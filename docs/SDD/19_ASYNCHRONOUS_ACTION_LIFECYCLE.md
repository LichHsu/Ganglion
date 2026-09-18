# Asynchronous Action Lifecycle — M12

**Status:** Implemented normative design — M12 Complete  
**Runtime SemanticVersion:** remains 0.4  
**RuntimeSessionContractVersion:** remains 1  
**ControlSessionContractVersion:** remains 1  
**Acceptance gate:** `docs/M12_ACCEPTANCE.md`

## 1. Purpose

M11 proves deterministic safety-gated control composition, but its `IActionExecutor.Execute` contract is synchronous and may return future outcomes immediately.

That model is useful for simulation and simple integrations but is not sufficient for real machine actions that remain in flight after command dispatch.

M12 adds an asynchronous lifecycle path without removing the M11 synchronous path:

```text
ActionIntent
 -> arbitration
 -> Safety Kernel
 -> IActionDispatcher.Dispatch
 -> ActionDispatchReceipt
 -> pending execution

... later, from external integration ...

ActionOutcome
 -> SubmitOutcome
 -> lifecycle validation
 -> OutcomeFeedbackAdapter
 -> SemanticInput
 -> RuntimeSession
```

## 2. Scope and compatibility

M12 is additive.

Existing contracts remain valid:

- `IActionExecutor` remains unchanged;
- `GanglionControlSession` remains ControlSessionContractVersion 1;
- Runtime SemanticVersion remains 0.4;
- M1-M11 behavior remains unchanged.

M12 adds new contracts in Ganglion.Adapters and one new lifecycle-oriented control session in Ganglion.Control.

## 3. New dispatch contract

Ganglion.Adapters adds:

```text
ActionDispatchReceipt
  ExecutionId
  IntentId
  CorrelationSequence

IActionDispatcher
  Dispatch(ActionIntent authorizedIntent)
    -> ActionDispatchReceipt
```

Dispatch means the authorized intent has been handed to the external execution boundary.

It does NOT mean the physical action is Accepted, Started, or Completed.

Those lifecycle facts arrive later as ActionOutcome.

A valid receipt MUST have:

- non-empty ExecutionId;
- IntentId equal to the dispatched ActionIntent;
- CorrelationSequence equal to the ActionIntent;
- ExecutionId not previously used by another intent in the same lifecycle-control session.

## 4. Lifecycle control session

Ganglion.Control adds `GanglionLifecycleControlSession`.

It owns one private GanglionRuntimeSession and composes:

```text
RuntimeSession
 -> ActionIntent batch
 -> IActionArbiter
 -> ISafetyKernel
 -> IActionDispatcher
```

It reuses the same arbitration and safety ordering as M11.

It MUST NOT depend on Ganglion.Simulation or hardware/vendor packages.

## 5. Runtime control flow

`Submit(SemanticInput)` and caller-driven runtime stepping follow M10/M11 rules.

For each runtime timestamp:

1. process one RuntimeSession timestamp;
2. arbitrate the complete NewActionIntents batch once;
3. evaluate each selected intent with the caller-supplied SafetyContextSnapshot;
4. dispatch only Allowed intents;
5. validate/store each ActionDispatchReceipt;
6. do not synthesize any ActionOutcome.

A denied or arbitration-rejected intent creates no pending execution.

## 6. Runtime quiescence vs external pending work

Runtime quiescence and action completion are distinct.

`RunUntilQuiescent` stops when the RuntimeSession has no scheduled logical work, even if one or more dispatched executions are still pending externally.

Pending execution count MUST NOT cause a busy loop or wall-clock wait.

External outcome ingress is a separate caller action.

## 7. Execution ledger

The lifecycle control session maintains an in-memory deterministic execution ledger.

Conceptual entry:

```text
ActionExecutionEntry
  ExecutionId
  Intent
  LastStatus?
  LastOutcomeTimestamp?
  Terminal
```

ExecutionId is the stable key.

The ledger is read-only to callers.

M12 does not persist it to disk.

## 8. Outcome ingress

Caller submits external lifecycle evidence through:

```text
SubmitOutcome(ActionOutcome outcome)
  -> ActionOutcomeIngressResult
```

The session MUST be Active.

Before feedback, the outcome MUST satisfy:

- non-empty ActionOutcomeId;
- defined ActionOutcomeStatus;
- known ExecutionId;
- IntentId equals the ledger intent;
- CorrelationSequence equals the ledger intent;
- LogicalTimestamp is strictly greater than the RuntimeSession committed logical time;
- lifecycle transition is legal;
- ActionOutcomeId has not previously been used with different content.

No outcome may mutate RuntimeSession directly.

## 9. Lifecycle transitions

M12 allows omitted intermediate notifications while preserving monotonic lifecycle.

Legal transitions:

