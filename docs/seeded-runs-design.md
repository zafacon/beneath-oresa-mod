# Seeded runs — implementation and design

Status (2026-12-05): compact run-code UI implemented, deployed and accepted
in live testing; RNG integration remains partial. See [static RNG analysis](rng-analysis.md).
The historical design and incremental implementation notes below are retained
for context; this current status supersedes earlier statements about missing
adapters, deployment, unset seeds and research-only scope.

## Current implementation and acceptance

- Six case-sensitive Base62 characters, alphabet 0-9 A-Z a-z; mixed radix
  seed, expedition (41), ordered compatible hero/companion pair (56), difficulty
  (10). Stable index tables live in RunCodeCatalog; trailing unused codes are
  rejected. Seed range 0 through 2,473,876 inclusive. Difficulty index is
  zero-based internally and displayed as 1–10. Code 000000 is the lowest
  configuration. No checksum or version field; compatibility is tied to
  these tables and supported game/content version.
- Ordinary menu drafts automatically choose a cryptographic random seed within
  the compact range unless a next-run explicit seed is configured. Selection
  changes update the code, not the draft seed. Explicit signed int32 seeds
  outside the compact range cannot produce a compact code.
- Main-menu Import is a dedicated screen-space overlay with native typography,
  the vertically flipped mission_item_positive sprite, independent hover
  animation and a shared text/icon hitbox. Native Continue/New Game rows
  move up one row; original layout is restored on close. The initial settled
  hub reference is reused on return at the same resolution.
- Import accepts Paste/Go/Back, rejects malformed codes and blocks import when
  a native save exists. Native selection automation stops at companion
  confirmation; Go remains a user action. Temporary selection/portrait and
  difficulty overrides are restored on cancellation. Imported Back returns
  directly to hub and resets native character previews; regular Back remains native.
- Confirmation displays the code above Go with Copy; the in-run HUD displays
  it below Settings with Copy. Localized catalog commands resolve names and
  stable IDs; the encoded format never depends on localization.
- User acceptance confirmed on 2026-12-05: Import visibility, alignment,
  icon, isolated hover, dialog, imported Back cleanup and return placement;
  regular code generation and companion updates, confirmation copy, in-run
  copy and code retention on resume. Build clean; 157 standalone tests passed.
  This is not an exhaustive test of all codes, resolutions or languages.
- Run-code-save.json in UserData/BeneathOresa binds configuration to SHA-256
  of the expected native game.data bytes before serialization. Recovery
  matches the exact saved bytes and checks the loaded configuration.
  Native saves are not replaced or edited. This is code identity persistence,
  not the full RNG checkpoint journal. Unmatched or legacy saves have no
  recovered code; crash/concurrency edge cases remain to be validated.
- World generation uses a one-shot derived world scope. Native world diagnostics
  and actual run start were observed. Draw-pile shuffling uses a build-hash
  guarded shared-generic native detour, preserving MethodInfo and limiting
  routing to the active run's draw pile; initial live shuffle observed.
  Replenishment and complete combat coverage remain unverified.
- Remaining work: deck reshuffle coverage; draft/effect/enemy/ammo/reward/event
  isolation; full RNG checkpoint capture and restore; repeated equivalent
  gameplay across seeds, animation settings and save/retry boundaries.

The remainder describes the broader determinism target, not a guarantee
provided by the present build.

## Contract

For a fixed game/content/mod version, seed, initial run configuration and equivalent gameplay decisions, gameplay outcomes should match across animation settings, idle time, frame rate and supported save/resume boundaries. Raw GUIDs and presentation details are excluded. Different eligibility pools or choices may legitimately change results. Keep vanilla mode available.

## Stream ownership

