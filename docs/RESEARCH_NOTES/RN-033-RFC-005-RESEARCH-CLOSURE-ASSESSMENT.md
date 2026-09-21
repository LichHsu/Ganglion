# RN-033 — RFC-005 Research Closure Assessment

**Status:** Concluded — first Physical Effect / Recovery semantic direction is research-complete  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Decision Question

> Are RN-028 through RN-032 sufficient to close the first RFC-005 Physical Effect / Recovery research direction against its promotion criteria?

---

## 2. Promotion Criterion — Minimal / Device-Independent Lifecycle

**SATISFIED by rejecting a universal physical lifecycle.**

RN-028 replaces a mandatory linear lifecycle with authority layers:

~~~text
E0 Dispatch Boundary Evidence
E1 External Execution Lifecycle Evidence
E2 Controller-Observed Equipment Condition
E3 Physical-Effect Truth
~~~

`Accepted` and `Started` remain optional E1 facts.

No device-independent claim requires every integration to expose the same physical stages.

---

## 3. Promotion Criterion — M13 Compatibility

**SATISFIED.**

Accepted interpretation:

~~~text
DispatchOrRecover Existing
    idempotency/existing-execution fact

Reconcile Confirmed
    execution identity/evidence confirmed
    not physical-effect confirmation

Missing / Ambiguous
    remain fail-closed
~~~

RN-031 adds a future semantic strengthening without invalidating M13:

~~~text
RecoveryReady
    = ExecutionReady AND ObservationReady
~~~

for deployments with reconciled level observations.

---

## 4. Promotion Criterion — Evidence Authority

**SATISFIED.**

RN-028 defines non-upgrade rules across E0-E3.

RN-029 further distinguishes:

~~~text
A0 Shared Condition State
A1 Temporal Response Evidence
A2 Execution-Bound Effect Evidence
C3 Actual Causality
~~~

`effect-evidence-for` is evidence association, not generic causal attribution.

CorrelationSequence, time proximity, equipment name, and consistent state are insufficient to invent A2.

---

## 5. Promotion Criterion — Several Distinct Physical Actions

**SATISFIED.**

RN-030 tests:

~~~text
discrete idempotent set-state
position / motion
long-running process
~~~

All fit the minimal model:

~~~text
ActionExecution
+ semantic effect subject
+ evidence occurrence
+ optional effect-evidence-for relation
~~~

No universal PhysicalEffect object is needed.

Partial/repeated/continuous effects are represented as evidence over semantic subjects.

`Failed` does not mean zero physical effect.

`Completed` is not a generic substitute for physical/equipment effect evidence.

---

## 6. Promotion Criterion — Ambiguous Remains Fail-Closed

**SATISFIED.**

RN-028 explicitly preserves:

~~~text
Missing
Ambiguous
    -> never reinterpret as 'nothing happened'
    -> fail closed for non-terminal recovery
~~~

RN-032 further requires unsupported capability combinations to fail/reject rather than silently degrade to guessing.

---

## 7. Recovery Readiness

RN-031 closes the key restart-state gap:

~~~text
ExecutionReady
+ ObservationReady
= RecoveryReady
~~~

where ObservationReady means a new authoritative level-observation epoch exists, not that all Conditions are Satisfied.

Ordinary causal progression must not consume pre-restart external level truth after the recovery boundary.

Safety remains an additional independent authority.

---

## 8. Adapter Capability Semantics

RN-032 supplies the minimum independent capability vocabulary:

~~~text
RestartSafeDispatch
ExecutionReconciliation
AuthoritativeObservationEpoch
LifecycleEvidence(kinds)
ExecutionBoundEffectEvidence
RecoverableExecutionBoundEffectEvidence
~~~

No ordinal assurance level is accepted.

This is sufficient for RFC-007 to package claims later without inventing their semantics.

---

## 9. Accepted First RFC-005 Direction

~~~text
Evidence authority:
    E0 / E1 / E2 / E3

Attribution strength:
    A0 / A1 / A2
    actual causality remains separate

Effect identity:
    ActionExecution
    + semantic effect subject
    + evidence occurrence
    + optional execution-bound relation

Recovery readiness:
    ExecutionReady AND ObservationReady

Adapter guarantees:
    independent C1-C6 capability set
~~~

---

## 10. Accepted Limitations / Deferred

Not decided or authorized:

- concrete adapter APIs / manifests;
- physical-effect evidence schema;
- host/runtime implementation changes;
- checkpoint/log schema changes;
- cancellation/retry semantics;
- exact continuous-valued Observation representation;
- physical wall-clock guarantees;
- hybrid/continuous controller contracts;
- manual-intervention source schema;
- certification/assurance scores;
- generic actual-causality analysis.

These are not closure blockers for the first semantic direction.

---

## 11. Cross-RFC Outputs

### RFC-004 receives

- bounded physical/recovery state distinctions;
- explicit Unknown/Ambiguous fault states;
- RecoveryReady semantics;
- adapter/effect capability constraints for explored scenarios.

### RFC-007 receives

- E0-E3 evidence authority classes;
- A0-A2 attribution strengths;
- required recovery/effect capabilities;
- non-upgrade and evidence-frontier rules.

### RFC-006 receives

- instance-correct physical/recovery blocker distinctions;
- explicit epistemic frontiers for WHY/WHY-NOT.

---

## 12. Conclusion

**RFC-005 first research direction: ACCEPTED.**

All stated promotion criteria have research-level answers.

Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.

No SDD, Acceptance contract, adapter API, Runtime/host patch, log/checkpoint schema, retry policy, capability manifest, or Safety change is authorized.

---

## 13. Reopening Conditions

Reopen RFC-005 if:

- a representative physical action cannot fit the accepted effect/evidence model;
- M13/M15 implementation constraints make dual recovery readiness impossible;
- a device requires a new independent evidence authority class;
- a real adapter cannot support required fail-closed reconciliation semantics;
- RFC-004 exploration exposes a missing physical/recovery state;
- RFC-007 cannot package required evidence without changing the authority model;
- target hardware introduces a decision-bearing continuous/hybrid effect requirement.