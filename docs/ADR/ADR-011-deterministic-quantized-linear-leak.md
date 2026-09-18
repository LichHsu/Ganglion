# ADR-011: Deterministic Quantized Linear Leak for First Advanced Neural Profile

**Status:** Accepted

## Decision

M6 introduces `LeakyAccumulator` as Ganglion's first advanced temporal neural profile.

Leak is deterministic, quantized, linear, and evaluated lazily on semantic neuron evaluation. The definition supplies a positive decimal `LeakAmount` and positive logical-time `LeakInterval`.

The runtime stores an independent `LeakAnchorAt` so frequent evaluations cannot erase elapsed sub-interval time.

Leak always moves potential toward zero and never schedules periodic decay events.

## Rationale

Ganglion needs a neural primitive that can represent fading temporal evidence, not only permanent accumulation or explicit timer circuits.

A textbook exponential LIF model would require a precise transcendental numeric contract. Defining it with `double`/`Math.Exp` would weaken exact deterministic replay and cross-machine reproducibility, while implementing a custom deterministic exponential numeric system is disproportionate for the first advanced profile.

Quantized linear leak gives real temporal evidence decay, sparse event-driven execution, exact `decimal` arithmetic, O(1) lazy evaluation, deterministic snapshot/replay, and no scan loop.

## Rejected alternatives

### Periodic runtime tick

Rejected because it introduces work unrelated to actual events and makes behavior depend on a scan cadence.

### Floating-point exponential LIF

Rejected for M6 because cross-platform exactness and canonical numeric behavior would require a much larger semantic/numeric specification.

### Implement leak as a timer circuit only

Rejected as the sole solution because decay of retained analog evidence is intrinsic neuron state dynamics, not merely delayed discrete output.

### Online adaptive leak/STDP

Rejected because M6 preserves immutable network definitions and deterministic replay.

## Consequences

Runtime SemanticVersion advances to 0.4.

Snapshots require persistent leak-anchor state.

Compiler/network hashing must include leak parameters.

Future exponential or adaptive neuron profiles require separate semantic definitions and must not silently reinterpret `LeakyAccumulator`.
