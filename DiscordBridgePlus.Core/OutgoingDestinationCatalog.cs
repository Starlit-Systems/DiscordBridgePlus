namespace DiscordBridgePlus.Core;

/// <summary>
/// Chat destinations the bridge is allowed to submit. The command strings are the
/// short aliases published by Square Enix. There is no separate cross-world alliance
/// command; alliance chat is <c>/a</c>, and a cross-world party still uses <c>/p</c>.
/// </summary>
public enum OutgoingChatDestination
{
    Party = 1,
    Alliance = 2,
    FreeCompany = 3,
    Tell = 4,
    CrossWorldLinkshell1 = 11,
    CrossWorldLinkshell2 = 12,
    CrossWorldLinkshell3 = 13,
    CrossWorldLinkshell4 = 14,
    CrossWorldLinkshell5 = 15,
    CrossWorldLinkshell6 = 16,
    CrossWorldLinkshell7 = 17,
    CrossWorldLinkshell8 = 18,
    Linkshell1 = 21,
    Linkshell2 = 22,
    Linkshell3 = 23,
    Linkshell4 = 24,
    Linkshell5 = 25,
    Linkshell6 = 26,
    Linkshell7 = 27,
    Linkshell8 = 28,
}

public enum OutgoingChatMode
{
    Disabled = 0,
    Automatic = 1,
    Manual = 2,
}

public sealed class OutgoingDestinationInfo
{
    public required OutgoingChatDestination Destination { get; init; }
    public required string Command { get; init; }
    public required string DisplayName { get; init; }
    public required string[] Aliases { get; init; }
    public required string[] IncomingChatTypes { get; init; }
    public int SlotIndex { get; init; } = -1;
}

public static class OutgoingDestinationCatalog
{
    public const int MaxChatBoxCharacters = 500;

    private static readonly OutgoingDestinationInfo[] AllDestinations =
    [
        Entry(OutgoingChatDestination.Party, "/p", "Party", ["p", "party"], ["Party", "CrossParty"]),
        Entry(OutgoingChatDestination.Alliance, "/a", "Alliance", ["a", "alliance"], ["Alliance"]),
        Entry(OutgoingChatDestination.FreeCompany, "/fc", "Free Company", ["fc", "freecompany"], ["FreeCompany"]),
        Entry(OutgoingChatDestination.Tell, "/tell", "Tell", ["tell", "t", "whisper", "w"], ["TellIncoming", "TellOutgoing"]),
        Cwls(1), Cwls(2), Cwls(3), Cwls(4), Cwls(5), Cwls(6), Cwls(7), Cwls(8),
        Ls(1), Ls(2), Ls(3), Ls(4), Ls(5), Ls(6), Ls(7), Ls(8),
    ];

    private static readonly Dictionary<string, OutgoingDestinationInfo> ByAlias = BuildAliases();

    public static IReadOnlyList<OutgoingDestinationInfo> All => AllDestinations;

    public static bool TryGet(OutgoingChatDestination destination, out OutgoingDestinationInfo info)
    {
        foreach (var candidate in AllDestinations)
        {
            if (candidate.Destination == destination)
            {
                info = candidate;
                return true;
            }
        }

        info = null!;
        return false;
    }

    public static bool TryGetByAlias(string alias, out OutgoingDestinationInfo info)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            info = null!;
            return false;
        }

        var key = alias.Trim().TrimStart('/', '!').ToLowerInvariant();
        return ByAlias.TryGetValue(key, out info!);
    }

    public static string ChatLine(OutgoingChatDestination destination, string body)
    {
        if (!TryGet(destination, out var info))
            throw new ArgumentOutOfRangeException(nameof(destination));

        return info.Command + " " + body;
    }

    public static bool TryMapIncoming(string incomingChatType, out OutgoingChatDestination destination)
    {
        foreach (var info in AllDestinations)
        {
            if (info.IncomingChatTypes.Contains(incomingChatType, StringComparer.Ordinal))
            {
                destination = info.Destination;
                return true;
            }
        }

        destination = default;
        return false;
    }

    private static Dictionary<string, OutgoingDestinationInfo> BuildAliases()
    {
        var map = new Dictionary<string, OutgoingDestinationInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var info in AllDestinations)
        {
            foreach (var alias in info.Aliases)
            {
                if (!map.TryAdd(alias, info))
                    throw new InvalidOperationException($"Duplicate outgoing alias '{alias}'.");
            }
        }

        return map;
    }

    private static OutgoingDestinationInfo Cwls(int slot) => Entry(
        (OutgoingChatDestination)((int)OutgoingChatDestination.CrossWorldLinkshell1 + (slot - 1)),
        "/cwl" + slot,
        "Cross-World Linkshell " + slot,
        ["cwl" + slot, "cwls" + slot, "cwlinkshell" + slot],
        ["CrossLinkShell" + slot],
        slot - 1);

    private static OutgoingDestinationInfo Ls(int slot) => Entry(
        (OutgoingChatDestination)((int)OutgoingChatDestination.Linkshell1 + (slot - 1)),
        "/l" + slot,
        "Linkshell " + slot,
        ["l" + slot, "ls" + slot, "linkshell" + slot],
        ["Ls" + slot],
        slot - 1);

    private static OutgoingDestinationInfo Entry(
        OutgoingChatDestination destination,
        string command,
        string displayName,
        string[] aliases,
        string[] incoming,
        int slotIndex = -1) => new()
    {
        Destination = destination,
        Command = command,
        DisplayName = displayName,
        Aliases = aliases,
        IncomingChatTypes = incoming,
        SlotIndex = slotIndex,
    };
}
