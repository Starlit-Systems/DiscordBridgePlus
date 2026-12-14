using System.Collections.Generic;
using Dalamud.Configuration;
using Dalamud.DiscordBridge.Model;
using Dalamud.Game.Text;
using Dalamud.Plugin;
using DiscordBridgePlus.Core;
using Newtonsoft.Json;

namespace Dalamud.DiscordBridge
{
    public class Configuration : IPluginConfiguration
    {
        public int Version { get; set; }

        public long DuplicateCheckMS { get; set; } = 5000;

        [JsonIgnore] private IDalamudPluginInterface pluginInterface;

        public string DiscordToken { get; set; } = string.Empty;
        public string DiscordOwnerName { get; set; } = string.Empty;
        public string DiscordBotPrefix { get; set; } = "xl!";

        public string DefaultAvatarURL = Constant.LogoLink;
        public Dictionary<XivChatType, string> ChatTypeAvatarURL { get; set; } = [];

        public Dictionary<ulong, DiscordChannelConfig> ChannelConfigs { get; set; } = [];
        public Dictionary<XivChatType, string> PrefixConfigs { get; set; } = [];

        public Dictionary<XivChatType, string> CustomSlugsConfigs { get; set; } = [];
        public string CFPrefixConfig { get; set; } = "";
        public bool ForceDefaultNameAvatar { get; set; } = false;
        public bool ForceEmbedFallbackMode { get; set; } = false;
        public bool SenderInMessage { get; set; } = false;

        public bool OutgoingEnabled { get; set; }
        public ulong DiscordOwnerId { get; set; }
        public bool CharacterLockEnabled { get; set; } = true;
        public List<AuthorizedCharacter> AuthorizedCharacters { get; set; } = [];
        public List<ulong> AllowedGuildIds { get; set; } = [];
        public int OutgoingMinimumIntervalMs { get; set; } = 1200;
        public int OutgoingMaxMessagesPerWindow { get; set; } = 5;
        public int OutgoingRateWindowMs { get; set; } = 10000;
        public bool EchoSuppressionEnabled { get; set; } = true;
        public bool DeliveryReactionsEnabled { get; set; } = true;
        public bool LegacyImportChecked { get; set; }
        

        public void Initialize(IDalamudPluginInterface pluginInterface)
        {
            this.pluginInterface = pluginInterface;
        }

        public void Save()
        {
            this.pluginInterface.SavePluginConfig(this);
        }
    }
}
