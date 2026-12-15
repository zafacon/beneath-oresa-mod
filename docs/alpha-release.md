# Beneath Oresa Mod v0.3.0-alpha.3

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
5. Launch the game. Confirm the main-menu version label includes Oresa Mod v0.3.0-alpha.3. Check MelonLoader/Latest.log if startup fails.

Package files:
- Mods/BeneathOresaMod.dll
- UserLibs/BeneathOresa.Model.dll
- UserLibs/BeneathOresa.Modules.dll
- UserLibs/BeneathOresa.Interfaces.Console.dll

No game assets, game assemblies or MelonLoader binaries are included.

## Use

Open **Options → General → Mod Animations**. Expand Cards, Combat or Presentation and toggle individual items or the whole group. Checked = normal/native playback; unchecked = faster or suppressed playback. Settings persist across restarts. Changes affect new playback, not an animation already in progress.

Press backtick to open the console. Use `help animation`, `status animation`, `disable animation all` or `enable animation all`. Individual category names are listed in the README. Card movement is accelerated 3× (discard-to-hand return 5×); the independent `selection-maneuvers` setting accelerates eligible shared maneuver timelines by 3×. The experimental `enemy-attacks` setting accelerates eligible enemy attacks by 2×; hero attacks, counterattacks and unsupported special timelines remain native. Existing saved animation preferences are retained; new categories absent from an existing settings file remain at normal playback until disabled.

New Game shows a six-character, case-sensitive run code on the companion confirmation screen. Copy it there or below Settings while playing. Import on the main menu accepts Paste, Go and Back, selects the encoded run configuration and stops at confirmation. Confirm with native Go. An existing save must be finished or abandoned through the native menu before importing; do not delete a save to bypass this.

## Known limitations

Run codes share the initial seed, expedition, hero/companion pair and difficulty, not a complete save or replay. Only world generation and scoped draw-pile shuffle integration are implemented; full deterministic gameplay, reward/enemy RNG and RNG continuation on resume are not guaranteed. Compatible saved runs can retain their code on resume. The native shuffle detour is restricted to the inspected GameAssembly hash; other builds may not have seeded deck support. Do not assume all animation categories are fully implemented or all possible run configurations tested. The specific reported in-combat card-modification effect remains unisolated; shared maneuvers are accelerated, but their effects still use native markers. Special animations and non-blocking effect resolution remain open. The full-screen console prototype needs broader controller and combat-input regression. Actual resource loading is unchanged. Intermittent music loss and occasional missing enemy names were not reproduced after the tooltip/popup changes. Shuffle-specific regression testing is incomplete. Menu layouts and controller input outside the tested environment need validation. Imported selections may include content not normally unlocked; use a separate backup/test profile if progression matters.

## Test and report

- Startup, version label, Options group/individual toggles, native and accelerated 3D attacks, common maneuvers, special sequences and restoring normal playback.
- Virus/curse insertion, card removal, discard-to-hand retrieval, shuffle, selection markers and effects.
- Boss reward reveal button, transparent eye view, tooltip visibility, Regroup, scavenge consequence highlights, strategic map tooltips and floor transitions.
- Import, code copy, invalid input, Back, hero/companion changes and menu hover.
- Code retention on save/resume, including a game restart.
- Crashes, hangs, UI overlap, unintended changes to game progress.

Report through https://github.com/zafacon/beneath-oresa-mod/issues or the Discord testing discussion. Include game/mod/loader versions, OS/Proton version, reproduction steps, run code if applicable, expected/actual behavior and relevant excerpts of MelonLoader/Latest.log. Remove personal paths or other private information before sharing logs.

## Uninstall

Close the game and remove only the four mod DLLs listed above. Do not delete native saves. Mod settings and run-code metadata are in UserData/BeneathOresa; optionally back up and remove this directory to reset mod state. Leave other mods and MelonLoader installed unless you separately choose to uninstall them. Restore your pre-alpha backup if needed.

MIT license; see LICENSE and THIRD-PARTY-NOTICES.md. Independent community project, not affiliated with Broken Spear. Developed collaboratively by Pablo Castañeda and ChatGPT.
