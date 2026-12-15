namespace DiscordBridgePlus.Core;

public interface IClock
{
    long UnixMilliseconds { get; }
}

public interface IChatSubmitter
{
    void Submit(string chatLine);
}

public sealed class SystemClock : IClock
{
    public long UnixMilliseconds => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

public sealed class ProcessedMessageCache
{
    private readonly Dictionary<ulong, long> seen = [];
    private readonly long retentionMs;

    public ProcessedMessageCache(long retentionMs = 10 * 60 * 1000)
    {
        this.retentionMs = retentionMs;
    }

    public bool TryBegin(ulong messageId, long nowUnixMs)
    {
        Purge(nowUnixMs);
        if (messageId == 0)
            return true;
        if (seen.ContainsKey(messageId))
            return false;

        seen[messageId] = nowUnixMs;
        return true;
    }

    private void Purge(long nowUnixMs)
    {
        if (seen.Count == 0)
            return;

        List<ulong>? stale = null;
        foreach (var pair in seen)
        {
            if (nowUnixMs - pair.Value > retentionMs)
                (stale ??= []).Add(pair.Key);
        }

        if (stale == null)
            return;

        foreach (var id in stale)
            seen.Remove(id);
    }
}

public sealed class RateLimiter
{
    private readonly Queue<long> recent = new();
    private long lastAccepted;

    public bool TryAcquire(long nowUnixMs, int minimumIntervalMs, int maximumMessages, int windowMs)
    {
        while (recent.Count > 0 && nowUnixMs - recent.Peek() > windowMs)
            recent.Dequeue();

        if (lastAccepted != 0 && nowUnixMs - lastAccepted < minimumIntervalMs)
            return false;
        if (recent.Count >= maximumMessages)
            return false;

        recent.Enqueue(nowUnixMs);
        lastAccepted = nowUnixMs;
        return true;
    }
}

public readonly record struct EchoMatch(ulong DiscordChannelId, ulong DiscordMessageId, OutgoingChatDestination Destination);

public sealed class OutgoingEchoTracker
{
    private readonly List<EchoRecord> pending = [];
    private readonly long lifetimeMs;
    public bool Enabled { get; set; } = true;

    public OutgoingEchoTracker(long lifetimeMs = 20_000)
    {
        this.lifetimeMs = lifetimeMs;
    }

    public void Record(
        ulong discordMessageId,
        ulong discordChannelId,
        OutgoingChatDestination destination,
        string message,
        long nowUnixMs)
    {
        if (!Enabled)
            return;

        lock (pending)
        {
            Expire(nowUnixMs);
            pending.Add(new EchoRecord(
                discordMessageId,
                discordChannelId,
                destination,
                MessageSanitizer.NormalizeForEcho(message),
                nowUnixMs + lifetimeMs));
        }
    }

    public void Cancel(ulong discordMessageId)
    {
        lock (pending)
            pending.RemoveAll(record => record.DiscordMessageId == discordMessageId);
    }

    public bool TryConsume(
        string incomingChatType,
        string? sender,
        string? localPlayerName,
        string? message,
        long nowUnixMs,
        out EchoMatch match)
    {
        match = default;
        if (!Enabled)
            return false;
        // An outgoing tell is always this character speaking. The log names the recipient, not the sender.
        if (!string.Equals(incomingChatType, "TellOutgoing", StringComparison.Ordinal)
            && !IsLocalSender(sender, localPlayerName))
            return false;
        if (!OutgoingDestinationCatalog.TryMapIncoming(incomingChatType, out var destination))
            return false;

        var normalized = MessageSanitizer.NormalizeForEcho(message);
        lock (pending)
        {
            Expire(nowUnixMs);
            var index = pending.FindIndex(record =>
                record.Destination == destination && record.NormalizedMessage == normalized);
            if (index < 0)
                return false;

            var record = pending[index];
            pending.RemoveAt(index);
            match = new EchoMatch(record.DiscordChannelId, record.DiscordMessageId, record.Destination);
            return true;
        }
    }

    public static bool IsLocalSender(string? sender, string? localPlayerName)
    {
        if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(localPlayerName))
            return false;
        if (sender.Equals(localPlayerName, StringComparison.OrdinalIgnoreCase))
            return true;

        var index = sender.LastIndexOf(localPlayerName, StringComparison.OrdinalIgnoreCase);
        if (index <= 0 || index + localPlayerName.Length != sender.Length)
            return false;

        return !char.IsLetterOrDigit(sender[index - 1]);
    }

    private void Expire(long nowUnixMs) =>
        pending.RemoveAll(record => record.ExpiresAtUnixMs <= nowUnixMs);

    private sealed record EchoRecord(
        ulong DiscordMessageId,
        ulong DiscordChannelId,
        OutgoingChatDestination Destination,
        string NormalizedMessage,
        long ExpiresAtUnixMs);
}

public sealed class PendingSubmission
{
    public required long Id { get; init; }
    public required int Generation { get; init; }
    public required long ExpiresAtUnixMs { get; init; }
    public required ulong DiscordMessageId { get; init; }
    public required ulong DiscordChannelId { get; init; }
    public required ulong ContentId { get; init; }
    public required string CharacterName { get; init; }
    public required OutgoingChatDestination Destination { get; init; }
    public required string SanitizedBody { get; init; }
    public required string ChatLine { get; init; }
}

public enum PipelineStatus
{
    Ignored = 0,
    ConfigurationCommand = 1,
    Rejected = 2,
    Duplicate = 3,
    Accepted = 4,
    Submitted = 5,
    Cancelled = 6,
}

