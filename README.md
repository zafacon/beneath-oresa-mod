# Beneath Oresa Mod

Independent research and development for a Beneath Oresa game mod. The initial feature target is a single fast-pacing toggle that disables all non-3D-battle animations and cosmetic transitions while preserving 3D battle animations at normal speed. A new gameplay mode is not a project requirement.

References: sibling repositories tower-dominion-toolkit (IL2CPP integration, model/runtime separation, commands, verification) and roguebook-mirror (run definitions, scheduling, persistence, optional service).

Start with [initial inspection](docs/initial-inspection.md). Generated game metadata stays local under research/local; no game binaries or assets are distributed. MelonLoader and the v0.1.0 version-label smoke test are installed locally; see [loader smoke test](docs/loader-smoke-test.md).

See [pacing investigation](docs/pacing.md) for the initial candidate inventory and safety boundaries.
