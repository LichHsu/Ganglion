# RN-028 — Physical Evidence Authority Layers and Recovery Non-Upgrade Rule

**Status:** Concluded — physical recovery must preserve evidence authority layers; no universal Accepted→Started→EffectObserved lifecycle is justified  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> After validated dispatch, what minimum distinctions must Ganglion preserve between external command acceptance, external execution lifecycle evidence, controller-observed Equipment Condition, and physical-effect truth so restart/recovery never upgrades uncertain evidence into a stronger claim?

RN-028 audits existing M12-M15 semantics before adding any new physical-effect lifecycle.

---

## 2. Repository Finding — A Universal Linear Lifecycle Is Not Supported

RFC-005 began with the candidate sequence:

~~~text
IntentProduced
Authorized
DispatchRequested
CommandAccepted
PhysicalExecutionStarted
EffectObserved
OutcomeConfirmed
~~~

The current repository does not support promoting this to a universal lifecycle.

M12 explicitly allows omitted intermediate external lifecycle notifications:

~~~text
none -> Accepted
none -> Started
none -> Completed | Failed | Cancelled

Accepted -> Started
Accepted -> Completed | Failed | Cancelled

Started -> Completed | Failed | Cancelled
~~~

Therefore:

~~~text
Accepted
Started
~~~

are optional external lifecycle facts, not mandatory universal physical stages.

M13 `Confirmed` is also not a physical-effect stage. It is a reconciliation disposition meaning the adapter can confirm the known external execution identity and may return authoritative ActionOutcome evidence.

Therefore the first RFC-005 model should classify evidence by **authority**, not force every device into one lifecycle.

---

## 3. Accepted Evidence Authority Layers

### E0 — Dispatch Boundary Evidence

Canonical evidence:

~~~text
ActionDispatchReceipt
or
DispatchOrRecover Created / Existing receipt
~~~

It proves:

- a specific ActionIntent is bound to a specific ActionExecutionId;
- the command was handed to the external execution boundary for a validated fresh dispatch;
- or an execution for the same deterministic ActionIntentId already existed and was adopted without creating a duplicate command.

It does **not** prove:

~~~text
device accepted command
physical execution started
physical effect occurred
Equipment Condition became satisfied
external execution completed
~~~

This preserves the RN-022 deadline anchor without overstating what dispatch means.

---

### E1 — External Execution Lifecycle Evidence

Canonical evidence:

~~~text
ActionOutcome
    Accepted
    Started
    Completed
    Failed
    Cancelled
~~~

These are external-integration lifecycle assertions bound to:

~~~text
ActionExecutionId
ActionIntentId
CorrelationSequence
logical timestamp
~~~

They prove only the lifecycle fact defined by the adapter/execution contract.

In the current generic model:

~~~text
Completed
!=
Equipment Condition satisfied
!=
physical-effect truth
~~~

Likewise:

~~~text
Failed
!=
proved no physical effect
~~~

because a device may fail after partial or irreversible physical activity.

A stronger mapping is allowed only when a future explicit Equipment/adapter contract justifies it.

---

### E2 — Controller-Observed Equipment Condition

Canonical source:

~~~text
hardware observation / authoritative snapshot
-> SemanticInput
-> RFC-002 Observation / Condition semantics
~~~

M14 authoritative snapshots establish controller-known level evidence for the current connection generation.

Under RN-023:

~~~text
Good true/false
    -> known Condition level

Unknown / Bad
    -> Unknown
~~~

An authoritative snapshot may justify:

> the controller currently knows the observed Equipment Condition to have this value within the declared observation epoch.

It does **not** by itself prove:

- which ActionExecution caused the state;
- whether a particular command completed;
- whether the state changed during the crash interval and changed back;
- the complete physical history;
- actual causality.

Therefore:

~~~text
authoritative current state
!=
authoritative command-effect attribution
~~~

---

### E3 — Physical-Effect Truth

