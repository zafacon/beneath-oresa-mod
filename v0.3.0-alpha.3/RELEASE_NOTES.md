# Beneath Oresa Mod v0.3.0-alpha.3

Testing candidate for Beneath Oresa 1.1.5 and MelonLoader 0.7.3. Follow-up to alpha.2 addressing animation-pacing feedback. Not a stable release.

## Changes

- Shortened draw-pile, discard-pile, reward and Escape popup background fades from 200 ms to 1 ms when their relevant animation settings are unchecked. Native popup time-scale behavior and transparent eye view are not deliberately changed.
- Shortened encounter black fades and encounter-choice UI transitions; actual scene/resource loading remains native.
- Strategic minimap node tooltip feedback is nearly instant under Tooltips.
- Scavenge consequence highlights run at 10×, with associated brightness fades shortened from 200 ms to 20 ms. Native consequence execution, choice order and completion callbacks remain intact.
- Card maneuvers: 239 card definitions including upgrades are eligible for 3× playback on the common H_Maneuver_01 sequence. Native hero, delegate/skip-marker and director checks guard playback. Ammo Trick, Take Cover, Grim Duality and Cobalt Roulette were observed at the intended speed. End of Reign is included but needs specific live validation.
- Experimental Enemy attacks option: eligible enemy attack timelines run at 2× when unchecked. Hero attacks, counterattacks, time-scale-altering directors and unsupported special actions remain native. No global time-scale adjustment.
- Full-screen console prototype with selectable transcript, font sizing, themes, copy/clear, multiline composer (single-command execution) and persistent background opacity. Broader input/controller testing remains pending.

## Verification

186 game-independent tests pass. Linux/Steam Proton live feedback confirms faster scavenge, common maneuvers, draw/discard and Escape fades, map tooltips and encounter transitions. Logs confirm sampled enemy melee/ranged acceleration. Expanded card coverage is not exhaustively tested. Native Windows and other loader/platform versions need community testing.

## What to test next

Please identify any particular card, enemy action or screen that still feels slow; special camera-focused sequences are intentionally retained for now. Verify that accelerated effects resolve normally, including damage, reactions, counterattacks, card choices and pile changes. In particular test End of Reign and upgraded Ammo Trick, then compare against native playback by checking the corresponding options. Report the exact card/enemy, run code if applicable, and relevant log excerpts. Do not assume the 3× setting makes maneuvers completely non-blocking; effects still execute through authored markers.

Existing settings are retained. Enemy attacks is enabled (native) when absent from an existing preference file. Checked means native playback; unchecked means accelerated/suppressed where implemented. Run codes still describe initial configuration, not deterministic replay or complete saves. Back up saves before installing; see INSTALL.md for compatibility and instructions.
