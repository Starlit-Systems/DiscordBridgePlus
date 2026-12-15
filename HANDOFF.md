# Handoff

Last updated: 2026-12-14T21:20:00-07:00

## Phase

Version 2.1.5.0 is in the working tree and is not published. The feed still lists 2.1.4.0. A tell typed in the game is labeled with the recipient.

## Upstream

- Remote `upstream`: `https://github.com/reiichi001/Dalamud.DiscordBridge.git`
- Revision: `0c7fe0cea244d0c695121c5efbf23e740f30fdf0`
- License: AGPL-3.0, confirmed from `LICENSE`
- Do not push to `upstream`

## This fork

- Internal name: `DiscordBridgePlus`
- Assembly version in the tree: 2.1.5.0. The published feed is still 2.1.4.0.
- GitHub repo: `https://github.com/Starlit-Systems/DiscordBridgePlus`
- Source commit: `69a40be330ec991cec8968eafd9aea1d0a2c9b8b`, tag `v2.1.4.0`
- Release zip: `https://github.com/starlit-systems/DiscordBridgePlus/releases/download/v2.1.4.0/DiscordBridgePlus.zip`
- Dalamud API: 15, Discord.Net 3.20.1, .NET 10
- Chat submission: `UIModule.ProcessChatBoxEntry` on the framework thread, one allowlisted command plus sanitized text

## Completed

- Upstream clone and baseline Release build (0 errors).
- Outgoing router, commands, character lock, sanitizer, rate limit, duplicate and stale message handling, echo suppression, `/pdiscord` sections, and config import that does not modify `Dalamud.DiscordBridge.json`.
- `dotnet test DiscordBridgePlus.Tests --configuration Release`: 34 passed, 0 failed, on 2026-12-14.
- Plugin Release build: 0 errors. Zip: `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus\latest.zip`.
- Outgoing tells: a reply to a relayed tell, or `!t Forename Surname@World message`, submits one `/tell` command.
- Both feeds list Discord Bridge+ 2.1.4.0. Honorific Carousel stayed at 0.0.0.3 and SubLedger stayed at 0.8.1.0.
  - Install feed: `https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json` (`1841e86`)
  - Older feed: `https://raw.githubusercontent.com/starlit-systems/HonorificCarousel/main/pluginmaster.json` (`6352014`)
- Tag workflow `49460956630` completed and published `DiscordBridgePlus.zip` (1,951,755 bytes, HTTP 200).

## Not done

- No in-game test of `ProcessChatBoxEntry`. Do not claim delivery works.

## Decisions

- Separate internal name so the original plugin and config can stay on disk and be re-enabled for rollback.
- `IsBidirectional` is ignored. Outgoing defaults off.
- Numerical owner ID is required. A numeric value already stored in `DiscordOwnerName` is accepted as that ID. A username is not.
- Linkshell slots are enforced only when the info proxy shows at least one occupied slot. An all-empty proxy is treated as unknown.
- 500 characters includes the channel command. Overlong text is rejected, not split.
- Smileys that Discord turns into emoji are sent as the text that was typed. `:)` stays `:)`, and `:D` stays `:D`.
- Symbols confirmed in FFXIV chat are kept, including the Alt+3 heart. Discord's emoji heart is sent as that heart. Other emoji are removed before the chat line is built.
- A submitted Discord message gets no reaction. A rejected message gets a cross and a short reason. That message is not posted back into Discord, including an outgoing tell. Messages typed in the game still relay. A tell typed in the game is labeled `[tell Forename Surname@World]`.
- Free Company membership comes from `InfoProxyFreeCompany`. An empty nameplate tag does not block `/fc`.
- `/pdiscord` uses a themed header and sidebar, in the same style as the other Starlit plugin windows. Bot setup and Chat setup open step-by-step guides from the sidebar.

## Next step

Close and reopen `/xlplugins`, then update Discord Bridge+ to 2.1.4.0. Leave **Don't repeat Discord messages back into Discord** on. A message typed in Discord, including a tell, should stay in Discord once, and a rejected send should still get a cross. Messages typed in the game should still appear in Discord. The live checks still open are that echo, the Alt+3 heart, the setup guides, `:D` sent as `:D`, and Free Company chat.

## Files

- Core: `DiscordBridgePlus.Core`
- Tests: `DiscordBridgePlus.Tests`
- Game sender and bridge: `Dalamud.DiscordBridge/Outgoing`
- Specs: `PROJECT_SPEC.md`, `ARCHITECTURE.md`, `INSTALLATION.md`
