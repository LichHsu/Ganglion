# RN-022 — Dispatch-Anchored Response Deadline and Outcome Classification

**Status:** Concluded — first physical-response deadline opens on validated dispatch evidence and closes on declared Condition satisfaction, not lifecycle completion  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> For `Enable Vacuum -> require VacuumEstablished within 1500 ms`, what exact event starts the deadline, what evidence closes it successfully, and how are pre-dispatch failure, lifecycle failure, unknown observations, and true timeout distinguished?

RN-021 separated causal Procedure progression from observational Control Contract semantics. RN-022 fixes the first bounded-response semantics shared by both layers.

---

## 2. Existing Ganglion Action Boundary

The current asynchronous action lifecycle already separates:

~~~text
ActionIntent produced
-> Arbitration
-> Safety
-> ActionDispatchReceipt
-> external pending execution
-> ActionOutcome Accepted / Started / Completed / Failed / Cancelled
~~~

M12 explicitly defines dispatch as:

> the authorized intent has been handed to the external execution boundary.

It also explicitly states that dispatch does not mean:

~~~text
Accepted
Started
Completed
~~~

Arbitration-rejected and Safety-denied intents create no pending execution.

This gives Ganglion a natural boundary between:

~~~text
pre-execution control decision
and
external physical-response interval
~~~

---

## 3. First Canonical Deadline Anchor — ActionDispatched

For the first physical-response obligation:

~~~text
ChuckVacuum.Enable
-> VacuumEstablished within 1500 ms
~~~

the canonical start anchor is:

~~~text
validated ActionDispatched / ActionDispatchReceipt
~~~

not:

~~~text
Operation invocation
ActionIntentProduced
Arbitration Selected
Safety Allowed
ActionOutcome Accepted
ActionOutcome Started
~~~

### Why not request / ActionIntent?

Those events occur before arbitration and Safety.

Starting the physical-response clock there would mix:

~~~text
controller authority/admission delay
+ physical/external response delay
~~~

and would incorrectly turn rejection or Safety denial into an equipment-response timeout.

### Why not Safety Allowed?

`Allowed` authorizes dispatch but does not prove the command crossed the external execution boundary.

A dispatch failure may still occur.

### Why not Accepted / Started?

Those events are external lifecycle evidence after dispatch.

Starting there would exclude command-transport/acceptance/start latency from the response obligation.

Therefore validated dispatch is the first precise boundary after which Ganglion can say:

> the command was handed to the external execution boundary and the physical-response obligation may now run.

---

## 4. Deadline Time Domain

The first canonical RFC-003 deadline is defined over:

~~~text
Ganglion logical time / NcsTime
~~~

matching current Runtime and M19 `EventuallyAfter(... maxLogicalNanoseconds)` semantics.

Conceptually:

~~~text
T_deadline = T_dispatch + 1500 ms
~~~

This does **not** by itself prove:

~~~text
1500 ms of trusted physical wall-clock elapsed time
~~~

If a product requirement is a physical real-time response deadline, the deployment must provide a trusted mapping/evidence relationship between Ganglion logical time and physical elapsed time. That belongs to the physical timing/evidence boundary, not to RFC-003 syntax alone.

Timed-automata practice similarly ties bounded behavior to explicit transition/clock semantics rather than an implicit notion of elapsed time.

---

## 5. Success Evidence — Condition Satisfaction

The deadline closes successfully when the declared RFC-002 Condition is satisfied under its accepted evidence semantics.

For this target:

~~~text
success = VacuumEstablished satisfied
~~~

not:

~~~text
ActionOutcome.Accepted
ActionOutcome.Started
ActionOutcome.Completed
~~~

Lifecycle outcomes describe the external execution lifecycle.

They are not automatically proof of the Equipment Condition.

This preserves:

~~~text
Requested Operation != Confirmed Effect
Action lifecycle completion != declared physical/equipment Condition
~~~

A future Equipment definition may explicitly map a trustworthy outcome to a Condition, but RN-022 does not infer that relationship.

---

## 6. Already-Satisfied Condition

A bounded `await Condition within D` is a condition-satisfaction obligation, not an actual-causality claim.

Therefore if the Condition is already validly satisfied at the dispatch boundary, the wait may complete immediately unless the model explicitly requires:

