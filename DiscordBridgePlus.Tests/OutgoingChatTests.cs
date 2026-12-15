using DiscordBridgePlus.Core;

namespace DiscordBridgePlus.Tests;

public sealed class OutgoingChatTests
{
    private const ulong Owner = 100;
    private const ulong ChannelId = 42;
    private const long Now = 1_700_000_000_000;

    [Fact]
    public void Automatic_cwls2_routes_plain_text()
    {
        var decision = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "Hey everyone! Anyone doing roulettes tonight?");
        Assert.Equal(RouteKind.Accept, decision.Kind);
        Assert.Equal("/cwl2 Hey everyone! Anyone doing roulettes tonight?", decision.ChatLine);
    }

    [Fact]
    public void Unknown_free_company_membership_does_not_block_chat()
    {
        var unknown = Route(Auto(OutgoingChatDestination.FreeCompany), "Good morning", game: Online(inFreeCompany: null));
        Assert.Equal(RouteKind.Accept, unknown.Kind);
        Assert.Equal("/fc Good morning", unknown.ChatLine);

        var absent = Route(Auto(OutgoingChatDestination.FreeCompany), "Good morning", game: Online(inFreeCompany: false));
        Assert.Equal(OutgoingReasons.FreeCompanyUnavailable, absent.Reason);
    }

    [Fact]
    public void Automatic_cwls1_and_fc_route_plain_text()
    {
        var friends = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell1), "Hello friends");
        var company = Route(Auto(OutgoingChatDestination.FreeCompany), "Good morning");
        Assert.Equal("/cwl1 Hello friends", friends.ChatLine);
        Assert.Equal("/fc Good morning", company.ChatLine);
    }

    [Fact]
    public void Manual_party_and_alliance_prefixes_route()
    {
        var channel = Manual(OutgoingChatDestination.Party, OutgoingChatDestination.Alliance);
        Assert.Equal("/p I'll be ready in a minute.", Route(channel, "/p I'll be ready in a minute.").ChatLine);
        Assert.Equal("/a Thanks for the run everyone!", Route(channel, "/a Thanks for the run everyone!").ChatLine);
        Assert.Equal("/p I'll be ready in a minute.", Route(channel, "!p I'll be ready in a minute.").ChatLine);
        Assert.Equal("/a Thanks for the run everyone!", Route(channel, "!a Thanks for the run everyone!").ChatLine);
    }

    [Fact]
    public void Say_command_uses_forced_destination_without_becoming_a_chat_command()
    {
        Assert.True(OutgoingCommandParser.TryParse("xl!say p I'll be ready in a minute.", "xl!", out var command));
        Assert.Equal(OutgoingCommandKind.Say, command.Kind);
        var decision = Route(
            Manual(OutgoingChatDestination.Party, OutgoingChatDestination.Alliance),
            command.SayBody,
            forced: command.Destination);
        Assert.Equal("/p I'll be ready in a minute.", decision.ChatLine);
    }

    [Fact]
    public void Manual_plain_text_is_not_submitted()
    {
        var decision = Route(Manual(OutgoingChatDestination.Party, OutgoingChatDestination.Alliance), "I'll just type normally");
        Assert.Equal(RouteKind.Reject, decision.Kind);
        Assert.Equal(OutgoingReasons.NeedsExplicit, decision.Reason);
        Assert.Equal(string.Empty, decision.ChatLine);
    }

    [Fact]
    public void Prohibited_destination_is_rejected()
    {
        var decision = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "/fc Good morning");
        Assert.Equal(RouteKind.Reject, decision.Kind);
        Assert.Equal(OutgoingReasons.DestinationNotAllowed, decision.Reason);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Bots_and_webhooks_are_ignored(bool bot, bool webhook)
    {
        var decision = Route(Auto(OutgoingChatDestination.FreeCompany), "hello", bot: bot, webhook: webhook);
        Assert.Equal(RouteKind.Ignore, decision.Kind);
    }

    [Fact]
    public void Unauthorized_user_is_ignored()
    {
        var decision = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "hello", author: 999);
        Assert.Equal(RouteKind.Ignore, decision.Kind);
        Assert.False(decision.Notify);
    }

    [Fact]
    public void Configuration_command_is_not_chat()
    {
        var decision = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "xl!setoutgoing cwls2");
        Assert.Equal(RouteKind.ConfigurationCommand, decision.Kind);
        Assert.Equal(string.Empty, decision.ChatLine);
    }

    [Fact]
    public void Logged_out_and_wrong_character_are_rejected()
    {
        var loggedOut = Route(Auto(OutgoingChatDestination.FreeCompany), "hello", game: GameReadiness.Offline);
        Assert.Equal(OutgoingReasons.NotLoggedIn, loggedOut.Reason);

        var wrong = Route(Auto(OutgoingChatDestination.FreeCompany), "hello", game: Online(name: "Other Character", contentId: 7));
        Assert.Equal(OutgoingReasons.CharacterNotAuthorized, wrong.Reason);
    }

    [Fact]
    public void Missing_owner_id_fails_closed()
    {
        var decision = Route(Auto(OutgoingChatDestination.FreeCompany), "hello", ownerId: 0);
        Assert.Equal(RouteKind.Ignore, decision.Kind);
    }

    [Fact]
    public void Paused_and_incoming_only_do_not_submit()
    {
        var paused = Route(Auto(OutgoingChatDestination.FreeCompany), "hello", enabled: false);
        Assert.Equal(OutgoingReasons.Paused, paused.Reason);

        var incoming = Route(new ChannelOutgoingSettings(), "hello");
        Assert.Equal(RouteKind.Ignore, incoming.Kind);
    }

    [Fact]
    public void Unsupported_command_and_newline_injection_are_rejected()
    {
        var command = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "/logout");
        Assert.Equal(OutgoingReasons.UnsupportedCommand, command.Reason);

        var injected = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "hello\n/logout");
        Assert.Equal(OutgoingReasons.Injection, injected.Reason);

        var multiline = Route(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "hello\neveryone");
        Assert.Equal("/cwl2 hello everyone", multiline.ChatLine);
    }

    [Fact]
    public void Overlong_message_is_rejected_without_truncation()
    {
        var decision = Route(Auto(OutgoingChatDestination.Party), new string('a', 500));
        Assert.Equal(RouteKind.Reject, decision.Kind);
        Assert.Contains("500", decision.Reason, StringComparison.Ordinal);
        Assert.Equal(string.Empty, decision.ChatLine);
    }

    [Fact]
    public void Mentions_are_not_left_as_markup()
    {
        var decision = Route(Auto(OutgoingChatDestination.FreeCompany), "Hello <@123> <:smile:99> **friend**");
        Assert.Equal("/fc Hello @user friend", decision.ChatLine);
    }

    [Fact]
    public void Discord_smiley_emoji_becomes_text()
    {
        var slight = Route(Auto(OutgoingChatDestination.Party), "See you \U0001F642");
        var grin = Route(Auto(OutgoingChatDestination.Party), "See you \U0001F604");
        var emojiHeart = Route(Auto(OutgoingChatDestination.Party), "Thanks \u2764\uFE0F");
        var suitHeart = Route(Auto(OutgoingChatDestination.Party), "Thanks \u2665");
        var symbols = Route(Auto(OutgoingChatDestination.Party), "\u2665\u2605\u266A\u2600\u2713\u2192\u2460");
        Assert.Equal("/p See you :)", slight.ChatLine);
        Assert.Equal("/p See you :D", grin.ChatLine);
        Assert.Equal("/p Thanks \u2665", emojiHeart.ChatLine);
        Assert.Equal("/p Thanks \u2665", suitHeart.ChatLine);
        Assert.Equal("/p \u2665\u2605\u266A\u2600\u2713\u2192\u2460", symbols.ChatLine);
    }

    [Fact]
    public void Other_emoji_are_not_sent_to_the_game()
    {
        var decision = Route(Auto(OutgoingChatDestination.Party), "Party \U0001F389 time <a:dance:5>");
        Assert.Equal("/p Party time", decision.ChatLine);

        var onlyEmoji = Route(Auto(OutgoingChatDestination.Party), "\U0001F389");
        Assert.Equal(RouteKind.Reject, onlyEmoji.Kind);
        Assert.Equal(OutgoingReasons.Empty, onlyEmoji.Reason);
    }

    [Fact]
    public void Duplicate_event_submits_once_and_old_messages_are_not_replayed()
    {
        var clock = new FixedClock(Now);
        var pipeline = new OutgoingPipeline(clock);
        var submitter = new RecordingSubmitter();
        var first = pipeline.Handle(Input(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "hello", messageId: 5));
        var second = pipeline.Handle(Input(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "hello", messageId: 5));
        Assert.Equal(PipelineStatus.Accepted, first.Status);
        Assert.Equal(PipelineStatus.Duplicate, second.Status);

        var executed = pipeline.Execute(first.Pending!, Policy(), Online(), submitter);
        Assert.Equal(PipelineStatus.Submitted, executed.Status);
        Assert.Equal(["/cwl2 hello"], submitter.Lines);

        var replay = pipeline.Handle(Input(
            Auto(OutgoingChatDestination.CrossWorldLinkshell2),
            "old message",
            messageId: 6,
            timestamp: Now - 60_000));
        Assert.Equal(PipelineStatus.Ignored, replay.Status);
    }

    [Fact]
    public void Character_change_and_unload_cancel_pending_submission()
    {
        var pipeline = new OutgoingPipeline(new FixedClock(Now));
        var submitter = new RecordingSubmitter();
        var pending = pipeline.Handle(Input(Auto(OutgoingChatDestination.FreeCompany), "hello")).Pending!;

        var changed = pipeline.Execute(pending, Policy(), Online(name: "Other Character", contentId: 99), submitter);
        Assert.Equal(OutgoingReasons.CharacterChanged, changed.Reason);
        Assert.Empty(submitter.Lines);

        var again = pipeline.Handle(Input(Auto(OutgoingChatDestination.FreeCompany), "hello again", messageId: 8, now: Now + 5_000)).Pending!;
        pipeline.Invalidate();
        var cancelled = pipeline.Execute(again, Policy(), Online(), submitter);
        Assert.Equal(PipelineStatus.Cancelled, cancelled.Status);
        Assert.Empty(submitter.Lines);
    }

    [Fact]
    public void Echo_suppresses_only_the_matching_remote_submission()
    {
        var clock = new FixedClock(Now);
        var pipeline = new OutgoingPipeline(clock);
        var consumedDuringSend = false;
        var submitter = new RecordingSubmitter(() =>
        {
            consumedDuringSend = pipeline.Echo.TryConsume(
                "CrossLinkShell2",
                "Test Character",
                "Test Character",
                "Good morning everyone!",
                clock.UnixMilliseconds,
                out var match);
            Assert.True(consumedDuringSend);
            Assert.Equal(ChannelId, match.DiscordChannelId);
        });

        var pending = pipeline.Handle(Input(Auto(OutgoingChatDestination.CrossWorldLinkshell2), "Good morning everyone!")).Pending!;
        Assert.Equal(PipelineStatus.Submitted, pipeline.Execute(pending, Policy(), Online(), submitter).Status);
        Assert.True(consumedDuringSend);

        Assert.False(pipeline.Echo.TryConsume("CrossLinkShell2", "Test Character", "Test Character", "Good morning everyone!", Now, out _));
        Assert.False(pipeline.Echo.TryConsume("CrossLinkShell2", "Someone Else", "Test Character", "Good morning everyone!", Now, out _));

        pipeline.Echo.Record(1, ChannelId, OutgoingChatDestination.CrossWorldLinkshell2, "Same text", Now);
        Assert.False(pipeline.Echo.TryConsume("CrossLinkShell2", "Someone Else", "Test Character", "Same text", Now, out _));
        Assert.True(pipeline.Echo.TryConsume("CrossLinkShell2", "1. Test Character", "Test Character", "Same text", Now, out var local));
        Assert.Equal(ChannelId, local.DiscordChannelId);
        Assert.False(pipeline.Echo.TryConsume("Party", "Test Character", "Test Character", "typed in game", Now, out _));
    }

    [Fact]
    public void Outgoing_tell_from_discord_is_not_relayed_back()
    {
        Assert.True(TellAddress.TryParseIdentity("Forename Surname@World", out var target));
        var pipeline = new OutgoingPipeline(new FixedClock(Now));
        var pending = pipeline.Handle(Input(Manual(OutgoingChatDestination.Tell), "On my way", reply: target)).Pending!;
        Assert.Equal(PipelineStatus.Submitted, pipeline.Execute(pending, Policy(), Online(), new RecordingSubmitter()).Status);

        Assert.False(pipeline.Echo.TryConsume("TellOutgoing", "Other Person", "Test Character", "Typed in the game", Now, out _));
        Assert.True(pipeline.Echo.TryConsume("TellOutgoing", "Other Person", "Test Character", "On my way", Now, out var echo));
        Assert.Equal(ChannelId, echo.DiscordChannelId);
    }

    [Fact]
    public void Rate_limit_blocks_a_burst()
    {
        var pipeline = new OutgoingPipeline(new FixedClock(Now));
        Assert.Equal(PipelineStatus.Accepted, pipeline.Handle(Input(Auto(OutgoingChatDestination.Party), "one", messageId: 1)).Status);
        var second = pipeline.Handle(Input(Auto(OutgoingChatDestination.Party), "two", messageId: 2, timestamp: Now + 100));
        Assert.Equal(OutgoingReasons.RateLimited, second.Reason);
    }

    [Fact]
    public void Legacy_import_preserves_channels_and_leaves_outgoing_disabled()
    {
        const string json = """
            {
              "DiscordToken": "fixture-secret-marker",
              "DiscordOwnerName": "123456789012345678",
              "DiscordBotPrefix": "xl!",
              "ChannelConfigs": {
                "111": {
                  "ChatTypes": [32, 37],
                  "WebhookId": 5,
                  "IsBidirectional": true,
                  "IsContentFinder": false
                }
              }
            }
            """;

        var inspection = LegacyConfigDocument.Inspect(json);
        Assert.False(inspection.EnableOutgoingAfterImport);
        Assert.Equal(123456789012345678UL, inspection.OwnerIdFromLegacyName);
        var compact = string.Concat(inspection.ChannelConfigsJson.Where(ch => !char.IsWhiteSpace(ch)));
        Assert.Contains("\"ChatTypes\":[32,37]", compact, StringComparison.Ordinal);
        Assert.True(inspection.LegacyBidirectionalFlagPresent);
        Assert.Equal(0UL, OwnerIdentity.Resolve(0, "legacy-username"));
    }

    [Fact]
    public void Commands_configure_the_four_channel_shapes()
    {
        var channel = new ChannelOutgoingSettings();
        Apply("xl!setoutgoing cwls2", channel);
        Assert.Equal(OutgoingChatMode.Automatic, channel.Mode);
        Assert.Equal(OutgoingChatDestination.CrossWorldLinkshell2, channel.DefaultDestination);
        Assert.Equal([OutgoingChatDestination.CrossWorldLinkshell2], channel.AllowedDestinations);

        Apply("xl!setoutgoing manual", channel);
        Apply("xl!setallowed p,alliance", channel);
        Assert.Equal(OutgoingChatMode.Manual, channel.Mode);
        Assert.Equal(
            [OutgoingChatDestination.Party, OutgoingChatDestination.Alliance],
            channel.AllowedDestinations);

        Apply("xl!setoutgoing none", channel);
        Assert.Equal(OutgoingChatMode.Disabled, channel.Mode);
    }

    [Fact]
    public void Catalog_uses_verified_short_aliases()
    {
        Assert.Equal("/p", Info(OutgoingChatDestination.Party).Command);
        Assert.Equal("/a", Info(OutgoingChatDestination.Alliance).Command);
        Assert.Equal("/fc", Info(OutgoingChatDestination.FreeCompany).Command);
        Assert.Equal("/cwl2", Info(OutgoingChatDestination.CrossWorldLinkshell2).Command);
        Assert.Equal("/l8", Info(OutgoingChatDestination.Linkshell8).Command);
        Assert.Equal("/tell", Info(OutgoingChatDestination.Tell).Command);
        Assert.Equal(20, OutgoingDestinationCatalog.All.Count);
        Assert.True(OutgoingDestinationCatalog.TryMapIncoming("TellIncoming", out var tell));
        Assert.Equal(OutgoingChatDestination.Tell, tell);
        Assert.True(OutgoingDestinationCatalog.TryMapIncoming("TellOutgoing", out var outgoingTell));
        Assert.Equal(OutgoingChatDestination.Tell, outgoingTell);
    }

    [Fact]
    public void Tell_command_submits_one_tell()
    {
        var channel = Manual(OutgoingChatDestination.Tell);
        Assert.Equal("/tell Forename Surname@World On my way.", Route(channel, "!t Forename Surname@World On my way.").ChatLine);
        Assert.Equal("/tell Forename Surname@World On my way.", Route(channel, "!tell Forename Surname@World On my way.").ChatLine);
        Assert.Equal("/tell Forename Surname@World On my way.", Route(channel, "!whisper Forename Surname＠World On my way.").ChatLine);
    }

    [Fact]
    public void Tell_reply_uses_the_referenced_character()
    {
        Assert.True(TellAddress.TryParseIdentity("Forename Surname＠World", out var target));
        var decision = Route(Manual(OutgoingChatDestination.Tell), "On my way.", reply: target);
        Assert.Equal(RouteKind.Accept, decision.Kind);
        Assert.Equal("/tell Forename Surname@World On my way.", decision.ChatLine);
    }

    [Fact]
    public void Tell_reply_does_not_override_an_explicit_destination()
    {
        Assert.True(TellAddress.TryParseIdentity("Forename Surname@World", out var target));
        var decision = Route(
            Manual(OutgoingChatDestination.Tell, OutgoingChatDestination.Party),
            "!p I'll be ready in a minute.",
            reply: target);
        Assert.Equal("/p I'll be ready in a minute.", decision.ChatLine);
    }

    [Fact]
    public void Tell_without_a_recipient_is_rejected()
    {
        var decision = Route(Manual(OutgoingChatDestination.Tell), "On my way.");
        Assert.Equal(RouteKind.Reject, decision.Kind);
        Assert.Equal(OutgoingReasons.TellNeedsRecipient, decision.Reason);
        Assert.Equal(string.Empty, decision.ChatLine);
    }

    [Fact]
    public void Tell_rejects_a_command_hidden_in_the_message()
    {
        var decision = Route(Manual(OutgoingChatDestination.Tell), "!t Forename Surname@World /logout");
        Assert.Equal(OutgoingReasons.UnsupportedCommand, decision.Reason);
        Assert.Equal(string.Empty, decision.ChatLine);
    }

    [Fact]
    public void Tell_say_command_uses_the_typed_recipient()
    {
        Assert.True(OutgoingCommandParser.TryParse("xl!say t Forename Surname@World On my way.", "xl!", out var command));
        var decision = Route(Manual(OutgoingChatDestination.Tell), command.SayBody, forced: command.Destination);
        Assert.Equal("/tell Forename Surname@World On my way.", decision.ChatLine);
    }

    [Fact]
    public void Tell_identity_parses_relay_names_and_ignores_commands()
    {
        Assert.True(TellAddress.TryParseIdentity("Forename Surname＠World", out var address));
        Assert.Equal("Forename Surname@World", address.Target);
        Assert.True(TellAddress.LooksLikeTellRelay("**[tell]** hello"));
        Assert.True(TellAddress.TryFindIdentity("**[tell]** Forename Surname＠World: hello", out var found));
        Assert.Equal("Forename", found.Forename);
        Assert.Equal("tell Forename Surname@World", TellAddress.WithRecipient("tell", "Forename Surname@World"));
        Assert.True(TellAddress.LooksLikeTellRelay("**[tell Forename Surname@World]** On my way"));
        Assert.True(TellAddress.TryReadLabeledRecipient("**[tell Forename Surname＠World]** On my way", out var labeled));
        Assert.Equal("Forename Surname@World", labeled.Target);
        Assert.False(TellAddress.TryReadLabeledRecipient("**[tell]** Forename Surname@World: hello", out _));
        Assert.False(TellAddress.TryParseMessage("!logout", out _, out _));
        Assert.False(TellAddress.TryParseIdentity("not a character", out _));
    }

    private static void Apply(string content, ChannelOutgoingSettings channel)
    {
        Assert.True(OutgoingCommandParser.TryParse(content, "xl!", out var command));
        OutgoingCommandParser.Apply(command, channel, Policy(), [], null);
    }

    private static OutgoingDestinationInfo Info(OutgoingChatDestination destination)
    {
        Assert.True(OutgoingDestinationCatalog.TryGet(destination, out var info));
        return info;
    }

    private static RouteDecision Route(
        ChannelOutgoingSettings channel,
        string content,
        ulong author = Owner,
        bool bot = false,
        bool webhook = false,
        bool enabled = true,
        ulong ownerId = Owner,
        GameReadiness? game = null,
        OutgoingChatDestination? forced = null,
        TellAddress? reply = null)
    {
        return OutgoingChatRouter.Evaluate(Input(channel, content, author, bot, webhook, enabled, ownerId, game, forced, reply: reply));
    }

    private static RouteInput Input(
        ChannelOutgoingSettings channel,
        string content,
        ulong author = Owner,
        bool bot = false,
        bool webhook = false,
        bool enabled = true,
        ulong ownerId = Owner,
        GameReadiness? game = null,
        OutgoingChatDestination? forced = null,
        ulong messageId = 1,
        long? timestamp = null,
        long? now = null,
        TellAddress? reply = null)
    {
        var current = now ?? Now;
        return new RouteInput
        {
            Message = new IncomingDiscordMessage
            {
                MessageId = messageId,
                ChannelId = ChannelId,
                GuildId = 7,
                AuthorId = author,
                IsBot = bot,
                IsWebhook = webhook,
                Content = content,
                TimestampUnixMs = timestamp ?? current,
            },
            Channel = channel,
            Policy = Policy(enabled, ownerId),
            Game = game ?? Online(),
            ForcedDestination = forced,
            ReplyTellTarget = reply,
            NowUnixMs = current,
        };
    }

    private static OutgoingPolicy Policy(bool enabled = true, ulong ownerId = Owner) => new()
    {
        GloballyEnabled = enabled,
        OwnerId = ownerId,
        CharacterLockEnabled = true,
        AuthorizedCharacters =
        [
            new AuthorizedCharacter { Name = "Test Character", World = "TestWorld", ContentId = 42 },
        ],
    };

    private static ChannelOutgoingSettings Auto(OutgoingChatDestination destination) => new()
    {
        Mode = OutgoingChatMode.Automatic,
        DefaultDestination = destination,
        AllowedDestinations = [destination],
    };

    private static ChannelOutgoingSettings Manual(params OutgoingChatDestination[] allowed) => new()
    {
        Mode = OutgoingChatMode.Manual,
        AllowedDestinations = allowed.ToList(),
    };

    private static GameReadiness Online(string name = "Test Character", ulong contentId = 42, bool? inFreeCompany = true)
    {
        var present = Enumerable.Repeat((bool?)true, 8).ToArray();
        return new GameReadiness
        {
            LoggedIn = true,
            CharacterName = name,
            HomeWorld = "TestWorld",
            ContentId = contentId,
            InParty = true,
            InAlliance = true,
            InFreeCompany = inFreeCompany,
            CrossWorldLinkshells = present,
            Linkshells = (bool?[])present.Clone(),
        };
    }

    private sealed class FixedClock(long now) : IClock
    {
        public long UnixMilliseconds { get; set; } = now;
    }

    private sealed class RecordingSubmitter : IChatSubmitter
    {
        private readonly Action? duringSubmit;
        public List<string> Lines { get; } = [];

        public RecordingSubmitter(Action? duringSubmit = null)
        {
            this.duringSubmit = duringSubmit;
        }

        public void Submit(string chatLine)
        {
            Lines.Add(chatLine);
            duringSubmit?.Invoke();
        }
    }
}
