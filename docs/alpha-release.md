# Beneath Oresa Mod v0.3.0-alpha.1

Unofficial public testing release. This is experimental software, not a stable release.

## Compatibility and prerequisites

- Steam version of Beneath Oresa 1.1.5, 64-bit.
- [MelonLoader 0.7.3](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3), installed separately.
- Development and live acceptance testing used Linux/Steam Proton 8.0. Native Windows and other Proton versions need community testing. Use the MelonLoader installation instructions for your platform.

## Install

1. Back up your native saves and existing mod files with the game closed. Windows saves are normally under `%USERPROFILE%/AppData/LocalLow/Broken Spear Inc/beneath-oresa`; Proton stores the equivalent path inside the game's Steam compatibility prefix (app ID 1803400).
2. Locate the game folder through Steam: Properties > Installed Files > Browse.
3. Install MelonLoader 0.7.3 if not already installed; launch the game once so the loader generates interop assemblies, then close it.
4. Extract this ZIP into the game folder, merging Mods and UserLibs, not into a separate nested directory. Replace only the four files listed below if updating.
5. Launch the game. Confirm the main-menu version label includes Oresa Mod v0.3.0-alpha.1. Check MelonLoader/Latest.log if startup fails.

Package files:
- Mods/BeneathOresaMod.dll
- UserLibs/BeneathOresa.Model.dll
- UserLibs/BeneathOresa.Modules.dll
- UserLibs/BeneathOresa.Interfaces.Console.dll

No game assets, game assemblies or MelonLoader binaries are included.

## Use

Press backtick to open the console. Use help animation, status animation, disable animation all or enable animation all. Individual categories can also be toggled. This controls implemented cosmetic patches only; 3D combat animations are intended to remain native.

New Game shows a six-character, case-sensitive run code on the companion confirmation screen. Copy it there or below Settings while playing. Import on the main menu accepts Paste, Go and Back, selects the encoded run configuration and stops at confirmation. Confirm with native Go. An existing save must be finished or abandoned through the native menu before importing; do not delete a save to bypass this.

## Known limitations

Run codes share the initial seed, expedition, hero/companion pair and difficulty, not a complete save or replay. Only world generation and scoped draw-pile shuffle integration are implemented; full deterministic gameplay, reward/enemy RNG and RNG continuation on resume are not guaranteed. Compatible saved runs can retain their code on resume. The native shuffle detour is restricted to the inspected GameAssembly hash; other builds may not have seeded deck support. Do not assume all animation categories are fully implemented or all possible run configurations tested. Menu layouts and controller input outside the tested environment need validation. Imported selections may include content not normally unlocked; use a separate backup/test profile if progression matters.

## Test and report

- Startup, version label, animation controls, native 3D combat behavior.
- Import, code copy, invalid input, Back, hero/companion changes and menu hover.
- Code retention on save/resume, including a game restart.
- Crashes, hangs, UI overlap, unintended changes to game progress.

Report through https://github.com/zafacon/beneath-oresa-mod/issues or the Discord testing discussion. Include game/mod/loader versions, OS/Proton version, reproduction steps, run code if applicable, expected/actual behavior and relevant excerpts of MelonLoader/Latest.log. Remove personal paths or other private information before sharing logs.

## Uninstall

Close the game and remove only the four mod DLLs listed above. Do not delete native saves. Mod settings and run-code metadata are in UserData/BeneathOresa; optionally back up and remove this directory to reset mod state. Leave other mods and MelonLoader installed unless you separately choose to uninstall them. Restore your pre-alpha backup if needed.

MIT license; see LICENSE and THIRD-PARTY-NOTICES.md. Independent community project, not affiliated with Broken Spear. Developed collaboratively by Pablo Castañeda and ChatGPT.