- World: run generation, biome/area/encounter/warband/zone selection.
- Starting draft: hero/mission starting selections.
- Deck: initial shuffle, replenishment, insertion and other native reshuffles.
- Draft: generated combat cards (including equipment and enemy effects).
- Card effects: random selection of existing cards and numerical effects.
- Enemy: action selection, targeting and secondary powers.
- Ammo: upgrade rolls and special ammo.
- Rewards: permanent fight card offers.
- Equipment: regular and boss fight offers.
- Events: encounter consequences and run-rule effects, classified by phase.
- Cosmetic: native RNG, not part of gameplay seed contract.

Names and subdivision are provisional. Derive stable stream seeds with a specified versioned algorithm, never runtime GetHashCode. Consider per-encounter reward seeds because FightConfig.Initialize regenerates offers; preserve current native eligibility. Do not confuse seed equality with identical candidate pools.

## Integration

Prefer short synchronous scopes: capture ambient Unity RNG state, load gameplay stream state, execute native operation, capture advanced stream state, restore ambient state in finalizer. Handle nested same/different streams correctly; no scope across an await or rendered frame. Do not globally replace Random.Range or generic Sample/Shuffle with one stream.
World entry point: Engine.GenerateRun, provided sync/no cosmetic side effects confirmed. Reward entry points: CardRewardSystem.Get, EquipmentRewardSystem.GetRegular/GetBoss, with owner context. Deck entry points include native async MoveNext segments because shuffle wrappers can be inlined; audit callbacks and scope precisely.
Sampling: SampleNode<T>.Resolve is synchronous. Classify by concrete node type, parameters, source provenance, phase. Track newly generated candidate cards from faction/neutral pool nodes; preserve provenance through filters but distinguish cards once inserted into actual gameplay collections. Unknown/mixed provenance must be diagnosed, not silently guessed. Validate shared native generic implementation interception.
Keep native distributions, order, duplicate prevention, GUID identity and gameplay side effects.

## Persistence

Proposed mod-owned versioned sidecar associated with exact native save checkpoint and run identity; store master seed, configuration/content identity, stream states and any necessary derived-seed counters. Coordinate with successful native SaveGame/LoadGameAsync and ClearSave, handle mismatches/crashes without silently claiming determinism. Old saves without seed metadata remain vanilla unless explicit migration. Do not modify proprietary save format without justification.

## Milestones and verification

- [ ] Finish static census, provenance, graphics and persistence analysis.
- [x] Validate native RNG state mechanics in explicit main-menu diagnostic.
- [x] Validate initial native world and deck patch interception (partial coverage).
- [x] Master seed input and isolated deterministic world generation diagnostics.
- [x] Versioned stream derivation, nesting and failure restoration tests.
- [ ] Deck shuffle coverage and explicit inspection-popup policy.
- [ ] Temporary drafting and existing-card sampling isolation.
- [ ] Permanent rewards, equipment, event/starting drafts.
- [ ] Enemy behavior, spawn/deployment, ammo and random effects.
- [ ] Checkpoint persistence and resume/retry validation.
- [ ] Compare ordered asset IDs, upgrades, modifiers, rewards and combat state across identical seeds and decisions.
- [ ] Repeat with animation categories toggled, different FPS/idle delays, and supported restart boundaries.
- [ ] Verify extra temporary drafts do not advance permanent reward RNG; extra cosmetic calls do not advance any gameplay stream.
- [ ] Vanilla mode regression, native 3D combat unchanged.

Do not mark live validation complete until verified. Proposed console vocabulary: set seed <integer>, get seed, clear seed, status rng. Seed changes should apply to next run, not silently reset a live run.

### Checkpoint detail

Bind sidecar metadata to serialized checkpoint identity and content (including native progress flags), not just live encounter/chapter index. Native resume can advance indices before scene load. Restore RNG before any resumed scene initialization. Maintain separate profile/mission selection randomness from active-run streams. The five-target native census is documented, but broader RNG entry-point and provenance coverage remains open.

### Sampling classification refinement

