# M12 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/19_ASYNCHRONOUS_ACTION_LIFECYCLE.md`

## M12-A — Allowed intent dispatches once

A selected, safety-allowed ActionIntent MUST call IActionDispatcher.Dispatch exactly once and create one pending execution entry from the valid receipt.

No ActionOutcome is synthesized.

## M12-B — Safety denial does not dispatch

Denied or missing/stale-context intents MUST create SafetyDecision evidence but no dispatcher invocation and no execution entry.

## M12-C — Resource rejection does not dispatch

Two same-time intents conflict on one exclusive resource.

Only the selected/allowed intent may dispatch.

## M12-D — Runtime can quiesce with pending execution

After a valid dispatch, RunUntilQuiescent MUST return while the execution remains pending if no runtime events are scheduled.

It MUST NOT poll, sleep, or wait for external completion.

## M12-E — Accepted outcome ingress

Submit a valid Accepted outcome for a known execution.

It MUST advance ledger status to Accepted, record the outcome once, and emit configured Accepted feedback through SemanticInput.

## M12-F — Started then Completed lifecycle

Accepted -> Started -> Completed outcomes with valid identity/correlation/timestamps MUST be accepted in order.

Completed marks the execution terminal.

## M12-G — Intermediate statuses may be omitted

A first outcome of Started or a terminal status MUST be legal.

The ledger reflects the supplied evidence without synthesizing missing states.

## M12-H — Unknown execution faults

Submit an outcome whose ExecutionId was never dispatched.

The session MUST fail-stop with UnknownExecution and produce no feedback.

## M12-I — Intent/correlation mismatch faults

Known ExecutionId with wrong IntentId or CorrelationSequence MUST fail-stop with InvalidActionOutcome.

## M12-J — Illegal lifecycle regression faults

Examples such as Started -> Accepted or terminal -> new non-duplicate status MUST fail-stop with InvalidActionOutcome.

## M12-K — Non-future runtime timestamp faults

An outcome whose LogicalTimestamp is less than or equal to the RuntimeSession committed time MUST fail-stop before feedback admission.

## M12-L — Per-execution timestamp regression faults

A new outcome earlier than the previous accepted outcome for that execution MUST fail-stop.

## M12-M — Exact duplicate is idempotent

Submitting the exact same ActionOutcome twice MUST return DuplicateIgnored on the second call.

There MUST be no duplicate history, feedback, or runtime input.

## M12-N — Conflicting duplicate faults

Reuse one ActionOutcomeId with different content.

The session MUST fail-stop with ConflictingDuplicateOutcome.

## M12-O — Invalid dispatch receipt faults

Dispatcher returns empty/reused ExecutionId or mismatched IntentId/correlation.

The session MUST fail-stop with InvalidDispatchReceipt.

## M12-P — Multiple executions remain independent

Two allowed intents with different execution IDs may remain pending concurrently.

Outcomes for one execution MUST NOT alter lifecycle state of the other.

## M12-Q — Feedback re-enters normal runtime semantics

Accepted lifecycle feedback is scheduled through RuntimeSession as SemanticInput and processed only by later caller-driven runtime stepping.

## M12-R — Stop does not cancel or fabricate outcomes

Stopping a session with pending execution entries MUST preserve them as read-only evidence and MUST NOT synthesize Cancelled or call a cancellation API.

## M12-S — Determinism

Two sessions with identical artifact/input/safety/dispatch receipts/outcome ingress sequence MUST produce identical execution ledger, histories, feedback, runtime state, and faults.

## M12-T — Dependency/version/regression gate

ActionLifecycleContractVersion MUST be 1.

Runtime remains 0.4; RuntimeSessionContractVersion and ControlSessionContractVersion remain 1.

The asynchronous lifecycle path MUST NOT require Ganglion.Simulation or vendor/hardware packages.

M1-M11 regressions and deployment CLI smoke remain green.

## Exit criteria

M12 is complete only when M12-A through M12-T pass, full CI is green, and README/ROADMAP/SDD/ADR reflect the implemented asynchronous action-lifecycle boundary.
