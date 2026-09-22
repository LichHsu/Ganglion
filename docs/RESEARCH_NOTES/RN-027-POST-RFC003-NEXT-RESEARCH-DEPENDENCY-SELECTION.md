# RN-027 — Post-RFC-003 Next Research Dependency Selection

**Status:** Concluded — RFC-005 Physical Effect / Recovery Model selected as the next active research topic  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Decision Question

> After RFC-001 / RFC-002 / RFC-003 / RFC-006 have converged, which remaining proposed RFC should activate next: RFC-004 Model Explorer, RFC-005 Physical Effect / Recovery, or RFC-007 Evidence / Assurance?

The decision is based on dependency order and the post-M20 Research North Star, not on topic novelty.

---

## 2. North-Star Test

The repository defines the overarching question as:

> Can Ganglion become a practical equipment-control platform whose differentiating guarantees are operationally affordable?

One explicit required capability is:

~~~text
recovery-safe physical-effect handling
~~~

RFC-005 directly owns this uncertainty.

RFC-004 and RFC-007 are important, but neither can resolve whether Ganglion can safely reason about commands whose physical outcome may be delayed, partial, externally completed, or ambiguous across crash/restart.

---

## 3. Dependency Test

### RFC-004 — Deterministic Model Explorer

RFC-004 explicitly depends on:

~~~text
RFC-003 properties
RFC-001 explanations
RFC-005 physical-effect / fault models
~~~

RFC-001 and RFC-003 are now accepted.

RFC-005 is not.

Therefore activating RFC-004 first would force the explorer either to:

- ignore physical-effect/recovery uncertainty;
- invent a temporary fault/effect model;
- or defer the most equipment-relevant scenarios.

That would create avoidable rework.

### RFC-007 — Evidence / Assurance Model

RFC-007 explicitly consumes:

~~~text
RFC-001
RFC-002
RFC-003
RFC-005
~~~

The first three are accepted; RFC-005 is not.

RFC-007 also says future assurance profiles must be grounded in explicit technical capabilities from RFC-005.

Therefore evidence packaging before physical-effect authority is settled would risk packaging undefined claims.

### RFC-005 — Physical Effect / Recovery Model

RFC-005 consumes already-existing runtime/recovery foundations:

~~~text
M12 asynchronous action lifecycle
M13 deterministic dispatch/recovery/reconciliation
M14-M17 hardware/vendor boundaries
RFC-001 provenance
RFC-002 Equipment semantics
RFC-003 Procedure/Contract semantics
~~~

and feeds both RFC-004 and RFC-007.

Therefore RFC-005 is the current upstream dependency.

---

## 4. Decision-Leverage Test

RFC-005 addresses a product-defining failure mode:

~~~text
command may have crossed the physical boundary
process crashes
software restarts
physical world may already have changed
evidence may be incomplete or ambiguous
~~~

If Ganglion cannot represent this without:

- blind retry;
- guessed physical truth;
- stale authorization reuse;
- duplicated actuation;
- or unverifiable recovery state;

then stronger modeling, exploration, and evidence packaging do not solve the core equipment-control problem.

Conversely, if RFC-005 establishes a minimal fail-closed physical-effect model, RFC-004 can explore it and RFC-007 can package its evidence.

---

## 5. Why RFC-004 Is Not Next

RFC-004 has a strong existing deterministic software-state basis and is likely technically feasible.

But its promotion criteria include useful fault/ordering/timing counterexamples.

Without RFC-005, the explorer can search only a software abstraction of physical execution.

That is valuable later, but it is not currently the highest decision leverage.

RFC-004 therefore remains:

~~~text
Proposed
blocked on first accepted RFC-005 physical-effect/fault semantics
~~~

not rejected.

---

## 6. Why RFC-007 Is Not Next

RFC-007's core question is what exact evidence and assurance context should be bound into one run.

But several candidate fields are not meaningful until RFC-005 answers:

~~~text
what counts as authoritative physical-effect evidence?
what remains Unknown / Ambiguous?
what adapter capability actually justifies a claim?
what recovery evidence is sufficient?
~~~

Evidence packaging should follow semantic authority, not define it accidentally.

RFC-007 therefore remains Proposed.

---

## 7. Selected Next Topic

**Activate RFC-005 — Physical Effect and Recovery Model.**

Research mode:

~~~text
Convergence
~~~

Do not begin by enumerating every possible lifecycle stage or adapter feature.

Start with one narrow decision boundary that current repository behavior already exposes.

---

## 8. First RFC-005 Decision Target

The first question should be:

> After validated dispatch, what minimum distinctions must Ganglion preserve between external command acceptance, external execution lifecycle evidence, controller-observed Equipment Condition, and physical-effect truth so recovery never upgrades uncertain evidence into a stronger claim?

This directly tests the existing candidate statement:

~~~text
CommandAccepted
!= ExecutionStarted
!= EffectObserved
!= OutcomeConfirmed
~~~

against actual M12-M15 repository semantics.

Do not assume all four become universal lifecycle stages.

The research should first determine which are distinct **knowledge/evidence classes** and which lifecycle stages are device-specific.

---

## 9. Minimum Repository Evidence for the First RFC-005 Cycle

Audit only the files needed to settle that boundary:

~~~text
M12 asynchronous action lifecycle
M13 restart recovery / dispatch reconciliation
M14 hardware integration boundary
ActionDispatchReceipt / ActionOutcome
recovery reconciliation result/status types
checkpoint/restart barrier
hardware observation / authoritative snapshot semantics
RFC-001 provenance/evidence frontier
RFC-002 requested-operation vs observed-state boundary
RFC-003 dispatch-anchored response semantics
~~~

External prior art is only needed if repository semantics leave a real decision unresolved.

---

## 10. What Is Not Activated

This selection does not activate:

- adapter assurance levels;
- capability-based type implementation;
- physical timing/WCET;
- hybrid control / CBF;
- retry/cancellation policy;
- evidence bundle schema;
- explorer implementation;
- vendor SDK work;
- Safety certification.

Those remain dependent or deferred questions.

---

## 11. Conclusion

**Selected next active research topic: RFC-005 Physical Effect / Recovery Model.**

Reason:

~~~text
North-Star critical
+
upstream dependency of RFC-004 and RFC-007
+
current repository already exposes the ambiguity boundary
+
decision can materially invalidate or confirm Ganglion's equipment-control viability
~~~

RFC-004 and RFC-007 remain Proposed and should not be independently expanded until RFC-005 establishes the minimum physical-effect/evidence authority model they consume.

No implementation is authorized.

---

## 12. Reopening Conditions

Revisit this ordering if:

- RFC-005 becomes blocked on evidence that RFC-004 must generate first;
- RFC-007 reveals a mandatory evidence identity needed even to state RFC-005 semantics;
- a new product requirement makes bounded exploration the immediate decision blocker;
- or repository dependency declarations materially change.

Absent such a trigger, continue with the first narrow RFC-005 decision target.