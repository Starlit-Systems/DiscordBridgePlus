# Discord Bridge+

Discord Bridge+ is a fork of [Dalamud.DiscordBridge](https://github.com/reiichi001/Dalamud.DiscordBridge). The original plugin relays Final Fantasy XIV chat to Discord. This fork can also submit chat you type in Discord as your logged-in character.

Outgoing chat is off until you turn it on. Setup, migration, and rollback are in [INSTALLATION.md](INSTALLATION.md). The project is licensed under the GNU AGPL v3; see [LICENSE](LICENSE) and [NOTICE](NOTICE).

Original work by goat, Franz, and reiichi001. Discord Bridge+ is maintained by Starlit Systems.

## Install from Dalamud

1. In game, run `/xlsettings` and open **Experimental**.
2. Add this custom plugin repository if it is not already there:

   ```text
   https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json
   ```

3. Run `/xlplugins`, install **Discord Bridge+**, and disable the original **Discord Chat Bridge** before logging the bot in. Both copies use the same bot token and must not run together.

The first launch copies your existing Discord Bridge settings into Discord Bridge+ and leaves the original file in place. Outgoing chat stays off.

## What the fork adds

- Automatic routing from one Discord channel to one FFXIV chat channel, such as Cross-World Linkshell 2.
- Manual routing with `!p`, `!a`, `!fc`, `!cwl1`–`!cwl8`, `!l1`–`!l8`, or `xl!say p message` when a channel carries more than one chat type.
- A numerical Discord user ID requirement, a character lock, a pause switch, rate limiting, and suppression of the echo that would otherwise repost your own remote message.

`/pdiscord` opens the settings window. `xl!help` lists commands. `xl!status` reports whether the bridge is ready without showing the bot token.
