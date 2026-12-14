namespace DiscordBridgePlus.Core;

public static class OutgoingChatRouter
{
    public static RouteDecision Evaluate(RouteInput input)
    {
        var message = input.Message;
        var policy = input.Policy;

        if (message.IsBot || message.IsWebhook || !message.IsOrdinaryUserMessage)
            return RouteDecision.Ignore();

        if (IsConfigurationCommand(message.Content, policy.BotCommandPrefix))
            return RouteDecision.Configuration();

        if (policy.OwnerId == 0 || message.AuthorId != policy.OwnerId)
            return RouteDecision.Ignore();

        if (message.TimestampUnixMs > 0
            && input.NowUnixMs > 0
            && input.NowUnixMs - message.TimestampUnixMs > policy.MaxMessageAgeMs)
            return RouteDecision.Ignore();

        if (policy.AllowedGuildIds.Count > 0
            && (message.GuildId == null || !policy.AllowedGuildIds.Contains(message.GuildId.Value)))
            return RouteDecision.Reject(OutgoingReasons.GuildNotApproved);

        var channel = input.Channel;
        if (channel == null || channel.Mode == OutgoingChatMode.Disabled)
            return RouteDecision.Ignore();

        if (!policy.GloballyEnabled)
            return RouteDecision.Reject(OutgoingReasons.Paused);

        if (message.HasNonTextContent)
            return RouteDecision.Reject(OutgoingReasons.Attachments);

        if (!TryResolveDestination(input, out var destination, out var body, out var tellTarget, out var failure))
            return RouteDecision.Reject(failure);

        if (destination == OutgoingChatDestination.Tell && tellTarget == null)
            return RouteDecision.Reject(OutgoingReasons.TellNeedsRecipient);

        if (StartsWithCommandToken(body))
            return RouteDecision.Reject(OutgoingReasons.UnsupportedCommand);

        var sanitized = MessageSanitizer.Sanitize(body);
        if (!sanitized.Ok)
            return RouteDecision.Reject(sanitized.Error ?? OutgoingReasons.Empty);

        var chatLine = destination == OutgoingChatDestination.Tell
            ? tellTarget!.ToCommand(sanitized.Text)
            : OutgoingDestinationCatalog.ChatLine(destination, sanitized.Text);
        if (chatLine.Length > policy.MaxChatBoxCharacters)
            return RouteDecision.Reject(OutgoingReasons.TooLong(chatLine.Length, policy.MaxChatBoxCharacters));

        if (!input.Game.LoggedIn)
            return RouteDecision.Reject(OutgoingReasons.NotLoggedIn);

        if (policy.CharacterLockEnabled)
        {
            if (policy.AuthorizedCharacters.Count == 0)
                return RouteDecision.Reject(OutgoingReasons.NoCharacterAuthorized);

            if (!policy.AuthorizedCharacters.Any(character => character.Matches(input.Game)))
                return RouteDecision.Reject(OutgoingReasons.CharacterNotAuthorized);
        }

        if (!DestinationAvailable(destination, input.Game, out var availabilityReason))
            return RouteDecision.Reject(availabilityReason);

        return RouteDecision.Accept(destination, sanitized.Text, chatLine);
    }

    public static bool IsConfigurationCommand(string? content, string? prefix)
    {
        if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(prefix))
            return false;

