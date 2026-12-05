# Static RNG analysis

Target: Beneath Oresa 1.1.5, Steam build 17385018, Unity 2022.3.7f1, Windows IL2CPP.
Evidence: local Cpp2IL ISIL/native disassembly, generated bindings, and UnityPy inspection of resources.assets. No runtime RNG instrumentation or gameplay verification has been performed. Raw proprietary metadata and assets remain excluded from Git.

## Native RNG

SeedSystem.Generate derives an int from DateTime.Now.Ticks. Apply saves UnityEngine.Random.state and calls InitState; Revert restores the saved state. No direct SeedSystem callers identified by symbolic search; unused/inlined/indirect usage remains unresolved.
BrokenSpear.SDK.ListExtensions.Sample uses integer Random.Range; Shuffle implements Fisher-Yates.
Gameplay and cosmetic code share UnityEngine.Random. URP PostProcessUtils.ConfigureDithering and ConfigureFilmGrain call InitState(Time.frameCount) when their respective paths execute; active scene settings remain unverified. Cinemachine, floating damage, particles, card motion, minimap reveal and audio middleware also consume randomness.

Native integer Range target in inspected image: 0x1826650B0 (build-specific VA, not a portable patch address). Address search found 19 files in Assembly-CSharp and Assembly-CSharp-firstpass, including SDK helpers and Minimap.<AnimateReveal>d__25.MoveNext missed by symbolic search. This is not an exhaustive whole-process RNG census.

## World generation

RunController.StartRun and RunFactory.Build call ProceduralGeneration.Engine.GenerateRun. Engine selects chapter templates, then ChapterGenerator.GenerateChapter selects biome/areas/encounters and generates minimap data. EncounterGenerator.GenerateEncounter calls Encounter.Random, Warband.Random and Zone.Random. Context maintains planned biomes, areas, encounters, warbands and once-per-run/chapter limits. These pools and their history are inputs to determinism.

RunTemplateAsset contains ordered lists of chapter templates, encounters, warbands, boss rewards, and card/equipment collections. CardCollection.GetFactionCardAssets/GetHeroCardAssets copy asset lists; filtering and native list sampling preserve order in inspected paths. No GUID-based sorting identified. Asset ordering across versions and all fallback branches remain unverified.

## Combat

CardDrawPile.<Activate>d__22.MoveNext initially shuffles. CardDrawPile.Shuffle and OnDrawPilePopupClose shuffle the actual draw pile. ReplenishDrawPileAction, InsertCardInDrawPileAction, ShuffleCardFromHandAction and ShuffleCardFromDiscardPileAction state machines call ListExtensions.Shuffle directly (some wrapper calls inlined). Opening/closing the inspection popup is therefore a gameplay RNG event in vanilla, not purely cosmetic.
RandomBehavior.Draw samples enemy actions; RandomFoeNode.Resolve and CharacterSampleNode select targets; RandomIntValueNode.Resolve rolls numerical effects. CharacterFaction3Power.<LoadAmmo>d__31.MoveNext rolls ammo upgrades and samples special ammo. CharacterSpawner.Spawn samples secondary foe powers and sometimes zones; DeploymentSystem.GetDeploymentSlots samples deployment patterns. Classify visual positioning separately only when verified not to affect combat.

## Behavior graph sampling

SampleNode<T>.Resolve reads context[contextReads["Collection"]], validates size, copies the collection, samples without replacement with Random.Range, writes result via contextWrites["Collection"], and returns a completed UniTask. CardSampleNode and CharacterSampleNode inherit this implementation. Generic patch reachability remains untested.
Serialized resources.assets byte scan identified 344 occurrences: CardSampleNode 185, RandomIntValueNode 54, RandomFoeNode 43, CharacterSampleNode 35, CardRewardGeneratorNode 15, EquipmentRewardGeneratorNode 12. Includes upgrades and non-card assets; not unique mechanics or exhaustive graph traversal.
Examples: NeutralCardH5MP (Whispers of Tyr-Nihl), Hero10Card1, Hero8Card2, Faction2Card51 and Faction3Card46 combine faction/neutral pools, sampling and insertion. Equipment29 and FoeC03Card4 also generate cards. CardRewardGeneratorNode occurrences in this scan were consequences (11) and run rules (4), not combat card assets. Hero assets also use sampling for starting selection; equipment generator nodes occur in hero, consequence and run rule assets.
All four card behavior fields (onPlay, onDraw, onDiscard, onComesIntoPlay), reaction graphs, equipment, hero, foe and mission graphs need coverage.
Factory.CreateFightCustomBehaviourParameters supplies FightContext and Run; CreateRunCustomBehaviourParameters supplies Run and Hero. CustomBehaviour.Run passes context into TaskNode.Run. Reactions can capture context. CustomBehaviour.Seed simply assigns a context, not RNG state.
FactionCardsCollectionNode and NeutralCardsCollectionNode construct new Card objects from assets. CardCollectionFilter copies lists and retains card instances while executing asynchronous predicates. Candidate provenance can potentially track card instances across filters; mixed pools, already-inserted cards, copied references and lifetime cleanup require explicit handling. Context keys alone are insufficient.

