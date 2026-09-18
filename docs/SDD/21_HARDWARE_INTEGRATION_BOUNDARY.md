# Hardware Integration Boundary — M14

**Status:** Implemented normative design — M14 Complete  
**Runtime SemanticVersion:** remains 0.4  
**RecoveryContractVersion:** remains 1  
**Acceptance gate:** `docs/M14_ACCEPTANCE.md`

## 1. Purpose

M14 defines the vendor-neutral boundary between physical/device I/O and Ganglion's existing deterministic adapter/control contracts.

It does not add Siemens, Beckhoff, EtherCAT, OPC UA, robot, drive, or PLC-specific code.

The milestone establishes two reusable reference boundaries:

```text
physical observations
  -> connection generation / snapshot / frame sequencing
  -> existing BooleanSensoryAdapter
  -> SemanticInput

ActionIntent
  -> existing safety/control path
  -> reference recoverable hardware dispatcher
  -> stable external ExecutionId / reconcile outcomes
```

## 2. Project

M14 introduces:

```text
src/Ganglion.Hardware/
```

Allowed dependencies:

```text
Ganglion.Hardware
  -> Ganglion.Core
  -> Ganglion.Adapters
```

Ganglion.Hardware MUST NOT depend on:

- Runtime;
- Hosting;
- Control;
- Safety;
- Simulation;
- Compiler/Authoring;
- CLI;
- databases;
- network protocols;
- vendor SDKs.

It is a boundary/reference library, not a device driver.

## 3. Hardware integration contract version

M14 introduces:

```text
HardwareIntegrationContractVersion = "1"
```

It identifies connection/snapshot/frame-sequence and reference-dispatch behavior.

No existing runtime/compiler/control version changes.

## 4. Signal identity and binding

M14 defines immutable:

```text
HardwareSignalId
HardwareBooleanChannelBinding
  SignalId
  BooleanSensoryBinding
```

HardwareSignalId is adapter-local physical identity such as a symbolic tag/address chosen by the embedding integration.

It is deliberately separate from SemanticInputBindingId and NeuronId.

Bindings MUST have unique HardwareSignalId values.

## 5. Connection state

The sensory gateway exposes:

```text
Disconnected
Synchronizing
Ready
Faulted
```

Initial state is Disconnected.

`BeginConnection(generation)`:

- generation must be non-zero;
- generation must be strictly greater than every previously begun generation;
- transitions Disconnected/Faulted -> Synchronizing;
- clears prior per-generation frame identity;
- does not emit SemanticInput.

`Disconnect()`:

- transitions any non-Faulted connected state to Disconnected;
- emits no SemanticInput;
- preserves highest generation so stale callbacks remain detectable.

A new generation is required after disconnect/fault before delivery resumes.

## 6. Authoritative snapshot

Every connection generation starts unsynchronized.

Conceptual frame:

```text
HardwareBooleanSnapshotFrame
  ConnectionGeneration
  Sequence
  LogicalTimestamp
  Values[]
    SignalId
    Value
    ObservationQuality
    CorrelationSequence?
```

Snapshot rules:

- gateway must be Synchronizing;
- generation must equal current generation;
- sequence establishes the first accepted global frame sequence for that generation;
- each configured LevelWithReconciliation signal must appear exactly once;
- unknown/duplicate signal IDs are invalid;
- EdgeOnly signals may appear but do not emit reconciliation events;
- level values are normalized by HardwareSignalId ordinal before encoding;
- each level value is encoded through existing BooleanSensoryAdapter with IsReconciliation=true;
- successful complete snapshot transitions Synchronizing -> Ready.

No incremental frame is accepted before the snapshot.

An empty snapshot is valid when there are no level bindings; it still establishes the sequence baseline.

## 7. Incremental frame

Conceptual frame:

```text
HardwareBooleanIncrementalFrame
  ConnectionGeneration
  Sequence
  LogicalTimestamp
  SignalId
  Value
  ObservationQuality
  CorrelationSequence?
```

Accepted frame is converted through the configured BooleanSensoryAdapter with IsReconciliation=false.

The hardware layer never injects runtime state directly.

## 8. Global frame sequence

Sequence is global per connection generation, not per signal.

After a snapshot with sequence S, the next new incremental frame must be S+1.

Rules:

### Older generation
Frame generation < current generation:

```text
StaleIgnored
```

No fault, no input, no state change.

### Future/unannounced generation
Frame generation > current generation:

fault `GenerationMismatch`.

### Sequence below last accepted
`StaleIgnored`.

### Sequence equal last accepted
If byte/value-equivalent to the last accepted incremental frame:

```text
DuplicateIgnored
```

Otherwise fault `ConflictingDuplicateFrame`.

A snapshot sequence cannot be duplicated by an incremental frame.

