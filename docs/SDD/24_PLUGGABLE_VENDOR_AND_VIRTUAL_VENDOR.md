# Pluggable Vendor Adapter and Virtual Vendor — M17

**Status:** Implemented normative design — M17 Complete  
**Ganglion v1.0.0 baseline:** unchanged  
**VendorAdapterContractVersion:** 1  
**Acceptance gate:** `docs/M17_ACCEPTANCE.md`

## 1. Purpose

M17 adds a replaceable vendor/device boundary above the vendor-neutral M14 hardware contracts.

The replacement mechanism is ordinary dependency injection through an explicit interface. M17 does not introduce reflection-based plugin discovery, dynamic assembly loading, service discovery, remote deployment, or a vendor registry.

The first implementation is a deterministic built-in Virtual Vendor that acts as the executable semantic reference for later real vendor packages.

## 2. Projects and assembly ownership

M17's public vendor contract remains the `Ganglion.Vendors.Abstractions` namespace, but post-M19 assembly consolidation compiles that namespace into `Ganglion.Hardware`. The concrete deterministic reference vendor remains separate:

```text
src/Ganglion.Hardware/
  -> includes Ganglion.Vendors.Abstractions namespace
src/Ganglion.Vendors.Virtual/
```

Dependency direction:

```text
Ganglion.Hardware / Ganglion.Vendors.Abstractions namespace
  -> Ganglion.Core
  -> Ganglion.Adapters

Ganglion.Vendors.Virtual
  -> Ganglion.Core
  -> Ganglion.Adapters
  -> Ganglion.Hardware
```

The assembly containing the vendor contract and the Virtual Vendor project MUST NOT depend on Runtime, Hosting, Control, Safety, Production, Simulation, Compiler, Authoring, Release, CLI, a network protocol, or a vendor SDK.

Ganglion.Production does not gain a dependency on a concrete vendor package.

## 3. Contract version

M17 introduces:

```text
VendorAdapterContractVersion = "1"
```

This is post-v1 contract metadata and does not alter the frozen Ganglion v1.0.0 compatibility matrix.

## 4. Adapter identity

Conceptual immutable descriptor:

```text
VendorAdapterDescriptor
  AdapterId
  DisplayName
  ContractVersion
```

AdapterId is a stable non-empty logical adapter type identity such as `virtual` or a future vendor-specific identifier.

Descriptor fields contain no machine-local path, PID, timestamp, or random identity.

## 5. Vendor adapter contract

```text
IVendorAdapter : IRecoverableActionDispatcher
  Descriptor
  HardwareBindings[]
  ConnectionState
  Connect(VendorConnectionRequest) -> HardwareBooleanSnapshotFrame
  Disconnect()
  TryReceiveIncremental(out HardwareBooleanIncrementalFrame) -> bool
```

Connection request:

```text
VendorConnectionRequest
  ConnectionGeneration
  LogicalTimestamp
```

The adapter therefore composes directly with existing M14/M13 surfaces:

- returned snapshot -> `GanglionProductionHost.BeginHardwareConnection + ApplyHardwareSnapshot`;
- returned incremental frames -> `AcceptHardwareIncremental`;
- adapter itself -> injected `IRecoverableActionDispatcher`.

M17 does not bypass HardwareSensoryGateway.

## 6. Connection state

Vendor-side state:

```text
Disconnected
Connected
```

Initial state is Disconnected.

Connect:

- generation must be non-zero;
- generation must be strictly greater than every generation previously opened by that adapter instance;
- returns exactly one authoritative snapshot for the current physical/vendor state;
- transitions to Connected only after snapshot construction succeeds;
- emits no incremental frame by itself.

Disconnect is idempotent and produces no synthetic frame/outcome.

The M14 gateway remains authoritative for Synchronizing/Ready/Faulted semantic-ingress state.

## 7. Hardware bindings

`HardwareBindings` is immutable-by-observation and deterministic.

Rules:

- unique non-empty HardwareSignalId;
- order returned by the adapter is HardwareSignalId ordinal;
- the adapter cannot mutate binding identity after construction;
- a real vendor package maps its own addresses/tags into these M14 bindings.

## 8. Incremental delivery

`TryReceiveIncremental` is caller-driven and non-blocking.

It:

- returns false when no frame is available;
- never waits, sleeps, or polls internally;
- returns frames in adapter-defined deterministic arrival order;
- does not call Runtime/Production itself.

A real SDK callback implementation may buffer observations internally, but crossing into Ganglion occurs only through this pull contract.

## 9. Virtual Vendor signal model

`Ganglion.Vendors.Virtual` defines explicit initial Boolean signal state:

```text
VirtualBooleanSignalDefinition
  Binding
  InitialValue
  InitialQuality
  InitialCorrelationSequence?
```

Every configured HardwareSignalId is unique.

The Virtual Vendor stores current authoritative value/quality/correlation for each signal.

## 10. Virtual connection snapshot