## Rewards

FightConfig.Initialize clears cardRewards/equipmentRewards and calls GenerateReward. Both FightPhase activation and RewardPhase.Activate call Initialize; the former does so before checking fight completion. RewardPhase checks reward completion after initialization. Thus generation may repeat even for completed phases.
CardRewardSystem.Get rolls rarity through CardDropRarity.Roll, filters candidates, falls back to lesser rarity and removes selected candidates. EquipmentRewardSystem.GetRegular filters and samples; GetBoss samples a template, sorts slots by rate, rolls slot probabilities and removes selected equipment. The boss comparator returns -1 if a.rate > b.rate, otherwise +1, including equality: violates comparator contract. Do not change without separate approval.
CardRewardGeneratorNode.Resolve also calls CardRewardSystem.Get; EquipmentRewardGeneratorNode calls GetRegular. Context must distinguish encounter/mission/starting selections from fight rewards. Reward eligibility may change between fight and reward phase; preserve native rules, inspect actual inputs.

## Identity and persistence

CardReference(CardAsset) and Card(CardAsset) generate Guid.NewGuid; DynamicBlackboardKey also generates GUIDs. CardReference copy/deep-copy preserves GUID. CardReferenceDataExtractor saves it and CardReferenceLoader restores it. FightPhase.<OnFightEnded>b__0 compares GUIDs for destroyed-card reconciliation. CardIdentityMatcherNode compares cardID and optionally upgrade IDs, not instance GUIDs. No evidence GUIDs are used as random ordering keys in inspected paths. Do not reseed GUID creation.
RunData contains chapter data, hero/teamwork, deck, equipment, difficulty, mission/template and progression indices; EncounterData contains asset, zones, warbands, area, selected option, minimap and progress. Neither exposes seed/state or generated reward cache.
SaveSystem.SaveGame extracts RunData and serializes game.data; LoadGameAsync calls RunLoader.Load. Observed save calls after encounter consequences, fight completion and reward completion. SaveSystem.ClearSave deletes game.data. Exact resume/retry and crash consistency boundaries remain to be verified.

## Open questions

- Full native address census including float Range, value, state reset, indirect calls and other RNG implementations.
- Active URP camera/postprocess settings.
- Full graph execution order and candidate provenance (especially mixed/reused pools).
- Stable content/order across profiles, progression and builds; boss equal-rate slots.
- Exact save/resume boundaries and reward eligibility changes.
- Harmony native generic sharing/inlining, synchronous callback reentrancy and state access.
- Explicit decision on draw-pile inspection shuffle; retain vanilla until approved otherwise.

## Extended native census and resume findings

Five native target addresses (image VA, specific to inspected build): InitState 0x182665070, integer Range 0x1826650B0, float Range 0x1826650F0, state getter 0x182665240, state setter 0x1826652F0. Direct call/jump scan identified 116 sites in 69 methods across 50 files: float Range 70, integer Range 36, InitState 6, getter 2, setter 2. Files larger than 15 MB were excluded. This does not cover value/inside-unit-circle/sphere, indirect calls, alternate RNGs or native Unity internals. Local inventory: research/local/rng-native-addresses.txt.
LensFlareCommonSRP explicitly saves/restores state around its random operations. PostProcessUtils dithering/film grain paths reset using frameCount without equivalent restoration in inspected methods. MagicaCloth CopyObject also contains InitState.
Serialized camera/volume scan (local rng-render-settings.txt) identified 247 UniversalAdditionalCameraData, 64 VolumeProfile and 45 Volume components; no FilmGrain component matched the scan's script-reference mapping. Runtime activation and camera field decoding remain unverified.
RunController.StartRun saves profile, not game.data in the inspected method. AreaSceneController.AreaCompleted advances run indices; ResumeRunUI.LoadScene and its resume state machine also call EncounterCompleted/ChapterCompleted before loading scenes. Restore seeded state against the actual serialized checkpoint before scene initialization, not a guessed current encounter index.

## Collection provenance and card lifecycle

CardCollectionNode.Resolve retrieves an optional existing List<Card> from context, appends a card and writes the collection back; mixed provenance is possible. CardFromAssetNode constructs new cards; CardDeckNode constructs Card objects from existing CardReference entries, so object creation alone does not identify drafting.
Additional resources.assets scan found 14 CardSampleNode-containing assets with both generated-card and existing-card source node names. Examples: Faction2Card51/A, Faction3Card46/A/B, NeutralCardH5S2, NeutralCardMEB07, Hero10 and Mission06.A/07.A/16.A. This is co-occurrence evidence, not proof that a single sample consumes a mixed pool. No CardCollectionNode occurrence matched among the scanned sampling assets. An initial scan using system Python failed due to missing UnityPy; rerun in the existing UnityPy venv succeeded.
InsertCardInHandAction, InsertCardInDrawPileAction and InsertCardInDiscardPileAction call FightContext.AddCardToDeck before activation/insertion reactions. AddCardToDeck state machine appends to Deck and calls Fight.CardAddedToDeck. This is a candidate lifecycle boundary; classify sampled cards using actual live deck membership as well as producer provenance, not creation alone. DuplicateAndAddCardsNode creates a new CardReference with fresh GUID and copies alterations/keywords to the permanent deck.