### Sequence exactly last + 1
Process normally.

### Sequence greater than last + 1
Fault `SequenceGap`.

Sequence overflow is rejected rather than wrapped.

## 9. Sensory gateway faults

Stable kinds:

```text
InvalidConnectionGeneration
SnapshotRequired
SnapshotGenerationMismatch
IncompleteSnapshot
DuplicateSnapshotSignal
UnknownSignal
GenerationMismatch
ConflictingDuplicateFrame
SequenceGap
SequenceOverflow
```

A protocol/configuration fault transitions the gateway to Faulted.

Faulted state accepts no snapshot/incremental frame until BeginConnection with a strictly newer generation.

Fault identity contains only deterministic generation/sequence/signal evidence, never exception text or wall-clock metadata.

## 10. Sensory processing result

Conceptual result:

```text
HardwareIngressResult
  Status = Accepted | DuplicateIgnored | StaleIgnored | Faulted
  SemanticInputs[]
  Fault?
```

Snapshot may emit multiple SemanticInputs.

Incremental frame emits zero or one.

Collections are deterministic.

## 11. Explicit quality

ObservationQuality remains owned by Ganglion.Adapters.

M14 MUST NOT map Unknown/Bad to false/zero.

BooleanSensoryAdapter remains authoritative:

```text
Good + true  -> TrueSourceNeuronId
Good + false -> FalseSourceNeuronId
Unknown/Bad  -> UnknownQualitySourceNeuronId
```

## 12. Logical time

Hardware frames carry explicit NcsTime supplied by the embedding transport/time-mapping layer.

Ganglion.Hardware does not read DateTime, Stopwatch, Environment.TickCount, Task.Delay, Thread.Sleep, or any implicit clock.

Mapping physical/vendor timestamp -> NcsTime remains adapter/application policy.

## 13. Reference recoverable hardware dispatcher

M14 provides `ReferenceRecoverableHardwareDispatcher` implementing `IRecoverableActionDispatcher`.

It is an in-memory deterministic reference boundary used for integration tests and as an executable contract example.

For ActionIntent:

- ExecutionId is deterministically derived from ActionIntentId;
- Dispatch creates once and rejects duplicate fresh dispatch;
- DispatchOrRecover returns Existing for an already-known ActionIntentId without incrementing create count;
- Reconcile returns Confirmed for known execution;
- authoritative outcomes can be explicitly recorded by test/embedding code;
- outcome order is normalized by LogicalTimestamp then ActionOutcomeId.

It performs no physical I/O and makes no real-hardware claim.

## 14. Reference dispatcher outcome recording

`RecordOutcome(ActionOutcome)` validates:

- known ExecutionId;
- matching IntentId/correlation;
- non-empty ActionOutcomeId;
- defined status;
- duplicate outcome ID with equal value is idempotent;
- conflicting duplicate ID rejected.

The reference dispatcher does not enforce Ganglion.Control lifecycle transitions; Control remains authoritative for lifecycle semantics.

It stores external evidence for later Reconcile.

## 15. Reconnect semantics

A reconnect MUST use a strictly newer generation.

Level sources are reconstructed from the new authoritative snapshot even if physical changes occurred while disconnected.

Edge-only missed occurrences are not synthesized.

This distinction is explicit and preserved from M4.

## 16. Threading

M14 contracts are caller-driven.

The reference implementations do not create threads, Tasks, timers, callbacks, event loops, or background polling.

A real vendor package may receive callbacks/threads from its SDK, but it must serialize those observations into the M14 frame contract before crossing into Ganglion deterministic control code.

## 17. Versioning

M14 introduces only:

```text
HardwareIntegrationContractVersion = "1"
```

Unchanged:

```text
Runtime SemanticVersion = 0.4
RuntimeSessionContractVersion = 1
ControlSessionContractVersion = 1
ActionLifecycleContractVersion = 1
RecoveryContractVersion = 1
RecoveryCheckpointFormatVersion = 1
CLI = 1.1.0
CompilerVersion = 1.2.0
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
```

## 18. Non-scope

M14 does not implement:

- actual fieldbus/network protocol;
- OPC UA/MQTT/Modbus/EtherCAT;
- PLC/robot/drive vendor SDK;
- background polling;
- real-time scheduling;
- physical timestamp synchronization;
- safety I/O certification;
- persistent hardware mapping files;
- driver discovery;
- remote deployment;
- UI.

## 19. Implementation order

```text
1. Ganglion.Hardware project/contracts
2. connection/generation state machine
3. snapshot validation and reconciliation encoding
4. incremental sequence validation
5. duplicate/stale/gap rules
6. reference recoverable hardware dispatcher
7. M14 acceptance tests
8. docs synchronization
```