~~~text
fresh observation after dispatch
state transition after dispatch
or operation-caused effect
~~~

Those are stronger semantics and must be declared separately.

RN-022 does not infer:

~~~text
Operation caused Condition
~~~

from temporal ordering alone.

---

## 7. Procedure Classification Before Dispatch

The physical-response deadline does not open unless validated dispatch occurs.

### Arbitration rejection

~~~text
ActionIntent
-> RejectedByArbitration
~~~

Procedure result:

~~~text
OperationRejected
~~~

not timeout.

No physical-response obligation was opened.

### Safety denial

~~~text
Selected
-> Safety Denied
~~~

Procedure result:

~~~text
OperationDenied
~~~

not timeout.

No physical-response obligation was opened.

### Dispatch failure

~~~text
Allowed
-> dispatcher fault / invalid receipt
~~~

Procedure result:

~~~text
DispatchFault / DispatchIndeterminate
~~~

not timeout.

M12 already warns that a dispatcher exception may be unable to prove whether the command crossed the external boundary.

Therefore RFC-003 must not manufacture a normal response timer from ambiguous dispatch evidence.

Reconciliation/effect authority remains a separate concern.

---

## 8. Procedure Classification After Dispatch

Once validated dispatch exists, the bounded Condition wait is open.

### Condition satisfied before deadline

~~~text
Procedure result = AwaitSatisfied
progress to next step
~~~

### ActionOutcome Accepted / Started

~~~text
deadline remains open
~~~

These statuses neither satisfy nor fail the Condition wait.

### ActionOutcome Completed without Condition satisfaction

~~~text
deadline remains open
~~~

`Completed` is not automatically `VacuumEstablished`.

### ActionOutcome Failed / Cancelled

For first Procedure semantics:

~~~text
Procedure result = OperationFailed / OperationCancelled
~~~

The procedure may terminate this step early instead of waiting uselessly for its normal success progression.

This is distinct from `DeadlineExpired`.

Retry/compensation behavior remains deferred.

### Deadline expires before Condition satisfaction

~~~text
Procedure result = DeadlineExpired
~~~

This is the first canonical true timeout.

---

## 9. Unknown / Bad / Stale Condition Evidence

RFC-002 established that controller-known state is not physical truth and that Unknown/Bad evidence must not silently become false.

For bounded Procedure progression:

~~~text
Condition Satisfied
    -> success

Condition explicitly Unsatisfied
    -> keep waiting until deadline

Condition Unknown / Bad / stale-under-declared-validity
    -> keep waiting but preserve epistemic reason
~~~

If the deadline expires while the Condition remains unresolved due to explicit Unknown/Bad/stale evidence:

~~~text
Procedure result
    = DeadlineExpired
      with terminal condition knowledge = Unknown/Bad/Stale
~~~

rather than pretending the controller proved the physical condition false.

This distinction is diagnostic information.

---

## 10. Missing Evidence Is Not the Same as Unknown

Two cases must remain separate.

### Semantic Unknown

The system retained evidence that the observation/Condition quality was Unknown/Bad/stale.

The history is complete enough to conclude:

~~~text
the required Condition was not known satisfied by the deadline
~~~

### Evidence Gap

The selected evidence surface is missing required records, is truncated, or cannot establish whether dispatch/Condition satisfaction occurred.

Then the Contract result is:

~~~text
Partial / Unavailable
~~~

not a violation inferred from absence.

This preserves RFC-001/RFC-006 evidence-frontier semantics.

---

## 11. Independent Contract Semantics

For the first canonical bounded response Contract:

~~~text
after Dispatch(Operation O),
Condition C must be satisfied within D logical time
~~~

the obligation opens only on validated dispatch evidence.

Possible results:

~~~text
NotTriggered
Satisfied
ViolatedDeadline
Partial(frontier)
Unavailable
Invalid / Contradictory
~~~

### Rejection / Safety denial

If the contract is specifically dispatch-triggered:

~~~text
NotTriggered
~~~

because no physical-response obligation opened.

A separate contract may require that a requested Operation eventually be dispatched; that is a different obligation.

### Dispatch failure / ambiguous dispatch

If evidence cannot establish a valid dispatch boundary:

~~~text
Partial / Unavailable
~~~

for the physical-response contract, with the dispatch fault preserved as related evidence.

