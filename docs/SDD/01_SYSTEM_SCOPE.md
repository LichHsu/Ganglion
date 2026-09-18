# System Scope

**Status:** Normative system requirements

## Mission

Ganglion is a deterministic neuromorphic control runtime for event-driven industrial automation. Its purpose is to express reactive and temporal control as a network of immutable definitions and explicit runtime state, while keeping physical safety authorization outside neural computation.

## System loop

```text
Physical / external world
  -> observation/adaptation
  -> semantic input
  -> deterministic temporal neural runtime
  -> action intent
  -> deterministic arbitration and safety authorization
  -> action execution
  -> outcome/physical observation
  -> semantic input
```

## System-level requirements

Ganglion MUST be:
- deterministic for a defined semantic version;
- event-native rather than dependent on a global scan loop;
- based on monotonic logical time;
- snapshotable and replayable;
- causally inspectable;
- safe by architectural boundary;
- composable through reusable circuits;
- independent of concrete hardware vendors in its semantic core.

Ganglion MUST NOT require:
- machine learning;
- stochastic execution;
- GPU acceleration;
- a UI;
- a database;
- a network transport;
- a specific fieldbus or PLC vendor.

## Current product boundary

M1-M3 implement:
- deterministic runtime;
- temporal circuit semantics;
- virtual-time simulation;
- snapshot/restore;
- replay;
- passive tracing and causal explanation.

M4 adds the first external closed loop:
- sensory adapter contracts;
- deterministic action-intent projection;
- deterministic resource arbitration contract;
- safety-kernel skeleton;
- virtual executor/outcome feedback.

## Deferred capabilities

The following are intentionally outside the current baseline:
- real hardware drivers;
- functional-safety certification claims;
- distributed runtime / remote synapses;
- live topology mutation;
- online learning / STDP;
- persistent configuration database;
- graphical authoring studio;
- GPU optimization.

These may be added later only without weakening the core invariants.