```text
none -> Accepted
none -> Started
none -> Completed | Failed | Cancelled

Accepted -> Started
Accepted -> Completed | Failed | Cancelled

Started -> Completed | Failed | Cancelled
```

Terminal statuses:

```text
Completed
Failed
Cancelled
```

After a terminal status, no new non-duplicate outcome is legal for that ExecutionId.

Accepted after Started is illegal.

Started after Started is illegal unless it is the exact duplicate event described below.

## 10. Outcome timestamp ordering

For one ExecutionId, each new non-duplicate outcome MUST have:

```text
LogicalTimestamp >= previous accepted outcome LogicalTimestamp
```

Equal logical timestamps are allowed when lifecycle order is still legal.

Every outcome must additionally be strictly later than the RuntimeSession's already committed logical time so feedback can enter through M10 without retimestamping.

## 11. Duplicate outcome idempotence

External delivery may repeat evidence.

M12 defines:

- same ActionOutcomeId + value-equal ActionOutcome -> DuplicateIgnored;
- same ActionOutcomeId + different content -> control fault.

DuplicateIgnored MUST NOT:

- advance lifecycle state;
- create duplicate history;
- create duplicate SemanticInput feedback;
- change runtime state.

## 12. Outcome feedback

After a new valid outcome is accepted into the ledger:

1. record it exactly once;
2. pass it to OutcomeFeedbackAdapter.Encode;
3. if encoding returns SemanticInput, submit through the owned RuntimeSession;
4. return the accepted outcome/feedback evidence.

Feedback admission failures are fail-stop control faults and are never retried implicitly.

## 13. Outcome ingress result

Conceptual result:

```text
ActionOutcomeIngressResult
  Status = Accepted | DuplicateIgnored | Faulted
  ExecutionId
  Outcome?
  FeedbackInput?
  ControlFault?
```

The result is deterministic for valid deterministic input history.

## 14. Lifecycle control faults

M12 uses stable fault kinds separate from Runtime SemanticFault:

```text
RuntimeFault
ArbitrationFailure
SafetyEvaluationFailure
DispatchFailure
InvalidDispatchReceipt
UnknownExecution
InvalidActionOutcome
ConflictingDuplicateOutcome
FeedbackFailure
ControlCycleLimitExceeded
```

Arbitrary exception messages are diagnostic detail only and do not form normative fault identity.

Any non-runtime M12 fault is fail-stop. No automatic retry occurs.

## 15. Dispatch exception behavior

If IActionDispatcher.Dispatch throws:

- the lifecycle control session becomes Faulted with DispatchFailure;
- no execution entry is created;
- no retry occurs.

A physical integration that cannot determine whether the command crossed its boundary requires later reconciliation semantics; M12 does not guess.

## 16. Safety behavior

Safety remains immediately before dispatch.

The lifecycle control session MUST NOT:

- dispatch arbitration-rejected intents;
- dispatch denied intents;
- infer missing safety context;
- extend stale safety context;
- cache a previous Allow decision for a later intent.

Each selected ActionIntent receives exactly one Safety evaluation for that control step.

## 17. Stop behavior

Stop is terminal and non-actuating.

Stop does not cancel pending executions, synthesize Cancelled outcomes, or dispatch new commands.

Pending ledger entries remain inspectable after Stop.

Actual external cancellation requires a future explicit contract.

## 18. Determinism

Given identical:

- validated artifact;
- SemanticInput history;
- caller run-operation sequence;
- safety snapshots;
- deterministic arbiter and Safety Kernel;
- deterministic dispatcher receipts;
- submitted ActionOutcome sequence;
- feedback binding;

the lifecycle control session produces identical normative ledger state, control evidence, feedback inputs, runtime state, and faults.

No wall clock or thread scheduling participates.

## 19. Versioning

M12 introduces:

```text
ActionLifecycleContractVersion = "1"
```

Unchanged:

```text
Runtime SemanticVersion = 0.4
RuntimeSessionContractVersion = 1
ControlSessionContractVersion = 1
CLI = 1.1.0
CompilerVersion = 1.2.0
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
```

## 20. Non-scope

M12 does not implement:

- persistence of the execution ledger;
- restart/reconnect reconciliation;
- querying physical device state;
- cancellation commands;
- timeout policy for external actions;
- automatic retry;
- vendor drivers;
- background polling;
- asynchronous .NET task scheduling requirements;
- remote deployment;
- functional-safety certification.

Those require explicit later contracts.

## 21. Implementation order

```text
1. IActionDispatcher + ActionDispatchReceipt
2. lifecycle ledger contracts
3. GanglionLifecycleControlSession
4. M11-equivalent arbitration/safety gate
5. receipt validation
6. SubmitOutcome validation/state machine
7. duplicate idempotence
8. feedback admission
9. quiescence behavior with pending executions
10. M12 acceptance tests
11. docs synchronization
```
