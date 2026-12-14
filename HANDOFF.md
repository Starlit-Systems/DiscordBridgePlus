# Handoff

Last updated: 2026-12-14T11:20:00-07:00

## Phase

Version 2.1.0.0 adds outgoing tells. Live in-game verification has not been done. Public docs use generic channel examples.

## Upstream

- Remote `upstream`: `https://github.com/reiichi001/Dalamud.DiscordBridge.git`
- Revision: `0c7fe0cea244d0c695121c5efbf23e740f30fdf0`
- License: AGPL-3.0, confirmed from `LICENSE`
- Do not push to `upstream`

## This fork

- Internal name: `DiscordBridgePlus`
- Assembly version: 2.1.0.0
- GitHub repo: `https://github.com/Starlit-Systems/DiscordBridgePlus`
- Tag `v2.0.0.0` is replaced by `v2.1.0.0` so the published tree matches this version.
- Dalamud API: 15, Discord.Net 3.20.1, .NET 10
- Chat submission: `UIModule.ProcessChatBoxEntry` on the framework thread, one allowlisted command plus sanitized text

## Completed

- Upstream clone and baseline Release build (0 errors).
- Outgoing router, commands, character lock, sanitizer, rate limit, duplicate and stale message handling, echo suppression, `/pdiscord` sections, and config import that does not modify `Dalamud.DiscordBridge.json`.
- `dotnet test DiscordBridgePlus.Tests --configuration Release`: 30 passed, 0 failed, on 2026-12-14.
- Plugin Release build: 0 errors. Zip: `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus\latest.zip`.
- Outgoing tells: a reply to a relayed tell, or `!t Forename Surname@World message`, submits one `/tell` command.
- Feeds still need to move from 2.0.0.0 to 2.1.0.0 after the new zip exists. Honorific Carousel stays 0.0.0.3 and SubLedger stays 0.8.1.0.

## Not done

- No in-game test of `ProcessChatBoxEntry`. Do not claim delivery works.

## Decisions

- Separate internal name so the original plugin and config can stay on disk and be re-enabled for rollback.
- `IsBidirectional` is ignored. Outgoing defaults off.
- Numerical owner ID is required. A numeric value already stored in `DiscordOwnerName` is accepted as that ID. A username is not.
- Linkshell slots are enforced only when the info proxy shows at least one occupied slot. An all-empty proxy is treated as unknown.
- 500 characters includes the channel command. Overlong text is rejected, not split.

## Next step

Publish 2.1.0.0, point both feeds at that zip, then install it, disable the original Discord Bridge, set the numerical Discord user ID, authorize the logged-in character, and run the checklist in TESTING.md.

## Files

- Core: `DiscordBridgePlus.Core`
- Tests: `DiscordBridgePlus.Tests`
- Game sender and bridge: `Dalamud.DiscordBridge/Outgoing`
- Specs: `PROJECT_SPEC.md`, `ARCHITECTURE.md`, `INSTALLATION.md`
