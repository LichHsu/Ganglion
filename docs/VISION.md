# Vision

## Thesis

Ganglion treats an automation system as a continuously active event network rather than a program that repeatedly polls state and advances a procedure counter.

The conceptual loop is:

```text
Physical world
  -> sensory encoding
  -> temporal neural network
  -> action intent
  -> deterministic safety authorization
  -> actuation
  -> physical world
```

The goal is not to imitate biology for its own sake and not to create an opaque AI controller. The goal is to use a neural/event vocabulary where it improves industrial control: sparse event propagation, explicit temporal behavior, excitation/inhibition, distributed state, composable reactive circuits, and causal replay.

## Core properties

Ganglion should be:

- **Deterministic**: identical network, initial state, and input stream produce identical observable output.
- **Temporal**: time participates directly in computation.
- **Event-native**: only affected parts of the network execute when events occur.
- **Inspectable**: every firing and action can be causally explained.
- **Replayable**: recorded inputs and snapshots can reproduce an execution.
- **Composable**: higher-level control concepts are circuits built from small primitives.
- **Safe by boundary**: hard safety is enforced outside neural decision-making.

## What Ganglion is not

Ganglion 0.1 is not a machine-learning framework, PLC replacement, safety PLC, GPU SNN simulator, or adaptive black box. Learning may be explored later only after deterministic execution semantics are mature.

## Long-term direction

A future industrial DSL may compile human-readable control intent into a neural intermediate representation. Operators and automation engineers should not need to reason directly in membrane potentials or biological terminology unless they choose to inspect that lower level.
