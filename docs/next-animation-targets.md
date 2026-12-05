# Remaining animation work — v0.3.0

Order follows combat selection, encounter rewards, traversal.

1. Combat selection: Precog (exact asset-to-popup trace pending), HandPopup, DrawPilePopup, DiscardPilePopup. Scope shared UI duration and cosmetic waits to relevant popup roots. DODissolveImageComponent, DOBlurComponent, DOAnchorPosComponent/X/Y, DOFadeComponent, DOScaleComponent. Inspect StaticPopup.closeDelay and SelectionScope._firstselectionDelay independently; preserve native selection events and callbacks.
2. Card reward: FightCardRewardPopup. Root scale 1 s; background 0.5 s after 1.5 s; title and confirmation after 1.7 s; subtitle after 1.6 s; selection counter after 1.75 s; content after 1.8 s. Reuse scoped popup controls under rewards, not card-selection.
3. AQ/equipment reward: FightEquipmentRewardPopup, same staged timings. EquipmentDisplay.PlayRevealAnimation and PlayDiscardAnimation create sequences in async state machines and await ToUniTask; preserve native completion. FightBossRewardPopup has distinct reveal flow; inspect separately.
4. Traversal: RoamingPhase.Activate binds timeline and plays director, then invokes activated callback. OnDirectorStopped calls sound close and completed callback. Inspect timeline assets/markers before advancing to final state. Never skip generic combat timelines. Minimap.AnimateAdvance requests MinimapStep.Activate 0.3 s, MinimapPath.Activate 6 s, WaitForSeconds 4 s and 0.25 s; scope duration and wait changes to map. HoloMap activation delay is separate.

Evidence: serialized popup inventory research/local/popup-inventory.txt and local ISIL dumps. No new patches for these targets yet. User confirmed startup and ammo patches; existing startup configuration preserved.

## Implementation candidate
Shared popup duration patch now handles selection and reward categories separately, including closing and initial selection waits. Hand and draw pile patch execution observed in logs; visual acceptance pending. VictoryLabel serialized event only invokes TextAnimatorController.DisplayText; hide its dedicated label object under combat-ui. Reward sequence capture scopes EquipmentDisplay reveal/discard and boss button show/hide state machines. Minimap advance yielded WaitForSeconds replaced with one frame; node/path durations shortened under transitions. Roaming timeline remains native pending complete asset track inspection. 19 independent tests pass; gameplay verification pending.

## Validated roaming implementation
RoamingAnimationPatch targets RoamingPhase.Activate only. After native context binding and activation callback, it evaluates the dedicated playing director in 1/30-second increments, then evaluates the end and stops it. The native stopped callback advances the encounter. A 60-second duration guard and asset identity check limit scope. User confirmed walking suppression works. Combat timelines remain untouched. Selection, victory, reward and minimap patches were previously validated.