For each successful Connect:

- snapshot generation equals the request generation;
- snapshot LogicalTimestamp equals the request timestamp;
- snapshot sequence is 1 for that generation;
- values are emitted in HardwareSignalId ordinal;
- snapshot reflects current signal state, including changes made while disconnected;
- pending incremental queue from the old generation is cleared.

This deliberately exercises M14 reconnect reconciliation.

## 11. Virtual signal mutation

Conceptual API:

```text
SetBoolean(
  SignalId,
  Value,
  Quality,
  LogicalTimestamp,
  CorrelationSequence?)
```

Unknown signals are rejected.

When Disconnected:

- authoritative current state changes;
- no incremental frame is queued.

When Connected:

- authoritative state changes;
- one incremental frame is queued;
- generation is current generation;
- global sequence increments exactly once;
- the supplied logical time/quality/correlation are preserved.

Sequence overflow is rejected.

## 12. Virtual frame fault injection

The Virtual Vendor exposes an explicit diagnostic/testing-only operation that queues a caller-supplied raw `HardwareBooleanIncrementalFrame` without normalizing generation/sequence/content.

Its purpose is to test the M14 boundary with stale generations, duplicate/conflicting frames, and sequence gaps.

It is not part of `IVendorAdapter` and real vendors do not need to implement it.

The Virtual Vendor itself does not reinterpret whether the injected frame is legal; M14 HardwareSensoryGateway remains the conformance boundary.

## 13. Virtual action boundary

The Virtual Vendor implements the inherited `IRecoverableActionDispatcher` semantics.

For a new ActionIntent:

- ExecutionId is deterministic from ActionIntentId;
- `Dispatch` creates exactly once and rejects duplicate fresh dispatch;
- `DispatchOrRecover` returns Created for first ownership and Existing afterward;
- external create count increments only for Created.

No actual hardware I/O occurs.

## 14. Virtual outcome evidence

Virtual Vendor provides explicit outcome recording:

```text
RecordOutcome(ActionOutcome)
```

Rules match the M14 reference dispatcher contract:

- known ExecutionId;
- matching IntentId/correlation;
- valid non-empty outcome identity;
- exact duplicate idempotent;
- conflicting duplicate rejected.

Reconcile returns Confirmed for known execution with outcomes sorted by LogicalTimestamp then ActionOutcomeId.

Unknown execution reconciles as Missing.

Control remains authoritative for legal Accepted/Started/terminal lifecycle transitions.

## 15. Fault-injection scope

Virtual Vendor may support deterministic explicit operations for:

- raw stale/gap/conflicting frames;
- explicit outcome statuses including Failed/Cancelled;
- disconnect/reconnect;
- signals changing while disconnected.

M17 does not add randomness, autonomous background behavior, wall-clock timers, or scripted scenario engines.

Scenario/autonomous local execution belongs to later local-host/pilot work.

## 16. Replaceability invariant

Code written only against `IVendorAdapter` must not require:

- the Virtual Vendor concrete type;
- ReferenceRecoverableHardwareDispatcher;
- vendor-specific addresses/types;
- reflection/dynamic loading.

A later real vendor package can replace Virtual Vendor if it satisfies the same M17/M14/M13 contracts.

## 17. Production compatibility

M17 does not change GanglionProductionHost.

An embedding/local host composes a vendor adapter by:

```text
definition.HardwareBindings = vendor.HardwareBindings
dispatcher = vendor
snapshot = vendor.Connect(...)
production.BeginHardwareConnection(generation)
production.ApplyHardwareSnapshot(snapshot)

while vendor.TryReceiveIncremental(out frame):
    production.AcceptHardwareIncremental(frame)
```

M18 will own this local orchestration.

## 18. Threading/time

M17 reference code:

- creates no Task/thread/timer/background worker;
- never calls Thread.Sleep/Task.Delay;
- never reads DateTime.Now/UtcNow/Stopwatch for semantic timestamps;
- accepts NcsTime explicitly in connection/mutation operations.

## 19. Versioning

M17 introduces only:

```text
VendorAdapterContractVersion = "1"
```

Ganglion v1.0.0 subsystem versions remain frozen.

## 20. Non-scope

M17 does not implement:

- real PLC/robot/drive/vendor SDK;
- OPC UA/Modbus/EtherCAT/MQTT;
- dynamic plugin loading/discovery;
- local executable;
- immutable execution log;
- log verifier/analysis pattern;
- Windows Service/systemd/container packaging;
- remote APIs/deployment;
- HA/distributed execution.

## 21. Implementation order

```text
1. Vendor abstraction contract in the Hardware assembly
2. IVendorAdapter contract/descriptor/connection state
3. Virtual Vendor signal state and connect snapshot
4. queued incremental delivery
5. explicit raw-frame fault injection
6. recoverable action dispatch
7. outcome recording/reconciliation
8. M17 acceptance
9. docs synchronization
```
