# Tasks

## Done

- Cloned `reiichi001/Dalamud.DiscordBridge` at `0c7fe0c` with history, and named the remote `upstream`.
- Confirmed AGPL-3.0, Dalamud.NET.Sdk 15.0.0, and Discord.Net 3.20.1.
- Baseline Release build of that commit succeeded.
- Chose a separate internal name, `DiscordBridgePlus`, and a non-destructive config import.
- Implemented outgoing routing, commands, character lock, sanitizing, rate limits, echo suppression, and the `/pdiscord` sections.
- A tell typed in the game is labeled `[tell Forename Surname@World]` in Discord.
- Release build of 2.1.5.0 succeeded with 0 errors. Core tests: 34 passed.
- A tell sent from Discord is not posted back into that Discord channel. Messages typed in the game still relay.
- Published `Starlit-Systems/DiscordBridgePlus` at `db4784a`, tag `v2.1.5.0`. Both feeds list 2.1.5.0. Honorific Carousel remains 0.0.0.3 and SubLedger remains 0.8.1.0.
- Outgoing tells: reply to a relayed tell, or use `!t Forename Surname@World message`.
- Discord smiley emoji are rewritten as text. Discord's `:D` emoji is `:D`, and a closed-mouth smile is `:)`.
- Game chat symbols, including the Alt+3 heart, are kept. Discord's emoji heart becomes that heart.
- `/pdiscord` sidebar opens a bot setup guide and a channel and chat guide.
- Successful sends do not get a check or an eye. A rejected message gets a cross and a short reason.

## In progress

- In-game verification of chat submission. Blocked on the user installing the plugin and sending the test messages.

## Pending

- After upstream moves, review `git fetch upstream` and merge only the relay fixes we still want.
- Optional later work, not part of this release: native Discord slash commands, more destinations, message splitting, and login/logout notices.

## Acceptance for the first live test

The manual checklist in TESTING.md passes for the channels you configure, including one tell reply and one manual tell, with the original plugin disabled and no duplicate echo.
