using System.Linq;
using System.Numerics;
using System.Diagnostics;
using Dalamud.Bindings.ImGui;
using Dalamud.DiscordBridge.Outgoing;
using Dalamud.Plugin.Services;
using DiscordBridgePlus.Core;

namespace Dalamud.DiscordBridge
{
    public class PluginUI(DiscordBridgePlugin plugin)
    {
        static readonly IPluginLog Logger = Service.Logger;
        private readonly DiscordBridgePlugin Plugin = plugin;
        private bool isVisible;
        private bool showToken;

        private string token = string.Empty;
        private string username = string.Empty;
        private string ownerId = string.Empty;
        private string allowedText = string.Empty;
        private string notice = string.Empty;
        private int minimumInterval = 1200;
        private int channelIndex;
        private int modeIndex;
        private int destinationIndex;
        private GameReadiness readiness = GameReadiness.Offline;

        private static Vector4 errorColor = new(1f, 0f, 0f, 1f);
        private static Vector4 fineColor = new(0.337f, 1f, 0.019f, 1f);

        public void Show()
        {
            this.token = this.Plugin.Config.DiscordToken;
            this.username = this.Plugin.Config.DiscordOwnerName;
            this.ownerId = this.Plugin.Config.DiscordOwnerId == 0 ? string.Empty : this.Plugin.Config.DiscordOwnerId.ToString();
            this.minimumInterval = this.Plugin.Config.OutgoingMinimumIntervalMs;
            this.notice = string.Empty;
            this.RefreshReadiness();
            this.LoadSelectedChannel();
            this.isVisible = true;
        }

        public void Draw()
        {
            if (!this.isVisible)
                return;

            ImGui.SetNextWindowSize(new Vector2(680, 760), ImGuiCond.FirstUseEver);
            ImGui.Begin("Discord Bridge+", ref this.isVisible);

            ImGui.TextWrapped("Discord Bridge+ keeps the original FFXIV-to-Discord relay and can also submit chat you type in Discord. Disable the original Discord Bridge before connecting, because both plugins would use the same bot token.");
            if (!string.IsNullOrEmpty(this.notice))
                ImGui.TextWrapped(this.notice);

            if (ImGui.CollapsingHeader("Connection", ImGuiTreeNodeFlags.DefaultOpen))
                this.DrawConnection();

            if (ImGui.CollapsingHeader("Remote messaging", ImGuiTreeNodeFlags.DefaultOpen))
                this.DrawRemoteMessaging();

            if (ImGui.CollapsingHeader("Channel routing"))
                this.DrawChannels();

            if (ImGui.CollapsingHeader("Diagnostics"))
                this.DrawDiagnostics();

            ImGui.End();
        }

