namespace DiscordBridgePlus.Core;

public enum RouteKind
{
    Ignore = 0,
    ConfigurationCommand = 1,
    Reject = 2,
    Accept = 3,
}

public sealed class AuthorizedCharacter
{
    public string Name { get; set; } = string.Empty;
    public string World { get; set; } = string.Empty;
    public ulong ContentId { get; set; }

    public bool Matches(GameReadiness game)
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(game.CharacterName))
            return false;

        if (!Name.Equals(game.CharacterName, StringComparison.OrdinalIgnoreCase))
            return false;

        if (ContentId != 0 && game.ContentId != 0 && ContentId != game.ContentId)
            return false;

        if (!string.IsNullOrWhiteSpace(World)
            && !string.IsNullOrWhiteSpace(game.HomeWorld)
            && !World.Equals(game.HomeWorld, StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }
}

public sealed class ChannelOutgoingSettings
{
    public OutgoingChatMode Mode { get; set; } = OutgoingChatMode.Disabled;
    public OutgoingChatDestination? DefaultDestination { get; set; }
    public List<OutgoingChatDestination> AllowedDestinations { get; set; } = [];
    public bool AllowExplicitOverride { get; set; } = true;
}

public sealed class IncomingDiscordMessage
{
    public ulong MessageId { get; init; }
    public ulong ChannelId { get; init; }
    public ulong? GuildId { get; init; }
    public ulong AuthorId { get; init; }
    public bool IsBot { get; init; }
    public bool IsWebhook { get; init; }
    public bool IsOrdinaryUserMessage { get; init; } = true;
    public bool HasNonTextContent { get; init; }
    public string Content { get; init; } = string.Empty;
    public long TimestampUnixMs { get; init; }
}

public sealed class OutgoingPolicy
{
    public bool GloballyEnabled { get; init; }
    public ulong OwnerId { get; init; }
    public bool CharacterLockEnabled { get; init; } = true;
    public IReadOnlyList<AuthorizedCharacter> AuthorizedCharacters { get; init; } = [];
    public IReadOnlyList<ulong> AllowedGuildIds { get; init; } = [];
    public string BotCommandPrefix { get; init; } = "xl!";
    public int MaxMessageAgeMs { get; init; } = 15_000;
    public int MaxChatBoxCharacters { get; init; } = OutgoingDestinationCatalog.MaxChatBoxCharacters;
    public int MinimumIntervalMs { get; init; } = 1_200;
    public int MaxMessagesPerWindow { get; init; } = 5;
    public int RateWindowMs { get; init; } = 10_000;
    public int QueueExpiryMs { get; init; } = 4_000;
    public bool EchoSuppressionEnabled { get; init; } = true;
}

public sealed class GameReadiness
{
    public bool LoggedIn { get; init; }
    public string CharacterName { get; init; } = string.Empty;
    public string HomeWorld { get; init; } = string.Empty;
    public ulong ContentId { get; init; }
    public bool? InParty { get; init; }
    public bool? InAlliance { get; init; }
    public bool? InFreeCompany { get; init; }
    public bool?[] CrossWorldLinkshells { get; init; } = new bool?[8];
    public bool?[] Linkshells { get; init; } = new bool?[8];

    public static GameReadiness Offline { get; } = new();
}

public sealed class RouteInput
{
    public required IncomingDiscordMessage Message { get; init; }
    public ChannelOutgoingSettings? Channel { get; init; }
    public required OutgoingPolicy Policy { get; init; }
    public required GameReadiness Game { get; init; }
    public OutgoingChatDestination? ForcedDestination { get; init; }
    public TellAddress? ReplyTellTarget { get; init; }
    public long NowUnixMs { get; init; }
}

public sealed class RouteDecision
{
    public RouteKind Kind { get; init; }
    public OutgoingChatDestination? Destination { get; init; }
    public string SanitizedBody { get; init; } = string.Empty;
    public string ChatLine { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public bool Notify { get; init; }

    public static RouteDecision Ignore() => new() { Kind = RouteKind.Ignore };

    public static RouteDecision Configuration() => new() { Kind = RouteKind.ConfigurationCommand };

    public static RouteDecision Reject(string reason) => new()
    {
        Kind = RouteKind.Reject,
        Reason = reason,
        Notify = true,
    };

    public static RouteDecision Accept(OutgoingChatDestination destination, string body, string chatLine) => new()
    {
        Kind = RouteKind.Accept,
        Destination = destination,
        SanitizedBody = body,
        ChatLine = chatLine,
        Reason = OutgoingReasons.Submitted,
    };
}

public static class OutgoingReasons
{
    public const string Paused = "Outgoing messaging is paused.";
    public const string NotLoggedIn = "Character is not logged in.";
    public const string CharacterNotAuthorized = "Current character is not authorized.";
    public const string NoCharacterAuthorized = "No FFXIV character is authorized for outgoing chat.";
    public const string DestinationNotAllowed = "Destination is not allowed in this channel.";
    public const string NeedsExplicit = "Message requires an explicit destination such as !p, !a, or xl!say.";
    public const string UnsupportedCommand = "That command is not an allowed chat destination.";
    public const string Injection = "Message was rejected because a new line looked like a command.";
    public const string Attachments = "Attachments, stickers, and images are not sent to the game.";
    public const string Empty = "Message is empty.";
    public const string RateLimited = "Outgoing chat is rate limited. Wait a moment and try again.";
    public const string Expired = "That message expired before the game could accept it.";
    public const string Cancelled = "Outgoing chat was cancelled.";
    public const string CharacterChanged = "Character changed before the message could be sent.";
    public const string PartyUnavailable = "Party chat is unavailable because you are not in a party.";
    public const string AllianceUnavailable = "Alliance chat is unavailable because you are not in an alliance.";
    public const string FreeCompanyUnavailable = "Free Company chat is unavailable because this character is not in a Free Company.";
    public const string LinkshellMissing = "That linkshell slot is not registered on this character.";
    public const string Submitted = "Submitted to the game client. This does not confirm that the server delivered it to other players.";
    public const string GuildNotApproved = "This Discord server is not approved for outgoing chat.";
    public const string OverrideDisabled = "Explicit destinations are turned off for this channel.";
    public const string NoDefault = "This channel has no default outgoing destination.";
    public const string NoAllowed = "No outgoing destinations are allowed in this channel yet.";
    public const string GameUnavailable = "Game chat is currently unavailable.";
    public const string TellNeedsRecipient = "A tell needs a recipient. Reply to that person's message, or send !t Forename Surname@World message.";

    public static string TooLong(int actual, int limit) =>
        $"Message is {actual} characters with the chat command. The game chat box limit is {limit}. Shorten it and send it again.";
}

public static class OwnerIdentity
{
    public static ulong Resolve(ulong configuredOwnerId, string? legacyOwnerName)
    {
        if (configuredOwnerId != 0)
            return configuredOwnerId;

        return ulong.TryParse(legacyOwnerName, out var parsed) ? parsed : 0;
    }
}
