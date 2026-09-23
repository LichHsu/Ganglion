# Architecture

**Status:** Directional; execution semantics remain authoritative.

## System view

```text
Physical / external world
        |
        v
+----------------------+      raw values/events
| Sensory Adapters     |
+----------+-----------+
           | semantic input
           v
+----------------------+      immutable definition
| Ganglion Runtime     | <-----------------------+
| scheduler + network  |                         |
+----------+-----------+                         |
           | ActionIntent                        |
           v                                     |
+----------------------+                         |
| Safety Kernel        |                         |
+----------+-----------+                         |
           | authorized action                   |
           v                                     |
+----------------------+                         |
| Action Executors     |                         |
+----------+-----------+                         |
           |                                     |
           +------------ physical world --------+

Trace / Snapshot / Replay observe the semantic runtime without affecting it.
```

## Modules and boundaries

### `Ganglion.Equipment`
Canonical immutable Equipment engineering semantics introduced by M21: Equipment Definition, Role, Observation, Condition, leaf Operation, typed identities, and semantic relations. It is a compile-time/engineering semantic layer above the deterministic execution substrate; Runtime does not interpret Equipment objects.

### `Ganglion.Core`
Pure semantic contracts and value types: IDs, logical time, spike, neuron/synapse definitions, state contracts, network definitions, action intents, faults, and snapshot models. No hardware, UI, IPC, database, or wall-clock dependency.

### `Ganglion.Runtime`
Single-threaded deterministic reference execution engine: event queue, batching, microsteps, propagation, neuron evaluation, deterministic sequencing, and runtime fault generation.

### `Ganglion.Simulation`
Virtual logical clock, input injection, scenario harness, snapshot/restore helpers, replay drivers, and deterministic simulation utilities.

### `Ganglion.Circuits`
Reusable domain-neutral neural circuits such as latch, TON/timeout, debounce, watchdog/heartbeat, gates, sequence primitives, and bounded temporal patterns. Circuits have no privileged runtime semantics.

### `Ganglion.Adapters`
Boundary contracts for converting external/raw state into semantic input and converting authorized actions toward external systems. Vendor-specific integrations should live outside the core repository or in later extension packages.

### `Ganglion.Safety`
Deterministic authorization boundary for `ActionIntent`. It is deliberately not an SNN. It evaluates hard constraints and emits authorization/denial results with explicit reasons.

### `Ganglion.Observability`
Passive traces and causal/explanation queries retained as a public compatibility namespace inside the `Ganglion.Runtime` assembly. It is a logical API boundary, not a separate assembly/version boundary.

### `Ganglion.Deployment`
Offline compiled-artifact integrity, compatibility, exact-byte identity, and deterministic deployment-manifest verification.

### `Ganglion.Hosting`
Validated in-process activation and caller-driven runtime-session orchestration. It accepts `SemanticInput`, exposes immutable schema-3 Equipment projection metadata, and admits a known leaf Operation by projecting it back through the existing SemanticInput boundary before delegating to the reference runtime. It projects generated spikes to `ActionIntent` exactly once and owns in-memory session checkpoint/restore. Runtime remains unaware of Equipment, and Hosting deliberately stops before arbitration, safety authorization, and executor/hardware side effects.

### `Ganglion.Control`
Deterministic safety-gated orchestration above Hosting. It may forward M21 leaf Operation admission to the hosted runtime session, but all resulting `ActionIntent` values still traverse the existing arbitration and Safety path. The synchronous M11 path invokes an injected `IActionExecutor`; the asynchronous M12 path dispatches through `IActionDispatcher`; M13 adds recovery checkpoints, explicit reconciliation, and replay-safe idempotent dispatch through `IRecoverableActionDispatcher`. It owns no vendor driver, background scheduler, retry loop, or storage provider.

### `Ganglion.Recovery`
Deterministic serialization for M13 lifecycle recovery checkpoints. It persists runtime-session checkpoint state, execution-ledger snapshots, and accepted-outcome deduplication evidence without owning storage scheduling, safety evaluation, dispatch, or runtime stepping. It remains a separate assembly because that physical boundary enforces recovery serialization independence from Safety.

## Dependency rules

Preferred direction:

```text
Core
 ^
 |-- Runtime
 |-- Circuits
 |-- Simulation
 |-- Adapters
 |-- Safety
 |-- Deployment
 |-- Hosting
 |-- Control
 |-- Recovery
 |-- Hardware
 |-- Production
 |-- Release
```

Higher modules may depend on Core. Core must not depend on them.

Runtime must not depend on concrete hardware adapters or UI. Safety must not reach into mutable neuron internals; it receives immutable intents plus explicit safety context. Hosting may compose Deployment, Adapters, Runtime, and Core but must not depend on Safety, Simulation, executors, or hardware. Control may compose Hosting, Adapters, Safety, and Core, while concrete vendor executors remain injected behind `IActionExecutor`.

