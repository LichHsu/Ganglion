# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Design goals

- Event-driven rather than scan-loop-centric control.
- Deterministic execution, simulation, snapshot, replay, and causal tracing.
- Time as a first-class part of computation.
- Small runtime semantics; complex behavior through composable circuits.
- Hardware-independent sensory encoding and action intents.
- Explicit separation between neural control and hard safety enforcement.

## Initial scope

Version 0.1 focuses on a deterministic temporal neural runtime. It intentionally excludes online learning, STDP, GPU acceleration, distributed execution, graphical editors, hardware drivers, and safety certification.

## Repository layout

```text
Ganglion/
├─ docs/       # Normative specifications and architecture
├─ src/        # Planned implementation modules
├─ tests/      # Semantic and deterministic verification
└─ examples/   # Executable reference scenarios
```

Start with [`docs/EXECUTION_SEMANTICS.md`](docs/EXECUTION_SEMANTICS.md). Runtime behavior must conform to that document.
