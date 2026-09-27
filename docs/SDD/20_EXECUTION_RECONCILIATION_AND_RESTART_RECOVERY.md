# Execution Reconciliation and Restart Recovery — M13

**Status:** Implemented normative design — M13 Complete  
**Runtime SemanticVersion:** remains 0.4  
**ActionLifecycleContractVersion:** remains 1  
**Acceptance gate:** `docs/M13_ACCEPTANCE.md`

## 1. Purpose

M12 models external actions that outlive the dispatch call, but its execution ledger is in memory only.

M13 defines restart-safe recovery for that asynchronous lifecycle, including the crash window where a command may already have crossed the external execution boundary even though the latest persisted checkpoint does not contain its receipt.

The governing invariant is:

```text
After restart, Ganglion must never redispatch an ActionIntent
that the external execution boundary may already have accepted.
```

## 2. Recovery strategy

M13 combines three mechanisms:

1. deterministic lifecycle checkpoint persistence;
2. reconciliation of executions already recorded in that checkpoint;
3. idempotent DispatchOrRecover keyed by deterministic ActionIntentId for intents replayed after the checkpoint.

A checkpoint alone is insufficient because it cannot prove what happened after its last durable write.

## 3. Recoverable dispatcher contract

Ganglion.Adapters adds:

```text
IRecoverableActionDispatcher : IActionDispatcher

DispatchOrRecover(ActionIntent authorizedIntent)
  -> ActionDispatchResolution

Reconcile(ActionExecutionReconciliationRequest request)
  -> ActionExecutionReconciliationResult
```

### DispatchOrRecover

The external adapter MUST treat ActionIntentId as an idempotency key within the configured machine/execution namespace.

Result:

```text
ActionDispatchResolution
  Kind = Created | Existing
  Receipt
```

`Created` means this call created a new external execution.

`Existing` means an execution for the same ActionIntentId already existed before this call. No second physical command may be emitted.

Receipt identity/correlation rules remain identical to M12.

### Reconcile

A known execution may be queried after restart.

Request contains:

```text
ExecutionId
Intent
LastStatus?
LastOutcomeTimestamp?
```

Result disposition:

```text
Confirmed
Missing
Ambiguous
```

Confirmed may contain zero or more authoritative ActionOutcome values newer than or equal to already persisted evidence.

Missing means the adapter asserts the execution no longer exists/cannot be found.

Ambiguous means the adapter cannot prove whether the execution exists or what occurred.

Missing and Ambiguous are fail-closed recovery faults for a non-terminal checkpoint execution.

## 4. External atomicity requirement

M13 does not prescribe how a vendor adapter implements idempotency.

A conforming IRecoverableActionDispatcher must ensure its own boundary provides the equivalent of:

```text
lookup ActionIntentId
if found:
    return Existing(existing receipt)
else:
    create command exactly once
    bind ActionIntentId -> ExecutionId durably
    return Created(receipt)
```

If a target device/protocol cannot provide or emulate this guarantee, that adapter cannot claim M13 restart-safe dispatch.

## 5. Recovery checkpoint

Ganglion.Control adds immutable:

```text
ActionLifecycleRecoveryCheckpoint
  RecoveryContractVersion
  RuntimeSessionCheckpoint
  ExecutionLedger[]
  AcceptedOutcomes[]
```

`ExecutionLedger` stores the complete M12 execution entry snapshots.

`AcceptedOutcomes` stores every unique accepted ActionOutcome needed to preserve duplicate-idempotence and validate ledger state after restart.

The runtime checkpoint already binds ArtifactFileDigest, ArtifactVersion, NetworkVersion, runtime state, pending events, and processed generated-spike cursor.

## 6. Checkpoint creation

An Active or Reconciling GanglionLifecycleControlSession may create a recovery checkpoint even while external executions are pending.

M15 extends checkpoint creation to Reconciling so partial reconciliation progress can be durably committed without changing the checkpoint format.

Checkpoint creation:

- has no observer effect;
- performs no external query;
- performs no dispatch;
- does not imply external quiescence.

A Faulted or Stopped lifecycle session cannot create a new recovery checkpoint. Checkpoint creation while Reconciling has no observer effect and performs no external query.

## 7. Checkpoint persistence project

M13 introduces:

```text
src/Ganglion.Recovery/
```

Allowed dependencies:

```text
Ganglion.Recovery
  -> Ganglion.Control
  -> Ganglion.Hosting
  -> Ganglion.Runtime
  -> Ganglion.Core
```

It owns deterministic JSON serialization for ActionLifecycleRecoveryCheckpoint.

It MUST NOT own:

- dispatcher calls;
- safety evaluation;
- runtime stepping;
- hardware/vendor transport;
- database/network storage.

