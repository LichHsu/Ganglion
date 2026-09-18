# Domain Model

This document names the initial semantic concepts. Exact C# API shape may evolve, but changes must preserve `EXECUTION_SEMANTICS.md`.

## Identity value objects

Use stable strongly typed IDs rather than arbitrary object references:

```text
NetworkId
NetworkVersion
NeuronId
SynapseId
ActionIntentId
```

Definition IDs are provided by the network definition and are immutable. Runtime events use deterministic monotonic sequence numbers.

## `NcsTime`

A value object wrapping signed 64-bit nanoseconds of logical time. Arithmetic must check overflow. Semantic ordering never depends on wall-clock time.

## `Spike`

Immutable occurrence propagated through the network.

Conceptual fields:

```text
Sequence: ulong
SourceId: stable source/neuron ID
Timestamp: NcsTime
Microstep: uint
Strength: decimal
CauseSequence: ulong?
CorrelationSequence: ulong
```

## `SynapseDefinition`

Immutable edge:

```text
Id
SourceNeuronId
TargetNeuronId
Weight: decimal
Delay: NcsTime >= 0
Enabled
```

## `NeuronDefinition`

Immutable behavior/configuration identity. Common properties may include:

```text
Id
Kind
Threshold
RefractoryDuration
ResetPolicy
TemporalDuration
```

Semantic version 0.4 defines `Accumulator`, `ResettableTimeout`, `SetResetLatch`, and `LeakyAccumulator` as standard deterministic neuron kinds. `LeakyAccumulator` adds immutable `LeakAmount` and `LeakInterval` definition parameters. Circuit names such as watchdog and debounce are higher-level compositions, not scheduler event kinds.

## `NeuronState`

Mutable semantic state owned by the runtime and never by UI/adapters. Reference accumulator state includes:

```text
Potential: decimal
RefractoryUntil: NcsTime
LastEvaluatedAt: NcsTime
LeakAnchorAt: NcsTime
Generation: ulong
```

All state must support snapshot/restore.

## `ScheduledEvent`

Internal immutable scheduler entry. Conceptually ordered by:

```text
Timestamp
Microstep
Phase
TargetId
SourceId
Sequence
```

The concrete representation should avoid allocating more than necessary, but optimization cannot change ordering.

## `NetworkDefinition`

Immutable aggregate containing neuron definitions, synapse definitions, stable indexes, semantic version, and network version. Validation occurs before execution begins.

Validation should reject at least duplicate IDs, missing endpoints, negative synapse delays, invalid thresholds/configuration, and values outside supported numeric ranges.

## `ExecutionState`

Runtime-owned aggregate containing logical time, current neuron states, pending events, next deterministic sequence, and execution configuration.

## `ActionIntent`

Immutable request emitted by a neural output boundary. It states what the neural system wants to happen, not what is permitted to happen.

Conceptual envelope:

```text
IntentSequence
IntentType
Payload
Timestamp
CorrelationSequence
CauseSequence
NetworkVersion
```

## `SafetyDecision`

Immutable result from the deterministic safety boundary:

```text
Allowed / Denied
Intent reference
Reason codes
Evaluated safety-context version
```

## `SemanticFault`

Structured deterministic execution fault. Faults are records in the execution history, not swallowed exceptions.

## `RuntimeSnapshot`

A serializable complete reference-runtime checkpoint containing semantic/runtime version, network version, execution configuration, logical time, deterministic counters, neuron states, pending scheduler events, temporal generations, retained causal provenance, and diagnostic continuity data required for exact restore.

The concrete v0.3 snapshot stores pending events in scheduler order and restores their original event/spike sequence identities.

## `SpikeCausalityRecord`

Diagnostic record keyed by generated spike sequence. It contains all directly retained contributing spike sequences for that firing. The spike's scalar `CauseSequence` remains the deterministic primary cause while this record preserves multi-input causality.

## `ExecutionTrace`

Append-only passive observation stream. Trace entries have their own trace index and reference semantic event/spike sequences without allocating new semantic IDs. Trace format should be versioned independently so storage formats may evolve without changing runtime semantics.

## `SimulationOperation`

Journal entry representing one externally invoked simulation operation such as inject, advance-to, or run-until-idle. Replaying the ordered journal preserves interleaving between input injection and generated semantic work.
