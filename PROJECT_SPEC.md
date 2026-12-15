# Project specification

Discord Bridge+ turns Dalamud.DiscordBridge into a two-way chat bridge. The original FFXIV-to-Discord relay stays. Discord-to-FFXIV is the new behavior, and it is off until the owner enables it.

The owner authorizes each character in `/pdiscord`. The plugin does not hardcode a character name.

## Preserved relay

Keep webhook delivery, per-channel incoming chat types, avatars, prefixes, custom chat-type names, Free Company notifications, Duty Finder notifications, retainer sale notifications, duplicate filtering, `xl!` configuration, owner checks, and inter-plugin messages. The default command prefix remains `xl!` and follows a custom prefix when one is set.

Do not run Discord Bridge+ and the original plugin together. They use one bot token.

## Routing

Channels are not hardcoded.

- One destination per channel can be automatic: a normal Discord message is submitted as that character, with no Discord label unless a future option says so.
- A channel with several destinations is manual. Plain text is not submitted. `!p`, `!a`, and the other allowlisted prefixes select the destination. `xl!say p message` is the form that does not depend on Discord's slash-command box.
- An explicit destination is still limited to that channel's allow list. A CWLS 2 channel does not gain Free Company unless the owner adds it.
- Party covers a normal party and a cross-world party through `/p`. Alliance is `/a`. There is no invented cross-world alliance command.

Example setup, after the owner sends the commands in the channels they choose:

| Example | Incoming | Outgoing |
|---|---|---|
| One cross-world linkshell | `cwls1` | automatic CWLS 1 |
| Party and alliance | party and alliance | manual, allowed party and alliance |
| Free Company | `fc` | automatic Free Company |
| Tells | `tell` | manual, allowed tell |

## Destinations

Allowlisted outgoing destinations are party, alliance, Free Company, tells, CWLS 1–8, and linkshell 1–8, using `/p`, `/a`, `/fc`, `/tell`, `/cwl1`–`/cwl8`, and `/l1`–`/l8`. Configuration also accepts `cwlsN` and `lsN`.

A tell is `/tell Forename Surname@World` plus the sanitized message. The recipient comes from a reply to that person's relayed tell, or from `!t`, `!tell`, `!w`, `!whisper`, or `xl!say t`. The name is two letter-only words and the world is one letter-only word. A tell-only channel treats a reply to a relayed character as that recipient. A mixed channel does so only when the referenced message is labeled `[tell]`. A tell typed in the game is relayed as `[tell Forename Surname@World]`. Plain text with no recipient is rejected.

Say, yell, shout, and PvP team are not enabled. Incoming-only events such as retainer sales and Free Company login notices are not outgoing destinations.

## Configuration

Each channel has one outgoing mode: disabled, automatic, or manual. Disabled is the default for new and imported channels. Automatic stores one default destination and an allow list. Manual has no default and submits only an explicit allowed destination.

Commands, using the configured prefix:

- `setoutgoing <destination|manual|none>`
- `setallowed <destination,destination>` or `none`
- `setoverride on|off`
- `listoutgoing`
- `pauseoutgoing` and `resumeoutgoing`
- `status`
- `say <destination> <message>`
- `setguild this|any` as an optional extra server restriction
- `help` includes the outgoing commands

These commands are never submitted as chat. Settings survive plugin reload and game restart.

`/pdiscord` shows connection state, the hidden token, the numerical owner ID, the master switch, the current character, the lock, rate limits, reactions, echo suppression, each channel's incoming types and outgoing route, and short diagnostics. Diagnostics do not include message text or the token.

## Security

- Outgoing chat checks `message.Author.Id` against the saved numerical owner ID. If that ID is missing, outgoing chat fails closed.
- Only a configured channel ID can submit. Bots, webhooks, system messages, edits, deletions, unconfigured threads, and unconfigured DMs are ignored. Strangers do not get a configuration dump.
- The character lock compares name, world when both sides have one, and content ID when both sides have one. A different logged-in character cannot send. An empty lock with the lock enabled rejects every outgoing message.
- The submitted string is exactly one catalog command plus sanitized text. Macros, emotes, combat, items, teleport, logout, and plugin commands are not executable paths.
- Pause from Discord or from `/pdiscord` stops outgoing chat immediately and invalidates pending submissions. Incoming relay continues.

## Delivery

The game must be logged in. Messages are not stored for later and are not replayed after a reconnect. Each attempt rechecks login, the authorized character, the allow list, and the known game state. A short in-memory queue exists only to reach the framework thread and expires in a few seconds.

Discord reactions: a cross when the message was not submitted, with a short reason. A submitted message gets no reaction. If reactions are forbidden, the short reason is still sent.

Echo suppression remembers the originating channel, destination, normalized text, and a short lifetime. It drops only that channel's copy of that submission, including an outgoing tell whose log line names the recipient. The owner's normal in-game typing and other players' identical text still relay.

Rate limiting defaults to at least 1200 ms between submissions and at most 5 in 10 seconds. Discord message IDs are remembered so a duplicate event submits once.

## Text

The message should look like the character typed it. Discord mentions become plain names. A smiley that Discord replaced with an emoji is turned back into the text that was typed, such as `:)` or `:D`. Symbols the game chat font can draw, including the Alt+3 heart, are kept. Discord's emoji heart is sent as that same heart. Other emoji, including custom server emoji, are removed because the game chat box cannot draw them. Markdown is flattened. Attachment-only and sticker-only messages are rejected. A newline that starts another command is rejected. Other newlines become spaces. Text longer than 500 characters including the channel command is rejected and is not truncated.

## Migration and license

Import copies the existing config into `DiscordBridgePlus.json` after writing a backup next to the original. It does not modify the original. Outgoing fields stay off. `IsBidirectional` is ignored.

The project remains AGPL-3.0, with the original copyright and license. It is a Starlit Systems plugin and is added beside Honorific Carousel and SubLedger in both Dalamud `pluginmaster.json` files. Do not publish secrets or private logs with it.

## Done when

The owner can keep the four incoming feeds, enable outgoing chat, speak from Discord as the authorized character in those channels, see a client-side acknowledgement, avoid the echo, stop outgoing chat immediately, and resume development from HANDOFF.md on another machine or agent.