public sealed class PipelineOutcome
{
    public PipelineStatus Status { get; init; }
    public RouteDecision? Decision { get; init; }
    public PendingSubmission? Pending { get; init; }
    public string Reason { get; init; } = string.Empty;
    public bool Notify { get; init; }
    public bool EchoConsumedDuringSubmit { get; init; }
}

public sealed class OutgoingPipeline
{
    private readonly IClock clock;
    private readonly ProcessedMessageCache processed = new();
    private readonly RateLimiter rate = new();
    private readonly object gate = new();
    private int generation = 1;
    private long nextId = 1;
    private int pendingCount;

    public OutgoingPipeline(IClock? clock = null)
    {
        this.clock = clock ?? new SystemClock();
    }

    public OutgoingEchoTracker Echo { get; } = new();

    public long Now => clock.UnixMilliseconds;

    public int PendingCount
    {
        get { lock (gate) return pendingCount; }
    }

    public PipelineOutcome Handle(RouteInput input)
    {
        var decision = OutgoingChatRouter.Evaluate(input);
        if (decision.Kind is RouteKind.Accept or RouteKind.Reject)
        {
            if (!processed.TryBegin(input.Message.MessageId, input.NowUnixMs))
            {
                return new PipelineOutcome
                {
                    Status = PipelineStatus.Duplicate,
                    Decision = decision,
                };
            }
        }

        if (decision.Kind == RouteKind.Ignore)
            return new PipelineOutcome { Status = PipelineStatus.Ignored, Decision = decision };
        if (decision.Kind == RouteKind.ConfigurationCommand)
            return new PipelineOutcome { Status = PipelineStatus.ConfigurationCommand, Decision = decision };
        if (decision.Kind == RouteKind.Reject)
        {
            return new PipelineOutcome
            {
                Status = PipelineStatus.Rejected,
                Decision = decision,
                Reason = decision.Reason,
                Notify = decision.Notify,
            };
        }

        if (!rate.TryAcquire(
                input.NowUnixMs,
                input.Policy.MinimumIntervalMs,
                input.Policy.MaxMessagesPerWindow,
                input.Policy.RateWindowMs))
        {
            return new PipelineOutcome
            {
                Status = PipelineStatus.Rejected,
                Decision = decision,
                Reason = OutgoingReasons.RateLimited,
                Notify = true,
            };
        }

        PendingSubmission pending;
        lock (gate)
        {
            pending = new PendingSubmission
            {
                Id = nextId++,
                Generation = generation,
                ExpiresAtUnixMs = input.NowUnixMs + input.Policy.QueueExpiryMs,
                DiscordMessageId = input.Message.MessageId,
                DiscordChannelId = input.Message.ChannelId,
                ContentId = input.Game.ContentId,
                CharacterName = input.Game.CharacterName,
                Destination = decision.Destination!.Value,
                SanitizedBody = decision.SanitizedBody,
                ChatLine = decision.ChatLine,
            };
            pendingCount++;
        }

        return new PipelineOutcome
        {
            Status = PipelineStatus.Accepted,
            Decision = decision,
            Pending = pending,
            Reason = OutgoingReasons.Submitted,
        };
    }

    public PipelineOutcome Execute(PendingSubmission pending, OutgoingPolicy policy, GameReadiness game, IChatSubmitter submitter)
    {
        var now = clock.UnixMilliseconds;
        lock (gate)
        {
            if (pending.Generation != generation)
            {
                pendingCount = Math.Max(0, pendingCount - 1);
                return Cancelled(OutgoingReasons.Cancelled);
            }

            pendingCount = Math.Max(0, pendingCount - 1);
        }

        if (now > pending.ExpiresAtUnixMs)
            return Rejected(OutgoingReasons.Expired);
        if (!policy.GloballyEnabled)
            return Rejected(OutgoingReasons.Paused);
        if (!game.LoggedIn)
            return Rejected(OutgoingReasons.NotLoggedIn);

        var sameCharacter = pending.ContentId != 0 && game.ContentId != 0
            ? pending.ContentId == game.ContentId
            : pending.CharacterName.Equals(game.CharacterName, StringComparison.OrdinalIgnoreCase);
        if (!sameCharacter || (policy.CharacterLockEnabled && !policy.AuthorizedCharacters.Any(character => character.Matches(game))))
            return Rejected(OutgoingReasons.CharacterChanged);

        Echo.Enabled = policy.EchoSuppressionEnabled;
        Echo.Record(pending.DiscordMessageId, pending.DiscordChannelId, pending.Destination, pending.SanitizedBody, now);
        try
        {
            submitter.Submit(pending.ChatLine);
        }
        catch (Exception)
        {
            Echo.Cancel(pending.DiscordMessageId);
            return Rejected(OutgoingReasons.GameUnavailable);
        }

        return new PipelineOutcome
        {
            Status = PipelineStatus.Submitted,
            Pending = pending,
            Reason = OutgoingReasons.Submitted,
        };
    }

    public void Invalidate()
    {
        lock (gate)
        {
            generation++;
            pendingCount = 0;
        }
    }

    private static PipelineOutcome Rejected(string reason) => new()
    {
        Status = PipelineStatus.Rejected,
        Reason = reason,
        Notify = true,
    };

    private static PipelineOutcome Cancelled(string reason) => new()
    {
        Status = PipelineStatus.Cancelled,
        Reason = reason,
        Notify = true,
    };
}
