# GreenHell Assistant 0.3.6

C# source for the [GreenHell Assistant MOD](https://madifeng.github.io/mods/?mod=greenhell-assistant) for Green Hell on Steam, Windows x64. The mod adds a minimap, wildlife filters, navigation, inventory tools and survival hints.

[Changelog](CHANGELOG.md) · [Windows verification](WINDOWS.md)

F8 → Diagnostics can save local session summaries in `BepInEx/config/GreenHellAssistant/Diagnostics`. Automatic summaries are on by default. Turn them off in that panel. The plugin never uploads them. The Game version is Unity’s application version and may differ from the Steam build number.

## Compatibility

Version 0.3.6 uses the log capacity calculation for bamboo. It checks the held bundle during pickup and can rebuild empty extensions after a native slot reset. Extra ropes use separate slots at the original display positions. Native insertion still checks the item and controls inventory updates. F8 shows the number of ropes in the inventory, which can exceed the number of visible positions.

Both capacity options default to off. Start at 2× and try picking up a fourth bamboo item of the same type and an eleventh rope. Use one rope and pick up another. Compare the actual counts in F8 → Diagnostics. The vine harvest multiplier and backpack weight limit are independent.

This release keeps the Q quick-drop shortcut and vine bonus from 0.3.4. Both default to on. Version 0.3.6 has passed offline checks only.

Game hooks, save compatibility and multiplayer behavior still need testing in Green Hell on Windows for the new features. Use a backed-up single-player save. Put heavy items down and return the backpack to its original capacity before saving, reducing the multiplier, disabling the mod or reverting to an earlier version.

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
