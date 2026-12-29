# AntiSLCrush

LabApi plugin that protects SCP: Secret Laboratory servers. Modified version of AntiSLCrush by ui_2506, maintained by Rysik5318.

## Branches

| Branch | Game | Game references (`SL_REFERENCES`) |
|---|---|---|
| `main` | 14.2.9 | https://exmod-team.github.io/SL-References/Master.zip |
| `scpsl-15.0` | 15.0 beta | https://exmod-team.github.io/SL-References/Dev.zip |

Make changes on `main` first, then merge `main` into `scpsl-15.0`. Keep the game references, `ReserveAmmoSyncUpdateDeltaPatch.cs` and the game version in the README of `scpsl-15.0`. The archives contain no publicized `Mirror`, `LiteNetLib4Mirror` and `UnityEngine.CoreModule`: create them with `BepInEx.AssemblyPublicizer.Cli`. Check that the game version in the archive matches the branch.

## Release every new build

Every new build of the plugin gets a GitHub release. Do this without being asked:

1. Increase `Version` in `AntiSLCrush/Main.cs` and in both README files. Both branches use the same version.
2. Build and test both branches. Do not release a build that fails.
3. Push both branches.
4. Create one archive per game version, `AntiSLCrush-SCPSL-14.2.9.zip` and `AntiSLCrush-SCPSL-15.0.zip`. Each contains exactly:
   - `LabAPI/plugins/global/AntiSLCrush.dll`
   - `LabAPI/dependencies/global/0Harmony.dll` (Lib.Harmony 2.4.3, net48)
   - `LICENSE.md` and `Harmony-LICENSE.txt` (both licenses require it)
5. Publish one release with both archives. Tag: the version, for example `3.9.2`, on `main`. Title: `AntiSLCrush 3.9.2`. The text is in English and lists the changes, both downloads, the installation with the required Harmony update, the Discord contact of Rysik5318 and the credits.

If the session is not allowed to create releases, do not work around it. Give the user both archives, the finished text and a link to `https://github.com/Rysik5318/AntiSLCrush/releases/new` with the tag, the target and the title filled in, and say clearly that the release is not published yet.

## Rules

- ui_2506 must stay the original author and the license must stay unchanged. Credit Rysik5318 for the modifications and sickmane0 for help with finding exploits.
- The repository is public. Describe what is protected in commits, the README and releases, not how to carry out an attack. Never commit logs, dumps or IP addresses of players.
- Ban only for data that a real client never sends. Limits only disconnect.
- `Main.Log` uses `Time.time` and only works on the main thread. Use `Logger` with a `LogLimiter` on other threads.
- Code, comments and commits are in English. `README.md` is English, `README.ru.md` is Russian, change both together.