The application chooses where bytes are durably stored.

## 8. Recovery checkpoint serialization

Recovery checkpoint format:

```text
RecoveryCheckpointFormatVersion = 1
```

Serialization uses deterministic compact UTF-8 JSON.

For one checkpoint object:

```text
serialize -> deserialize -> serialize
```

MUST be byte-identical under the same Ganglion version.

The format contains no wall-clock timestamp, machine name, file path, process ID, user, or random identifier.

M13 does not cryptographically sign recovery checkpoint bytes.

## 9. Restore state

Restoring a lifecycle session from a recovery checkpoint always creates:

```text
ControlSessionState.Reconciling
```

even when the checkpoint contains no pending execution.

Before returning the restored object, Ganglion validates:

- RecoveryContractVersion;
- runtime checkpoint identity/version through M10 restore rules;
- unique ExecutionId values;
- unique accepted ActionOutcomeId values;
- every persisted outcome maps to a persisted execution;
- intent/correlation identities;
- legal lifecycle progression;
- entry LastStatus/LastOutcomeTimestamp/Terminal equals reconstructed accepted-outcome history.

Invalid checkpoint data is rejected before recovery can continue.

## 10. Reconciliation barrier

While Reconciling:

- runtime Submit is rejected;
- RunNextTimestamp is rejected;
- RunUntilQuiescent is rejected;
- new dispatch is impossible;
- known ActionOutcome ingress is allowed;
- explicit Reconcile is allowed;
- read-only diagnostics/ledger are allowed.

This creates a hard actuation barrier.

## 11. Reconcile operation

`Reconcile()` queries every non-terminal checkpoint execution in ordinal ExecutionId order exactly once per call.

For each request:

- dispatcher/reconciler exception -> ReconciliationFailure;
- mismatched result identity -> InvalidReconciliationEvidence;
- Missing -> ExecutionMissingDuringReconciliation;
- Ambiguous -> ExecutionAmbiguousDuringReconciliation;
- Confirmed -> process returned outcomes through the same M12 identity/lifecycle/deduplication rules.

Returned outcomes are normalized by:

```text
(LogicalTimestamp, ActionOutcomeId ordinal)
```

before ingress.

If all executions become terminal, session transitions Reconciling -> Active.

If at least one execution remains confirmed but non-terminal, session remains Reconciling and Reconcile returns Pending.

No background polling occurs.

## 12. External outcome ingress during reconciliation

A known execution may receive ActionOutcome through SubmitOutcome while Reconciling.

The same M12 validation applies.

If the accepted outcome makes the final non-terminal execution terminal, the session automatically becomes Active.

Unknown execution ingress during reconciliation remains fail-stop.

## 13. Replay-safe dispatch after restore

After a restored session becomes Active, every later safety-allowed intent uses:

```text
IRecoverableActionDispatcher.DispatchOrRecover(intent)
```

rather than plain Dispatch.

### Created

Create a normal new M12 execution entry and remain Active.

### Existing

Create/adopt the returned execution entry and mark the current runtime intent batch as requiring reconciliation.

The already-produced batch completes deterministically so no intent from that runtime step is silently lost. All selected intents in that batch were already arbitrated together and independently safety-evaluated.

After the current batch completes, transition Active -> Reconciling.

No later runtime timestamp or later intent batch may proceed until every adopted/pending execution is reconciled.

This handles the stale-checkpoint crash window:

```text
checkpoint persisted
 -> intent dispatched externally
 -> process crashes before new checkpoint
 -> old checkpoint restored
 -> runtime deterministically replays same ActionIntentId
 -> DispatchOrRecover returns Existing
 -> no duplicate command
 -> reconcile existing external execution
```

## 14. Fresh sessions

A fresh, never-restored M12 GanglionLifecycleControlSession may continue to use IActionDispatcher exactly as before.

M13 does not change M12 behavior or ActionLifecycleContractVersion.

Restart-safe behavior is only claimed for sessions restored with IRecoverableActionDispatcher and a valid recovery checkpoint.

## 15. Reconciliation outcomes and logical time

Every newly accepted reconciliation ActionOutcome must still satisfy M12 rules:

- identity/correlation match;
- legal lifecycle transition;
- per-execution timestamp monotonicity;
- LogicalTimestamp strictly greater than restored RuntimeSession.CurrentTime.

Ganglion does not retimestamp external evidence.

If an integration cannot map recovered device evidence to valid logical time, it must fail reconciliation rather than guess.

## 16. Recovery faults

M13 extends lifecycle control fault kinds with:

```text
InvalidRecoveryCheckpoint
ReconciliationFailure
InvalidReconciliationEvidence
ExecutionMissingDuringReconciliation
ExecutionAmbiguousDuringReconciliation
```

All are fail-stop.

Fault identity never incorporates arbitrary exception text.

## 17. Reconciliation result

Conceptual immutable result:

```text
ActionLifecycleReconciliationResult
  Status = Completed | Pending | Faulted
  QueriedExecutionIds[]
  AcceptedOutcomes[]
  FeedbackInputs[]
  Fault?
```

Collections are deterministic and ordered.

## 18. Persistence responsibility

Ganglion.Recovery provides deterministic bytes, not durable storage guarantees.

The embedding application is responsible for atomic/durable file/database replacement.

A future Production Host milestone will define when checkpoints are persisted during service operation.

## 19. Safety boundary

Recovery never reuses a historical SafetyDecision to authorize a new command.

A replayed ActionIntent that has no existing external execution and therefore needs a Created dispatch still receives current explicit Safety Kernel evaluation immediately before DispatchOrRecover.

Existing external execution adoption does not create a new actuation, so it is reconciled rather than re-authorized as a new command.

## 20. Determinism

Given identical:

- validated artifact;
- recovery checkpoint;
- injected Safety Kernel/arbiter;
- deterministic recoverable-dispatcher responses;
- reconciliation results;
- external outcome ingress;
- caller operation sequence;

the restored lifecycle session produces identical normative runtime/ledger/feedback/fault evidence.

Storage timing and external physical side effects are outside the deterministic semantic model.

## 21. Versioning

M13 introduces:

```text
RecoveryContractVersion = "1"
RecoveryCheckpointFormatVersion = 1
```

Unchanged:

```text
Runtime SemanticVersion = 0.4
RuntimeSessionContractVersion = 1
ControlSessionContractVersion = 1
ActionLifecycleContractVersion = 1
CLI = 1.1.0
CompilerVersion = 1.2.0
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
```

## 22. Non-scope

M13 does not implement:

- automatic checkpoint scheduling;
- database/file durability policy;
- vendor-specific reconciler;
- background polling;
- command cancellation;
- timeout/retry policy;
- failover between hosts;
- distributed consensus;
- remote deployment;
- hardware driver packages;
- functional-safety certification.

## 23. Implementation order

```text
1. IRecoverableActionDispatcher contracts
2. ControlSessionState.Reconciling
3. lifecycle recovery checkpoint contract
4. checkpoint creation
5. restore validation/reconstruction
6. reconciliation barrier
7. known-execution Reconcile
8. SubmitOutcome during reconciliation
9. replay-safe DispatchOrRecover path
10. Ganglion.Recovery deterministic serializer
11. M13 acceptance tests
12. docs synchronization
```

## M22 additive leaf-Operation admission

M22 may expose the already-defined M21 leaf Operation admission through `GanglionLifecycleControlSession`.

Normative rules:

- admission is permitted only while `ControlSessionState.Active`;
- admission is rejected while Reconciling, Faulted, or Stopped;
- the lifecycle session delegates to the existing hosted `SubmitOperation(OperationId, NcsTime, correlation?)`;
- `CorrelationSequence` remains context only and never defines OperationInvocation identity;
- the resulting root Spike is part of the ordinary RuntimeSession checkpoint;
- M22 adds no Operation-invocation persistence table or new recovery-checkpoint field;
- restored execution continues to derive deterministic next identities from existing Runtime state.

This is an additive post-v1 control surface and does not change RecoveryContractVersion 1 or the frozen v1.0.0 matrix.

## M25 additive Procedure checkpoint state

M25 may extend `RuntimeSessionCheckpoint` with an optional Procedure runtime checkpoint owned by `Ganglion.Hosting`.

Normative rules:

- the additive state contains the activated `ProcedureInstanceId` set and the current `ProcedureInstanceSnapshot` when present;
- the snapshot preserves current step index, wait deadline, last `OperationInvocationId`, state, and terminal result;
- restore validates Procedure identity and state against the active artifact before the lifecycle session may leave the reconciliation barrier;
- checkpoints that predate M25 and omit Procedure state remain valid and restore with no active Procedure occurrence;
- `RecoveryContractVersion`, `RecoveryCheckpointFormatVersion`, `RuntimeSessionContractVersion`, and Runtime `SemanticVersion` remain unchanged because the field is optional and additive;
- stale-checkpoint replay continues to rely on deterministic Runtime replay plus `DispatchOrRecover(ActionIntentId)`; Procedure state MUST NOT introduce a second dispatch-idempotency mechanism;
- recovery ambiguity remains fail closed and Procedure progression MUST NOT advance while the lifecycle session is Reconciling.
