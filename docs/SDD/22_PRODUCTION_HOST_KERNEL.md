# Production Host Kernel — M15

**Status:** Implemented normative design — M15 Complete  
**Runtime SemanticVersion:** remains 0.4  
**RecoveryContractVersion:** remains 1  
**ProductionHostContractVersion:** 1  
**Acceptance gate:** `docs/M15_ACCEPTANCE.md`

## 1. Purpose

M15 composes the already-defined deployment, hardware, safety-gated lifecycle, recovery, and persistence-format contracts into one headless production host kernel.

The host owns operational sequencing; it does not redefine neural/runtime semantics.

```text
.gngc + .gngm
  -> validated artifact
  -> hardware gateway
  -> lifecycle control session
  -> recoverable dispatcher
  -> recovery checkpoint store
  -> health/status
```

## 2. Projects

M15 introduces:

```text
src/Ganglion.Production/
```

Allowed dependencies:

```text
Ganglion.Production
  -> Ganglion.Core
  -> Ganglion.Adapters
  -> Ganglion.Safety
  -> Ganglion.Hosting
  -> Ganglion.Control
  -> Ganglion.Recovery
  -> Ganglion.Hardware
```

It MUST NOT depend on Simulation, Compiler, Authoring, or CLI.

M15 does not add a vendor SDK. A real deployment supplies an IRecoverableActionDispatcher and hardware frames through the M14 contracts.

## 3. Host state

```text
Created
Recovering
Ready
Faulted
Stopped
```

A host is Created before Start.

Ready is the only state that accepts new hardware ingress or caller-triggered runtime execution.

Recovering accepts only recovery operations and known external ActionOutcome evidence.

Faulted and Stopped are terminal for mutating operations.

## 4. Host activation inputs

The host constructor receives immutable:

```text
ProductionHostDefinition
  ArtifactBytes
  ManifestBytes
  HardwareBindings[]
  OutcomeFeedbackBinding
```

and injected:

- ISafetyKernel;
- IRecoverableActionDispatcher;
- IRecoveryCheckpointStore;
- optional IActionArbiter.

Artifact and manifest bytes are copied on construction.

The host never compiles source.

## 5. Artifact activation

Start MUST validate artifact+manifest through RuntimeArtifactLoader.

Invalid deployment bytes fault startup before:

- hardware connection starts;
- control session exists;
- dispatcher is invoked;
- recovery checkpoint is overwritten.

No fallback to artifact-without-manifest is allowed in M15 production activation.

## 6. Recovery checkpoint store

M15 defines:

```text
IRecoveryCheckpointStore
  TryRead() -> byte[]?
  WriteAtomic(byte[])
```

Store semantics:

- null means no prior checkpoint;
- returned bytes are treated as immutable input;
- WriteAtomic replaces the previous checkpoint as one host-level commit;
- store exceptions fault the host;
- the host never silently ignores persistence failure.

The interface contains no async/background semantics.

## 7. Atomic file store

M15 provides FileRecoveryCheckpointStore.

Rules:

- one configured checkpoint path;
- temp file is created in the same directory;
- bytes are written and Flush(true) is requested;
- temp replaces target by same-directory rename/move;
- stale temp is cleaned on the next write attempt;
- no wall-clock name, random GUID, PID, or timestamp participates in the path;
- checkpoint directory is created explicitly if absent.

This is a process-level atomic replacement policy, not a claim of storage-controller power-loss certification.

## 8. Fresh startup

If TryRead returns null:

1. validate artifact/manifest;
2. create fresh GanglionLifecycleControlSession using IRecoverableActionDispatcher as its IActionDispatcher;
3. create HardwareSensoryGateway from configured bindings;
4. persist an initial recovery checkpoint;
5. transition Created -> Ready.

Fresh startup performs no physical action.

## 9. Recovery startup

If checkpoint bytes exist:

1. deserialize through Ganglion.Recovery;
2. restore GanglionLifecycleControlSession for reconciliation;
3. create HardwareSensoryGateway in Disconnected state;
4. transition Created -> Recovering.

No hardware connection or new runtime input is admitted automatically.

The host does not call Reconcile in a background loop.

## 10. Reconciliation

`Reconcile()` is explicit and legal only in Recovering.

It delegates to the lifecycle session.

After each successful reconciliation call, including Pending, the host persists the latest recovery checkpoint.

If lifecycle state becomes Active:

- host transitions Recovering -> Ready;
- checkpoint is persisted before Ready is externally observable.

If lifecycle faults or checkpoint persistence fails:

- host transitions Faulted.

## 11. M13 checkpoint extension

M15 extends M13 checkpoint creation:

```text
GanglionLifecycleControlSession.CreateRecoveryCheckpoint()
```

is legal in:

- Active;
- Reconciling.

It remains illegal in Faulted or Stopped.

Checkpoint format/version remains unchanged.

This is required so partial reconciliation progress can be durably committed.

## 12. Hardware connection operations

Ready host exposes:

```text
BeginHardwareConnection(generation)
DisconnectHardware()
ApplyHardwareSnapshot(frame)
AcceptHardwareIncremental(frame)
```

Connection operations delegate to HardwareSensoryGateway.

A hardware ingress result with SemanticInputs is admitted to the lifecycle control session in returned order.

Hardware gateway fault transitions the production host to Faulted before any runtime execution is attempted for that faulting frame.

Accepted hardware input does not implicitly read a SafetyContext from global state.

## 13. Runtime execution

Ready host exposes:

```text
RunUntilQuiescent(SafetyContextSnapshot?, maxTimestampSteps)
```

It delegates to the lifecycle control session.

After the operation:

