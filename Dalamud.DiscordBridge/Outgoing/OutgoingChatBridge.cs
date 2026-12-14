using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Discord;
using Discord.WebSocket;
using DiscordBridgePlus.Core;

namespace Dalamud.DiscordBridge.Outgoing;

internal sealed class OutgoingChatBridge : IDisposable
{
    private readonly DiscordBridgePlugin plugin;
    private readonly OutgoingPipeline pipeline = new();
    private readonly FrameworkGameChatSender sender = new();
    private bool disposed;

    public OutgoingChatBridge(DiscordBridgePlugin plugin)
    {
        this.plugin = plugin;
    }

    public OutgoingEchoTracker Echo => this.pipeline.Echo;

    public int PendingCount => this.pipeline.PendingCount;

    public string LastResult { get; private set; } = "No outgoing message yet.";

    public void InvalidatePending(string reason)
    {
        this.pipeline.Invalidate();
        this.LastResult = reason;
    }

    public async Task HandleIncomingAsync(SocketMessage message)
    {
        await this.EvaluateAsync(message, message.Content ?? string.Empty, null);
    }

    public async Task HandleSayAsync(SocketMessage message, OutgoingChatDestination destination, string body)
    {
        await this.EvaluateAsync(message, body, destination);
    }

    public async Task ExecuteCommandAsync(SocketMessage message, ParsedOutgoingCommand command)
    {
        if (command.Kind == OutgoingCommandKind.Error)
        {
            await ReplyAsync(message, "Outgoing chat", command.Error, false);
            return;
        }

        if (command.Kind == OutgoingCommandKind.Say)
        {
            await this.HandleSayAsync(message, command.Destination!.Value, command.SayBody);
            return;
        }

        if (command.Kind == OutgoingCommandKind.List)
        {
            var channel = this.plugin.Config.ChannelConfigs.TryGetValue(message.Channel.Id, out var existing)
                ? Copy(existing)
                : null;
            var policy = this.Policy();
            var text = OutgoingCommandParser.DescribeChannel(
                channel,
                policy.GloballyEnabled,
                this.CharacterAuthorized(policy),
                policy.OwnerId != 0);
            await ReplyAsync(message, "Outgoing channel", text, true);
            return;
        }

        if (command.Kind == OutgoingCommandKind.Status)
        {
            await ReplyAsync(message, "Bridge status", await this.BuildStatusAsync(message.Channel.Id), true);
            return;
        }

        if (!this.plugin.Config.ChannelConfigs.TryGetValue(message.Channel.Id, out var config))
            config = new Model.DiscordChannelConfig();

        var settings = Copy(config);
        var guilds = this.plugin.Config.AllowedGuildIds.ToList();
        var result = OutgoingCommandParser.Apply(command, settings, this.Policy(), guilds, GuildId(message));
        if (command.Kind == OutgoingCommandKind.Error || result == command.Error && command.Kind == OutgoingCommandKind.SetAllowed && result.StartsWith("The default", StringComparison.Ordinal))
        {
            await ReplyAsync(message, "Outgoing chat", result, false);
            return;
        }

        if (command.Kind == OutgoingCommandKind.Pause)
        {
            this.plugin.Config.OutgoingEnabled = false;
            this.InvalidatePending(OutgoingReasons.Paused);
            this.plugin.Config.Save();
            await ReplyAsync(message, "Outgoing chat", "Outgoing messaging is paused. Incoming FFXIV messages continue.", true);
            return;
        }

        if (command.Kind == OutgoingCommandKind.Resume)
        {
            if (result != "resumed")
            {
                await ReplyAsync(message, "Outgoing chat", result, false);
                return;
            }

            this.plugin.Config.OutgoingEnabled = true;
            this.plugin.Config.Save();
            await ReplyAsync(message, "Outgoing chat", "Outgoing messaging is on for channels that have it configured.", true);
            return;
        }

        if (result.StartsWith("The default destination", StringComparison.Ordinal)
            || result.StartsWith("Run setguild", StringComparison.Ordinal)
            || result.StartsWith("Unknown", StringComparison.Ordinal))
        {
            await ReplyAsync(message, "Outgoing chat", result, false);
            return;
        }

        CopyBack(settings, config);
        this.plugin.Config.ChannelConfigs[message.Channel.Id] = config;
        this.plugin.Config.AllowedGuildIds = guilds;
        this.plugin.Config.Save();
        await ReplyAsync(message, "Outgoing chat", result, true);
    }