This is the external-world claim:

~~~text
the physical effect actually occurred
with the claimed extent / identity / timing / attribution
~~~

Generic Ganglion software evidence does not automatically possess authority to assert E3.

E3 may become justified only when a concrete device/integration contract supplies evidence strong enough for the particular effect claim.

Examples may later include:

- device-native execution identity plus effect/completion evidence;
- an authoritative sensor model explicitly sufficient for the effect;
- a trusted device snapshot with defined semantics;
- a combination of evidence sources.

RN-028 does not define those capabilities yet.

The critical rule is:

> E3 is not inferred merely because E0, E1, or E2 exists.

---

## 4. Recovery Knowledge Is Separate from Physical Truth

M13 defines:

~~~text
Reconcile(execution)
    -> Confirmed
       Missing
       Ambiguous
~~~

These are recovery-knowledge dispositions about the external execution/evidence boundary.

### Confirmed

Means:

> the adapter can confirm the requested ActionExecution identity and may provide authoritative ActionOutcome lifecycle evidence.

It does not mean:

~~~text
physical effect confirmed
Equipment Condition confirmed
terminal completion confirmed
~~~

A Confirmed result with zero terminal outcomes remains pending.

### Missing

Means the adapter asserts the execution cannot be found / no longer exists under the recovery contract.

For a non-terminal checkpoint execution, current M13 fails closed.

RFC-005 must not reinterpret Missing as:

~~~text
command definitely never reached device
or
no physical effect occurred
~~~

### Ambiguous

Means the adapter cannot prove whether the execution exists or what occurred.

It is an explicit epistemic frontier.

Current M13 correctly fails closed.

RN-028 preserves this behavior.

---

## 5. DispatchOrRecover `Existing` Is an Idempotency Fact

In the stale-checkpoint crash window:

~~~text
checkpoint persisted
-> command dispatched
-> crash before receipt is durably checkpointed
-> old checkpoint restored
-> deterministic ActionIntent reappears
-> DispatchOrRecover returns Existing
~~~

`Existing` proves:

> do not emit a second physical command for this ActionIntentId.

It does not prove:

~~~text
Accepted
Started
Completed
EffectObserved
Condition satisfied
~~~

The session correctly enters/re-enters reconciliation instead of guessing.

---

## 6. Two Independent Recovery Channels

The current architecture already implies two separate evidence channels.

### Execution reconciliation channel

~~~text
ActionExecutionId
-> Reconcile
-> execution existence + ActionOutcome evidence
~~~

### Equipment observation channel

~~~text
new hardware connection generation
-> authoritative snapshot
-> current Observation / Condition evidence
~~~

M15 restores into `Recovering`, reconciles external executions, and creates the hardware gateway disconnected. Hardware state is not silently reconstructed from ActionOutcome history.

This separation is desirable.

Therefore:

> execution reconciliation and equipment-state reconciliation must not be collapsed into one generic `Recovered` state.

---

## 7. Non-Upgrade Rules

The first physical-effect model accepts the following monotonic evidence discipline.

~~~text
E0 Dispatch evidence
    cannot be upgraded to E1 lifecycle evidence without explicit external lifecycle evidence

E1 lifecycle evidence
    cannot be upgraded to E2 Equipment Condition without an explicit semantic/evidence mapping

E2 observed Condition
    cannot be upgraded to per-command physical-effect attribution without explicit effect correlation evidence

E0/E1/E2
    cannot be upgraded to E3 physical truth beyond what the evidence source is explicitly authoritative to claim
~~~

Recovery may add new evidence.

Recovery may not reinterpret old weaker evidence as stronger evidence merely because the process restarted.

---

## 8. Important Examples

### Example A — Completed but sensor says Unknown

~~~text
ActionOutcome.Completed
VacuumEstablished = Unknown
~~~

Allowed conclusion:

~~~text
external execution lifecycle says Completed
controller does not know VacuumEstablished
~~~

