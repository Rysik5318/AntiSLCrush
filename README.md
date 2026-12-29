# AntiSLCrush

**English** | [Русский](README.ru.md)

![SCP:SL Plugin](https://img.shields.io/badge/SCP--SL%20Plugin-blue?style=for-the-badge)
![Game version](https://img.shields.io/badge/SCP%3ASL-14.2.9-darkred?style=for-the-badge)
![Game version](https://img.shields.io/badge/SCP%3ASL-15.0-darkred?style=for-the-badge)
![Language](https://img.shields.io/badge/Language-C%23-blueviolet?style=for-the-badge)
[![Downloads](https://img.shields.io/github/downloads/Rysik5318/AntiSLCrush/total?style=for-the-badge&color=brightgreen)](https://github.com/Rysik5318/AntiSLCrush/releases)

AntiSLCrush is a LabApi plugin for SCP: Secret Laboratory servers. It protects the server from crashes, freezes, ping spikes and memory exhaustion caused by malicious clients, game bugs and other plugins.

This is a modified version of [AntiSLCrush by ui_2506](https://github.com/ui2506/AntiSLCrush), maintained by [Rysik5318](https://github.com/Rysik5318).

> **If you run into new problems and the plugin does not help, message Rysik5318 on Discord!**

| Game version | Archive | Branch |
|---|---|---|
| 14.2.9 | `AntiSLCrush-SCPSL-14.2.9.zip` | [main](../../tree/main) |
| 15.0 public beta 2 | `AntiSLCrush-SCPSL-15.0.zip` | [scpsl-15.0](../../tree/scpsl-15.0) |

Both archives are in the same release. Make sure to download the one for your game version.

## Protection

**Network packets**
- Malformed, nested and incomplete packets
- Packets from connections that were rejected or closed
- Floods of server status requests

**Messages from clients**
- Arrays, lists and byte data that claim to be longer than the received data
- Oversized public keys and signatures
- Truncated messages and broken batches
- Oversized ability and item commands
- Attack commands that are cut off to move other players
- Too many packets, too many messages of one type and messages that take too much time
- Broken time in pickup requests
- NaN and infinity in numbers, vectors and rotations

**Game stability**
- Destroyed objects that prevent players from joining
- Network calls from background threads (reported in the log)
- Log spam caused by clients

## Bans

Bans are temporary, apply to the IP address and are kept in memory only. A server restart removes them.

| Reason | Action |
|---|---|
| Data that a real client never sends | Banned for 3 minutes (`attack_ban_seconds`) |
| Data for an unknown connection | Banned for 10 seconds (`unknown_connection_ban_seconds`) |
| More than 5000 packets per second | Banned for 3 minutes (`attack_ban_seconds`) |
| Too many messages or an oversized command | Disconnected, not banned |
| More than 200 messages that block the server for more than 500 ms within a second | Disconnected, not banned |

The plugin can't reduce the traffic that reaches your server. Block addresses that keep attacking in your firewall or ask your hosting provider.

## Installation

1. Download the archive for your game version from the [Releases](../../releases) page. It contains both DLL files in the folders described below.
2. **Required:** put `0Harmony.dll` (Harmony 2.4.3) into `LabAPI/dependencies/global` and replace the old version. The plugin is built for this version and may not start with an older one.
3. Put `AntiSLCrush.dll` into `LabAPI/plugins/global`. Remove other versions of AntiSLCrush.
4. Restart the server completely.

The log should contain:

```
Successfully loaded 0Harmony, Version=2.4.3.0
Successfully enabled 'AntiSLCrush', Version: 3.9.2
ReadArray/ReadList patched, methods: 7.
```

## Configuration

| Option | Default | Description |
|---|---|---|
| `debug` | `true` | Writes additional messages to the log |
| `attack_ban_seconds` | `180` | How long an IP address is banned for an attack. `0` disables these bans, the data is still rejected |
| `unknown_connection_ban_seconds` | `10` | How long an IP address is banned for data of an unknown connection. This can also happen to normal players, so keep it short. `0` disables these bans |

New options are added to an existing `config.yml` on the next start. Restart the server after changing them.

## Log messages

| Message | Meaning |
|---|---|
| `Rejected malformed packet from IP=...` | The client sent invalid data and was banned |
| `[Merged] Rejected ... from IP=...` | Attack with malformed or nested packets |
| `[Fragments] Rejected message from IP=...` | Attempt to fill the server's memory |
| `[MessageLimiter] Disconnecting IP=...` | The client exceeded a limit. Please report it if this was a normal player |
| `[CRITICAL THREAD VIOLATION]` | Another plugin uses the network from a background thread. The stack trace shows which one |

## Support

Message **Rysik5318** on Discord. Attach the full server log and, for ping spikes, a network dump if you have one.

Please do not publish logs with IP addresses of players or details of new attacks.

## Building

The SDK-style project targets .NET Framework 4.8. Install a .NET SDK with C# 12 or newer support and the .NET Framework 4.8 targeting pack.
NuGet dependencies are restored through `PackageReference`.

Set the `SL_REFERENCES` environment variable to the directory containing the game assemblies from your server version. The project uses `$(SL_REFERENCES)` to resolve its game DLL references.

For a build in the current PowerShell session:

```powershell
$env:SL_REFERENCES = "C:\path\to\game-assemblies"
dotnet build AntiSLCrush.sln -c Release
```

The assembly directory must contain `Assembly-CSharp-Publicized.dll`, `Mirror-Publicized.dll`, `UnityEngine.CoreModule-Publicized.dll`, `NorthwoodLib.dll`, and `Pooling.dll`.

For Visual Studio, add `SL_REFERENCES` to your Windows user environment variables and restart Visual Studio so it picks up the value.

The plugin is written to `AntiSLCrush/bin/Release/AntiSLCrush.dll`.

## Authors

- **[ui_2506](https://github.com/ui2506)**: original author of AntiSLCrush
- **[Rysik5318](https://github.com/Rysik5318)**: author of this modified version
- **[sickmane0](https://github.com/sickmane0)**: help with finding exploits

`SecureNetThreading.cs` contains code derived from [AntiDDoS](https://github.com/I-WAS-FUTURE/AntiDDoS) by I-WAS-FUTURE.

ui_2506 did not make and does not endorse the modifications in this version.

## License

[ui_2506 Non-Commercial License](LICENSE.md). Commercial use is not allowed, and modified versions must keep the attribution and this license.

[Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike is distributed with the releases under the MIT License.
