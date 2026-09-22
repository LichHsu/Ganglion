# RN-031 — Dual Recovery Readiness Barrier

**Status:** Concluded — execution reconciliation alone is insufficient when restored control can consume hardware level state; recovery readiness requires a renewed authoritative observation epoch before causal progression resumes  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> After restart, is execution reconciliation alone sufficient to reopen control, or must recovery readiness also require re-established Equipment observation validity for control-relevant level Conditions before new actuation can resume?

---

## 2. Repository Finding

Current M15 recovery sequence is:

~~~text
restore lifecycle checkpoint
-> host Recovering
-> reconcile external executions
-> lifecycle Active
-> host Ready
~~~

The HardwareSensoryGateway is recreated in:

~~~text
Disconnected
~~~

and a new connection generation / authoritative snapshot is not required before `Ready` becomes externally observable.

`Ready` permits:

~~~text
RunUntilQuiescent
hardware connection operations
hardware ingress
~~~

Therefore execution reconciliation and hardware observation reconciliation are currently independent operational steps.

---

## 3. Conflict with Accepted Condition Validity Semantics

RN-023 establishes:

~~~text
within one observation epoch
    no new data -> level persists

new observation/reconciliation epoch
    old generation is not new-generation evidence
    authoritative snapshot establishes the new level
~~~

A process restart breaks continuous knowledge of the physical world.

While the process was down:

~~~text
clamp may have opened
axis may have moved
vacuum may have decayed
operator may have intervened
device may have faulted/reset
~~~

Restored Runtime state may still contain controller state derived from pre-crash observations.

That historical controller state must not automatically become current post-restart physical knowledge.

---

## 4. Dispatch-Only Blocking Is Not Sufficient

A weaker proposal would be:

~~~text
allow Runtime/Procedure progression
but block only final physical dispatch
until hardware snapshot arrives
~~~

This is rejected.

Reason:

~~~text
restored stale ClampClosed = Satisfied
-> Procedure evaluates await ClampClosed
-> Procedure advances
-> later dispatch may be blocked
~~~

Even without physical dispatch, causal Procedure state may already have progressed using invalid post-restart evidence.

Therefore the barrier must protect:

~~~text
causal runtime/procedure progression that can consume restored external level state
~~~

not merely the dispatcher.

---

## 5. Accepted Dual Readiness Model

First recovery model:

~~~text
ExecutionReady
    all required execution reconciliation is complete
    no Missing/Ambiguous fail-closed fault

ObservationReady
    a current authoritative observation epoch has been established
    for configured reconciled level inputs required by the deployment

RecoveryReady
    = ExecutionReady AND ObservationReady
~~~

Only `RecoveryReady` permits ordinary causal control progression after restart.

---

## 6. ObservationReady Means Valid Epoch, Not Satisfied State

`ObservationReady` does not require every Condition to be true.

An authoritative snapshot may establish:

~~~text
ClampClosed = Unsatisfied
VacuumEstablished = Unknown
DoorClosed = Satisfied
~~~

and still establish a valid current observation epoch.

Procedure/Contract semantics then decide what may progress.

Therefore:

~~~text
ObservationReady
!=
all Conditions Satisfied
~~~

It means:

> the controller has current-epoch evidence, including explicit Unknown where applicable, instead of silently relying on pre-restart levels.

---

## 7. First Scope — LevelWithReconciliation

The first barrier should use the existing M14 semantic boundary:

~~~text
LevelWithReconciliation
~~~

A deployment with configured reconciled level inputs must establish a new authoritative snapshot before ordinary causal control resumes after restart.

This is intentionally broader than trying to statically compute only the exact subset of control-relevant signals.

Reason:

- one snapshot is already the M14 consistency boundary;
- selective dependency analysis would add complexity before evidence shows the global snapshot barrier is operationally problematic;
- recovery is infrequent relative to ordinary control execution.

If a deployment has no reconciled level inputs, `ObservationReady` is trivially satisfied.

---

## 8. Edge-Only Inputs

M14 explicitly does not synthesize missed edge-only occurrences after reconnect.

Therefore:

~~~text
new authoritative snapshot
does not reconstruct missed edge history
~~~

RecoveryReady may still be established for current level knowledge.

Any Procedure/diagnostic question that requires a missed edge occurrence remains at an evidence frontier unless another durable evidence source provides it.

Do not invent the missed event.

---

## 9. Execution and Observation Channels Need No Semantic Ordering

The accepted requirement is a conjunction:

~~~text
ExecutionReady AND ObservationReady
~~~

not a mandatory evidence ordering.

A future host may obtain:

~~~text
execution reconciliation first
or
hardware authoritative snapshot first
~~~

provided ordinary causal control remains blocked until both required channels are ready.

Current M15 API ordering is an implementation detail of the existing baseline, not the future semantic requirement.

---

## 10. A2 Effect Evidence

RN-029 execution-bound effect evidence may add a third conditional recovery requirement:

~~~text
EffectEvidenceReady
~~~

but only for an Operation/deployment whose accepted recovery contract explicitly requires A2 evidence before continuation.

Do not make A2 mandatory for every action.

First generic readiness remains:

~~~text
ExecutionReady
+ ObservationReady
~~~

with stronger per-operation evidence requirements layered only when declared.

---

## 11. Safety Boundary

Fresh Safety evaluation remains mandatory for newly created dispatch.

But Safety is not a substitute for ObservationReady.

Reason:

- Procedure may progress incorrectly before the Safety boundary;
- SafetyContext may use a different evidence set;
- the deterministic semantic model must not knowingly consume invalid restored physical observations merely because a later independent Safety check may reject the action.

Therefore:

~~~text
Recovery semantic validity
and
Safety authorization
~~~

remain separate mandatory boundaries.

---

## 12. Current M15 Compatibility Assessment

M15 remains the implemented v1 baseline.

RFC-005 research exposes a future semantic strengthening:

~~~text
M15 Ready-after-execution-reconcile
    is insufficient as a future Equipment-level RecoveryReady claim
    when reconciled hardware level state exists
~~~

This does not authorize an M15 patch in the research phase.

It becomes a future SDD/Acceptance design input if RFC-005 is promoted.

---

## 13. Conclusion

**Hypothesis result: DUAL RECOVERY READINESS REQUIRED.**

Accepted first rule:

~~~text
after restart:

ExecutionReady
    = external executions safely reconciled

ObservationReady
    = new authoritative M14 level-observation epoch established

RecoveryReady
    = ExecutionReady AND ObservationReady
~~~

Ordinary causal Runtime/Procedure progression must not resume using pre-restart external level evidence before RecoveryReady.

Unknown current observations are valid epistemic state; stale pre-restart truth is not silently carried across the recovery boundary.

No host state enum, Runtime invalidation mechanism, checkpoint change, hardware API change, or Safety implementation change is authorized.

---

## 14. Next RFC-005 Research Question

> What minimum adapter capability declarations are required to state which recovery/effect guarantees a deployment can actually claim, without inventing ordinal assurance levels?

Derive capabilities only from RN-028 through RN-031 claims.

---

## 15. Reopening Conditions

Reopen RN-031 if a deployment can prove continuous physical observation authority across process restart, if global authoritative snapshot recovery is operationally unacceptable and a smaller sound dependency slice is required, or if a target architecture guarantees no causal state can consume external level evidence before explicit resynchronization.