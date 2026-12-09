# Developer console — design exploration

Status: proposed, not implemented. Branch `feature/developer-console`, based on released `v0.3.0-alpha.2` (`d96f84e`). Do not merge the co-op/DSL research work into this branch merely to implement its console. The published alpha stays unchanged.

## Goals

Build an in-game full-screen development workspace, usable for ordinary mod commands now and capable of attaching independent REPL, inspection, log, replay and debugging sessions later. Share the console model with a possible standalone/headless client. Do not embed a second gameplay engine or parser into the presentation layer.

## Existing implementation and evidence

- `OresaConsoleOverlay` is Unity IMGUI drawn by `OnGUI`: maximum 950×510 px, 18-line scroll calculation, game/default GUI font, manual single-line input/caret, 200 history entries and 1,000 text output lines. It currently discards structured result details and has one input/history/output context.
- `ConsoleCommandAssistance` in the game-independent Interfaces.Console assembly already delegates help/completion to the command registry. `CanonicalCommandExecutor.ExecuteDetailed` returns `CommandOutcome`, optionally with typed error, data, changes and preview. Preserve canonical command syntax; improve rendering rather than fork the parser. `CommandInbox` is a single-file request/response transport polled on the main thread; it is not a concurrent session protocol.
- `ConsoleInputCapturePatch` blocks selected native action entry points. Overlay disables the active EventSystem and restores its previous enabled state, including scene changes; retains release callbacks and same-frame key protection. This behavior cannot be copied unmodified into a clickable uGUI console because TMP needs a working event system.
- `RunCodeImportUI` and `AnimationOptionsUI` prove programmatic uGUI/TMP controls can be created on this IL2CPP build. Generated bindings include TextMeshPro, UIElements, TextCore and IMGUI assemblies. Presence alone does not prove all APIs work; Font dump does not establish usable OS-font loading. TMP exposes CreateFontAsset(Font) and character population methods. Probe actual runtime font loading before selecting a distribution method.
- Read-only inspection of separate `research/coop-arena` checkout at cd1d6c0 (including current untracked DSL work): the DSL compiler has Syntax/Binding/Typing/Runtime/State/Cli layers; CLI already checks syntax/names/types, inspects resolved programs and evaluates named pure values. Runtime has execution diagnostics, bounded evaluation and value inspection. State implementation has provisional replay-to-frontier; many state APIs internal. The current headless fight prototype has IFightSession with revision-checked commands/views. The existing standalone SessionService uses authenticated loopback framed JSON for history research, not a production DSL debug protocol. The Unity mod is net6.0; DSL projects and SessionService target net10.0. A direct reference is not currently viable. No modifications to research checkout were made.
- DSL requirements OBS-01/02, TOOL-01..04 and history contracts require authorized committed projections, common typed introspection, diagnostic traces separate from history, and explicit privileged debug isolation. Console tooling must not introduce new authoritative inputs, change outcomes, or persist derived changes as history.

## Rendering options

| Option | Benefits | Risks | Role |
| --- | --- | --- | --- |
| Improve IMGUI | Smallest patch; existing input capture; fast proof of full screen/font scale | Manual text editing, layout, accessibility, clipping, selection, pane focus; GUI state coupling | Fallback/spike only |
| uGUI + TextMeshPro | Existing runtime evidence, input field, canvas scaling, buttons, scroll/clip, styled text | EventSystem isolation, font asset loading, multiline editing, virtualized scrollback need testing | Preferred first prototype |
| UI Toolkit | Retained widgets and styling; could help complex layouts | API stripping/interop and runtime panel behavior unverified | Compare only if uGUI fails important needs |
| Native IMGUI library / terminal emulator | Rich terminal/editor ecosystem | Native plugin ABI, Proton/Windows packaging, terminal VT/PTY semantics and input focus | Defer; not prerequisite for logical multiplexing |
| External CLI/TUI or desktop client | Natural headless use, can run independently and reconnect | Separate app and transport, does not itself satisfy in-game workspace | Later client of the same model |

## Proposed presentation

