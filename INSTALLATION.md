# Installation

Discord Bridge+ uses its own Dalamud internal name, `DiscordBridgePlus`. The original plugin and its config file stay installed until you disable the original. Do not enable both. Discord allows one gateway session per bot token, and the second login disconnects the first.

## Before installing

1. In game, disable **Discord Chat Bridge** on the plugin list. Do not delete it yet.
2. The config to preserve is `%AppData%\XIVLauncher\pluginConfigs\Dalamud.DiscordBridge.json`. Leave that file where it is. On first launch, Discord Bridge+ copies it to `Dalamud.DiscordBridge.json.bak-before-discordbridgeplus` in the same folder and writes a new `DiscordBridgePlus.json`. Outgoing chat is off in the copy. The original file is not rewritten.
3. If you want an extra copy before launching, copy the json file yourself to a folder outside the plugin directory. Do not send that file to anyone. It contains the bot token.

## Install the development build

Dalamud's dev plugins directory is usually `%AppData%\XIVLauncher\devPlugins\DiscordBridgePlus`. Copy every file from `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus\latest.zip` into that folder, then restart the game. `/xlplugins` should list **Discord Bridge+**.

A Release build from this tree has not been installed into the live game by this project. Install it only when you want to test.

## Install from the Starlit Systems feed

Version 2.1.5.0 is listed in the feed.

1. `/xlsettings`, **Experimental**, custom plugin repository:

   ```text
   https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json
   ```

2. `/xlplugins`, install **Discord Bridge+**.
3. Keep the original plugin disabled while this one is enabled.

The older feed URL, `https://raw.githubusercontent.com/starlit-systems/HonorificCarousel/main/pluginmaster.json`, lists the same 2.1.5.0 release. Later feed edits must not roll Honorific Carousel or SubLedger backward.

## First run

1. Open `/pdiscord`. The token and channel relay should already be present if import succeeded. The token field is hidden until you check **Show token**.
2. Enter your numerical Discord user ID and save the connection. The legacy owner name still works for the original relay commands. Outgoing chat will not.
3. Authorize the character you want to speak as. Authorize only the character that is logged in.
4. Leave **Enable Discord-to-FFXIV messaging** off until each channel's outgoing mode is set.

## Example channels

Use the incoming types and destinations you actually want. The names below are examples, not required channel names.

| Example | Incoming | Outgoing |
|---|---|---|
| One cross-world linkshell | `xl!setchannel cwls1` | `xl!setoutgoing cwls1` |
| Party and alliance | `xl!setchannel p,alliance` | `xl!setoutgoing manual` then `xl!setallowed p,alliance` |
| Free Company | `xl!setchannel fc` | `xl!setoutgoing fc` |
| Tells | `xl!setchannel tell` | `xl!setoutgoing manual` then `xl!setallowed tell` |

Then enable remote messaging in `/pdiscord`, or run `xl!resumeoutgoing`.

In an automatic channel, type a normal message. In a manual channel, name the destination: `!p message`, `!a message`, or `!fc message`. Discord often captures a leading `/` as its own slash command, so `!` and `xl!say p message` are the dependable forms. No extra Discord slash command is registered.

Tells need a recipient. Reply to the Discord message for that tell and type the response. The bridge reads the character on the message you replied to and submits one `/tell Forename Surname@World` command. When there is no message to reply to, use `!t Forename Surname@World message` or `xl!say t Forename Surname@World message`. `!tell`, `!w`, and `!whisper` are the same command.

On a channel whose incoming types are only tells, a reply to any relayed character message is a tell. On a channel that also carries other chat, the reply is a tell only when that message is labeled `[tell]`. A tell typed in the game is labeled `[tell Forename Surname@World]`.

`xl!pauseoutgoing` stops outgoing chat and drops anything not yet submitted. Incoming relay continues. The same switch is the checkbox in `/pdiscord`.

## Update

Replace the dev-plugin files with a newer zip, or install the newer feed version. `DiscordBridgePlus.json` is kept. Disable the plugin before copying files over a running game.

## Rollback

1. Disable Discord Bridge+.
2. Enable the original Discord Chat Bridge.
3. The original config file is still `Dalamud.DiscordBridge.json`. If it was ever damaged, restore `Dalamud.DiscordBridge.json.bak-before-discordbridgeplus` over it only after making another copy.

## Troubleshooting

- Outgoing commands say a numerical user ID is required: set it in `/pdiscord` while logged into the game. Do not put the bot token in Discord chat.
- `xl!status` says the character is not authorized: authorize the current character, or log into the authorized one.
- A cross appears: the message was not submitted. The reply under it says why. A message with no reaction was handed to the game client.
- No reaction appears: the bot needs Add Reactions in that channel. The plugin also sends a short message when the reaction fails.
- Both plugins flapping online and offline: one of them is still enabled. Disable the original.
