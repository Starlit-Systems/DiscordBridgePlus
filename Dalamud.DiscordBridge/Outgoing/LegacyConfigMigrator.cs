using System;
using System.IO;
using Dalamud.Plugin;
using DiscordBridgePlus.Core;
using Newtonsoft.Json;

namespace Dalamud.DiscordBridge.Outgoing;

internal static class LegacyConfigMigrator
{
    public static Configuration Apply(Configuration current, IDalamudPluginInterface pluginInterface)
    {
        if (current.DiscordOwnerId == 0)
            current.DiscordOwnerId = OwnerIdentity.Resolve(0, current.DiscordOwnerName);

        if (current.LegacyImportChecked || pluginInterface.ConfigFile == null)
            return current;

        var directory = pluginInterface.ConfigFile.DirectoryName;
        if (string.IsNullOrEmpty(directory))
            return current;

        var legacyPath = Path.Combine(directory, "Dalamud.DiscordBridge.json");
        if (string.Equals(legacyPath, pluginInterface.ConfigFile.FullName, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(legacyPath))
            return current;

        if (!string.IsNullOrEmpty(current.DiscordToken))
        {
            current.LegacyImportChecked = true;
            current.Save();
            return current;
        }

        var backupPath = Path.Combine(directory, "Dalamud.DiscordBridge.json.bak-before-discordbridgeplus");
        try
        {
            if (!File.Exists(backupPath))
                File.Copy(legacyPath, backupPath);

            var imported = JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(legacyPath));
            if (imported == null)
                return current;

            imported.Initialize(pluginInterface);
            imported.OutgoingEnabled = false;
            imported.LegacyImportChecked = true;
            imported.DiscordOwnerId = OwnerIdentity.Resolve(imported.DiscordOwnerId, imported.DiscordOwnerName);
            foreach (var channel in imported.ChannelConfigs.Values)
            {
                channel.OutgoingMode = OutgoingChatMode.Disabled;
                channel.DefaultOutgoingDestination = null;
                channel.AllowedOutgoingDestinations = [];
                channel.AllowExplicitOverride = true;
            }

            imported.Save();
            Service.Logger.Information("Imported Discord Bridge settings into Discord Bridge+. Outgoing chat is off, and the original configuration file was not modified.");
            return imported;
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, "Could not import the existing Discord Bridge configuration. The original file was not modified.");
            current.LegacyImportChecked = true;
            current.Save();
            return current;
        }
    }
}