        private void DrawConnection()
        {
            ImGui.TextWrapped("Enter the bot token and the owner identity, then click Save connection. The token is hidden unless you ask to show it.");
            var flags = this.showToken ? ImGuiInputTextFlags.None : ImGuiInputTextFlags.Password;
            ImGui.InputText("Bot token", ref this.token, 100, flags);
            ImGui.Checkbox("Show token", ref this.showToken);
            ImGui.InputText("Legacy owner name or ID", ref this.username, 50);
            ImGui.InputText("Numerical Discord user ID", ref this.ownerId, 32);
            ImGui.TextWrapped("Remote chat requires the numerical user ID. A display name is not enough.");

            ImGui.Text("Discord: ");
            ImGui.SameLine();
            var message = this.Plugin.Discord.State switch
            {
                DiscordState.None => "Not started",
                DiscordState.Ready => "Connected",
                DiscordState.TokenInvalid => "Token empty or invalid",
                _ => "Unknown",
            };
            ImGui.TextColored(this.Plugin.Discord.State == DiscordState.Ready ? fineColor : errorColor, message);

            if (this.Plugin.Discord.State == DiscordState.Ready && ImGui.Button("Join my server"))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"https://discordapp.com/oauth2/authorize?client_id={this.Plugin.Discord.UserId}&scope=bot&permissions=2684742720",
                    UseShellExecute = true,
                });
            }

            if (ImGui.Button("Save connection"))
            {
                if (!ulong.TryParse(this.ownerId, out var parsed) && !string.IsNullOrWhiteSpace(this.ownerId))
                {
                    this.notice = "The numerical Discord user ID must contain only digits.";
                }
                else
                {
                    Logger.Information("Reloading Discord connection.");
                    this.Plugin.Config.DiscordToken = this.token;
                    this.Plugin.Config.DiscordOwnerName = this.username;
                    this.Plugin.Config.DiscordOwnerId = string.IsNullOrWhiteSpace(this.ownerId) ? 0 : parsed;
                    this.Plugin.Config.Save();
                    this.Plugin.Discord.Dispose();
                    this.Plugin.Discord = new DiscordHandler(this.Plugin);
                    _ = this.Plugin.Discord.Start();
                    this.notice = "Connection saved. The bot is reconnecting.";
                }
            }
        }

        private void DrawRemoteMessaging()
        {
            var enabled = this.Plugin.Config.OutgoingEnabled;
            if (ImGui.Checkbox("Enable Discord-to-FFXIV messaging", ref enabled))
            {
                this.Plugin.Config.OutgoingEnabled = enabled;
                if (!enabled)
                    this.Plugin.Outgoing.InvalidatePending("Outgoing messaging is paused.");
                this.Plugin.Config.Save();
            }

            ImGui.Text("Character: " + (this.readiness.LoggedIn
                ? this.readiness.CharacterName + (string.IsNullOrEmpty(this.readiness.HomeWorld) ? string.Empty : " @ " + this.readiness.HomeWorld)
                : "(logged out)"));
            var authorized = this.Plugin.Config.AuthorizedCharacters.Any(character => character.Matches(this.readiness));
            ImGui.Text("Authorized for remote chat: " + (authorized ? "yes" : "no"));

            var lockEnabled = this.Plugin.Config.CharacterLockEnabled;
            if (ImGui.Checkbox("Restrict remote chat to authorized characters", ref lockEnabled))
            {
                this.Plugin.Config.CharacterLockEnabled = lockEnabled;
                this.Plugin.Config.Save();
            }

            if (ImGui.Button("Authorize current character"))
                this.notice = this.Plugin.AuthorizeCurrentCharacter();
            ImGui.SameLine();
            if (ImGui.Button("Refresh character"))
                this.RefreshReadiness();

            foreach (var character in this.Plugin.Config.AuthorizedCharacters.ToArray())
            {
                var label = character.Name + (string.IsNullOrEmpty(character.World) ? string.Empty : " @ " + character.World);
                ImGui.Text(label);
                ImGui.SameLine();
                if (ImGui.Button("Remove##" + character.Name + character.ContentId))
                    this.Plugin.RemoveAuthorizedCharacter(character.ContentId, character.Name);
            }

            ImGui.InputInt("Minimum milliseconds between messages", ref this.minimumInterval);
            if (this.minimumInterval < 0)
                this.minimumInterval = 0;
            if (ImGui.Button("Save rate limit"))
            {
                this.Plugin.Config.OutgoingMinimumIntervalMs = this.minimumInterval;
                this.Plugin.Config.Save();
                this.notice = "Rate limit saved.";
            }

            var reactions = this.Plugin.Config.DeliveryReactionsEnabled;
            if (ImGui.Checkbox("React to submitted and rejected messages", ref reactions))
            {
                this.Plugin.Config.DeliveryReactionsEnabled = reactions;
                this.Plugin.Config.Save();
            }

            var echo = this.Plugin.Config.EchoSuppressionEnabled;
            if (ImGui.Checkbox("Suppress the Discord echo of remotely submitted chat", ref echo))
            {
                this.Plugin.Config.EchoSuppressionEnabled = echo;
                this.Plugin.Outgoing.Echo.Enabled = echo;
                this.Plugin.Config.Save();
            }
        }

        private void DrawChannels()
        {
            var channels = this.Plugin.Config.ChannelConfigs.OrderBy(pair => pair.Key).ToArray();
            if (channels.Length == 0)
            {
                ImGui.TextWrapped("No channels are configured yet. Use xl!setchannel in Discord, then xl!setoutgoing.");
                return;
            }

            if (this.channelIndex >= channels.Length)
                this.channelIndex = 0;

            var labels = channels.Select(pair =>
            {
                var name = this.Plugin.Discord.DescribeChannel(pair.Key);
                return string.IsNullOrEmpty(name) ? pair.Key.ToString() : name + " " + pair.Key;
            }).ToArray();

            if (ImGui.Combo("Channel", ref this.channelIndex, labels, labels.Length))
                this.LoadSelectedChannel();

            var selected = channels[this.channelIndex];
            var incoming = selected.Value.ChatTypes.Count == 0
                ? "(none)"
                : string.Join(", ", selected.Value.ChatTypes.Select(type => type.GetSlug()));
            ImGui.TextWrapped("Incoming chat: " + incoming);
            ImGui.TextWrapped("Channel ID: " + selected.Key);

            ImGui.Combo("Outgoing mode", ref this.modeIndex, ["Disabled", "Automatic", "Manual"], 3);
            var destinationLabels = new[] { "(none)" }.Concat(OutgoingDestinationCatalog.All.Select(info => info.DisplayName)).ToArray();
            ImGui.Combo("Default destination", ref this.destinationIndex, destinationLabels, destinationLabels.Length);
            ImGui.InputText("Allowed aliases", ref this.allowedText, 200);
            ImGui.TextWrapped("Example: p,alliance, tell, or cwls1. Automatic channels send ordinary text to the default destination. Tells need a reply or !t Forename Surname@World.");

            if (ImGui.Button("Save channel routing"))
            {
                if (!this.TryParseAllowed(out var allowed, out var error))
                {
                    this.notice = error;
                    return;
                }

                selected.Value.OutgoingMode = (OutgoingChatMode)this.modeIndex;
                selected.Value.DefaultOutgoingDestination = this.destinationIndex == 0
                    ? null
                    : OutgoingDestinationCatalog.All[this.destinationIndex - 1].Destination;
                selected.Value.AllowedOutgoingDestinations = allowed;
                if (selected.Value.OutgoingMode == OutgoingChatMode.Automatic
                    && selected.Value.DefaultOutgoingDestination != null
                    && !allowed.Contains(selected.Value.DefaultOutgoingDestination.Value))
                    allowed.Add(selected.Value.DefaultOutgoingDestination.Value);

                this.Plugin.Config.Save();
                this.notice = "Channel routing saved. Outgoing chat still obeys the master switch and character lock.";
            }
        }

        private void DrawDiagnostics()
        {
            var version = typeof(DiscordBridgePlugin).Assembly.GetName().Version?.ToString() ?? "2.0.0.0";
            ImGui.Text("Plugin version: " + version);
            ImGui.Text("Dalamud API: 15");
            ImGui.Text("Game ready: " + (this.readiness.LoggedIn ? "logged in" : "logged out"));
            ImGui.Text("Pending outgoing submissions: " + this.Plugin.Outgoing.PendingCount);
            ImGui.TextWrapped("Last result: " + this.Plugin.Outgoing.LastResult);
            ImGui.TextWrapped("A check mark in Discord means the game client accepted the chat-box entry. It does not prove the server delivered the message.");
        }

        private void LoadSelectedChannel()
        {
            var channels = this.Plugin.Config.ChannelConfigs.OrderBy(pair => pair.Key).ToArray();
            if (channels.Length == 0 || this.channelIndex >= channels.Length)
            {
                this.modeIndex = 0;
                this.destinationIndex = 0;
                this.allowedText = string.Empty;
                return;
            }

            var channel = channels[this.channelIndex].Value;
            this.modeIndex = (int)channel.OutgoingMode;
            this.destinationIndex = 0;
            if (channel.DefaultOutgoingDestination != null)
            {
                var index = 1;
                foreach (var info in OutgoingDestinationCatalog.All)
                {
                    if (info.Destination == channel.DefaultOutgoingDestination)
                    {
                        this.destinationIndex = index;
                        break;
                    }

                    index++;
                }
            }

            this.allowedText = string.Join(",", channel.AllowedOutgoingDestinations.Select(destination =>
                OutgoingDestinationCatalog.TryGet(destination, out var info) ? info.Aliases[0] : destination.ToString()));
        }

        private bool TryParseAllowed(out System.Collections.Generic.List<OutgoingChatDestination> allowed, out string error)
        {
            allowed = [];
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(this.allowedText) || this.allowedText.Equals("none", System.StringComparison.OrdinalIgnoreCase))
                return true;

            foreach (var part in this.allowedText.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
            {
                if (!OutgoingDestinationCatalog.TryGetByAlias(part, out var info))
                {
                    error = $"Unknown destination '{part}'.";
                    return false;
                }

                if (!allowed.Contains(info.Destination))
                    allowed.Add(info.Destination);
            }

            return true;
        }

        private void RefreshReadiness()
        {
            try
            {
                this.readiness = GameReadinessProbe.Capture();
            }
            catch (System.Exception)
            {
                this.readiness = GameReadiness.Offline;
            }
        }
    }
}
