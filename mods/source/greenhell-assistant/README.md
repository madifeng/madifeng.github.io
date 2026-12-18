# GreenHell Assistant 0.4.1

C# source for the [GreenHell Assistant MOD](https://madifeng.github.io/mods/?mod=greenhell-assistant) for Green Hell on Steam, Windows x64. The mod adds a minimap, wildlife filters, navigation, inventory tools and survival hints.

[Changelog](CHANGELOG.md) · [Windows verification](WINDOWS.md) · [Pending Windows tests](WINDOWS-TODO.md)

F8 → Diagnostics can save local session summaries in `BepInEx/config/GreenHellAssistant/Diagnostics`. Automatic summaries are on by default. Turn them off in that panel. The plugin never uploads them. The Game version is Unity’s application version and may differ from the Steam build number.

## Guide markers, equipment and local visibility

Use F7 → 攻略点 to select the campaign and enable loot, blueprints, landmarks or events. The [coordinate guide and sources](GUIDE.md) explain mode differences and approximate grid positions. F6 resource scans remain separate.

Equipment wear protection remains under F8 → 功能 → 生存与采集. Under F8 → 功能 → 画面与提示, turn on 可见度增强 and choose the exploration or construction preset. Exploration adds warm light after dusk. Construction uses daylight fill throughout the day and softens distance fog. Both presets affect the local camera only and need Windows playtesting.

The previous clock patch has been removed. Legacy duration settings are ignored. Visibility starts off and can be disabled independently of manual color controls.

## Compatibility

F8 groups settings into inventory, survival, construction, exploration, minimap and display. The first group (背包与搬运) contains two independent multiplier rows. F6 shows resource selections as switches. Changing the category clears the search query and retains selected items. Select any integer from 2× to 10× in each row. Bamboo uses the same multiplier as logs and other shoulder loads. Rope uses the backpack material multiplier shared with sticks. For example, 4× hauling and 6× backpack materials target 12 bamboo items and 60 ropes if the original limits are 3 and 10.

Both switches default to off with 2× preselected. Turning a switch off restores native capacity when the excess items have been removed. The previous selection is retained. Legacy 1× settings migrate to off with 2× preselected. Extra ropes share the original display positions. Check the rope count in F8 and allow for the weight limit. Vine yield remains independent.

This release keeps the Q quick-drop shortcut and vine bonus from 0.3.4. Both default to on. Version 0.4.1 has passed offline checks only.

### Save compatibility

0.3.8 separates recovery from pickup settings. As long as the plugin has loaded, a recognized material slot lookup can recreate the requested position with F9 off or a lower multiplier. Occupied slots are retained until emptied. For native stack and shoulder attachment requests, the plugin can supply the next missing position during a recognized load. It never generates missing items or replays inventory from a second source.

A separate switch in F8 → Diagnostics enables local copies by default even with F9 off. Before recognized reads and writes, the plugin attempts to copy the previous contents of SPSlot and MPSlot files to BepInEx/config/GreenHellAssistant/SaveBackups. Copies are checked against the bytes read from storage. Identical copies of the same slot are reused. The limits are 64 MiB per file and 512 MiB total. No automatic deletion or restoration. A backup failure does not cancel a game save. Copies can contain private game data. Keep them local.

Missing hooks, disabled loaders, new slots without earlier data, client saves and unknown file names may have no backup. The extra I/O can add latency. Check the folder and keep an independent copy before testing.

**Saving and reloading excess inventory is unverified.** Slot capacity and item persistence are separate. Using a rope from an original slot can leave a rope in an extra slot even when the total is back to ten. Before saving, lowering a multiplier or disabling the mod, put down all shoulder loads and transfer the entire affected material type into normal storage. Disable expansion before taking items back up to the original limit.

Keep a backup outside Steam and use an empty single-player save slot. For existing saves with extra items, keep the same plugin and multipliers for the first reload. Avoid overwriting the original save if anything is missing or duplicated. See the [Windows test procedure](CHANGELOG.md#save-check). Multiplayer requires separate testing.

- [src](src) contains the plugin and the C# project.
- [build](build) contains the build step that binds framework types to Unity Mono.
- [tests](tests) contains the offline test runner.
- [features.json](features.json) lists features, defaults and proposed additions.
- [INSTALL.txt](INSTALL.txt) covers installation and gameplay in Chinese.

## Build

Use the .NET 10 SDK. Supply the following references locally. Game files and third-party DLLs are excluded from this repository.

1. Copy `BepInEx.dll`, `0Harmony.dll` and `Mono.Cecil.dll` from `BepInEx/core` in [BepInEx 5.4.23.2](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2) into `ref/bep/`.
2. Place the UnityEngine 2019.4.40 reference assemblies listed in [GreenHellAssistant.csproj](src/GreenHellAssistant.csproj) in `ref/unity/`. This build used UnityEngine.Modules from the [BepInEx NuGet feed](https://nuget.bepinex.dev/v3/index.json).
3. Run the following from the directory containing this file.

```sh
dotnet build src -c Release
dotnet run --project tests -c Release -- src/bin/Release/netstandard2.0/GreenHellAssistant.dll
```

Use absolute paths with `-p:UnityLib=...` and `-p:BepLib=...` to override the default reference directories. The project compiles against .NET Standard 2.0 and then runs `BindUnityMono` to target the framework libraries provided by the game. That step maps LINQ and HashSet to System.Core and the remaining framework types used in this release to mscorlib. Review those mappings when introducing new framework APIs.

After a successful build and test, use only `src/bin/Release/netstandard2.0/GreenHellAssistant.dll` as the plugin. The intermediate DLL in `obj/` lacks the Unity Mono compatibility step. The build tool runs on the development machine only.

## Verification

The tests cover game rules, simulated state changes, DLL metadata, framework references and the cursor execution order. They do not launch Unity. On Windows, verify the F8 cursor, F7 map, the minimap position, and F9 shutdown in a test save. Multiplayer behavior needs separate validation.