At each synchronous SampleNode<Card>.Resolve, inspect the actual input collection. Proposed precedence: existing live combat-deck membership (including previously drafted cards), explicit permanent-deck source, generated candidate provenance, unknown/mixed. Combine with execution phase; generated run-level candidates may represent starting drafts or encounter rewards. Preserve native list order. Do not classify an entire asset or all new Card objects as drafting. CardCollectionNode can append to an existing list. FightContext.AddCardToDeck is a candidate transition point, but querying actual membership avoids relying solely on bookkeeping hooks. Use run/fight-scoped provenance with safe identity/lifetime handling; do not use random GUID values to derive seeds. Unknown/mixed pools need a documented deterministic fallback and diagnostic coverage before a full-seeding claim.

### Representative graph regression cases

NeutralCardH5S2 must advance the existing-card stream for Hand -> CardRemoved and the drafting stream for FactionCards -> Sample. Whispers of Tyr-Nihl must advance drafting only for its generated offer. NeutralCardMEB07 and Faction3Card46 must preserve generated provenance through filtering even when the same behavior accesses the draw pile or hand. Use decoded port inventory for coverage, not a hardcoded key-name classifier.

### Provenance census baseline

Static classification covers 185 serialized sampling nodes: 105 generated and 80 existing. Use this as a regression inventory, with phase classification separating combat drafting from starting/encounter selection. Do not use asset-wide static classification as the sole live routing mechanism. Validate actual collection provenance and membership at invocation.

### Fight reward seed policy (proposed)

Derive a fresh deterministic reward seed from master seed, algorithm version, chapter/encounter index, active warband occurrence and reward domain (card/regular equipment/boss equipment). Run the synchronous native FightConfig.GenerateReward with that seed each invocation; restore ambient RNG afterwards. Do not include invocation count, frame count, random GUID or current RNG state. Identical inputs regenerate identical offers, including repeated initialization before completed-phase checks. Native eligibility inputs may legitimately change offers. Route encounter/mission/hero calls to the same reward helpers through their own owner domains. Do not double-scope nested reward methods in a way that resets the outer stream.

Checkpoint capture should correspond to native RunDataExtractor.Extract, not the end of an asynchronous write. Publish only after native save success, using a native-save content fingerprint and versioned mod metadata; reject a mismatched pair after interruption rather than claiming reproducibility. A sidecar alone is not an atomic two-file transaction. Recovery policy and exact native write completion hook require verification.

### Interrupted-save recovery (proposed)

Use a write-ahead checkpoint journal rather than relying on a post-save sidecar alone. Prepare metadata containing the exact expected native file fingerprint and captured RNG state before the native write begins. Preserve the previous committed metadata until the new native bytes match the prepared fingerprint. On load, accept only an exact fingerprint match to a committed or prepared checkpoint; promote a matching prepared checkpoint. If neither matches, report seeded-resume unavailable and do not silently reseed. This recovers the window between native write completion and metadata promotion, not a corrupted/truncated native save. No native save replacement is proposed. Journal publication must be atomic within the mod-owned file, with explicit write-failure handling. Exact encoded payload capture, async completion and concurrent save handling need runtime validation.

## Seed derivation specification v1 (proposed)

Master seed: signed int32, full range including zero and negatives. A configured seed applies to the next run; an active run retains its original seed. Absence of a seed means vanilla mode.
Canonical derivation message, in order:
1. ASCII ORESA-RNG followed by one NUL byte.
2. Algorithm version as uint32 little-endian (1).
3. Master seed as int32 little-endian.
4. Domain as uint32 byte length followed by exact UTF-8 bytes.
5. Chapter index and encounter index, each int32 little-endian.
6. Warband asset identifier as uint32 byte length followed by exact UTF-8 bytes.
7. Selected option as int32 little-endian.

