# Changelog

## 2.1.5.0

- A tell typed in the game is labeled `[tell Forename Surname@World]` in Discord.

## 2.1.4.0

- A tell sent from Discord is not posted back into Discord. Messages typed in the game still relay. A failed send still gets a cross.

## 2.1.3.0

- The Alt+3 heart, and the other chat symbols the game font can draw, are sent unchanged. Discord's emoji heart is sent as that heart instead of `<3`.
- `/pdiscord` has Bot setup and Chat setup guides. Bot setup covers the Discord application, token, and invite. Chat setup covers channels, remote chat, and the commands.

## 2.1.2.0

- Discord's `:D` emoji is sent as `:D`. A closed-mouth smile is still sent as `:)`.
- A submitted message no longer gets a check mark or an eye reaction. A rejected message still gets a cross and a short reason.

## 2.1.1.0

- Discord smiley emoji are sent as text such as `:)`. Other emoji are left out of the game chat line.
- Free Company chat is no longer blocked because the nameplate tag is empty.
- The settings window uses the same kind of header, sidebar, and palette as the other Starlit plugins.

## 2.1.0.0

- Adds outgoing tells. Replying to a relayed tell sends `/tell` to that character. `!t Forename Surname@World message` is the manual form.
- Public docs use generic channel examples.

## 2.0.0.0

First Discord Bridge+ build, based on Dalamud.DiscordBridge `0c7fe0c`.

- Adds Discord-to-FFXIV chat for party, alliance, Free Company, linkshells 1–8, and cross-world linkshells 1–8.
- Automatic and manual channel modes, `xl!` configuration commands, and `/pdiscord` controls.
- Outgoing chat is off by default, including after a copy of an existing Discord Bridge config.
- Requires a numerical Discord user ID and can lock outgoing chat to authorized characters.
- Sanitizes text, rate limits submissions, drops duplicate and stale Discord events, and suppresses the echo of a remotely submitted message in the channel it came from.
- Submits through the game's chat box on the framework thread. A Discord check mark means the client accepted that entry, not that the server delivered it.

Not yet verified inside a running FFXIV client.
