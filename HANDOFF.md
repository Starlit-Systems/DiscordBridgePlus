# Handoff

Last updated: 2026-12-14T20:15:00-07:00

## Phase

Version 2.1.0.0 is published. Live in-game verification has not been done. Public docs use generic channel examples. `main` was rewritten so the published history is upstream plus one commit.

## Upstream

- Remote `upstream`: `https://github.com/reiichi001/Dalamud.DiscordBridge.git`
- Revision: `0c7fe0cea244d0c695121c5efbf23e740f30fdf0`
- License: AGPL-3.0, confirmed from `LICENSE`
- Do not push to `upstream`

## This fork

- Internal name: `DiscordBridgePlus`
- Assembly version: 2.1.1.0
- GitHub repo: `https://github.com/Starlit-Systems/DiscordBridgePlus`
- Source commit: `7c46b58d3e1ab3d5571cde8a3ffa5fbf733d8625` on `main`, tag `v2.1.0.0`
- Release zip: `https://github.com/starlit-systems/DiscordBridgePlus/releases/download/v2.1.0.0/DiscordBridgePlus.zip`
- Dalamud API: 15, Discord.Net 3.20.1, .NET 10
- Chat submission: `UIModule.ProcessChatBoxEntry` on the framework thread, one allowlisted command plus sanitized text

## Completed

- Upstream clone and baseline Release build (0 errors).
- Outgoing router, commands, character lock, sanitizer, rate limit, duplicate and stale message handling, echo suppression, `/pdiscord` sections, and config import that does not modify `Dalamud.DiscordBridge.json`.
- `dotnet test DiscordBridgePlus.Tests --configuration Release`: 33 passed, 0 failed, on 2026-12-14.
- Plugin Release build: 0 errors. Zip: `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus\latest.zip`.
- Outgoing tells: a reply to a relayed tell, or `!t Forename Surname@World message`, submits one `/tell` command.
- Both feeds list Discord Bridge+ 2.1.0.0. Honorific Carousel stayed at 0.0.0.3 and SubLedger stayed at 0.8.1.0.
  - Install feed: `https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json` (`28c2bc7`)
  - Older feed: `https://raw.githubusercontent.com/starlit-systems/HonorificCarousel/main/pluginmaster.json` (`81cb1b2`)

## Not done

- No in-game test of `ProcessChatBoxEntry`. Do not claim delivery works.

## Decisions

- Separate internal name so the original plugin and config can stay on disk and be re-enabled for rollback.
- `IsBidirectional` is ignored. Outgoing defaults off.
- Numerical owner ID is required. A numeric value already stored in `DiscordOwnerName` is accepted as that ID. A username is not.
- Linkshell slots are enforced only when the info proxy shows at least one occupied slot. An all-empty proxy is treated as unknown.
- 500 characters includes the channel command. Overlong text is rejected, not split.
- Smileys that Discord turns into emoji are sent as text such as `:)`. Other emoji are removed before the chat line is built.
- Free Company membership comes from `InfoProxyFreeCompany`. An empty nameplate tag does not block `/fc`.
- `/pdiscord` uses a themed header and sidebar, in the same style as the other Starlit plugin windows.

## Next step

Install Discord Bridge+ 2.1.0.0 from the Starlit Systems feed, disable the original Discord Bridge, set the numerical Discord user ID, authorize the logged-in character, and run the checklist in TESTING.md, including one tell reply.

## Files

- Core: `DiscordBridgePlus.Core`
- Tests: `DiscordBridgePlus.Tests`
- Game sender and bridge: `Dalamud.DiscordBridge/Outgoing`
- Specs: `PROJECT_SPEC.md`, `ARCHITECTURE.md`, `INSTALLATION.md`
