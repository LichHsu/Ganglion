# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Current implementation

M1 through M5 now provide the deterministic reference runtime, temporal circuit semantics, state recovery/observability, deterministic external control boundaries, and a deterministic authoring compiler:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, standard neuron kinds, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, positive-delay delivery, zero-delay microsteps, generic temporal wakeups, and propagation-cycle protection.
- Ganglion.Circuits: resettable timeout, heartbeat/watchdog, debounce, set/reset latch, and timed sequence builders.
- Ganglion.Simulation: explicit virtual-time control, snapshot JSON round-trip, operation journaling, and deterministic replay.
- Ganglion.Observability: passive trace capture and causal explanation over generated spikes.
- Ganglion.Adapters: sensory encoding/reconciliation, ActionIntent projection, deterministic resource arbitration, executor contracts, and outcome feedback.
- Ganglion.Safety: deterministic fail-closed policy evaluation with explicit safety context and stable denial reasons.
- Ganglion.Simulation: closed-loop virtual sensor -> runtime -> intent -> safety -> executor -> outcome -> runtime simulation.
- Ganglion.Authoring: deterministic lexer/parser, source spans, syntax trees, and syntax diagnostics for Ganglion Authoring Language v1.
- Ganglion.Compiler: deterministic symbol binding/lowering, stable IDs, source maps, canonical artifacts, and content-addressed NetworkVersion/ArtifactVersion values.
- Ganglion.Runtime.Tests: M1-M5 semantic, temporal, recovery, causality, external-boundary, safety, compiler, artifact, and closed-loop equivalence tests.

Real hardware, UI, persistence, distributed execution, advanced neural profiles, and learning remain later milestones.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with `docs/SDD/README.md` for the system design map, then `docs/EXECUTION_SEMANTICS.md` for normative runtime behavior.

M1-M5 are implemented and green. Ganglion Authoring Language v1 is deliberately explicit: it exposes pulse/Boolean inputs, accumulator neurons, weighted/delayed connections, standard temporal circuits, qualified module references, and action bindings without inventing hidden PLC-style temporal semantics. See `examples/TransferCell.ganglion`.
