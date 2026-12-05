# Pacing improvements — initial feature target (2026-12-05)

Goal: when the initial mod is enabled, disable all animations and cosmetic transitions except 3D battle animations, which remain at vanilla speed. When disabled, preserve vanilla pacing. Non-battle includes menus, fades, card UI movement, reward reveals, progression displays, and between-encounter roaming. Preserve game rules, state, RNG, rewards, scoring, persistence, input and completion callbacks. Use one user-facing master toggle initially; internal category switches may assist diagnostics. Do not use global timeScale or blanket tween/timeline skipping.

Scope clarification: preserve 3D battle cinematics, attacks, counterattacks, movement, deaths, and associated battle effects. Conservatively preserve fight-opening 3D cinematics until their classification is confirmed; UI overlays during battle remain eligible for removal. True loading and gameplay synchronization are not cosmetic delays. Where an immediate completion path is unsafe, use the shortest verified safe duration and record the exception rather than silently treating it as a complete skip.

## Static candidate inventory
| Candidate | Evidence | Proposed investigation |
|---|---|---|
| Scene fades | SceneLoader.FadeIn(float), FadeInAsync; _fadeInDuration | Shorten fade only; retain actual loading/unloading |
| Black overlays | BlackFadeUI._duration, FadeIn/Out and async versions | Short positive duration, preserve completion |
| Menu transitions | MenuSceneGenericPhase.deactivationDelay, Deactivate | Verify input and dependencies before reducing |
| Between-encounter roaming | RoamingPhase._director, _timeline, OnDirectorStopped | Identify timeline content and accelerate normal playback |
| Fight opening | FightPhase.PlayOpeningCutscene, TimelineOpeningCutsceneAction.Run | Trace callbacks and input activation before any skip |
| Chapter intro | IntroPhase._postMinimapAnimationWaitDuration, _preRunRulesActivationWaitDuration | Constants may be inlined; preserve run rule activation and healing |
| Card movement | CardActionAnimation.Play(Action), AnimationDelayTotal; CardAnimation.StackAnimationDelayTotal | Trace callback chains and animation delay accounting |
| Boss reward | BossRewardPopupInteractor._startRevealDelay, RevealFirstRewards, PlayRevealRewardAnimation | Retain selection and reveal state |
| Equipment | EquipmentDisplay.PlayRevealAnimation/PlayDiscardAnimation | Preserve completion and inventory state |
| Run summary | GameOverUI.SkipAnimation, AnimationEnded, AnimateProgress | Inspect native skip and progression handling |
| Opening cutscene | SkipCutscene.Update, _playableDirector, _skipped | Identify exact scope and native skip conditions |
| Tween components | DOTweenComponent.animationDuration, waitDuration, OnEventRaised, Play | Identify exact component instances before changing; no blanket patch |

## Important safety boundary
TimelineBaseAction.SetControlsAndImpactMarker takes Damage and Character. SetDelegateAndSkipMarkers takes TaskNode delegates. MarkerHandler.OnDelegateActionMarkerTrigger, OnSkipMarkerTrigger, ResolveNext, and DelegatesCompleted indicate that timelines may carry game logic. Never assume that jumping to the end, disabling a director, or bypassing an async action is cosmetic. FightEndState.WaitForLastDeadCharacterAnimation is also a later target due to lifecycle dependencies. WaitNode.Resolve is a general behavior node, not a safe global target.

## First implementation candidate
After establishing an isolated development installation and loader compatibility, instrument scene and black fades, roaming, and fight opening. Record start/end timestamps, requested duration, scene/phase, and input readiness. Select the first actual bottleneck using a vanilla baseline and user feedback. Start with shortened fades (e.g. 0.1 seconds as an experimental value), then verify immediate completion paths. Preserve 3D battle animation speed. Expose one master toggle; use independent internal switches for diagnosis. No feature patch is implemented or runtime tested yet.