Unspecified indices/option are -1; unspecified warband is empty string. Use canonical asset IDs, never localization, object pointers or GUIDs. Domain strings are case-sensitive fixed constants: world, starting-draft, deck, draft, card-effects, enemy, ammo, events, reward.card, reward.equipment, reward.boss. Additional domain names require documented ownership. Hash with SHA-256; interpret first 4 digest bytes as signed int32 little-endian for Unity Random.InitState. Independent states are isolated but 32-bit seed collisions are possible; do not promise mathematically disjoint sequences.
Reference vectors (generated offline in Python):
- seed 0, world: 995538731
- seed 123456, world: -1827644393
- seed 123456, deck: -633312142
- seed 123456, draft: -1416884125
- seed 123456, reward.card, chapter 0, encounter 2, warband test-warband, option 0: -2073556824
- same reward identity, option 1: -867911559
- seed -1, world: 2022551626
- seed -2147483648, world: -34544133
- seed 2147483647, world: -1220402558

## Native state and scope contract (proposed)

UnityEngine.Random.State in the installed interop has four public signed int32 fields s0/s1/s2/s3 at byte offsets 0/4/8/12. Persist the four exact bit patterns and the generator/build identity; reject incompatible schema, missing required streams, malformed values and all-zero state. Validate state round-trip against native Unity before accepting saved data.
Core Model contracts should express seed identity, stream key, four-word state, checkpoint and RNG backend independently of Unity. Modules should own deterministic derivation, stream registry and scope coordination. Mod adapter alone accesses UnityEngine.Random and Harmony. No runtime implementation in this research pass.
All scopes are synchronous, main-thread-only, LIFO and exception-safe. Never await within a scope. No-op in vanilla mode.
- Outermost advancing scope A: save ambient, load stored A (or initialize A from derived seed); execute; capture A on exit; restore ambient in finally.
- Nested same-key A -> A: reuse active generator without saving/reloading stale state or committing twice.
- Nested different key A -> B: suspend A by capturing its current live state; initialize/load B; on exit store B and restore suspended A. A -> B -> A must resume latest A, update its registry state, then resume B; when B exits, restore latest A rather than the earlier suspended snapshot.
- Derived one-shot reward scope: initialize once per logical invocation, discard advanced state on exit. Nested helper calls inherit the active reward key; never restart the sequence inside helper methods.
- Native error: preserve whatever randomness was consumed by the failing operation (no implicit rollback of gameplay), restore ambient in finally, log failure. State-backend failure or scope imbalance invalidates deterministic guarantee; report and disable seeded operation safely rather than silently continuing a supposedly valid seeded run.
- Cosmetic consumers invoked synchronously inside gameplay scopes require an explicit ambient bypass or narrower interception. Do not assume a synchronous method is entirely gameplay.
- No active scope at a checkpoint; capture only consistent registry state. Serialize stream state by canonical key, not dictionary enumeration order.

### Pure unit test contract

Derivation vectors including signed limits, changed domain/encounter/option, invariant culture and UTF-8 framing; same seed repeatability. Fake backend: outer scope restores ambient; same-key nesting; different-key nesting; A->B->A reentry; one-shot repeatability; exception restoration; initialization failure; invalid/out-of-order disposal; cross-thread rejection; zero/malformed state rejection; vanilla no-op; checkpoint capture with active scope rejected. Journal tests: old/new/prepared fingerprints, interrupted write, malformed metadata, version mismatch, concurrent save rejection. Runtime diagnostics remain a separate approval gate.

## Standalone core implementation

Implemented RngState, RngKey and IRngBackend in Model; SeedDerivation and RngCoordinator in Modules. No Unity adapter, Harmony hooks, console seed commands or checkpoint journal yet. The registry supports lazy stream initialization and four-word state snapshots; a full checkpoint envelope (version, master seed, save fingerprint and expected stream metadata) remains to be implemented.
Release build succeeded with zero errors/warnings. Existing 19 animation tests and 27 RNG tests passed (46 total). Fake backend tests cover all nine reference vectors, ambient restoration, same-key and A-B-A nesting, independent streams, repeatable one-shot scopes, exception restoration, transactional invalid-state rejection, active checkpoint rejection, out-of-order disposal recovery, thread affinity, initialization failure/fault rejection and vanilla no-op.
Remaining pure-core work: backend capture/restore fault injection, invariant culture/UTF-8 cases, mode/key validation, journal implementation and persistence tests. Native generator semantics, actual patch reachability and deterministic game outcomes remain unverified. No deployment.