    public void NoteEcho(EchoMatch match)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await this.plugin.Discord.TryAddReactionAsync(match.DiscordChannelId, match.DiscordMessageId, "\U0001F441");
            }
            catch (Exception ex)
            {
                Service.Logger.Debug(ex, "Could not mark the local chat echo.");
            }
        });
    }

    public void Dispose()
    {
        if (this.disposed)
            return;

        this.disposed = true;
        this.pipeline.Invalidate();
    }

    private async Task EvaluateAsync(SocketMessage message, string content, OutgoingChatDestination? forced)
    {
        if (this.disposed)
            return;

        var policy = this.Policy();
        this.plugin.Config.ChannelConfigs.TryGetValue(message.Channel.Id, out var config);
        ChannelOutgoingSettings? channel = config == null ? null : Copy(config);
        TellAddress? replyTarget = null;
        if (forced == null && config != null && config.OutgoingMode != OutgoingChatMode.Disabled)
            replyTarget = await this.ResolveReplyTellAsync(message, config);

        var incoming = new IncomingDiscordMessage
        {
            MessageId = message.Id,
            ChannelId = message.Channel.Id,
            GuildId = GuildId(message),
            AuthorId = message.Author.Id,
            IsBot = message.Author.IsBot,
            IsWebhook = message.Author.IsWebhook,
            IsOrdinaryUserMessage = message.Type is MessageType.Default or MessageType.Reply,
            HasNonTextContent = message.Attachments.Count > 0 || message.Stickers.Count > 0,
            Content = content,
            TimestampUnixMs = message.Timestamp.ToUnixTimeMilliseconds(),
        };

        PipelineOutcome outcome;
        try
        {
            outcome = await Service.Framework.RunOnFrameworkThread(() =>
            {
                var game = GameReadinessProbe.Capture();
                var handled = this.pipeline.Handle(new RouteInput
                {
                    Message = incoming,
                    Channel = channel,
                    Policy = policy,
                    Game = game,
                    ForcedDestination = forced,
                    ReplyTellTarget = replyTarget,
                    NowUnixMs = this.pipeline.Now,
                });
                if (handled.Status != PipelineStatus.Accepted || handled.Pending == null)
                    return handled;

                return this.pipeline.Execute(handled.Pending, policy, GameReadinessProbe.Capture(), this.sender);
            });
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, "Outgoing chat could not be scheduled.");
            this.LastResult = OutgoingReasons.GameUnavailable;
            await ReplyAsync(message, "Outgoing chat", OutgoingReasons.GameUnavailable, false);
            return;
        }

        await this.AcknowledgeAsync(message, outcome);
    }

    private async Task<TellAddress?> ResolveReplyTellAsync(SocketMessage message, Model.DiscordChannelConfig config)
    {
        if (message is not IUserMessage userMessage)
            return null;

        var reference = userMessage.Reference;
        if (reference?.MessageId.IsSpecified != true)
            return null;

        IMessage referenced = userMessage.ReferencedMessage;
        if (referenced == null)
        {
            try
            {
                referenced = await message.Channel.GetMessageAsync(reference.MessageId.Value).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Service.Logger.Debug(ex, "Could not read the Discord message being replied to.");
                return null;
            }
        }

        if (referenced == null)
            return null;

        var content = referenced.Content ?? string.Empty;
        string? embedAuthor = null;
        string? embedTitle = null;
        if (referenced.Embeds.Count > 0)
        {
            var embed = referenced.Embeds.First();
            embedAuthor = embed.Author?.Name;
            embedTitle = embed.Title;
            if (string.IsNullOrWhiteSpace(content))
                content = embed.Description ?? string.Empty;
        }

        var looksLikeTell = IsTellOnly(config)
            || TellAddress.LooksLikeTellRelay(content)
            || TellAddress.LooksLikeTellRelay(embedTitle);
        if (!looksLikeTell)
            return null;

        if (TellAddress.TryParseIdentity(referenced.Author.Username, out var fromAuthor))
            return fromAuthor;
        if (TellAddress.TryParseIdentity(embedAuthor, out var fromEmbed))
            return fromEmbed;
        if (TellAddress.TryFindIdentity(content, out var fromContent))
            return fromContent;

        return null;
    }

    private static bool IsTellOnly(Model.DiscordChannelConfig config)
    {
        var hasTell = false;
        foreach (var type in config.ChatTypes)
        {
            var name = type.ToString();
            if (name is "TellIncoming" or "TellOutgoing")
            {
                hasTell = true;
                continue;
            }

            if (OutgoingDestinationCatalog.TryMapIncoming(name, out var destination)
                && destination != OutgoingChatDestination.Tell)
                return false;
        }

        return hasTell;
    }

    private async Task AcknowledgeAsync(SocketMessage message, PipelineOutcome outcome)
    {
        this.LastResult = string.IsNullOrEmpty(outcome.Reason) ? outcome.Status.ToString() : outcome.Reason;
        if (outcome.Status == PipelineStatus.Submitted)
        {
            this.LastResult = OutgoingReasons.Submitted;
            if (!this.plugin.Config.DeliveryReactionsEnabled)
                return;

            if (!await TryReactAsync(message, "\u2705"))
                await ReplyAsync(message, "Outgoing chat", OutgoingReasons.Submitted, true);
            return;
        }

        if (!outcome.Notify)
            return;

        if (this.plugin.Config.DeliveryReactionsEnabled)
            await TryReactAsync(message, "\u274C");
        await ReplyAsync(message, "Outgoing chat", outcome.Reason, false);
    }

    private async Task<string> BuildStatusAsync(ulong channelId)
    {
        GameReadiness game;
        try
        {
            game = await Service.Framework.RunOnFrameworkThread(GameReadinessProbe.Capture);
        }
        catch (Exception)
        {
            game = GameReadiness.Offline;
        }

        var policy = this.Policy();
        var channel = this.plugin.Config.ChannelConfigs.TryGetValue(channelId, out var config) ? Copy(config) : null;
        var ready = this.plugin.Discord.IsConnected
            && policy.GloballyEnabled
            && policy.OwnerId != 0
            && game.LoggedIn
            && this.CharacterAuthorized(policy, game)
            && channel != null
            && channel.Mode != OutgoingChatMode.Disabled;

        var character = game.LoggedIn
            ? game.CharacterName + (string.IsNullOrEmpty(game.HomeWorld) ? string.Empty : " @ " + game.HomeWorld)
            : "(logged out)";

        return string.Join('\n',
        [
            "Discord bot: " + (this.plugin.Discord.IsConnected ? "connected" : "not connected"),
            "FFXIV: " + (game.LoggedIn ? "logged in" : "logged out"),
            "Character: " + character,
            "Character authorized: " + (this.CharacterAuthorized(policy, game) ? "yes" : "no"),
            "Outgoing messaging: " + (policy.GloballyEnabled ? "enabled" : "paused"),
            "Numerical owner configured: " + (policy.OwnerId != 0 ? "yes" : "no"),
            "This channel: " + (channel == null ? "not configured" : channel.Mode.ToString()),
            "Ready for outgoing chat: " + (ready ? "yes" : "no"),
            "Pending submissions: " + this.PendingCount,
            "Last result: " + this.LastResult,
            "A check mark means the game client accepted the chat box entry. It does not prove the server delivered it.",
        ]);
    }

    private bool CharacterAuthorized(OutgoingPolicy policy, GameReadiness? game = null)
    {
        if (!policy.CharacterLockEnabled)
            return true;
        if (policy.AuthorizedCharacters.Count == 0)
            return false;
        if (game == null || !game.LoggedIn)
            return policy.AuthorizedCharacters.Count > 0;

        return policy.AuthorizedCharacters.Any(character => character.Matches(game));
    }

    private OutgoingPolicy Policy()
    {
        var config = this.plugin.Config;
        return new OutgoingPolicy
        {
            GloballyEnabled = config.OutgoingEnabled,
            OwnerId = OwnerIdentity.Resolve(config.DiscordOwnerId, config.DiscordOwnerName),
            CharacterLockEnabled = config.CharacterLockEnabled,
            AuthorizedCharacters = config.AuthorizedCharacters
                .Select(character => new AuthorizedCharacter
                {
                    Name = character.Name,
                    World = character.World,
                    ContentId = character.ContentId,
                })
                .ToList(),
            AllowedGuildIds = config.AllowedGuildIds.ToList(),
            BotCommandPrefix = string.IsNullOrWhiteSpace(config.DiscordBotPrefix) ? "xl!" : config.DiscordBotPrefix,
            MinimumIntervalMs = config.OutgoingMinimumIntervalMs,
            MaxMessagesPerWindow = config.OutgoingMaxMessagesPerWindow,
            RateWindowMs = config.OutgoingRateWindowMs,
            EchoSuppressionEnabled = config.EchoSuppressionEnabled,
        };
    }

    private static ChannelOutgoingSettings Copy(Model.DiscordChannelConfig config) => new()
    {
        Mode = config.OutgoingMode,
        DefaultDestination = config.DefaultOutgoingDestination,
        AllowedDestinations = config.AllowedOutgoingDestinations.ToList(),
        AllowExplicitOverride = config.AllowExplicitOverride,
    };

    private static void CopyBack(ChannelOutgoingSettings settings, Model.DiscordChannelConfig config)
    {
        config.OutgoingMode = settings.Mode;
        config.DefaultOutgoingDestination = settings.DefaultDestination;
        config.AllowedOutgoingDestinations = settings.AllowedDestinations.ToList();
        config.AllowExplicitOverride = settings.AllowExplicitOverride;
    }

    private static ulong? GuildId(SocketMessage message)
    {
        if (message.Channel is SocketGuildChannel guildChannel)
            return guildChannel.Guild.Id;
        if (message.Channel is SocketThreadChannel thread)
            return thread.Guild.Id;
        return null;
    }

    private static async Task<bool> TryReactAsync(SocketMessage message, string emoji)
    {
        try
        {
            if (message is IUserMessage userMessage)
            {
                await userMessage.AddReactionAsync(new Emoji(emoji));
                return true;
            }
        }
        catch (Exception ex)
        {
            Service.Logger.Debug(ex, "Discord reaction was not added.");
        }

        return false;
    }

    private static async Task ReplyAsync(SocketMessage message, string title, string body, bool success)
    {
        try
        {
            await DiscordHandler.SendGenericEmbed(message.Channel, body, title, success ? 0x478CFF : 0xD10303u);
        }
        catch (Exception ex)
        {
            Service.Logger.Debug(ex, "Could not send an outgoing-chat reply.");
        }
    }
}
