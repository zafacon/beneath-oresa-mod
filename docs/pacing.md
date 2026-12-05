# Pacing improvements — initial feature target (2026-12-05)

Goal: remove or shorten selected cosmetic transitions and animations that slow gameplay, without changing game rules, state, RNG, rewards, scoring, or persistence. Preserve player input and completion callbacks. Prefer individually configurable changes; do not use global timeScale or blanket tween/timeline skipping.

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
After establishing an isolated development installation and loader compatibility, instrument scene and black fades, roaming, and fight opening. Record start/end timestamps, requested duration, scene/phase, and input readiness. Select the first actual bottleneck using a vanilla baseline and user feedback. Start with shortened fades (e.g. 0.1 seconds as an experimental value), not zero-duration or skipped callbacks. Keep options independently disableable. No feature patch is implemented or runtime tested yet.

## Acceptance criteria
- Original transitions complete once, input returns, no softlock or residual black overlay.
- Scene loading, fight setup, damage, card effects, rewards, progression and save/resume remain correct.
- Compare time from completed encounter to next actionable screen, and combat setup to first actionable turn, against unmodified runs.
- Verify vanilla behavior with each feature disabled and regression-test several consecutive encounters.
