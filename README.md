# Beneath Oresa Mod

Independent research and development for a Beneath Oresa game mod. The initial feature target is independently configurable animation categories that disables all non-3D-battle animations and cosmetic transitions while preserving 3D battle animations at normal speed. A new gameplay mode is not a project requirement.

References: sibling repositories tower-dominion-toolkit (IL2CPP integration, model/runtime separation, commands, verification) and roguebook-mirror (run definitions, scheduling, persistence, optional service).

Start with [initial inspection](docs/initial-inspection.md). Generated game metadata stays local under research/local; no game binaries or assets are distributed. MelonLoader and the v0.1.0 version-label smoke test are installed locally; see [loader smoke test](docs/loader-smoke-test.md).

See [pacing investigation](docs/pacing.md) for the initial candidate inventory and safety boundaries.

## Console (v0.3.0)

Press backtick to open the console. Use `help animation`, `status animation`,
`disable animation ammo`, `enable animation ammo`, or `disable animation all`.
Enabled means native animation playback; disabled means suppression of the
implemented cosmetic patches. 3D combat animations are excluded.
Settings persist in UserData/BeneathOresa/animations.json. F8 is no longer bound.

Run independent tests: `dotnet run --project tests/BeneathOresa.Tests -c Release`.

## Current implementation (v0.3.0)

Console categories: cards, card-selection, ammo, combat-ui, rewards, transitions, menus, startup, and all. User-validated coverage includes startup, ammo display, selection popups, victory presentation, reward presentation, minimap progression, and roaming. Other animation work remains tracked in [the checklist](docs/v0.3.0-checklist.md). See [implementation notes](docs/next-animation-targets.md).

Build and deploy locally with `./scripts/deploy.sh` after closing the game. The game installation must already have MelonLoader and generated interop assemblies. Only mod binaries are deployed; no game assets are distributed.

## Repository

Game Familiar is the primary Git remote. The GitHub mirror, when configured, uses a separate `github` remote. Push the main branch to each explicitly.
