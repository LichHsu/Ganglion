# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Current implementation

M1 contains the first deterministic reference runtime:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, zero-delay microsteps, inhibition through negative weights, and propagation-cycle protection.
- Ganglion.Runtime.Tests: acceptance scenarios A, C, D plus repeated-run determinism regression.

The implementation intentionally remains single-threaded and small. Snapshot/replay, temporal circuits, adapters, safety integration, UI, hardware, distributed execution, and learning remain later milestones.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with docs/EXECUTION_SEMANTICS.md. Runtime behavior must conform to that document.