Full-screen opaque workspace (optional opacity/compact overlay). Header: session identity/target, connection, revision/frontier, mode, tabs. Main resizable pane tree. Default command pane with bounded searchable selectable scrollback and multiline composer, completion/diagnostics, keyboard/mouse editing. Optional side or bottom panes for logs, inspectors, REPL and trace. Status strip shows key hints, execution state, active target and whether read-only/sandbox/live. Monospace typography with configurable size, line spacing, colors and background; font fallback; optional text wrapping. User-defined themes/keybindings/layout presets stored separately from existing animation settings. Start with one recommended font (e.g. JetBrains Mono or DejaVu Sans Mono, subject to runtime probe and redistribution-license check). No proprietary game font asset distribution. Layout adapts to window resolution and scaling, no fixed pixel line count.

Candidate bindings: backtick opens/closes in command mode, Esc first dismisses suggestions then closes, Enter submit single command, Shift+Enter inserts newline, Ctrl+Enter submits multiline cell, Tab completes, Ctrl+F searches transcript, Ctrl+ +/- scales font. Avoid treating backtick inside a DSL cell as a global toggle; configurable explicit toggle chord. Exact shortcuts and visual design are proposals, not settled.

## Logical multiplexing (distinct from a PTY)

A workspace contains a split tree and tabs; a pane is a view into a named session/channel. Sessions own independent command/REPL context, input draft, history, scroll position and request sequence. Multiple panes may view one session. Closing a pane does not implicitly kill a session. Sessions can run independently where their backends support concurrency; authoritative mutation for one run stays serialized by its owner. New pane, split horizontal/vertical, focus, resize, rename, switch, detach/reattach. Local logs and inspector views are subscribers, not command endpoints. No shell or arbitrary process execution in shipped console. Real terminal emulation (ANSI/VT/PTY, platform-specific subprocess I/O) is a separate later capability only if needed.

## Layered architecture

1. Game-independent console workspace: layout tree, session registry, command editor state, bounded transcript, typed entries (request, result, diagnostic, log, trace, state projection), preferences, history, focus. Extend `BeneathOresa.Interfaces.Console`; don't reference Unity.
2. Frontend: Unity canvas/TMP adapter, rendering, input routing, lifecycle, scaling, scrolling and keyboard/mouse. Existing IMGUI renderer may remain temporary fallback. Headless CLI/TUI can reuse contracts without Unity.
3. Backend adapter contract: identify session/target and capabilities; submit correlated requests asynchronously; ordered per-session events/results, status, cancel request where supported, reconnect/snapshot if applicable; explicit error/disconnect. Native mod adapter wraps existing executor/assistance and dispatches game actions on Unity main thread. Never block Unity waiting for a worker. Existing file inbox compatibility preserved.
4. Independent worker/service: .NET 10 DSL compiler/interpreter and later engine sessions; transport-neutral protocol and version/capability handshake. Start with isolated local process/loopback IPC; evaluate reuse of the existing authenticated framed-JSON approach without mistaking its history protocol for a debug API. No hardcoded device paths or credentials. Do not require worker for ordinary mod commands.
5. Engine/DSL owns parsing, binding, typing, evaluator, state, RNG, trace, input acceptance and replay. Console consumes approved projections/diagnostics; never duplicates semantics or controls the gameplay scheduler.

## REPL and debugger roadmap

- First DSL connection: check/inspect/evaluate existing definitions via compiler/CLI adapter, report typed values and source spans. Pure evaluation read-only, explicit budgets and bounded output. Keep command and DSL sessions distinct; no heuristically mixed grammars. A REPL workspace can later persist imports and bindings across cells; settle incremental compiler/module semantics and symbol/version identity with DSL team. Failed cell leaves last valid workspace intact. No assumption that current named-value evaluator supports arbitrary fragments or stateful REPL today.
- Next: authorized state inspector (entities, scope hierarchy, reaction registrations, pending decisions, RNG stream positions, committed revisions), read-only query evaluation and source-linked trace viewer. Never expose tentative atomic intermediate state as committed state. Trace must not change execution or record authoritative history.
- Isolated developer sandbox: build fixture, evaluate effect/operation, inject controlled inputs/randomness under explicit debug privileges, compare state and replay. Mark sandbox distinct from live, do not write native saves or authoritative run history. Replay viewer may seek settled semantic frontiers, not arbitrary Unity frames. Forward/backward debugging relies on isolated replay/continuations and defined safe boundaries; don't promise arbitrary reverse execution or pause of remote authoritative games. Real live commands must pass normal authorization, revision and acceptance paths; a pane's focus is not authorization.
- Later: source/editor view, breakpoints, stepping, watches, call/effect stack, test runner, history/diff views. Define breakpoint/step semantics with interpreter and scope/atomic invariants. No C# eval or unrestricted live mutation by default.

