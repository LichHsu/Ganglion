# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Current implementation

M1 through M4 now provide the deterministic reference runtime, temporal circuit semantics, state recovery/observability, and deterministic external control boundaries:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, standard neuron kinds, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, positive-delay delivery, zero-delay microsteps, generic temporal wakeups, and propagation-cycle protection.
- Ganglion.Circuits: resettable timeout, heartbeat/watchdog, debounce, set/reset latch, and timed sequence builders.
- Ganglion.Simulation: explicit virtual-time control, snapshot JSON round-trip, operation journaling, and deterministic replay.
- Ganglion.Observability: passive trace capture and causal explanation over generated spikes.
- Ganglion.Adapters: sensory encoding/reconciliation, ActionIntent projection, deterministic resource arbitration, executor contracts, and outcome feedback.
- Ganglion.Safety: deterministic fail-closed policy evaluation with explicit safety context and stable denial reasons.
- Ganglion.Simulation: closed-loop virtual sensor -> runtime -> intent -> safety -> executor -> outcome -> runtime simulation.
- Ganglion.Runtime.Tests: M1-M4 semantic, temporal, recovery, causality, external-boundary, safety, arbitration, and closed-loop determinism tests.

Real hardware, UI, persistence, distributed execution, authoring DSL, advanced neural profiles, and learning remain later milestones.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with `docs/SDD/README.md` for the system design map, then `docs/EXECUTION_SEMANTICS.md` for normative runtime behavior.

M1-M4 are implemented and green. M5 now has a detailed design and acceptance gate and is ready for compiler implementation. The v1 authoring language is deliberately explicit: it exposes inputs, neurons, weighted/delayed connections, standard temporal circuits, and action bindings without inventing hidden PLC-style temporal semantics.
