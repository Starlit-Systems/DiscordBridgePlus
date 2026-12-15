namespace Dalamud.DiscordBridge;

internal readonly record struct GuideStep(string Title, string Body, string? Copy = null, string? Warning = null);

internal static class SetupGuide
{
    public const string DeveloperPortal = "https://discord.com/developers/applications";
    public const string PluginRepository = "https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json";

    public static readonly GuideStep[] Bot =
    [
        new(
            "Create the application",
            "Open the Discord developer portal. Click New Application, name the bot, accept the terms, and click Create.",
            DeveloperPortal),
        new(
            "Installation",
            "Click Installation in the left sidebar.\nUser Install: off.\nGuild Install: on.\nInstall Link: None.\nClick Save Changes."),
        new(
            "Bot settings",
            "Click Bot in the left sidebar.\nUnder Authorization Flow, turn Public Bot off and Requires OAuth2 Code Grant off.\nUnder Privileged Gateway Intents, leave Presence and Server Members off, and turn Message Content on.\nClick Save Changes.\nThe bot name and picture can be changed on this page."),
        new(
            "Copy the token",
            "Stay on the Bot page. Click Reset Token, confirm the security check, and copy the token.",
            Warning: "Do not share the token. Anyone who has it can control the bot."),
        new(
            "Save it in this window",
            "Open Connection. Paste the token into Bot token.\nIn the Discord app, open User Settings, Advanced, and turn on Developer Mode. Right-click your own name and choose Copy User ID.\nPaste that number into Legacy owner name or ID and into Numerical Discord user ID.\nClick Save connection. The status should say Connected."),
        new(
            "Invite the bot",
            "Create a private Discord server if you need one.\nWhen the status says Connected, click Join my server. Choose the server, then Continue, then Authorize.\nThe bot joins that server. A separate OAuth2 page is not required."),
    ];

    public static readonly GuideStep[] Chat =
    [
        new(
            "Install",
            "This window is already open. On another computer, add the repository below in /xlsettings, Experimental. Then open /xlplugins, install Discord Bridge+, and disable the original Discord Bridge. Do not enable both. They would share one bot token.",
            PluginRepository),
        new(
            "Make a channel for each chat",
            "Create a text channel for each kind of FFXIV chat you want to receive. In that channel, set what it listens for.\nFree Company: xl!setchannel fc\nParty and alliance: xl!setchannel p,alliance\nOne cross-world linkshell: xl!setchannel cwls1\nAnother linkshell: xl!setchannel cwls2\nTells: xl!setchannel tell\nRetainer sales: xl!setchannel retainersale\nDuty Finder notices: xl!toggledf\nChange the linkshell number to the slot you use."),
        new(
            "Choose how Discord sends back",
            "Open Channels in this window and pick each room.\nFree Company and linkshells: Outgoing mode Automatic, default destination that chat, then Save channel routing.\nParty and alliance: Outgoing mode Manual, allowed aliases p,alliance, then Save channel routing.\nTells: Outgoing mode Manual, allowed aliases tell, then Save channel routing.\nRooms that only announce events, such as retainer sales, stay Disabled."),
        new(
            "Turn remote chat on",
            "Open Messaging. Turn on Restrict remote chat to authorized characters. Log into the character who should speak, then click Authorize current character. Turn on Discord-to-FFXIV messaging."),
        new(
            "Send a message",
            "In an automatic room, type a normal message.\nParty: !p Hello\nAlliance: !a Hello\nA tell: reply to the relayed tell, or type !t Forename Surname@World Hello\nThe character has to be logged into the game."),
        new(
            "Commands",
            "xl!help lists commands.\nxl!status shows the connection and does not print the token.\nxl!pauseoutgoing stops remote chat and drops anything not yet sent. Incoming relay stays on.\nxl!resumeoutgoing turns remote chat back on.",
            Warning: "Keep the bot token and the Discord rooms private."),
    ];
}
