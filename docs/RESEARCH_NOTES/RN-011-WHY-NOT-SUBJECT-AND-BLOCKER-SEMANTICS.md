# RN-011 — WHY-NOT Subject and Blocker Semantics

**Status:** Concluded — WHY-NOT requires an explicit expectation boundary; first canonical query is known-intent progression failure  
**Research parent:** RFC-006 — Engineering Diagnostics Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RFC-006 asks questions such as:

~~~text
WHY NOT did TransferReady become true?
WHAT BLOCKED this operation?
~~~

RN-011 asks:

> How should Ganglion explain WHY-NOT without inventing an event that never existed or conflating absence, rejection, denial, fault, and missing evidence?

Prior work on WHY-NOT provenance explains missing results through failed derivations relative to an expected result, rather than reverse-traversing a nonexistent event.

References:

- Lee et al. — Provenance Graphs for Queries with Negation  
  https://arxiv.org/abs/1701.05699
- Lee et al. — PUG: Why & Why-Not Provenance  
  https://arxiv.org/abs/1808.05752

---

## 2. Core Rule

A negative diagnostic requires:

~~~text
expected subject/progression
+
closed evaluation boundary
~~~

Without a boundary, "did not happen" may only mean "not yet."

Examples:

~~~text
TransferReady not emitted by logical time T

ActionIntent I not dispatched by completion of control step S

VacuumEstablished not observed before watchdog expiration
~~~

Therefore:

> absence is not a provenance node.

---

## 3. Two WHY-NOT Classes

### WN-P — Progression failure

The subject already exists.

Example:

~~~text
ActionIntent I exists
but no ActionExecution was dispatched
~~~

Question:

> At which downstream authority/lifecycle stage did I stop progressing?

### WN-G — Generation absence

The expected semantic occurrence never existed.

Example:

~~~text
TransferReady was expected by T
but no TransferReady spike was emitted
~~~

Question:

> Which candidate derivation failed to produce the expected occurrence?

WN-G requires negative/failed-evaluation evidence and is harder.

---

## 4. First Canonical WHY-NOT Query

RN-011 selects:

> **WHY-NOT-DISPATCHED(ActionIntentId)**

Progression:

~~~text
ActionIntent
→ Arbitration
→ Safety
→ Dispatch
~~~

This is the smallest useful negative diagnostic because:

- ActionIntent has deterministic identity;
- downstream stages are already explicit authority boundaries;
- live evidence retains typed decisions/faults;
- immutable log v1 already retains many relevant facts;
- no counterfactual model is required;
- no RFC-002 high-level predicate identity is required.

---

## 5. Typed Progression Outcomes

### RejectedByArbitration

Evidence:

~~~text
ArbitrationStatus.Rejected
ReasonCode
~~~

Meaning:

> the intent existed but arbitration did not select it.

### DeniedBySafety

Evidence:

~~~text
ArbitrationStatus.Selected
SafetyDecision.Allowed = false
SafetyDecision.Reasons[]
~~~

Meaning:

> Safety authority explicitly denied the selected intent.

### FaultedBeforeDispatch

Live lifecycle evidence may identify a fault such as:

~~~text
ArbitrationFailure
SafetyEvaluationFailure
DispatchFailure
InvalidDispatchReceipt
~~~

with an IntentId where applicable.

Meaning:

> progression terminated because the control path faulted before a valid dispatch relation was established.

### Dispatched

If a valid dispatch receipt exists for the intent, the negative premise is false.

---

## 6. Missing Evidence Is Not a Blocker

Example:

~~~text
Intent selected
Safety allowed
no ActionDispatched evidence
~~~

This must not automatically become:

~~~text
DispatchFailure
~~~

unless evidence actually establishes that fault for that intent.

Possible alternatives include:

- retention gap;
- schema omission;
- incomplete run;
- invalid evidence;
- real dispatch fault.

Therefore RFC-001 evidence-frontier semantics apply directly.

A valid diagnostic result may be Partial or Unavailable rather than a guessed blocker.

---

## 7. Current Live Capability

Current live lifecycle state retains:

- ActionIntent;
- ArbitrationDecision;
- SafetyDecision;
- DispatchReceipts;
- LifecycleControlFault with optional IntentId.

