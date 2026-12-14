# Build

Requirements: Windows, .NET SDK 10.0.303 or another 10.0 SDK, and the Dalamud API 15 dev assemblies at `%AppData%\XIVLauncher\addon\Hooks\dev`.

The upstream commit `0c7fe0cea244d0c695121c5efbf23e740f30fdf0` builds with `dotnet build Dalamud.DiscordBridge.sln --configuration Release` before the fork's outgoing-chat changes. That baseline completed with 0 errors on 2026-12-14.

## Commands

```powershell
dotnet test .\DiscordBridgePlus.Tests\DiscordBridgePlus.Tests.csproj --configuration Release
dotnet build .\Dalamud.DiscordBridge\Dalamud.DiscordBridge.csproj --configuration Release
```

The test project does not need Dalamud. The plugin project does.

Release output:

- `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus.dll`
- `Dalamud.DiscordBridge\bin\Release\DiscordBridgePlus\latest.zip`

The zip is what Dalamud installs. It includes `DiscordBridgePlus.json`, `DiscordBridgePlus.dll`, and `DiscordBridgePlus.Core.dll`.

GitHub Actions builds the same projects on `windows-2022` after downloading Dalamud from `https://goatcorp.github.io/dalamud-distrib/latest.zip`. A tag named `v2.1.0.0` publishes `DiscordBridgePlus.zip` on the release.

Do not point `upstream` at a push URL. Future upstream commits are reviewed with `git fetch upstream` and merged deliberately.
