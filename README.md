# Beneath Oresa Mod

Independent research and development for a Beneath Oresa game mod. The mod provides independently configurable animation pacing for cosmetic transitions, card feedback and selected non-attack maneuvers, with optional experimental enemy attack acceleration; hero attacks and counterattacks remain native. The mod also supports sharing seeded run configurations without adding a separate gameplay mode.

References: sibling repositories tower-dominion-toolkit (IL2CPP integration, model/runtime separation, commands, verification) and roguebook-mirror (run definitions, scheduling, persistence, optional service).

Start with [initial inspection](docs/initial-inspection.md). Generated game metadata stays local under research/local; no game binaries or assets are distributed. MelonLoader and the v0.1.0 version-label smoke test are installed locally; see [loader smoke test](docs/loader-smoke-test.md).

See [pacing investigation](docs/pacing.md) for the initial candidate inventory and safety boundaries.

## Alpha candidate — v0.3.0-alpha.3

See [alpha installation, limitations and testing instructions](docs/alpha-release.md) and [release notes](docs/v0.3.0-alpha.3-release-notes.md).

## Animation settings (v0.3.0)

Open **Options → General → Mod Animations** to expand the Cards, Combat and Presentation groups. Toggle individual categories or an entire group. Checked means normal playback; unchecked means accelerated or suppressed playback where implemented.

Press backtick to open the console. Use `help animation`, `status animation`,
`disable animation ammo`, `enable animation ammo`, or `disable animation all`.
Enabled means native animation playback; disabled means acceleration or suppression of the implemented effects. Hero attacks and counterattacks remain native. Reviewed card maneuvers can be accelerated; the independent experimental enemy-attacks category accelerates eligible enemy attack timelines. Changes apply to new playback.
Settings persist in UserData/BeneathOresa/animations.json. F8 is no longer bound.

Run independent tests: `dotnet run --project tests/BeneathOresa.Tests -c Release`.

## Current implementation (v0.3.0)

Console categories: `cards`, `card-hover`, `card-selection`, `selection-maneuvers`, `ammo`, `combat-ui`, `rewards`, `transitions`, `menus`, `startup`, `tooltips`, `enemy-attacks`, and `all`. Card movement runs at 3×, except discard-to-hand retrieval at 5×; hover interpolation is independently suppressed. Card maneuvers accelerate 239 reference-derived card IDs using the shared H_Maneuver_01 sequence at 3×, subject to native actor and marker checks; expanded coverage is experimental. Enemy attacks are an experimental 2× opt-in for existing preferences; actual effect markers remain native. User-validated coverage includes startup, ammo and counterattack charge feedback, selection popups, card previews, victory presentation, rewards, minimap progression, roaming, scene transitions, Regroup healing, Escape menu, tooltips, and specialized card movement. Shuffling and the broader selection-maneuver inventory still need targeted validation. See [the checklist](docs/v0.3.0-checklist.md) and [implementation notes](docs/next-animation-targets.md).

Build and deploy locally with `./scripts/deploy.sh` after closing the game. The game installation must already have MelonLoader and generated interop assemblies. Only mod binaries are deployed; no game assets are distributed.

## Developer console (experimental)

The source tree includes the first full-screen developer console prototype. Backtick opens/closes it; Esc closes it. A-/A+ adjust font size, Theme cycles presets, Copy copies the transcript, Clear clears output, and Background adjusts opacity from 20% to 100%. Presentation preferences are stored separately in \`UserData/BeneathOresa/console.json\`. The command grammar remains shared; multiline editing is supported but native commands still submit one command at a time. Monospace font loading and broader combat/controller input regression are pending. The alpha.3 candidate includes this prototype; broader input regression remains pending.

See [developer console design](docs/developer-console-design.md). Agents should use the MelonLoader local command interface rather than injecting desktop input; manual UI interaction tests must be coordinated with the player.

## Share a run

New Game generates a compact six-character, case-sensitive run code on the
companion confirmation screen. Copy it there or from the control below Settings
during gameplay. Main-menu Import accepts a code, with Paste, Go and Back.
Go selects the encoded expedition, hero, companion and difficulty and stops at
native confirmation; Back cancels and restores the hub. Existing saved runs
must be finished or abandoned through the native menu before importing.

Console: `inspect run 000000`, `import run 000000`, `status run`,
`export run`, `clear run`; `list heroes`, `list companions`,
`list expeditions`, `list pairs`, `list difficulties`.
Use `inspect hero`, `inspect companion` or `inspect expedition` with a
localized name or stable ID. `set seed <integer>` overrides the next generated
seed; `clear seed` returns to automatic generation for ordinary menu runs.

**Partial deterministic RNG support:** world generation and scoped native
draw-pile shuffling are implemented. Run codes describe initial configuration,
not full saves or guaranteed replays. Matching native saves retain their run
code on resume, but RNG stream continuation is not restored yet.
See [seeded runs](docs/seeded-runs-design.md) for the current contract and
remaining work. The run-code UI has passed live user acceptance; 186
standalone tests pass in the current development tree.

## Repository

Game Familiar is the primary Git remote. The GitHub mirror uses a separate `github` remote. Push the main branch to each explicitly.

## How this was made

Beneath Oresa Mod was developed collaboratively by **Pablo Castañeda** and **OpenAI's ChatGPT**. Pablo directed the feature design, defined the expected gameplay behavior, and tested changes in the running game. ChatGPT assisted with inspecting game interfaces, implementing the mod, debugging, documentation, and automated tests.

- **Game integration:** The mod uses MelonLoader, Harmony patches, and the game's generated IL2CPP C# bindings to control cosmetic animation playback. It keeps game-specific integration separate from shared model contracts, capability modules, and console interfaces. The goal is to preserve native gameplay mechanics and hero attack and counterattack timelines, with scoped maneuver and experimental enemy attack acceleration.
- **Iterative gameplay testing:** Features were implemented in small increments and checked in live runs, including startup animations, ammo display, combat card-selection popups, victory presentation, card and equipment rewards, minimap progression, and walking between encounters. The native Options interface and in-game console share independent animation controls.
- **Automated verification:** Automated tests cover game-independent contracts, command parsing, category independence, and settings persistence. Live game testing remains necessary for Unity UI, IL2CPP runtime patches, and gameplay regressions. The [v0.3.0 checklist](docs/v0.3.0-checklist.md) distinguishes validated features from remaining work.

This is an independent community mod, not an official Beneath Oresa project. **Review the code before using it**, as with any third-party mod; issues and corrections are welcome.

## License

MIT © 2026 Game Familiar. See [LICENSE](LICENSE) and [third-party notices](THIRD-PARTY-NOTICES.md).

## Source and compatibility

This project is an independent community modification, not affiliated with the game's developers. It does not include Beneath Oresa, MelonLoader, or proprietary game assemblies. Building the game adapter requires a local game installation with generated IL2CPP assemblies. Development and live validation have used Beneath Oresa 1.1.5 with MelonLoader 0.7.3. Compatibility with other versions is not guaranteed.