## Execution topology

Runtime semantic execution remains single logical-threaded and deterministic. Process placement is an outer hosting concern and MUST NOT leak into Runtime semantics.

The reusable placement model is defined in [Process-Independent Owner / Client Architecture](PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md).

Ganglion maps that model to a local **Execution Domain**:

~~~text
Ganglion Execution Domain
    authoritative state:
        ProductionHost
        Control / Safety
        Runtime / Recovery
        active artifact
        execution log ownership

carrier process:
        may vary by startup configuration
~~~

M20 implemented the first fixed placement:

~~~text
Ganglion.LocalHost.exe = Execution Owner
ganglionctl             = Client
~~~

M22 completed the generalized startup placement without changing semantic authority:

~~~text
development:
    Ganglion.LocalHost.exe   Owner
    Ganglion.Operator.exe    Client
    ganglionctl              Client
    Ganglion.Monitor         Client

compact deployment:
    Ganglion.Operator.exe    Owner
    ganglionctl              Client
    Ganglion.Monitor         Client
~~~

The process carrying the Owner may change between launches. The authoritative path does not:

~~~text
application facade
 -> Production
 -> Control
 -> Safety
 -> Vendor boundary
~~~

M22 completed startup-time Owner/Client placement only. Live ownership transfer, owner-generation fencing, crash takeover between carriers, network transports, distributed runtime, and remote synapses remain separately specified future work.

## Configuration philosophy

Definitions are immutable during one execution. Mutable runtime state is explicit and snapshotable. Configuration that changes topology, synapse weight, threshold, delay, or neuron profile creates a new network version.


### `Ganglion.Hardware`
Vendor-neutral physical integration boundary. It validates connection generations, authoritative reconnect snapshots, globally sequenced incremental frames, explicit stale/duplicate/gap semantics, and supplies a reference recoverable action dispatcher. The public `Ganglion.Vendors.Abstractions` namespace is compiled into this assembly because its adapter contract already depends on these hardware contracts and adds no dependency edge. Hardware does not depend on runtime/control/safety or any vendor/network SDK.


### `Ganglion.Production`
Caller-driven headless production host kernel. It activates validated artifact+manifest pairs, composes recovery-safe lifecycle control with hardware ingress, persists recovery checkpoints behind an explicit durability fence, exposes passive health, and performs graceful stop without background polling or vendor-specific service plumbing.


### `Ganglion.Release`
Top-level release metadata only. It exposes the Ganglion v1.0.0 compatibility matrix by reading subsystem-owned public version constants and emits deterministic compact JSON. No lower semantic/control layer depends on it.


### `Ganglion.Vendors.Abstractions`
Post-v1 replaceable vendor contract retained as a public compatibility namespace inside the `Ganglion.Hardware` assembly. `IVendorAdapter` supplies canonical M14 hardware bindings/snapshots/incremental frames and implements M13 recoverable dispatch/reconciliation. Adapter selection is explicit dependency injection, not reflection-based plugin discovery.

### `Ganglion.Vendors.Virtual`
Built-in deterministic reference implementation of `IVendorAdapter`. It owns explicit virtual signal state, reconnect snapshots, caller-driven frame delivery, raw fault injection, deterministic execution identity, outcome evidence, and reconciliation while performing no real hardware I/O.


### `Ganglion.Analysis`
Offline M19 verifier-side pattern compiler. It consumes human-authored `.gnga` plus one exact canonical target `.gngc` and emits a deterministic self-contained `.gngp` containing target identity, embedded target bytes, normalized property rules, and content-addressed PatternArtifactVersion. It never participates in NCS execution.

### `Ganglion.LogVerifier`
Independent static consumer of frozen M18 execution evidence. It loads only immutable log bytes plus `.gngp`, validates canonical/hash-chain integrity, checks universal Ganglion control/evidence relationships, then evaluates NCS-specific property rules. It does not reference or instantiate LocalHost, Production, Hosting, Runtime, Control, Safety, Hardware, Vendors, or Simulation.


## M21 equipment semantic topology

```text
Equipment authoring
      |
      v
Ganglion.Equipment canonical semantics
      |
      v
Ganglion.Compiler
      | deterministic lowering + semantic projection
      v
Network / SensoryBinding / ActionBinding
      |
      v
Ganglion.Hosting -> Ganglion.Runtime
      |                 |
      |                 v
      |             ActionIntent
      |                 |
      +-----------------v
              Control -> Safety -> ActionExecution
```

Runtime remains the single execution engine. `Ganglion.Runtime` must not depend on `Ganglion.Equipment`. Product/Job/Alarm/Studio surfaces remain outside Runtime state.