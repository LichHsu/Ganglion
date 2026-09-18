# ADR-017: Separate Action Dispatch from Action Outcome Delivery

**Status:** Accepted

## Decision

Add an asynchronous action-lifecycle path where command dispatch and lifecycle outcome delivery are separate operations.

`IActionDispatcher.Dispatch` returns only a stable ActionDispatchReceipt.

Physical lifecycle evidence arrives later through `SubmitOutcome(ActionOutcome)` and is validated against an in-memory execution ledger.

The existing synchronous `IActionExecutor` and M11 `GanglionControlSession` remain supported and unchanged.

## Rationale

Real industrial actions frequently outlive the software call that starts them. A motion command may be accepted now, start later, and complete or fail much later.

Returning future completion records from one synchronous Execute call is convenient for simulation but conflates command dispatch with external evidence.

Separating the two allows Ganglion to:

- remain caller-driven and deterministic;
- model in-flight work explicitly;
- accept real adapter callbacks/poll results later;
- deduplicate repeated external notifications;
- prepare for restart/reconciliation without inventing it prematurely.

## Consequences

- ActionLifecycleContractVersion begins at 1.
- Runtime and existing control contract versions do not change.
- Pending external executions do not prevent runtime quiescence.
- Exact duplicate outcomes are idempotent.
- Persistence, reconnect reconciliation, cancellation, and timeout policy remain later milestones.
