# Beneath Oresa Mod v0.3.0-alpha.2

Public testing candidate for Beneath Oresa 1.1.5 and MelonLoader 0.7.3. This follow-up to alpha.1 focuses on animation pacing, usability, and reported regressions. It is not a stable release.

## Changes

- Native Options → General → Mod Animations: expandable Cards, Combat and Presentation groups, independent and group toggles, shared persistent console settings.
- Restyled the run-code import dialog using native visual resources. No co-op functionality or changes to the run-code contract.
- Card movement: 3× native playback for drawing, discarding, insertion, removal and shuffle sequences; 5× discard-to-hand retrieval. Counterattack charge feedback runs at 3×. Native completion callbacks remain in place.
- Independent hand-hover and card-preview pacing, faster card selection and upgrade popups, and optional immediate enemy-name/keyword tooltips.
- Reviewed selection-related 3D maneuvers at 3× playback under an independent setting; normal attacks and counterattacks remain native. No global time-scale change.
- Faster Escape menu entrance/exit, encounter choices, Regroup health feedback, chapter closing delays and scene fades. Resource loading remains native.
- Boss equipment reward pacing retains native reveal-button lifecycle. Card-selection eye view retains its transparent combat background; event-scoped UI tween pacing replaces broad derived-method detours.

## Verification and limitations

171 game-independent tests pass. Live testing on Linux/Steam Proton covered the reported reward, hover, selection, tooltip, menu and transition changes, including floor advancement, viruses, curses, removal and discard-to-hand retrieval. The native save/resume code was observed restoring a matching run code. Automated runtime coverage is not exhaustive: shuffle-specific testing, broader card/sequence combinations and full gameplay regression remain open. The particular combat card-modification animation has not been isolated. Intermittent music loss was not reproduced; no audio behavior was changed. The original intermittent foe-name disappearance remains under observation. No claim of complete deterministic replay or RNG continuation is made.

Existing animation preferences and saves are not migrated destructively. New categories default to normal playback when absent from an existing settings file. Use the Options controls or `disable animation all` to activate the implemented faster paths; `enable animation all` restores native playback for subsequent animations. Back up saves before installing. See INSTALL.md in the archive for instructions and reporting details.
