# Discord Bridge+

Instructions for every coding agent working in this repository. Read [HANDOFF.md](HANDOFF.md) before changing code.

Discord Bridge+ is a fork of [Dalamud.DiscordBridge](https://github.com/reiichi001/Dalamud.DiscordBridge) by goat, Franz, and reiichi001. It keeps the original FFXIV-to-Discord relay and adds owner-authenticated Discord-to-FFXIV chat. The license is the GNU Affero General Public License version 3. See [LICENSE](LICENSE) and [NOTICE](NOTICE).

## Repository

- Source for this fork is published under the `starlit-systems` GitHub account as `DiscordBridgePlus`.
- `upstream` is `https://github.com/reiichi001/Dalamud.DiscordBridge.git`. Pull from it to review upstream changes. Do not push to it.
- Players install Starlit Systems plugins from `https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json`.
- The older feed `https://raw.githubusercontent.com/starlit-systems/HonorificCarousel/main/pluginmaster.json` must be updated to the same Discord Bridge+ version. Local checkouts are `D:\Projects\starlit-plugins` and `D:\Projects\honorific-carousel`.
- Do not publish a release, tag, or feed change unless the user has asked for that release. Do not overwrite either feed's other plugin entries with older versions.

## Security

- Outgoing chat is a remote message sent as the logged-in FFXIV character. It is disabled by default.
- Enabling it requires a numerical Discord user ID. Usernames, nicknames, roles, and channel access are not sufficient.
- Only Discord channels with an explicit outgoing mode accept messages. Bots, webhooks, system messages, edits, and unconfigured channels are ignored.
- Never pass raw Discord text to a general command executor. Build one allowlisted chat command plus sanitized text.
- Do not log message bodies, bot tokens, or Discord user tokens. Do not commit credentials, plugin config files, or conversation logs.
- Do not ask the user to paste a bot token into chat.
- Pausing outgoing chat must cancel pending submissions. Incoming relay stays on.

## Engineering

- Keep routing, sanitizing, authorization, and echo matching in `DiscordBridgePlus.Core`, which has no Dalamud dependency. Game calls stay behind `IChatSubmitter` and `GameReadinessProbe`.
- Submit chat only on the framework thread, through `UIModule.ProcessChatBoxEntry`, as one channel command.
- New outgoing settings default off when an existing Discord Bridge config is imported. Never modify or overwrite `Dalamud.DiscordBridge.json`. Copy a backup beside it before reading it.
- Do not run this plugin and the original Discord Bridge at the same time. They would share one bot token.
- Preserve upstream behavior for FFXIV-to-Discord relay unless a change is documented in [ARCHITECTURE.md](ARCHITECTURE.md).
- The obsolete `IsBidirectional` flag is ignored. Do not turn outgoing chat on because it is true.

## Before changing code

1. Read this file and [HANDOFF.md](HANDOFF.md).
2. Check `git status` and recent commits.
3. Confirm the task and any blocker in [TASKS.md](TASKS.md).

## Before stopping

1. Update [HANDOFF.md](HANDOFF.md), [TASKS.md](TASKS.md), and [CHANGELOG.md](CHANGELOG.md) when behavior changed.
2. Record the actual build and test commands and their results in [TESTING.md](TESTING.md). Do not invent a passing test or an in-game result.
3. Leave the user's uncommitted work intact if it is not part of the task.
