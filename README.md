# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Current implementation

M1 and M2 now provide the deterministic reference runtime plus temporal circuit semantics:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, standard neuron kinds, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, positive-delay delivery, zero-delay microsteps, generic temporal wakeups, and propagation-cycle protection.
- Ganglion.Circuits: resettable timeout, heartbeat/watchdog, debounce, set/reset latch, and timed sequence builders.
- Ganglion.Simulation: explicit virtual-time control through AdvanceTo, AdvanceBy, and RunUntilIdle.
- Ganglion.Runtime.Tests: acceptance scenarios A, B, C, D plus temporal-circuit and determinism regression tests.

Snapshot/restore, deterministic replay journal, causal explanation, adapters, safety integration, UI, hardware, distributed execution, and learning remain later milestones.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with docs/EXECUTION_SEMANTICS.md. Runtime behavior must conform to that document.
