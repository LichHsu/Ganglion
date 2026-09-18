# M13 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/20_EXECUTION_RECONCILIATION_AND_RESTART_RECOVERY.md`

## M13-A — Recovery checkpoint round trip

Create an Active M12 lifecycle session with at least one pending execution.

Create ActionLifecycleRecoveryCheckpoint.

Serialize -> deserialize -> serialize through Ganglion.Recovery MUST be byte-identical and preserve runtime checkpoint, execution ledger, and accepted-outcome identity.

## M13-B — Restore always enters reconciliation barrier

Restore a valid checkpoint.

State MUST be Reconciling.

Submit/run operations MUST be rejected before reconciliation completion and no dispatcher call may occur.

## M13-C — Terminal-only checkpoint reconciles immediately

Restore a checkpoint whose execution ledger contains only terminal executions.

One Reconcile call MUST return Completed and transition to Active without external query.

## M13-D — Confirmed pending execution remains blocked

Reconciler confirms a pending execution but returns no terminal evidence.

Reconcile MUST return Pending and session MUST remain Reconciling.

## M13-E — Reconciliation terminal outcome activates session

Reconciler returns valid terminal outcome evidence for the final pending execution.

Outcome/feedback MUST be accepted exactly once and session MUST transition to Active.

## M13-F — Missing execution fails closed

A pending checkpoint execution reconciles as Missing.

Session MUST Fault with ExecutionMissingDuringReconciliation and never dispatch.

## M13-G — Ambiguous execution fails closed

A pending execution reconciles as Ambiguous.

Session MUST Fault with ExecutionAmbiguousDuringReconciliation.

## M13-H — Invalid reconciliation evidence faults

Result execution identity mismatch or invalid lifecycle/timestamp evidence MUST Fault with InvalidReconciliationEvidence or the existing InvalidActionOutcome class as specified by implementation mapping.

No invalid feedback may enter runtime.

## M13-I — External outcome may complete reconciliation

While Reconciling, SubmitOutcome for a known pending execution is allowed.

A valid terminal outcome for the final pending execution MUST activate the session.

Unknown execution still faults.

## M13-J — Stale-checkpoint replay does not redispatch

Restore a checkpoint from before one deterministic ActionIntent was externally dispatched.

After reconciliation barrier completes, replay the runtime so the same ActionIntentId appears again.

DispatchOrRecover returns Existing.

The external create count MUST remain unchanged; session adopts the existing ExecutionId and re-enters Reconciling.

## M13-K — Existing replay must reconcile before more actuation

After DispatchOrRecover returns Existing, a later runtime step/dispatch MUST be blocked until the adopted execution is reconciled terminal.

## M13-L — Safe new dispatch after restore

For a post-restore ActionIntent whose idempotency key does not exist externally, current Safety evaluation allows it and DispatchOrRecover returns Created.

Exactly one external execution is created.

## M13-M — Historical duplicate outcome remains idempotent

Checkpoint contains an accepted ActionOutcome.

After restore, receiving the same ActionOutcomeId with value-equal content MUST be DuplicateIgnored and produce no second feedback.

## M13-N — Conflicting historical duplicate faults

Checkpoint contains an accepted ActionOutcome.

After restore, same ID with different content MUST fail-stop with ConflictingDuplicateOutcome.

## M13-O — Checkpoint tampering is rejected

Restore MUST reject duplicate ExecutionId, duplicate conflicting ActionOutcomeId, outcome-to-unknown-execution, entry/history mismatch, wrong RecoveryContractVersion, or mismatched runtime/artifact identity before reconciliation starts.

## M13-P — Reconcile query order deterministic

Multiple pending executions MUST be queried in ordinal ExecutionId order independent of dictionary/source insertion order.

## M13-Q — Reconcile has no background polling

A Confirmed pending result leaves the session Reconciling until the caller explicitly invokes Reconcile again or submits outcome evidence.

No Task.Delay/Thread.Sleep/background timer is permitted.

## M13-R — Reconciliation feedback uses normal runtime input

Recovered ActionOutcome feedback MUST enter the restored RuntimeSession only through SemanticInput.

Runtime logical time does not advance until the caller later runs the session after reconciliation completes.

## M13-S — Recovery determinism

Two restores from byte-identical checkpoint/artifact with identical reconciler responses and caller actions MUST produce equivalent reconciliation results, ledger, feedback, runtime state, and faults.

## M13-T — Dependency/version/regression gate

RecoveryContractVersion MUST be 1 and RecoveryCheckpointFormatVersion MUST be 1.

Runtime remains 0.4; RuntimeSession, ControlSession, and ActionLifecycle contract versions remain 1.

Ganglion.Recovery MUST NOT depend on Safety, Simulation, CLI, vendor/hardware, or network/database providers.

M1-M12 tests and deployment CLI smoke remain green.

## Exit criteria

M13 is complete only when M13-A through M13-T pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the restart-safe reconciliation contract.
