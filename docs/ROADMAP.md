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

## M5 — Industrial authoring layer

Explore a domain DSL that compiles control intent into immutable network definitions. The compiler is not part of runtime semantics.

## M6 — Optional advanced neural semantics

Only after the reference runtime is mature, evaluate versioned neuron profiles such as explicit leak/decay, rate coding, population coding, adaptive parameters, or learning. These must not silently alter v0.1 behavior.

## Deferred

- Distributed runtime and remote synapses.
- GPU acceleration.
- Graphical design studio.
- Real hardware vendor adapters.
- Persistent configuration/database.
- Functional-safety certification program.
