namespace DiscordBridgePlus.Core;

public enum OutgoingCommandKind
{
    Error = 0,
    SetAutomatic = 1,
    SetManual = 2,
    Disable = 3,
    SetAllowed = 4,
    SetOverride = 5,
    Pause = 6,
    Resume = 7,
    List = 8,
    Status = 9,
    Say = 10,
    SetGuild = 11,
}

public readonly record struct ParsedOutgoingCommand(
    OutgoingCommandKind Kind,
    OutgoingChatDestination? Destination,
    IReadOnlyList<OutgoingChatDestination>? Allowed,
    bool? OverrideEnabled,
    bool ClearGuilds,
    string SayBody,
    string Error)
{
    public static ParsedOutgoingCommand Fail(string error) => new(OutgoingCommandKind.Error, null, null, null, false, string.Empty, error);
}

public static class OutgoingCommandParser
{
    private static readonly string[] Verbs =
    [
        "setoutgoing", "setallowed", "setoverride", "pauseoutgoing", "resumeoutgoing",
        "listoutgoing", "status", "say", "setguild",
    ];

    public static bool TryParse(string? content, string? prefix, out ParsedOutgoingCommand command)
    {
        command = default;
        if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(prefix))
            return false;
        if (!content.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        var rest = content[prefix.Length..].TrimStart();
        if (rest.Length == 0)
            return false;

        var space = rest.IndexOf(' ');
        var verb = (space < 0 ? rest : rest[..space]).Trim().ToLowerInvariant();
        if (!Verbs.Contains(verb))
            return false;

        var args = space < 0 ? string.Empty : rest[(space + 1)..].Trim();
        command = verb switch
        {
            "setoutgoing" => ParseSetOutgoing(prefix, args),
            "setallowed" => ParseSetAllowed(prefix, args),
            "setoverride" => ParseOverride(prefix, args),
            "pauseoutgoing" => new ParsedOutgoingCommand(OutgoingCommandKind.Pause, null, null, null, false, string.Empty, string.Empty),
            "resumeoutgoing" => new ParsedOutgoingCommand(OutgoingCommandKind.Resume, null, null, null, false, string.Empty, string.Empty),
            "listoutgoing" => new ParsedOutgoingCommand(OutgoingCommandKind.List, null, null, null, false, string.Empty, string.Empty),
            "status" => new ParsedOutgoingCommand(OutgoingCommandKind.Status, null, null, null, false, string.Empty, string.Empty),
            "say" => ParseSay(prefix, args),
            "setguild" => ParseGuild(prefix, args),
            _ => ParsedOutgoingCommand.Fail("Unknown outgoing command."),
        };
        return true;
    }

    public static string Apply(
        ParsedOutgoingCommand command,
        ChannelOutgoingSettings channel,
        OutgoingPolicy policy,
        List<ulong> allowedGuildIds,
        ulong? currentGuildId)
    {
        switch (command.Kind)
        {
            case OutgoingCommandKind.SetAutomatic:
                var destination = command.Destination!.Value;
                channel.Mode = OutgoingChatMode.Automatic;
                channel.DefaultDestination = destination;
                channel.AllowedDestinations = [destination];
                channel.AllowExplicitOverride = true;
                if (destination == OutgoingChatDestination.Tell)
                    return "This channel sends tells. Reply to a relayed tell, or use !t Forename Surname@World message. A normal message has no recipient, so it is not sent.";
                return $"Automatic routing now sends this channel to {Display(destination)}. Other destinations are not allowed until you change them with setallowed.";
            case OutgoingCommandKind.SetManual:
                channel.Mode = OutgoingChatMode.Manual;
                channel.DefaultDestination = null;
                return channel.AllowedDestinations.Count == 0
                    ? "Manual routing is on. Choose destinations with setallowed before messages will be accepted."
                    : "Manual routing is on. Ordinary messages stay in Discord until they name an allowed destination.";
            case OutgoingCommandKind.Disable:
                channel.Mode = OutgoingChatMode.Disabled;
                return "Outgoing chat is off for this channel. Incoming FFXIV messages are unchanged.";
            case OutgoingCommandKind.SetAllowed:
                if (command.Allowed == null || command.Allowed.Count == 0)
                {
                    channel.AllowedDestinations = [];
                    return "Allowed outgoing destinations were cleared.";
                }

                if (channel.Mode == OutgoingChatMode.Automatic
                    && channel.DefaultDestination != null
                    && !command.Allowed.Contains(channel.DefaultDestination.Value))
                    return "The default destination has to stay in the allowed list. Add it, or switch the channel to manual.";

                channel.AllowedDestinations = command.Allowed.Distinct().ToList();
                return "Allowed outgoing destinations: " + string.Join(", ", channel.AllowedDestinations.Select(Display)) + ".";
            case OutgoingCommandKind.SetOverride:
                channel.AllowExplicitOverride = command.OverrideEnabled!.Value;
                return channel.AllowExplicitOverride
                    ? "Explicit destinations such as !p are allowed when they are on this channel's list."
                    : "Explicit destinations are off. Automatic channels only use their default destination.";
            case OutgoingCommandKind.Pause:
                return "paused";
            case OutgoingCommandKind.Resume:
                if (policy.OwnerId == 0)
                    return "Outgoing chat stays off until a numerical Discord user ID is saved in /pdiscord.";
                if (policy.CharacterLockEnabled && policy.AuthorizedCharacters.Count == 0)
                    return "Outgoing chat stays off until a character is authorized in /pdiscord.";
                return "resumed";
            case OutgoingCommandKind.SetGuild:
                if (command.ClearGuilds)
                {
                    allowedGuildIds.Clear();
                    return "Guild restriction cleared. Configured channels can send from any server the bot can see.";
                }

                if (currentGuildId == null)
                    return "Run setguild this inside the Discord server you want to approve.";
                if (!allowedGuildIds.Contains(currentGuildId.Value))
                    allowedGuildIds.Add(currentGuildId.Value);
                return "This Discord server is approved for outgoing chat.";
            default:
                return command.Error;
        }
    }