## Decoded serialized sample ports

Local research/local/rng-sample-ports.py and rng-sample-ports.txt decode the serialized TaskNode contextReads/contextWrites dictionaries and SampleNode size. All 185 CardSampleNode occurrences in the resources.assets scan decoded successfully. Input keys are graph-specific (e.g. Attacks, Gadgets), not reliable stream identifiers.
NeutralCardH5S2 (path ID 59138) has CardHandNode -> Hand -> CardSampleNode at 0x3b0 -> CardRemoved, and FactionCardsCollectionNode -> FactionCards -> CardSampleNode at 0x534 -> Sample. These are distinct existing-card and generated-card random operations in one asset. Serialized removal, selection and insertion nodes also present.
NeutralCardH5MP (59133) samples FactionCards -> Sample at 0x1ec; a filter reads/writes FactionCards and a selection popup reads Sample -> Selection. NeutralCardMEB07 (59177) filters FactionCards -> Attacks, samples Attacks -> Sample at 0x638; its draw-pile selection is a separate path. Faction3Card46 (58922) filters FactionCards -> AllGadgets and samples AllGadgets -> Sample at 0x958, despite also using hand operations.
These are port-level dataflow findings, not a complete reconstruction of control-flow branches or activation order.

## Automated provenance census

Local research/local/rng-provenance.py traces context input keys through producer outputs and filter/sample/selection/map nodes. All 185 sample occurrences classified: 105 generated, 80 existing, zero ambiguous/unresolved in this analysis. This is an asset-wide conservative key-dependency scan, not a control-flow-sensitive proof: repeated keys, captured contexts, and unrecognized producers still require runtime validation. Generated classification includes starting and encounter candidates, not exclusively temporary combat drafts.

## Reward regeneration and checkpoint ownership

FightConfig.Initialize reconstructs the fight deck (preserving reference GUIDs), clears rewards, and passes current warband, faction, tier, MultipartCardDropBonus and owned equipment into GenerateReward. Both FightPhase and RewardPhase initialize before checking their respective completion flags. FightPhase.OnFightEnded updates HP and removes destroyed permanent deck cards by GUID before marking fight complete and saving. HeroData persists the card-drop bonus; AlterCardDropBonusNode changes a native bonus component. Equipment eligibility predicates respect faction exclusions/inclusions and owned equipment; do not freeze eligibility at run generation. These findings favor deterministic encounter-local reward generation, not a single advancing fight-reward stream or a cached pre-combat offer.
SaveSystem.<SaveGame>d__3.MoveNext extracts RunData before calling SerializationManager.SerializeAsync for game.data. Capture mod RNG metadata at the extraction boundary, associate publication with successful completion of the corresponding native write, and reject mismatched save/sidecar pairs. No native save file was changed or inspected for personal data.

## Save transaction details

SerializationManager.<SerializeAsync>d__1.MoveNext calls JsonUtility.ToJson, EncryptDecrypt, File.WriteAllTextAsync(path, encoded, cancellationToken), then awaits the Task. No native temporary file/rename observed in this path. SaveSystem.<SaveGame>d__3.MoveNext awaits serialization and disables UI.DiskAccess after the await returns. State -2 alone cannot prove success (async exception paths may terminate as well). LoadGameAsync reconstructs Run through RunLoader.Load before completing its operation; restore metadata before any new gameplay random consumption, ideally before reconstruction if reconstruction has random side effects. ClearSave deletes game.data if present. Proposed write-ahead journal in design doc remains unimplemented.

## Unity state representation

Installed UnityEngine.CoreModule interop metadata confirms Random.State.s0, s1, s2, s3 are public int32 fields at explicit offsets 0, 4, 8, 12. This supports a four-word persistence adapter without serializing private native pointers. State setter/getter round-trip, seed initialization behavior and compatibility across builds are not yet runtime verified.

## Implementation follow-up (2026-12-05)

The earlier research-only status is superseded by the current implementation
summary in [seeded runs](seeded-runs-design.md). Native state diagnostics,
world-generation fingerprints and initial live draw-pile shuffle interception
have been observed. Run-code metadata binds the initial configuration to exact
native save bytes; it does not restore RNG state. The standalone checkpoint
journal exists but is not wired into gameplay continuation. The user accepted
the run-code UI and code retention on resume. Full RNG coverage remains open.
