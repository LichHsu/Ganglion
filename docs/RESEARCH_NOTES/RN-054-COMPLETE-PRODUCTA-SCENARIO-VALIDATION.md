# RN-054 — Complete ProductA Recipe / Job / Commissioning / Alarm Scenario Validation

**Status:** Concluded — one end-to-end product scenario fits RN-049 through RN-053 without adding a second execution model or new semantic primitive  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Purpose

> Validate one complete recipe + Job + recovery + commissioning/Teach + Alarm scenario using only already-accepted RFC-002/003/005/007 and RN-049 through RN-053 semantics.

---

## 2. Product / Machine Context

Stable machine semantics:

~~~text
Equipment Definition D1
Machine Semantic Configuration C1
Deployment Binding B1
Safety Policy S1
~~~

ProductA parameter set:

~~~text
ProductParameterSet P1
    TransferTarget = ProcessA
    LotQuantity = 1
~~~

These are assumed I4 Job/invocation bindings declared by D1.

Changing P1 values within their declared domains does not redefine D1.

---

## 3. Recipe Selection / Job Admission

Product service holds:

~~~text
recipe catalog
Job queue
operator UI state
~~~

as P1 product state.

Operator/scheduler selects ProductA P1.

Explicit admission creates:

~~~text
JobExecution J1
    context = D1 + C1 + B1 + P1
    top-level Procedure = Transfer
~~~

After admission:

- mutable recipe catalog no longer controls J1;
- UI selection may change without changing J1;
- P1 is immutable for J1;
- one top-level Procedure instance owns causal progression.

---

## 4. Automatic Procedure

Transfer Procedure performs accepted RFC-003 semantics such as:

~~~text
await ClampClosed
invoke Vacuum.Enable
await VacuumEstablished within declared bound
invoke TransferAxis.MoveTo(ProcessA)
await required terminal/effect Conditions
~~~

Leaf physical Operations follow:

~~~text
OperationInvocation
-> ActionIntent
-> arbitration
-> fresh Safety
-> ActionExecution
-> lifecycle/effect evidence
~~~

Job does not duplicate those steps in a product workflow engine.

---

## 5. Crash / Restart During Active Execution

Assume process crashes after a Move ActionExecution exists but before J1 is closed.

Recovery restores:

~~~text
same JobExecution J1
same ProductParameterSet P1
same D1 / C1 / B1
same Procedure recovery context
~~~

Execution reconciliation establishes the external execution state.

A new authoritative hardware observation epoch establishes current level Conditions.

Only after:

~~~text
ExecutionReady AND ObservationReady
~~~

does ordinary causal progression resume.

Recovery does not reread the currently selected recipe from the product UI/database.

---

## 6. Job Completion

Top-level Transfer Procedure reaches its declared terminal success semantics.

Then:

~~~text
JobExecution J1
    -> Closed(success)
~~~

J1 evidence binds P1 and all relevant execution/recovery identities.

A later product-data edit cannot rewrite J1.

---

## 7. Commissioning / Teach

Engineer opens CommissioningSession CS1.

To teach a new ProductA target:

### A. Physical positioning

Engineer requests bounded manual motion:

~~~text
Axis.MoveRelative(...) / MoveTo(...)
~~~

through:

~~~text
product authorization
-> canonical OperationInvocation
-> ActionIntent
-> fresh Safety
-> ActionExecution
-> observed AxisPosition
~~~

No vendor API bypass exists.

### B. Configuration capture

Controller-known AxisPosition is captured as a candidate product value.

Because this example declares ProcessA position as product-specific:

~~~text
candidate ProductParameterSet P2
~~~

is created with a new identity.

P1 and historical J1 remain unchanged.

P2 becomes eligible only after its own validation/activation path.

---

## 8. Alarm Projection

During commissioning, assume communication evidence causes:

~~~text
CommunicationLost = Satisfied
~~~

AlarmPolicy AP1 maps that semantic Condition to:

~~~text
AlarmInstance A1
    Raised / Active
~~~

Engineer acknowledges A1.

Result:

~~~text
A1 acknowledged
CommunicationLost still Satisfied
control/recovery semantics unchanged
~~~

Later a valid new observation epoch re-establishes communication and the declared alarm clear criterion becomes true.

Then A1 clears.

Alarm acknowledgement did not create the recovery evidence.

---

## 9. Product Service / HMI Failure

At any point after semantic admission:

~~~text
HMI restart
alarm service restart
recipe catalog restart
Job queue service restart
~~~

does not mutate:

~~~text
J1/P1 identity
Procedure state
ActionExecution state
Safety authority
current Equipment Conditions
recovery truth
~~~

Clients rebuild views from authoritative state/evidence.

---

## 10. Next Job Uses Taught Revision

After P2 is accepted as a product parameter revision:

~~~text
JobExecution J2
    selects P2
~~~

J2 is a new admitted Job context.

Nothing about J1 is retroactively changed.

---

## 11. Evidence Chain

RFC-007 Run Evidence Core / related product evidence can bind:

~~~text
D1 / C1 / B1
Safety Policy S1
JobExecution J1
ProductParameterSet P1
top-level Transfer Procedure instance
ActionIntent / SafetyDecision / ActionExecution evidence
recovery checkpoint/reconciliation origin
authoritative observation epoch
Job terminal result

CommissioningSession CS1
manual Operation/ActionExecution evidence
captured value source evidence
ProductParameterSet P2 identity

AlarmPolicy AP1
AlarmInstance A1 lifecycle
source CommunicationLost evidence
ack actor/context where required
~~~

These remain separate identities/roles rather than one mutable product record.

---

## 12. Primitive Sufficiency Check

The scenario requires no new execution primitive beyond:

~~~text
RFC-002 EquipmentRole / Observation / Condition / Operation
RFC-003 Procedure / Contract semantics
RFC-005 execution/effect/recovery semantics
RFC-007 evidence identities/frontiers

RFC-008:
    ProductParameterSet
    JobExecution activation context
    CommissioningSession context
    AlarmPolicy / AlarmInstance projection
    explicit semantic admission boundary
~~~

None becomes a second Runtime.

---

## 13. Conclusion

**Hypothesis result: COMPLETE PRODUCT SCENARIO SUPPORTED.**

Recipe selection, one Job, restart recovery, commissioning/Teach revision, Alarm acknowledgement/clear, evidence, and subsequent revised Job all fit the accepted boundaries.

No hidden database/UI state is required for deterministic execution.

No Safety/recovery/effect authority is bypassed.

No new semantic primitive is justified by this scenario.

No product implementation is authorized.

---

## 14. Next RFC-008 Research Question

> Are RN-049 through RN-054 sufficient to close RFC-008 against its promotion criteria under the user-selected first-phase scope that defers true hold-to-run Jog?

Do not expand product features during closure unless one promotion criterion remains genuinely unanswered.

---

## 15. Reopening Conditions

Reopen RN-054 if a representative real product flow requires product-side mutable state during active control, if Teach must modify active semantic configuration in place, if alarm acknowledgement must directly alter control authority, or if one Job needs independent concurrent top-level Procedures under one atomic Job semantic.