        return content.StartsWith(prefix, StringComparison.Ordinal);
    }

    private static bool TryResolveDestination(
        RouteInput input,
        out OutgoingChatDestination destination,
        out string body,
        out TellAddress? tellTarget,
        out string failure)
    {
        destination = default;
        body = string.Empty;
        tellTarget = null;
        var channel = input.Channel!;

        if (input.ForcedDestination != null)
        {
            if (channel.Mode == OutgoingChatMode.Automatic && !channel.AllowExplicitOverride)
            {
                failure = OutgoingReasons.OverrideDisabled;
                return false;
            }

            destination = input.ForcedDestination.Value;
            if (!TryBindTell(destination, input.Message.Content, input.ReplyTellTarget, out body, out tellTarget, out failure))
                return false;

            return Allow(channel, destination, out failure);
        }

        if (TryParseExplicit(input.Message.Content, out var explicitDestination, out var explicitBody))
        {
            if (channel.Mode == OutgoingChatMode.Automatic && !channel.AllowExplicitOverride)
            {
                failure = OutgoingReasons.OverrideDisabled;
                return false;
            }

            destination = explicitDestination;
            if (!TryBindTell(destination, explicitBody, null, out body, out tellTarget, out failure))
                return false;

            return Allow(channel, destination, out failure);
        }

        if (input.ReplyTellTarget != null && !StartsWithCommandToken(input.Message.Content))
        {
            destination = OutgoingChatDestination.Tell;
            body = input.Message.Content;
            tellTarget = input.ReplyTellTarget;
            return Allow(channel, destination, out failure);
        }

        if (StartsWithCommandToken(input.Message.Content))
        {
            failure = OutgoingReasons.UnsupportedCommand;
            return false;
        }

        if (channel.Mode == OutgoingChatMode.Manual)
        {
            failure = channel.AllowedDestinations.Count == 1
                && channel.AllowedDestinations[0] == OutgoingChatDestination.Tell
                ? OutgoingReasons.TellNeedsRecipient
                : OutgoingReasons.NeedsExplicit;
            return false;
        }

        if (channel.DefaultDestination == null)
        {
            failure = OutgoingReasons.NoDefault;
            return false;
        }

        destination = channel.DefaultDestination.Value;
        if (!TryBindTell(destination, input.Message.Content, input.ReplyTellTarget, out body, out tellTarget, out failure))
            return false;

        return Allow(channel, destination, out failure);
    }

    private static bool TryBindTell(
        OutgoingChatDestination destination,
        string content,
        TellAddress? replyTarget,
        out string body,
        out TellAddress? tellTarget,
        out string failure)
    {
        body = content;
        tellTarget = null;
        failure = string.Empty;
        if (destination != OutgoingChatDestination.Tell)
            return true;

        if (TellAddress.TryParseMessage(content, out var parsed, out var message))
        {
            tellTarget = parsed;
            body = message;
            return true;
        }

        if (replyTarget != null)
        {
            tellTarget = replyTarget;
            body = content;
            return true;
        }

        failure = OutgoingReasons.TellNeedsRecipient;
        return false;
    }

    private static bool Allow(ChannelOutgoingSettings channel, OutgoingChatDestination destination, out string failure)
    {
        if (channel.AllowedDestinations.Count == 0)
        {
            failure = OutgoingReasons.NoAllowed;
            return false;
        }

        if (!channel.AllowedDestinations.Contains(destination))
        {
            failure = OutgoingReasons.DestinationNotAllowed;
            return false;
        }

        failure = string.Empty;
        return true;
    }

    public static bool TryParseExplicit(string content, out OutgoingChatDestination destination, out string body)
    {
        destination = default;
        body = string.Empty;
        if (string.IsNullOrWhiteSpace(content))
            return false;

        var trimmed = content.TrimStart();
        if (trimmed.Length < 2 || (trimmed[0] != '/' && trimmed[0] != '!'))
            return false;

        var space = IndexOfWhitespace(trimmed);
        var token = space < 0 ? trimmed : trimmed[..space];
        if (!OutgoingDestinationCatalog.TryGetByAlias(token, out var info))
            return false;

        destination = info.Destination;
        body = space < 0 ? string.Empty : trimmed[space..].Trim();
        return true;
    }

    public static bool StartsWithCommandToken(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return false;

        var trimmed = content.TrimStart();
        if (trimmed.Length < 2 || (trimmed[0] != '/' && trimmed[0] != '!'))
            return false;

        var space = IndexOfWhitespace(trimmed);
        var token = space < 0 ? trimmed : trimmed[..space];
        return !OutgoingDestinationCatalog.TryGetByAlias(token, out _);
    }

    private static bool DestinationAvailable(OutgoingChatDestination destination, GameReadiness game, out string reason)
    {
        reason = string.Empty;
        if (!OutgoingDestinationCatalog.TryGet(destination, out var info))
        {
            reason = OutgoingReasons.UnsupportedCommand;
            return false;
        }

        switch (destination)
        {
            case OutgoingChatDestination.Party when game.InParty == false:
                reason = OutgoingReasons.PartyUnavailable;
                return false;
            case OutgoingChatDestination.Alliance when game.InAlliance == false:
                reason = OutgoingReasons.AllianceUnavailable;
                return false;
            case OutgoingChatDestination.FreeCompany when game.InFreeCompany == false:
                reason = OutgoingReasons.FreeCompanyUnavailable;
                return false;
        }

        if (info.SlotIndex < 0)
            return true;

        var slots = destination >= OutgoingChatDestination.Linkshell1
            ? game.Linkshells
            : game.CrossWorldLinkshells;
        if (slots == null || info.SlotIndex >= slots.Length)
            return true;

        if (slots[info.SlotIndex] == false)
        {
            reason = OutgoingReasons.LinkshellMissing;
            return false;
        }

        return true;
    }

    private static int IndexOfWhitespace(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
                return i;
        }

        return -1;
    }
}
