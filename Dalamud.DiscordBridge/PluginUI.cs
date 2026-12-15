using System;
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
        private enum Page
        {
            Connection,
            Messaging,
            Channels,
            Status,
        }

        private enum GuideKind
        {
            None,
            Bot,
            Chat,
        }

        static readonly IPluginLog Logger = Service.Logger;
        private readonly DiscordBridgePlugin Plugin = plugin;
        private bool isVisible;
        private bool showToken;
        private bool guideVisible;
        private Page page;
        private GuideKind guide = GuideKind.None;
        private string guideCopy = string.Empty;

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
            this.DrawSettings();
            this.DrawGuideWindow();
        }

        private void DrawSettings()
        {
            if (!this.isVisible)
                return;

            var started = false;
            BridgeTheme.Push();
            try
            {
                ImGui.SetNextWindowSize(BridgeTheme.S(920, 640), ImGuiCond.FirstUseEver);
                ImGui.SetNextWindowSizeConstraints(BridgeTheme.S(760, 480), new Vector2(float.MaxValue, float.MaxValue));
                var draw = ImGui.Begin(
                    "Discord Bridge+###DiscordBridgePlus",
                    ref this.isVisible,
                    ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
                started = true;
                if (draw)
                    this.DrawChrome();
            }
            finally
            {
                if (started)
                    ImGui.End();
                BridgeTheme.Pop();
            }
        }

        private void OpenGuide(GuideKind kind)
        {
            this.guide = kind;
            this.guideVisible = true;
            this.guideCopy = string.Empty;
        }

        private void DrawGuideWindow()
        {
            if (!this.guideVisible || this.guide == GuideKind.None)
                return;

            var bot = this.guide == GuideKind.Bot;
            var title = bot ? "Discord bot setup###DiscordBridgePlusBot" : "Channels and chat###DiscordBridgePlusChat";
            var subtitle = bot
                ? "Create a private bot, then connect it on the Connection tab."
                : "Tell each Discord room which FFXIV chat it carries, then turn remote chat on.";
            var steps = bot ? SetupGuide.Bot : SetupGuide.Chat;

            var started = false;
            BridgeTheme.Push();
            try
            {
                ImGui.SetNextWindowSize(BridgeTheme.S(560, 680), ImGuiCond.FirstUseEver);
                ImGui.SetNextWindowSizeConstraints(BridgeTheme.S(420, 360), new Vector2(float.MaxValue, float.MaxValue));
                var draw = ImGui.Begin(title, ref this.guideVisible, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
                started = true;
                if (!draw)
                    return;

                ImGui.TextColored(BridgeTheme.Lavender, bot ? "Discord bot setup" : "Channels and chat");
                ImGui.PushTextWrapPos(0);
                ImGui.TextDisabled(subtitle);
                ImGui.PopTextWrapPos();
                BridgeTheme.GradientLine();
                ImGui.Spacing();

                if (ImGui.BeginChild("##guide-steps", Vector2.Zero, false, ImGuiWindowFlags.AlwaysUseWindowPadding))
                {
                    for (var i = 0; i < steps.Length; i++)
                        this.DrawGuideStep(i + 1, steps[i]);
                }

                ImGui.EndChild();
            }
            finally
            {
                if (started)
                    ImGui.End();
                BridgeTheme.Pop();
            }
        }

        private void DrawGuideStep(int number, GuideStep step)
        {
            ImGui.TextColored(BridgeTheme.Pink, number.ToString());
            ImGui.SameLine();
            ImGui.TextColored(BridgeTheme.Lavender, step.Title);
            ImGui.Indent(BridgeTheme.S(22));
            ImGui.PushTextWrapPos(0);
            ImGui.TextWrapped(step.Body);
            if (!string.IsNullOrEmpty(step.Warning))
            {
                ImGui.Spacing();
                ImGui.TextColored(BridgeTheme.Pink, step.Warning);
            }

            ImGui.PopTextWrapPos();
            if (!string.IsNullOrEmpty(step.Copy))
            {
                this.guideCopy = step.Copy;
                ImGui.SetNextItemWidth(-1);
                ImGui.InputText("##copy" + number, ref this.guideCopy, 256, ImGuiInputTextFlags.ReadOnly);
            }

            ImGui.Unindent(BridgeTheme.S(22));
            ImGui.Spacing();
        }

        private void DrawChrome()
        {
            this.DrawHeader();
            var childFlags = ImGuiWindowFlags.AlwaysUseWindowPadding;
            if (ImGui.BeginChild("##navigation", new Vector2(BridgeTheme.S(168), 0), true, childFlags))
                this.DrawNavigation();
            ImGui.EndChild();
            ImGui.SameLine();

            if (ImGui.BeginChild("##workspace", Vector2.Zero, false, childFlags))
            {
                if (!string.IsNullOrEmpty(this.notice))
                {
                    ImGui.PushTextWrapPos(0);
                    ImGui.TextColored(BridgeTheme.Mint, this.notice);
                    ImGui.PopTextWrapPos();
                    ImGui.Spacing();
                }

                switch (this.page)
                {
                    case Page.Messaging:
                        this.DrawRemoteMessaging();
                        break;
                    case Page.Channels:
                        this.DrawChannels();
                        break;
                    case Page.Status:
                        this.DrawDiagnostics();
                        break;
                    default:
                        this.DrawConnection();
                        break;
                }
            }

            ImGui.EndChild();
        }

        private void DrawHeader()
        {
            var origin = ImGui.GetCursorScreenPos();
            var list = ImGui.GetWindowDrawList();
            var center = origin + BridgeTheme.S(16, 16);
            list.AddCircleFilled(center, BridgeTheme.S(15), BridgeTheme.U32(BridgeTheme.Frame));
            list.AddCircle(center, BridgeTheme.S(15), BridgeTheme.U32(BridgeTheme.Lavender), 32, BridgeTheme.S(1));
            list.AddCircle(center, BridgeTheme.S(8), BridgeTheme.U32(BridgeTheme.Blue), 24, BridgeTheme.S(1.5f));
            list.AddCircleFilled(center + BridgeTheme.S(6, -5), BridgeTheme.S(3), BridgeTheme.U32(BridgeTheme.Pink));
            ImGui.Dummy(BridgeTheme.S(32, 33));
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextColored(BridgeTheme.Lavender, "Discord Bridge+");
            ImGui.TextDisabled("Send and receive FFXIV chat through Discord");
            ImGui.EndGroup();

            var connected = this.Plugin.Discord.State == DiscordState.Ready;
            var label = connected ? "Connected" : "Not connected";
            var color = connected ? BridgeTheme.Mint : BridgeTheme.Pink;
            var textSize = ImGui.CalcTextSize(label);
            var pad = BridgeTheme.S(12, 5);
            var pill = textSize + pad * 2;
            ImGui.SameLine();
            var gap = ImGui.GetContentRegionAvail().X - pill.X;
            if (gap > 0)
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + gap);
            var pillPos = ImGui.GetCursorScreenPos();
            list.AddRectFilled(pillPos, pillPos + pill, BridgeTheme.U32(new Vector4(color.X, color.Y, color.Z, 0.16f)), BridgeTheme.S(12));
            list.AddRect(pillPos, pillPos + pill, BridgeTheme.U32(color), BridgeTheme.S(12), ImDrawFlags.None, BridgeTheme.S(1));
            list.AddText(pillPos + pad, BridgeTheme.U32(color), label);
            ImGui.Dummy(pill);
            BridgeTheme.GradientLine();
        }

        private void DrawNavigation()
        {
            var position = ImGui.GetWindowPos() + BridgeTheme.S(1, 1);
            var end = ImGui.GetWindowPos() + ImGui.GetWindowSize() - BridgeTheme.S(1, 1);
            ImGui.GetWindowDrawList().AddRectFilledMultiColor(
                position,
                end,
                BridgeTheme.U32(new Vector4(.22f, .34f, .60f, .32f)),
                BridgeTheme.U32(new Vector4(.30f, .22f, .53f, .19f)),
                BridgeTheme.U32(new Vector4(.63f, .24f, .51f, .25f)),
                BridgeTheme.U32(new Vector4(.28f, .20f, .44f, .14f)));

            this.NavigationItem("Connection", Page.Connection);
            this.NavigationItem("Messaging", Page.Messaging);
            this.NavigationItem("Channels", Page.Channels);
            ImGui.Separator();
            this.NavigationItem("Status", Page.Status);

            var buttonHeight = BridgeTheme.S(28);
            var reserved = (buttonHeight * 2f) + BridgeTheme.S(8);
            var spare = ImGui.GetContentRegionAvail().Y - reserved;
            if (spare > 0)
                ImGui.Dummy(new Vector2(0, spare));
            if (ImGui.Button("Bot setup", new Vector2(-1, buttonHeight)))
                this.OpenGuide(GuideKind.Bot);
            if (ImGui.Button("Chat setup", new Vector2(-1, buttonHeight)))
                this.OpenGuide(GuideKind.Chat);
        }

        private void NavigationItem(string label, Page target)
        {
            if (ImGui.Selectable(label, this.page == target, ImGuiSelectableFlags.None, new Vector2(0, BridgeTheme.S(28))))
                this.page = target;
        }

        private void DrawConnection()
        {
            BridgeTheme.Section("Connection", "Enter the bot token and the owner identity, then save. The token stays hidden unless you ask to show it. Disable the original Discord Bridge before connecting. Both plugins would use the same bot token.");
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
            ImGui.TextColored(this.Plugin.Discord.State == DiscordState.Ready ? BridgeTheme.Mint : BridgeTheme.Pink, message);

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
            BridgeTheme.Section("Messaging", "Outgoing chat stays off until you enable it here or with xl!resumeoutgoing. Incoming relay keeps running either way.");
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
            ImGui.TextColored(authorized ? BridgeTheme.Mint : BridgeTheme.Pink, authorized ? "This character may send from Discord." : "This character is not authorized yet.");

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
            if (ImGui.Checkbox("Mark a rejected message with a cross", ref reactions))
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
            BridgeTheme.Section("Channels", "Choose where each Discord channel sends. Example aliases: p, alliance, fc, tell, or cwls1.");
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
            BridgeTheme.Section("Status", "A cross in Discord means that message was not submitted. A sent message gets no reaction.");
            var version = typeof(DiscordBridgePlugin).Assembly.GetName().Version?.ToString() ?? "2.1.3.0";
            ImGui.Text("Plugin version: " + version);
            ImGui.Text("Dalamud API: 15");
            ImGui.Text("Game ready: " + (this.readiness.LoggedIn ? "logged in" : "logged out"));
            ImGui.Text("Pending outgoing submissions: " + this.Plugin.Outgoing.PendingCount);
            ImGui.TextWrapped("Last result: " + this.Plugin.Outgoing.LastResult);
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