Forbidden conclusion:

~~~text
Vacuum is physically established
~~~

unless an explicit adapter/equipment contract says Completed itself is authoritative for that condition/effect.

### Example B — Snapshot says ClampClosed after restart

~~~text
authoritative snapshot:
ClampClosed = Satisfied
~~~

Allowed conclusion:

~~~text
controller currently knows ClampClosed
~~~

Forbidden conclusion:

~~~text
the pre-crash Clamp.Close execution caused this state
~~~

without additional attribution evidence.

### Example C — Reconcile Confirmed with no outcomes

Allowed conclusion:

~~~text
execution identity is externally confirmed
execution remains non-terminal / pending
~~~

Forbidden conclusion:

~~~text
effect confirmed
~~~

### Example D — Reconcile Ambiguous

Allowed conclusion:

~~~text
physical/execution outcome is not knowable from available evidence
session fails closed
~~~

Forbidden conclusion:

~~~text
retry because nothing happened
~~~

---

## 9. Relationship to RFC-001 / RFC-002 / RFC-003

### RFC-001

Execution provenance and controller knowledge remain distinct from actual causality.

RN-028 does not introduce a generic `caused` edge.

### RFC-002

Preserves:

~~~text
Requested Operation
!=
Controller-Observed Condition
!=
Physical Truth
~~~

### RFC-003

Preserves:

~~~text
ActionDispatched
-> response obligation opens

Condition satisfaction
-> may satisfy Procedure/Contract requirement
~~~

without treating lifecycle `Completed` as Condition satisfaction.

---

## 10. Why `CommandAccepted` Is Not a New Universal Stage

M12 already has `ActionOutcomeStatus.Accepted`, but it permits that notification to be omitted.

Some devices/protocols may expose a meaningful acceptance acknowledgment; others may not.

Therefore acceptance is:

~~~text
optional E1 lifecycle evidence
~~~

not a mandatory physical-effect stage.

The same applies to `Started`.

This keeps RFC-005 device-independent.

---

## 11. Conclusion

**Hypothesis result: EVIDENCE-LAYER MODEL SUPPORTED; UNIVERSAL LINEAR PHYSICAL LIFECYCLE REJECTED.**

The minimum first RFC-005 boundary is:

~~~text
E0 Dispatch Boundary Evidence
    command crossed Ganglion external dispatch boundary / existing execution adopted

E1 External Execution Lifecycle Evidence
    Accepted / Started / Completed / Failed / Cancelled

E2 Controller-Observed Equipment Condition
    observation/snapshot-derived controller knowledge

E3 Physical-Effect Truth
    stronger external-world claim requiring explicit effect authority
~~~

Recovery dispositions (`Confirmed / Missing / Ambiguous`) describe knowledge about external execution reconciliation and must not be confused with E3 physical-effect confirmation.

`Missing` and `Ambiguous` remain fail-closed for non-terminal recovery.

No new lifecycle enum, adapter capability set, Runtime state, recovery algorithm, log schema, retry policy, or Safety change is authorized.

---

## 12. Next RFC-005 Research Question

The next narrow question is:

> What minimum evidence relationship is sufficient to bind a controller-observed effect/Condition occurrence to one specific ActionExecution without claiming stronger actual causality than the device/evidence source can justify?

This must distinguish at least:

~~~text
shared persistent level state
fresh post-dispatch observation
device-native execution/effect identity
manual or external intervention
one observed state satisfying multiple commands
~~~

Do not introduce generic `caused-by` semantics unless evidence authority supports it.

---

## 13. Reopening Conditions

Reopen RN-028 if a concrete device class proves that a stronger stage is truly universal across conforming adapters, if ActionOutcome.Completed is normatively defined as physical-effect truth for a supported operation class, if recovery cannot maintain the E0/E1/E2 separation, or if a product requirement requires a different evidence authority boundary.

Do not reopen merely because a vendor exposes more lifecycle statuses.