## Acceptance criteria
- All non-battle animation categories are inventoried and disabled when the master toggle is enabled, except documented technical limitations.
- 3D battle animations play normally; compare timing and visual behavior against vanilla.
- Original transitions complete once, input returns, no softlock or residual black overlay.
- Scene loading, fight setup, damage, card effects, rewards, progression and save/resume remain correct.
- Compare time from completed encounter to next actionable screen, and combat setup to first actionable turn, against unmodified runs.
- Verify vanilla behavior with each feature disabled and regression-test several consecutive encounters.

## v0.2.0 — first runtime candidate (2026-12-05)
- Master switch: F8, persisted through MelonPreferences category BeneathOresaMod, entry FastPacing, default true.
- SceneLoader.FadeIn: clamp positive duration above 0.05 seconds.
- BlackFadeUI FadeIn/FadeOut and async variants: clamp duration; retain original per component for restoration on next fade with fast pacing off.
- MenuSceneGenericPhase.Close: clamp deactivation delay with equivalent restoration on next close.
- No global speed, card animation, roaming, reward or combat timeline patches.
- Build succeeded without warnings or errors; deployed to actual Steam installation with game closed, backed up v0.1.0. Startup log confirms v0.2.0 initialized and label patched. F8, persistence, transition completion and combat regression still need user testing. Existing in-flight transitions are not retroactively restored; component instance ID tracking is provisional.
- Next: verify each candidate in live menu/run, then expand to UI tweens and card animations with native completion intact. True zero-duration paths not yet validated.

## v0.2.1 — card selection priority
User confirmed v0.2.0 sped up transitions, but wants them eliminated, especially card selection. The previous run's log confirms F8 toggling and preference saves, menu delay changes and black fade changes. Target immediate visual completion, not a general speed-up.
- Existing scene/black fades now use 0.0001s instead of 0.05s; menu deactivation waits become zero.
- DynamicPopup/StaticPopup: log instantiated popup name and tween count; remove close delay, collapse popup-center blur duration, and remove initial selection delay. Native selection, submit and dismiss callbacks remain in place.
- Explicit UI anchor-position, fade, dissolve and scale components (under a Canvas) use near-zero animation duration and zero waits; update cached realtime wait when changed. Dynamic popup event listener waits are zeroed; other listeners are not modified. Native routines still execute. These are first-pass candidates, not verified instantaneous completion.
- Preserve all 3D battle timelines and global game speed. Card hand movement, roaming, and any other popup animation systems not captured by these hooks still need investigation.
- Build succeeded without warnings/errors. Actual runtime verification and safe deployment pending game closure. Use scripts/deploy.sh with game closed; existing DLL backed up automatically.

## v0.2.2 — main menu regression fix
v0.2.1 caused the main menu to disappear. Log showed Security.VerificationException in generated generic Component.GetComponentInParent<T> called by UI tween and popup event prefixes, interrupting native UI events. Restore v0.2.0 transition timing, remove broad popup and selection delay patches, use non-generic GetComponentInParent with Il2CppType.Of for CardPopup and CardUpgradePopup only, catch patch exceptions, and remove generic component enumeration from diagnostics. No global clock or battle animation changes. Build and deployment succeeded; verify menu visibility and card-popup effects separately.

## v0.3.0 — combat cards (in development)
Whispers of Tyr-Nihl is NeutralCardH5MP (resources.assets path ID 59133), with three upgraded variants. Serialized behavior includes AnimationTimelineNode referencing Heroes/Faction2/Cards/Manoeuvre/H_Maneuver_01 and CardSelectionPopupNode. Native and asset inspection shows the maneuver contains character animation, audio and delegate/skip markers; do not skip it. Card-selection popups reuse black Background Images with DODissolveImageComponent and _DissolveTangentProgress. HandPopup has 0.25 s open/close, DrawPilePopup 0.3 s, DiscardPilePopup 0.25 s; fight reward has 0.5 s opening plus delay. Shared BlurProfilePopup is gray, not black. Patch the background dissolve only, keep material initialization and native completion. Gameplay verification pending. Combat card sequence completion and hand snap remain experimental; broader popup patches deferred.