## Standalone journal implementation

RngCheckpoint and RngStreamEntry define a versioned metadata envelope. CheckpointJournal implements SHA-256 fingerprinting of caller-supplied native bytes, canonical stream ordering, prepared/committed records, exclusive file locking, atomic same-directory replacement and file flush, strict required-field checks, duplicate field/stream rejection, generator/schema validation and recovery. Identical native fingerprints with differing RNG metadata are rejected rather than ambiguously restored. A matching prepared record is promoted; a matching committed record discards the stale prepared record. Mismatches retain evidence.
Caller contract: Recover and Clear must only execute when native writes are quiescent; lock protects journal operations, not the entire native async write. Native lifecycle integration must enforce that contract and distinguish load-without-save from an empty/corrupt native file. Lazy streams may be absent before first use; completeness of expected stream ownership is not verified by this envelope. File flush plus rename does not guarantee directory-entry durability under sudden power loss on every filesystem. Native partial writes remain unrecoverable by this journal. Exact expected native bytes and encoding, cross-process native write coordination and live save hooks remain unverified.
24 journal tests added, 70 total passing (19 animation, 27 RNG core, 24 journal). Build zero warnings/errors. No Unity adapter or deployment.

## Seed configuration and additional core validation

Implemented ISeedSettings, SeedSettings and SeedCommands.Register. Standalone grammar supports set seed <integer>, get seed, clear seed and status rng with existing help. Signed int32 decimal, zero valid, null means vanilla. Settings publish in-memory value after flushed temporary file replacement. Strict JSON field validation. Commands explicitly report unavailable gameplay integration and have not been registered in OresaMod.
RngCoordinator now marks out-of-order scope disposal as faulted, still permits correct unwind, makes consumed scope disposal idempotent even after backend failure, removes exited active slots in finally, and rejects one-shot reuse of persistent keys. Added capture/restore fault injection, key/mode validation, culture and UTF-8 repeatability tests. A backend restore failure cannot guarantee ambient restoration; seeded operations/checkpoints are rejected thereafter. Live failure handling remains to be designed.
99 tests passed: 19 animation, 37 RNG core, 24 journal, 19 seed settings/commands. Modules build zero warnings/errors. No runtime game changes or deployment.

## Unity adapter compilation

Implemented UnityRngBackend in Mod. Capture/Restore copy the four public Random.State fields exactly; Initialize delegates to Random.InitState. Reject all-zero state and off-owner-thread access. The adapter is intentionally not instantiated or registered by OresaMod. Full Release build of Model, Modules, Interfaces.Console and Mod succeeded against installed IL2CPP bindings with zero warnings/errors. Native execution, round-trip state correctness and main-thread integration remain unverified. Next diagnostic should explicitly save ambient state, initialize twice with identical signed seeds, compare native outputs/state, verify capture/restore continuation and nested stream isolation, and restore ambient state in finally. Do not run automatically at startup or during active gameplay; require explicit diagnostic authorization. No deployment.

## Native RNG diagnostic validation

UnityRngDiagnostics registered explicitly as test rng in the shared command grammar; only runs when active Unity scene name is Menu (verified via serialized BuildSettings). No automatic startup tests, no gameplay RNG hooks and no seed configuration registration. Diagnostic captures original ambient state and restores it in finally. Signed seed tests use 0, 123456, -1, int.MinValue and int.MaxValue; compare 32 integer draws, initial/final state, state round-trip; verify A-B-A nesting, one-shot repeatability, checkpoint continuation and ambient restoration.
Diagnostic build deployed and launched via Steam on installed Beneath Oresa 1.1.5 / MelonLoader 0.7.3. Loading-scene request correctly rejected. Main-menu request passed all 30 checks and reported ambient restored. No run started or save modified by diagnostic code. Native state mechanics verified; actual gameplay hook coverage and save integration remain open. No unrelated game process was stopped.

## World-generation integration