    public static string DescribeChannel(ChannelOutgoingSettings? channel, bool globallyEnabled, bool characterAuthorized, bool ownerConfigured)
    {
        if (channel == null)
            return "This Discord channel has no bridge configuration.";

        var allowed = channel.AllowedDestinations.Count == 0
            ? "(none)"
            : string.Join(", ", channel.AllowedDestinations.Select(Display));
        var destination = channel.DefaultDestination == null ? "(none)" : Display(channel.DefaultDestination.Value);
        return string.Join('\n',
        [
            "Outgoing mode: " + channel.Mode,
            "Default destination: " + destination,
            "Allowed destinations: " + allowed,
            "Explicit overrides: " + (channel.AllowExplicitOverride ? "on" : "off"),
            "Outgoing globally enabled: " + (globallyEnabled ? "yes" : "no"),
            "Numerical owner configured: " + (ownerConfigured ? "yes" : "no"),
            "Character lock satisfied: " + (characterAuthorized ? "yes" : "no"),
            "Manual syntax: !p message, !a message, !fc message, !cwl2 message, !t Forename Surname@World message, or xl!say p message.",
            "Tells: reply to the relayed tell, or use !t, !tell, !w, or !whisper with Forename Surname@World before the message.",
            "A leading slash may be eaten by Discord. The ! form and xl!say do not use Discord slash commands.",
        ]);
    }

    public static string Display(OutgoingChatDestination destination) =>
        OutgoingDestinationCatalog.TryGet(destination, out var info) ? info.DisplayName : destination.ToString();

    private static ParsedOutgoingCommand ParseSetOutgoing(string prefix, string args)
    {
        if (args.Length == 0)
            return ParsedOutgoingCommand.Fail($"Usage: {prefix}setoutgoing <destination|manual|none>");

        if (args.Equals("manual", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetManual, null, null, null, false, string.Empty, string.Empty);
        if (args.Equals("none", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.Disable, null, null, null, false, string.Empty, string.Empty);
        if (!OutgoingDestinationCatalog.TryGetByAlias(args, out var info))
            return ParsedOutgoingCommand.Fail($"Unknown destination '{args}'.");

        return new ParsedOutgoingCommand(OutgoingCommandKind.SetAutomatic, info.Destination, null, null, false, string.Empty, string.Empty);
    }

    private static ParsedOutgoingCommand ParseSetAllowed(string prefix, string args)
    {
        if (args.Length == 0)
            return ParsedOutgoingCommand.Fail($"Usage: {prefix}setallowed <destination,destination> or {prefix}setallowed none");
        if (args.Equals("none", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetAllowed, null, [], null, false, string.Empty, string.Empty);

        var destinations = new List<OutgoingChatDestination>();
        foreach (var part in args.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!OutgoingDestinationCatalog.TryGetByAlias(part, out var info))
                return ParsedOutgoingCommand.Fail($"Unknown destination '{part}'.");
            destinations.Add(info.Destination);
        }

        return new ParsedOutgoingCommand(OutgoingCommandKind.SetAllowed, null, destinations, null, false, string.Empty, string.Empty);
    }

    private static ParsedOutgoingCommand ParseOverride(string prefix, string args)
    {
        if (args.Equals("on", StringComparison.OrdinalIgnoreCase) || args.Equals("true", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetOverride, null, null, true, false, string.Empty, string.Empty);
        if (args.Equals("off", StringComparison.OrdinalIgnoreCase) || args.Equals("false", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetOverride, null, null, false, false, string.Empty, string.Empty);
        return ParsedOutgoingCommand.Fail($"Usage: {prefix}setoverride on|off");
    }

    private static ParsedOutgoingCommand ParseSay(string prefix, string args)
    {
        var space = args.IndexOf(' ');
        if (space <= 0)
            return ParsedOutgoingCommand.Fail($"Usage: {prefix}say <destination> <message>");

        var token = args[..space];
        var body = args[(space + 1)..].Trim();
        if (body.Length == 0)
            return ParsedOutgoingCommand.Fail("Say needs a message after the destination.");
        if (!OutgoingDestinationCatalog.TryGetByAlias(token, out var info))
            return ParsedOutgoingCommand.Fail($"Unknown destination '{token}'.");

        return new ParsedOutgoingCommand(OutgoingCommandKind.Say, info.Destination, null, null, false, body, string.Empty);
    }

    private static ParsedOutgoingCommand ParseGuild(string prefix, string args)
    {
        if (args.Equals("any", StringComparison.OrdinalIgnoreCase) || args.Equals("none", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetGuild, null, null, null, true, string.Empty, string.Empty);
        if (args.Equals("this", StringComparison.OrdinalIgnoreCase))
            return new ParsedOutgoingCommand(OutgoingCommandKind.SetGuild, null, null, null, false, string.Empty, string.Empty);
        return ParsedOutgoingCommand.Fail($"Usage: {prefix}setguild this|any");
    }
}
