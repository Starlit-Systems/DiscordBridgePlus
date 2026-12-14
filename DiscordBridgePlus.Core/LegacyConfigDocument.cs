using System.Text.Json;

namespace DiscordBridgePlus.Core;

public sealed class LegacyConfigInspection
{
    public required ulong OwnerIdFromLegacyName { get; init; }
    public required string BotPrefix { get; init; }
    public required string ChannelConfigsJson { get; init; }
    public required bool LegacyBidirectionalFlagPresent { get; init; }

    public bool EnableOutgoingAfterImport => false;
}

public static class LegacyConfigDocument
{
    public static LegacyConfigInspection Inspect(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var ownerName = ReadString(root, "DiscordOwnerName");
        var prefix = ReadString(root, "DiscordBotPrefix");
        if (string.IsNullOrWhiteSpace(prefix))
            prefix = "xl!";

        var channels = root.TryGetProperty("ChannelConfigs", out var channelElement)
            ? channelElement.GetRawText()
            : "{}";

        return new LegacyConfigInspection
        {
            OwnerIdFromLegacyName = OwnerIdentity.Resolve(0, ownerName),
            BotPrefix = prefix,
            ChannelConfigsJson = channels,
            LegacyBidirectionalFlagPresent = ContainsBidirectionalTrue(channelElementOrDefault: root),
        };
    }

    private static bool ContainsBidirectionalTrue(JsonElement channelElementOrDefault)
    {
        if (!channelElementOrDefault.TryGetProperty("ChannelConfigs", out var channels) || channels.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var channel in channels.EnumerateObject())
        {
            if (channel.Value.ValueKind != JsonValueKind.Object)
                continue;
            if (channel.Value.TryGetProperty("IsBidirectional", out var flag)
                && flag.ValueKind == JsonValueKind.True)
                return true;
        }

        return false;
    }

    private static string ReadString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            return string.Empty;
        return value.GetString() ?? string.Empty;
    }
}