Do not report `Satisfied` merely because no trigger is visible when an expected dispatch path ended ambiguously.

### Failed / Cancelled ActionOutcome

A pure dispatch-to-Condition response Contract remains open until:

~~~text
Condition satisfaction
or deadline
~~~

unless the Contract explicitly declares lifecycle failure/cancellation as an immediate violation condition.

This is intentionally different from Procedure behavior, which may terminate early on Failed/Cancelled.

---

## 12. Correlation Scope

The obligation must be scoped to one Procedure/Operation instance rather than all Vacuum activity globally.

Minimum conceptual chain:

~~~text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecutionId after dispatch
-> related Condition evidence
~~~

Existing `CorrelationSequence` is useful execution context but RN-022 does not promote it to a universal Equipment/Procedure instance identity.

Exact cross-evidence correlation remains a later RFC-003/RFC-007 design question.

---

## 13. Result Matrix

~~~text
Event / evidence                         Procedure                     Dispatch->Condition Contract
------------------------------------------------------------------------------------------------
Arbitration rejected                    OperationRejected             NotTriggered
Safety denied                           OperationDenied               NotTriggered
Dispatch fault, boundary uncertain      DispatchFault/Indeterminate   Partial / Unavailable
Valid dispatch                          open bounded wait             obligation opens
Outcome Accepted                        keep waiting                  obligation remains open
Outcome Started                         keep waiting                  obligation remains open
Outcome Completed only                  keep waiting                  obligation remains open
Outcome Failed                          OperationFailed               remains open unless specified
Outcome Cancelled                       OperationCancelled            remains open unless specified
Condition satisfied <= deadline         AwaitSatisfied / progress     Satisfied
Explicit Unknown/Bad until deadline     DeadlineExpired + epistemic   ViolatedDeadline*
Missing/truncated evidence              evidence-frontier result      Partial / Unavailable
No Condition satisfaction by deadline   DeadlineExpired               ViolatedDeadline
~~~

`*` Contract violation here means the requirement 'Condition must be known satisfied by deadline' was not met under complete evidence. It does not assert that the physical condition was false.

---

## 14. Why Dispatch Is the Right First Anchor

Dispatch creates a clean semantic partition:

~~~text
before dispatch
    controller arbitration / Safety / integration authority

after dispatch
    external execution / physical response interval
~~~

This makes diagnostics actionable.

For example:

~~~text
Vacuum never started because Safety denied Enable
~~~

is categorically different from:

~~~text
Vacuum Enable was dispatched, but VacuumEstablished
was not known satisfied within 1500 ms
~~~

Collapsing both into `VacuumTimeout` would destroy this distinction.

---

## 15. Conclusion

**Hypothesis result: SUPPORTED.**

The first canonical physical-response deadline is:

~~~text
anchor
    validated ActionDispatched

target
    declared RFC-002 Condition satisfied

time domain
    Ganglion logical time

pre-dispatch rejection/denial/fault
    not response timeout

post-dispatch lifecycle Accepted/Started/Completed
    not Condition satisfaction unless explicitly mapped

true timeout
    valid dispatch occurred
    + deadline elapsed
    + Condition was not satisfied
~~~

Procedure and Contract use this same anchor/target semantics but classify non-success differently according to their authority.

No source syntax, timer implementation, Runtime/log change, physical-clock claim, retry policy, or Safety change is authorized.

---

## 16. Next RFC-003 Research Question

The next narrow question is:

> What is the minimum Condition truth/validity model needed by Procedure and Contract evaluation — especially Satisfied / Unsatisfied / Unknown, freshness/staleness, and level versus event conditions — without reintroducing mutable physical-world `State`?

This is needed before broader operator semantics because `await C`, `before`, `until`, and deadline evaluation all depend on what it means for a Condition to hold at a boundary.

---

## 17. Reopening Conditions

Reopen RN-022 if a target equipment requirement explicitly defines response time from request, authorization, Accepted, or Started rather than dispatch; if deployment evidence cannot provide a trustworthy dispatch anchor; if physical-time requirements require a different trusted clock model; or if a representative operation's success is normatively defined by ActionOutcome rather than an Equipment Condition.

Do not reopen merely because different products choose different deadline anchors; those should be explicit contract choices rather than implicit reinterpretation.