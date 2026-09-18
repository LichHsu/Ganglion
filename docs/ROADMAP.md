# Roadmap

The roadmap is ordered to minimize semantic drift when code is generated with AI assistance.

## M0 — Specification freeze

- Execution semantics v0.1 reviewed.
- Domain terminology agreed.
- Safety boundary explicit.
- Golden acceptance scenarios written before runtime implementation.

## M1 — Deterministic reference runtime — Complete

- Logical time value object.
- Deterministic event/spike sequence allocation.
- Immutable spike and synapse definitions.
- Network validation.
- Priority scheduler with timestamp/microstep/phase ordering.
- Same-batch integration and neuron firing.
- Zero-delay propagation and cycle limits.

Exit: acceptance scenarios A, C, and D pass.

## M2 — Temporal circuits — Complete

- Virtual-time simulation harness.
- Generic deterministic temporal wakeups.
- Resettable timeout profile and timer/timeout circuit primitives.
- Set/reset latch profile.
- Debounce and heartbeat/watchdog patterns.
- Simple timed sequence pattern.

Exit: acceptance scenario B passes without wall-clock waits.

## M3 — State recovery and observability — Complete

- Snapshot/restore.
- Passive trace recorder.
- Deterministic replay.
- Causal explanation primitives.

Exit: snapshot/replay equivalence tests pass.

## M4 — External boundaries — Complete

- Sensory adapter contracts with explicit edge/level reconciliation semantics.
- Deterministic `ActionIntent` projection and independent intent identity.
- Exclusive-resource deterministic arbitration.
- Deterministic fail-closed safety-kernel skeleton.
- Virtual action executor and correlated outcome feedback.
- Closed-loop virtual simulation advancing one logical timestamp at a time.

Exit: M4-A through M4-G and repeated closed-loop determinism tests pass.

## M5 — Industrial authoring layer — Complete

Detailed design: `docs/SDD/08_AUTHORING_AND_COMPILATION.md`  
Acceptance gate: `docs/M5_ACCEPTANCE.md`

- Ganglion Authoring Language v1 textual DSL.
- Deterministic parser, symbol table, semantic validation, and lowering.
- Stable symbolic executable IDs independent of source location/order.
- Standard circuit lowering to existing Core/Circuits semantics.
- Sensory/action binding manifests.
- Canonical compiled artifact serialization.
- Content-addressed NetworkVersion and ArtifactVersion.
- Deterministic diagnostics and source maps.
- Execution-equivalence verification against hand-built M1-M4 definitions.

Exit: M5-A through M5-N, decimal canonicalization, and compiler-target compatibility tests pass with no runtime SemanticVersion change.

## M6 — Optional advanced neural semantics

Only after the reference runtime is mature, evaluate versioned neuron profiles such as explicit leak/decay, rate coding, population coding, adaptive parameters, or learning. These must not silently alter v0.1 behavior.

## Deferred

- Distributed runtime and remote synapses.
- GPU acceleration.
- Graphical design studio.
- Real hardware vendor adapters.
- Persistent configuration/database.
- Functional-safety certification program.