WorldSeedIntegration registers seed commands and test world; RunController.StartRun prefix snapshots configured seed, Engine.GenerateRun prefix enters a fresh derived world scope, postfix computes ordered world fingerprint, finalizer restores RNG. StartRun finalizer reports a missed hook or failed run. No other gameplay domains or save hooks yet. Fingerprint includes chapter tier/biome/areas, encounter and warband asset names, zones and minimap fields; asset names are diagnostic identifiers, not yet proven unique canonical IDs. Build corrected Il2CppProceduralGeneration namespace and existing Assembly-CSharp-firstpass reference. Initial diagnostic registration collided with test rng; resolved by separate test world domain.
Deployed build: isolated main-menu test calls patched Engine.GenerateRun on new engines using loaded Regular template, without StartRun or SaveSystem. Seed 123456 twice (100 ambient draws between): A27EC1A2565A13049A507EC76235B742DFF910DA4B85BCC512EA32377513C5E3. Seed 123457: 425B90BD29834C3BBE3F8D15F3737D6507453110F512E3AB5ADB8077EB3E5760. Each invocation verifies patch reached and ambient restored. Loading-scene diagnostic refused. Actual StartRun path and full gameplay/save-resume still need validation; no user run started. Seed settings default unset. 99 standalone tests passed. No commit.

## Native deck diagnostic

Static inventory: seven direct ListExtensions.Shuffle<Card> calls across six native classes (initial activation, replenishment, insertion, return from hand/discard, direct Shuffle and inspection popup close). Native call-site inlining makes patching only CardDrawPile.Shuffle insufficient. DeckSeedIntegration registers test deck; installs closed generic Harmony patch lazily at Menu, and routes only the isolated diagnostic list by native pointer. First startup-installed build eventually reached Menu after roughly 92 seconds and diagnostic failed with IL2CPP collected-object error. Revised build defers installation, allocates isolated uninitialized native Card reference objects solely for list permutation tests, retains wrappers through test completion and logs full exceptions. Revised build deployed successfully, startup normal on observed launch, test deck passed: two successive native shuffles for seed 123456 reproduced after 100 ambient draws, seed 123457 differed, exact pointer membership preserved, two prefix hits per list and ambient restored after each shuffle. This validates managed-wrapper invocation of native closed generic shuffle, not every native game caller or shared generic instantiation ABI. Do not assume startup delay was caused by patch. Live combat routing remains disabled; next verify native caller reachability, non-card generic isolation, draw-pile identity and active-run coordinator lifecycle before enabling seeded deck operations. Preserve native popup-close reshuffle. No run started or game save edited.

## Native generic ABI detour validation

The closed-generic Harmony trampoline passed CardDrawPile.Shuffle but failed on List<System.Object>: ICollection<Card>.get_Count MethodAccessException. Removed from deployed source; rejected version retained under research/local. Native shuffle at analyzed image address 0x1809429E0 accepts list and MethodInfo pointers. Replacement diagnostic uses Il2CppInteropRuntime.Instance.DetourProvider.Create, GenerateTrampoline and Apply, forwards both native arguments unchanged; IDisposable removal. Resolves target via generated MethodInfoStoreGeneric_Shuffle metadata; checks exact GameAssembly SHA256 6B173C7C44ECCAF3E6CCDA78963B3B563C9E051F7F3B5C30CC77A0BE30B87E15. No installation at startup. Explicit test deck at Menu passed on deployed game 1.1.5: inactive CardDrawPile native wrapper hits, two advancing permutations reproduced across ambient perturbation, distinct seed differed, pointer membership preserved, unrelated Object instantiation advanced ambient with different original MethodInfo, original first 32 code bytes restored on disposal, native shuffle worked afterward. Diagnostic-only; Validated intentionally false, no production deck scope. Persistent detour lifecycle, thread ownership, actual fight-list identity, run lifecycle and live combat coverage remain unverified. Raw callback must not allow managed exceptions across native boundary; verify failure and unload handling before production. No actual run started or save edited.
