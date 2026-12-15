# Architecture

## Upstream

Discord Bridge+ keeps the upstream relay in `Dalamud.DiscordBridge`. `DiscordHandler` logs in with the bot token, ignores bot and webhook authors, and treats text that starts with the configured prefix (default `xl!`) as a configuration command. Other Discord messages used to be ignored. FFXIV chat arrives on `IChatGui.ChatMessage`, is queued on a background thread in `DiscordMessageQueue`, and is posted to Discord with a webhook when the channel's incoming chat types include that message.

`IsBidirectional` exists on `DiscordChannelConfig` and is not read by upstream. This fork still deserializes it and does not use it to enable outgoing chat.

Dalamud identifies the plugin by `InternalName`. This fork uses `DiscordBridgePlus`, so its config file is `pluginConfigs/DiscordBridgePlus.json` and the original `Dalamud.DiscordBridge.json` is left untouched.

## Outgoing path

1. `DiscordHandler.SocketClientOnMessageReceived` drops bots and webhooks.
2. Text that does not start with the bot prefix is given to `OutgoingChatBridge`.
3. The bridge copies channel and policy settings, then `IFramework.RunOnFrameworkThread` reads `GameReadinessProbe` and calls `OutgoingPipeline`.
4. The pipeline rejects duplicates, stale messages, unauthorized authors, paused state, bad destinations, unsafe text, the wrong character, and rate limits.
5. `FrameworkGameChatSender` calls `UIModule.ProcessChatBoxEntry` with one string: an allowlisted command, a space, and the sanitized body. `saveToHistory` is false.
6. The echo tracker records the body before that call, because the local chat event can fire before the call returns.
7. A submitted message gets no Discord reaction. A rejected message gets a cross and a short reason.

Commands that start with the prefix never enter step 2. `xl!say` is parsed as a command and then submitted through the same pipeline with a forced destination.

## Core types

`DiscordBridgePlus.Core` has no Dalamud reference.

| Type | Role |
|---|---|
| `OutgoingDestinationCatalog` | Allowlisted destinations, commands, and aliases |
| `OutgoingChatRouter` | Pure accept, reject, or ignore decision |
| `MessageSanitizer` | One-line plain text, mentions flattened, smileys restored to text, other emoji removed, command-looking extra lines rejected |
| `OutgoingCommandParser` | `xl!` outgoing commands |
| `OutgoingPipeline` | Duplicate ids, rate limit, expiry, cancellation, echo records |
| `LegacyConfigDocument` | Proves import leaves outgoing disabled |

## Destinations

Submitted commands are the short aliases from the Lodestone text-command list: `/p`, `/a`, `/fc`, `/tell`, `/cwl1`–`/cwl8`, `/l1`–`/l8`. Party and cross-world party both use `/p`. There is no separate cross-world alliance command. Configuration aliases also accept the upstream slugs `cwls1`–`cwls8` and `ls1`–`ls8`.

A tell command is built only after the recipient parses as `Forename Surname@World`. The bridge reads that identity from the Discord message being replied to: a `[tell Forename Surname@World]` label, the webhook username, the embed author, or the relay text. It submits `/tell` plus the sanitized reply. `!t Forename Surname@World message` is the manual form. `TellIncoming` and `TellOutgoing` both map to that destination for echo suppression. A tell typed in the game is posted with the recipient in the label, `[tell Forename Surname@World]`. The webhook name stays the character who sent it.

Say, yell, shout, and PvP team are not destinations.

## Game state

Read on the framework thread only.

| Check | Source | If unknown |
|---|---|---|
| Logged in, name, home world, content ID | `IClientState`, `IPlayerState` | Treat as logged out |
| Party and alliance | `IPartyList.Length` and `IsAlliance` | Reject when the value is false |
| Free Company | `InfoProxyFreeCompany.Id`, then the company name, then a non-empty nameplate tag | Unknown when none of those are present, so the send is still attempted. An empty tag is not treated as "not in a Free Company" |
| Linkshell and CWLS slots | `InfoProxyLinkshell` and `InfoProxyCrossWorldLinkshell` | If every slot looks empty, treat the proxy as not loaded and do not block. If one slot is occupied, empty slots are rejected |

A submission to the client is not proof the slot is joined or that the server accepted the text. The 500-character limit is the chat-box limit, including the command, from the published command guide. It has not been remeasured in this client.

## Echoes

A pending echo matches the local player's name, the destination's incoming chat type (`Party` and `CrossParty` both match party), and the normalized text. An outgoing tell matches on the text alone, because that log line names the recipient. The first match within 20 seconds is consumed and that Discord channel is skipped. Other channels configured for the same incoming type still receive it. Another player, or the same player typing in game with no pending remote send, is relayed normally.

## Threading

Discord.Net callbacks are not the framework thread. Game reads and `ProcessChatBoxEntry` run inside `RunOnFrameworkThread`. Pending work carries a generation. Logout, pause, and plugin dispose increment it, so a queued submission is not sent. The queue expires after 4 seconds. It is not an offline outbox, and Discord reconnects do not replay messages older than 15 seconds.

## Dependencies

Dalamud.NET.Sdk 15.0.0, Discord.Net 3.20.1, and NetStone 1.4.1 are unchanged from upstream `0c7fe0c`. No ECommons dependency was added. Chat submission uses the FFXIVClientStructs build shipped with the installed Dalamud dev assemblies.
