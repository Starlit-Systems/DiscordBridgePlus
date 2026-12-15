# Testing

Automated tests live in `DiscordBridgePlus.Tests` and exercise `DiscordBridgePlus.Core` with a fake chat submitter. They do not start FFXIV, Discord, or Dalamud.

Last run on 2026-12-14, after an in-game tell label includes the recipient:

```text
dotnet test .\DiscordBridgePlus.Tests\DiscordBridgePlus.Tests.csproj --configuration Release
Passed: 34, Failed: 0
```

The plugin Release build the same day completed with 0 errors and 19 warnings. The tag `v2.1.5.0` workflow (run 49462157762) also completed with a successful test and build, and published the release zip (1,954,772 bytes, HTTP 200). Compilation does not show that a live client accepted a chat line. The setup guides are drawn by the plugin and were not opened in the live client.

## Covered by automated tests

- Automatic CWLS 1, CWLS 2, and Free Company routing
- Manual `/p`, `/a`, `!p`, and `!a`
- `xl!say p`
- `!t`, `!tell`, and `!whisper` build one `/tell Forename Surname@World` command
- A reply target becomes that tell, and an explicit `!p` on the same message stays party chat
- A tell with no recipient, or a tell whose message starts with `/`, is rejected
- Plain text in a manual channel is not submitted
- A destination outside the allow list is rejected
- Another Discord user, a bot, and a webhook are ignored
- Configuration commands are not turned into chat
- Logged out, the wrong character, a missing owner id, a paused bridge, and an incoming-only channel
- `/logout`, a newline followed by `/logout`, and ordinary multiline text collapsed to one line
- A message over the 500-character chat-box limit is rejected whole
- Mentions are flattened, Discord's `:)` emoji becomes `:)`, Discord's `:D` emoji becomes `:D`, the Alt+3 heart is kept, Discord's emoji heart becomes that heart, and other emoji are removed
- An unknown Free Company membership does not block Free Company chat; a known absence does
- A duplicate Discord message id submits once
- A message older than the replay window is ignored
- A character change and plugin invalidation cancel a pending submission
- The originating channel's echo is consumed once; an outgoing tell matches even though the log names the recipient; another player and an unmatched in-game line are not
- An in-game tell label is `[tell Forename Surname@World]`, and a reply uses that recipient. A plain `[tell]` label still counts, and a name after that label is not treated as the labeled recipient
- A burst inside the minimum interval is rate limited
- A sample legacy config keeps its channel chat types, copies a numeric owner id, and leaves outgoing disabled
- `xl!setoutgoing cwls2`, `manual`, `setallowed p,alliance`, and `none`

## Not covered

These need the game client and the user's Discord server. None of them has been run.

- `ProcessChatBoxEntry` actually delivers `/cwl2`, `/cwl1`, `/fc`, `/p`, and `/a`
- Party chat while in a cross-world party
- Linkshell proxy results while logged in
- Discord reaction permissions and the fallback message
- Import from the real `Dalamud.DiscordBridge.json` on this machine
- Plugin reload, logout, and reconnect with the bot online
- The in-game `/pdiscord` window

## Manual checklist

Do this with the original Discord Bridge disabled and outgoing chat still off, then enable it only after the owner id and character lock are set.

1. Confirm each configured channel still receives FFXIV chat.
2. `xl!status` shows the bot, the character, and that outgoing is not ready until enabled.
3. In `/pdiscord`, save the numerical Discord user ID and authorize the current character.
4. Set outgoing on the channels you use. For example, `xl!setoutgoing cwls1` on a linkshell channel, `fc` on a Free Company channel, `manual` plus `xl!setallowed p,alliance` on a party channel, and `manual` plus `xl!setallowed tell` on a tell channel.
5. Enable outgoing chat. Send one short message in each automatic channel.
6. Send `!p` and `!a` in the manual channel, and confirm plain text there is not submitted. Reply to one relayed tell and confirm the game submits a tell to that character. Also send `!t Forename Surname@World message` once.
7. Confirm the FFXIV message has no `[Discord]` prefix and the Discord channel does not immediately gain a second copy.
8. Confirm a message from another Discord account does nothing.
9. `xl!pauseoutgoing` stops a further message. Incoming relay still works.
10. Log out, or switch character, and confirm a Discord message is rejected.
11. Restart the game and confirm the channel settings are still there.