## Initial increments and acceptance gates

A. UI feasibility spike: full-screen uGUI/TMP on current build, mono font probe (OS/local asset/fallback), selection/copy/paste, multiline, scroll clipping and scaling at 720p/1080p/1440p, open/close across menu/combat/paused/selection scenes. Existing command execution and completion unchanged. Explicitly test keyboard, mouse, controller input leak, held key release, scene destruction and focus restoration. Do not change Time.timeScale; opening console is input capture, not game pause. Fail closed to native input restoration on exception.

B. Extract workspace model/settings/transcript and backend interface; test pure layout, focus, independent history/drafts, bounded buffer, theme persistence/migration, typed results and failure recovery. Test one renderer before broad layout work.

C. Add tabs, split tree, resize/focus, session lifecycle and log view; ensure two independent command contexts, no cross-routing, coherent shared subscriptions and no game-main-thread mutation concurrency. Persist only harmless preferences by default; do not persist potentially sensitive transcripts automatically. Bounded event queues/backpressure; sanitize displayed markup. Keep old command inbox working.

D. External worker prototype using a stable contract, capability handshake and minimal read-only DSL operations. Test cancellation/timeouts, stale responses, reconnect, worker absent/crashed, hostile/oversized frames, unauthorized requests. Treat the evolving DSL implementation as an adapter dependency, not a reason to couple Unity to its internals. Exact protocol and deployment requirements need separate review.

E. Engine/DSL integration with read-only debugging, then isolated mutable sandbox, then any approved live debugging. Include trace-on/off state/history equivalence, failed operation isolation, replay-frontier equivalence, permissions and session/worker resource cleanup tests. Coordinate with headless/DSL design before choosing concrete debugger primitives.

## Decisions still open

- Full screen default vs optional compact mode; exact visual theme and font; shortcut scheme.
- Retained UI feasibility, font loading and input ownership under IL2CPP/Proton. No direct font-asset redistribution decision yet.
- Tab/split UI interactions and session persistence lifetime; multiple views of one context vs distinct evaluation contexts.
- Local worker protocol, lifecycle, typed request schemas, capability authorization, integration with session service. No production debugger protocol selected.
- DSL interactive cell model, step semantics, snapshot/replay API, sandbox isolation, and allowed live debug permissions. Keep these with the DSL/engine team and do not settle them by UI implementation.

Recommended next implementation: a small disposable uGUI/TMP full-screen spike with font and input ownership checks, followed by model extraction. No change to alpha.2 build or publication during this exploration.

### Prototype checkpoint

Full-screen uGUI/TMP command workspace deployed locally, with independent console EventSystem, native command executor, multiline composer (command submissions remain single-command), selectable transcript, font sizing, theme presets and persistent preferences. Runtime confirmed open/focus and native command execution. OS font loading currently falls back to LiberationSans SDF; true monospace requires separate investigation. User accepted initial layout. Added 20–100% background opacity slider in session header, independent of theme. Header and controls remain solid; composited background alpha avoids double opacity under overlapping panels. Slider changes persist to console.json, missing legacy value defaults to opaque. No changes to gameplay time scale or native command handling. Build clean, 178 standalone tests passed; initial slider live test at 65% succeeded. Broader combat/controller/input regression remains pending.

### Agent interaction policy

Use Desktop Commander MCP for authorized filesystem, build, deployment and log work, and MelonLoader's local command interface for game commands. Do not use xdotool, GNOME remote control, desktop keyboard/mouse injection, clipboard mutation or window activation as a substitute for a command interface. Simulated UI input during the prototype review interfered with the player's input and changed opacity; do not repeat it while the user is interacting. Explicitly coordinate separate manual UI tests. Programmatic inspection should not steal focus, edit the player's draft, change settings or invoke gameplay. Programmatic mutations must be explicit and observable. The next feature will expose console presentation controls and existing command execution to agents on the Unity main thread, using a correlated local transport, with separate session and DSL backends deferred.