So live evidence can distinguish:

~~~text
RejectedByArbitration
DeniedBySafety
FaultedBeforeDispatch
Dispatched
~~~

subject to retention.

No new causal model is needed.

---

## 8. Immutable Log v1 Capability

Immutable log v1 records:

~~~text
ActionIntentProduced
ArbitrationDecision
SafetyDecision
ActionDispatched
FaultRaised
~~~

Therefore frozen evidence can strongly answer:

~~~text
RejectedByArbitration
DeniedBySafety
Dispatched
~~~

However the LocalHost FaultRaised projection records fault kinds but does not preserve the underlying lifecycle fault IntentId.

Therefore:

~~~text
Selected
→ Allowed
→ no Dispatch
→ FaultRaised
~~~

does not always prove that the fault belongs to the queried intent.

Correct result:

> Partial — intent-specific blocker linkage is not established.

Do not infer it from adjacency alone.

---

## 9. Why WN-G Is Harder

Runtime already has failed-evaluation facts such as:

~~~text
NeuronEvaluationRecord
    PotentialBefore
    InputSum
    PotentialAfterIntegration
    Fired
    IgnoredByRefractory
    IgnoredAsStaleTemporalWakeup
~~~

These can distinguish:

~~~text
evaluated but threshold not reached
ignored due to refractory
stale temporal wakeup ignored
~~~

But immutable log v1 records emitted spikes, not NeuronEvaluationRecord failures.

Therefore:

> frozen log v1 cannot generally answer WHY-NOT-EMITTED for a missing semantic predicate.

This is an evidence gap, not authorization to expand the log.

---

## 10. Diagnostic Terms Must Remain Distinct

~~~text
NotYet
    evaluation boundary has not closed

NotProduced
    expected occurrence absent by a closed boundary

Rejected
    produced intent rejected by arbitration

Denied
    selected intent denied by Safety

Faulted
    progression stopped because of a fault

Expired / TimedOut
    a specific temporal/domain event occurred

EvidenceGap
    available evidence cannot establish the blocker
~~~

These are not synonyms.

---

## 11. Relationship to RFC-001

RFC-006 consumes the accepted RFC-001 provenance substrate.

A composed explanation may say:

~~~text
WHY was intent I requested?
    → RFC-001 positive provenance

WHY was I not dispatched?
    → RFC-006 progression blocker
~~~

Example:

~~~text
MoveAxis was requested because:
    [S1 provenance]

It was not dispatched because:
    Safety denied it
    reason = RequiredFactFalse:DoorClosed
~~~

No generic caused edge is introduced.

---

## 12. First Result Contract

Research-level result space:

~~~text
Dispatched
RejectedByArbitration(reason)
DeniedBySafety(reasons)
FaultedBeforeDispatch(fault)
Partial(frontier)
Unavailable
Invalid / Contradictory
~~~

These are semantic distinctions, not API commitments.

---

## 13. Conclusion

**Hypothesis result: SUPPORTED.**

RFC-006 should begin with:

~~~text
WHY-NOT-DISPATCHED(ActionIntentId)
~~~

not arbitrary missing-event WHY-NOT.

The first query starts from an identified occurrence and asks where deterministic downstream progression stopped.

The harder query:

~~~text
WHY-NOT-EMITTED(expected semantic predicate, boundary)
~~~

remains valid but requires failed-derivation semantics and evidence not preserved by immutable log v1 today.

No Runtime, log, API, or UI change is authorized.

---

## 14. Next Research Question

Next:

> For WN-G generation absence, what minimum failed-derivation evidence is required to distinguish below-threshold, refractory, stale/cancelled temporal path, missing prerequisite input, and evidence-unavailable — without retaining every Runtime evaluation forever?

Do not broaden into causal diff or counterfactual execution before this is resolved.

---

## 15. Reopening Conditions

Reopen RN-011 if:

- ActionIntent is no longer the first downstream authority boundary;
- arbitration/Safety progression semantics materially change;
- immutable evidence gains stronger intent-linked fault information;
- RFC-002 introduces a canonical semantic-predicate occurrence model that materially changes WN-G;
- later diagnostics show that WN-P/WN-G separation is insufficient.

Do not reopen merely because a UI wants one generic Blocked label.