- if lifecycle Faulted -> host Faulted;
- otherwise persist a recovery checkpoint;
- only after persistence succeeds return the successful result.

This creates a durability fence around completed caller-visible control operations.

## 14. External action outcomes

Ready or Recovering host exposes:

```text
SubmitOutcome(ActionOutcome)
```

It delegates to the lifecycle session.

After Accepted or DuplicateIgnored:

- persist current recovery checkpoint;
- if Reconciling becomes Active, host becomes Ready only after persistence.

A faulted ingress transitions host Faulted.

No automatic runtime stepping occurs from outcome submission.

## 15. Hardware ingress durability

Accepted hardware snapshot/incremental SemanticInputs are submitted to the lifecycle session, then the resulting runtime checkpoint is persisted before the successful host ingress result is returned.

The host therefore makes admission durable even before caller chooses to run the runtime.

If checkpoint write fails after in-memory submission, host becomes Faulted and must be restarted from the last durable checkpoint; M13/M14 replay/idempotency rules govern re-admission.

## 16. Health

Read-only:

```text
ProductionHostHealth
  ContractVersion
  State
  ArtifactFileDigest?
  ArtifactVersion?
  NetworkVersion?
  ControlState?
  HardwareState?
  CurrentLogicalTime?
  PendingExecutionCount
  HostFault?
```

Health has no observer effect.

It contains no wall-clock time.

## 17. Host fault

Stable kinds:

```text
ActivationFailure
CheckpointReadFailure
CheckpointDeserializeFailure
CheckpointWriteFailure
RecoveryFailure
HardwareFault
ControlFault
InvalidHostOperation
```

Exception messages may be diagnostic detail but do not define fault identity.

The first host fault is retained.

## 18. Graceful stop

`Stop()` is idempotent.

If Ready or Recovering:

1. persist latest recovery checkpoint if lifecycle session is checkpointable;
2. stop lifecycle session;
3. disconnect hardware gateway;
4. transition to Stopped.

Stop MUST NOT:

- cancel external executions;
- synthesize outcomes;
- dispatch commands;
- advance runtime;
- delete recovery state.

If final checkpoint persistence fails, state becomes Faulted rather than Stopped.

## 19. Caller-driven operation

M15 production kernel creates no background Task, timer, thread, polling loop, or wall-clock scheduler.

The embedding OS service/daemon owns event-loop mechanics and calls host operations.

This preserves deterministic control semantics and keeps framework-specific daemon plumbing outside the control kernel.

## 20. Configuration immutability

ProductionHostDefinition is immutable after construction.

Changing artifact, manifest, hardware bindings, feedback binding, safety kernel, dispatcher, or checkpoint store requires a new host instance/startup sequence.

No hot reconfiguration is defined.

## 21. Versioning

M15 introduces:

```text
ProductionHostContractVersion = "1"
```

Unchanged:

```text
Runtime SemanticVersion = 0.4
RuntimeSessionContractVersion = 1
ControlSessionContractVersion = 1
ActionLifecycleContractVersion = 1
RecoveryContractVersion = 1
RecoveryCheckpointFormatVersion = 1
HardwareIntegrationContractVersion = 1
CLI = 1.1.0
CompilerVersion = 1.2.0
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
```

## 22. Non-scope

M15 does not implement:

- vendor protocol packages;
- Windows Service/systemd wrappers;
- ASP.NET health endpoints;
- remote API;
- remote deployment;
- hot artifact swap;
- automatic retry;
- background reconciliation polling;
- command cancellation;
- HA/failover;
- database checkpoint provider;
- functional-safety certification.

These are host-environment integrations, not semantic control behavior.

## 23. Implementation order

```text
1. allow checkpoint creation while Reconciling
2. ProductionHost contracts/state/fault/health
3. IRecoveryCheckpointStore
4. FileRecoveryCheckpointStore
5. fresh activation
6. recovery activation
7. reconciliation persistence fence
8. hardware ingress + persistence fence
9. runtime run + persistence fence
10. outcome ingress + persistence fence
11. graceful stop
12. M15 acceptance
13. docs synchronization
```

## M22 additive Equipment Operation admission

M22 may add `GanglionProductionHost.SubmitOperation(OperationId, NcsTime, ulong?)` as the Production-owned path for a local Equipment leaf Operation request.

Normative rules:

1. ProductionHost MUST be `Ready`.
2. The request delegates to the lifecycle-control M22 Operation admission path.
3. Unknown/incompatible Operation admission fails before dispatch.
4. After successful admission, ProductionHost MUST persist the ordinary recovery checkpoint before returning caller-visible success.
5. Checkpoint serialization/size/write failure uses the existing fail-stop Production fault boundary.
6. No Safety evaluation or physical dispatch occurs during admission itself; those remain part of the later existing `RunUntilQuiescent` control path.
7. No new checkpoint field, Runtime semantic version, or ProductionHostContract v1 historical-baseline rewrite is introduced.

LocalHost/UI code MUST NOT bypass this Production fence by calling Control/Hosting directly.

## M25 additive Procedure durability fence

M25 may expose bounded Procedure activation/progression through the existing Production Host.

Normative rules:

- `StartProcedure` and `AdvanceProcedure` are legal only while the host is Ready;
- both operations persist the resulting lifecycle recovery checkpoint before caller-visible success returns;
- `DescribeProcedure` is read-only and performs no checkpoint write;
- Procedure invocation continues through the existing runtime -> ActionIntent -> arbitration -> Safety -> dispatch/recovery path;
- a crash after external dispatch but before a newer checkpoint is recovered through the existing M13 `DispatchOrRecover(ActionIntentId)` stale-checkpoint path and MUST NOT create a second external action.
