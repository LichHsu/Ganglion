# RN-029 — Execution-Bound Effect Evidence Without Actual-Causality Overclaim

**Status:** Concluded — plain Condition satisfaction, temporal response evidence, and execution-bound effect evidence are distinct; CorrelationSequence/proximity do not establish per-execution attribution  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum evidence relationship is sufficient to bind a controller-observed effect/Condition occurrence to one specific ActionExecution without claiming stronger actual causality than the device/evidence source can justify?

---

## 2. Repository Boundary

Current hardware observations carry:

~~~text
HardwareSignalId
value / quality
logical timestamp
connection generation
optional CorrelationSequence
~~~

but no ActionExecutionId.

Current ActionOutcome evidence carries:

~~~text
ActionExecutionId
ActionIntentId
CorrelationSequence
status
logical timestamp
~~~

Outcome feedback can become SemanticInput, but the current SemanticInput surface preserves correlation context rather than the originating ActionExecutionId.

Therefore the current generic M14 observation surface cannot prove per-execution physical-effect attribution.

---

## 3. Three Accepted Evidence Relationships

### A0 — Shared Condition State

~~~text
Condition C is currently Satisfied / Unsatisfied / Unknown
~~~

No ActionExecution ownership is implied.

Examples:

~~~text
ClampClosed
VacuumEstablished
DoorClosed
~~~

A persistent level may legitimately satisfy multiple Procedure/Contract obligations.

### A1 — Temporal Response Evidence

~~~text
Condition C is observed/satisfied within
the response window opened by ActionExecution E
~~~

This establishes:

~~~text
evidence C satisfies obligation O(E)
~~~

but does not establish:

~~~text
E caused C
or
C belongs exclusively to E
~~~

A fresh post-dispatch observation is therefore stronger than A0 for temporal conformance but still not per-execution physical-effect attribution.

### A2 — Execution-Bound Effect Evidence

~~~text
evidence item X is explicitly reported/attested
for ActionExecution E by an authority-bearing source
~~~

This requires an evidence source that can preserve an explicit identity relationship between:

~~~text
ActionExecutionId
<-> device/external execution identity
<-> effect evidence identity
~~~

or directly emit effect evidence carrying the Ganglion ActionExecution identity under a defined adapter contract.

A2 supports the claim:

> this effect evidence is evidence for this ActionExecution.

It still does not automatically establish counterfactual or structural actual causality.

---

## 4. Relation Vocabulary

RFC-005 should avoid generic:

~~~text
caused-by
~~~

for this layer.

Research-level relation names:

~~~text
satisfies-obligation
    Condition/evidence -> ObligationInstance

effect-evidence-for
    authority-bearing effect evidence -> ActionExecution
~~~

`effect-evidence-for` means the evidence source explicitly associates the evidence with the execution under its declared authority.

It does not mean:

~~~text
actual-cause-of
sole-cause-of
necessary-cause-of
~~~

Those remain RFC-001 C3 actual-causality territory.

---

## 5. CorrelationSequence Is Insufficient

RN-024 already establishes CorrelationSequence as context/grouping rather than semantic instance identity.

Therefore:

~~~text
same CorrelationSequence
+ temporal proximity
+ same equipment
~~~

is insufficient for A2.

It may help locate candidate evidence, but cannot be the authority that upgrades A0/A1 into execution-bound effect evidence.

---

## 6. Fresh Post-Dispatch Observation

Example:

~~~text
E1 = Vacuum.Enable dispatched at T0
VacuumEstablished becomes Satisfied at T0 + 200 ms
~~~

Without an explicit execution/effect identity relationship:

~~~text
ResponseWithin(E1, VacuumEstablished, 1500 ms)
    may be satisfied
~~~

but the allowed claim is only:

> VacuumEstablished was known satisfied within E1's response window.

Forbidden stronger claim:

> E1 caused VacuumEstablished.

---

## 7. Manual / External Intervention

Suppose:

~~~text
E1 dispatched
operator manually opens a valve
VacuumEstablished becomes Satisfied
~~~

For a plain RFC-003 `ResponseWithin` requirement, the Condition may still satisfy the obligation because that Contract asks for state satisfaction, not causal attribution.

If the product requirement instead says:

~~~text
E1 itself must produce the effect
~~~

then A0/A1 evidence is insufficient.

The requirement needs A2 execution-bound effect evidence or reaches an evidence frontier.

This prevents temporal success from being silently upgraded into causal success.

---

## 8. Device-Native Execution Identity

A strong A2 path can conceptually be:

~~~text
ActionExecution E
    <-> DeviceExecution D

DeviceEffectEvidence X
    carries D

adapter authority:
    D maps uniquely to E

therefore:
    X effect-evidence-for E
~~~

The exact DeviceExecution identity field/schema is not selected.

Required semantic properties are:

- stable identity across dispatch/reconcile where restart-safe claims are made;
- unambiguous mapping to one ActionExecution unless multi-execution semantics are explicitly declared;
- evidence source authority for the claimed effect;
- deterministic preservation in recovery/evidence surfaces.

---

## 9. One Observed State and Multiple Commands

For A0 shared level state:

~~~text
VacuumEstablished = Satisfied
~~~

may legitimately satisfy multiple plain waits/Contracts.

For A1:

one observation may fall within multiple overlapping response windows and satisfy each state-based obligation.

This is not mis-correlation when the requirement is only state satisfaction.

For A2:

execution-bound evidence must not be reused as effect evidence for another ActionExecution unless the evidence authority explicitly states that the same effect evidence applies to multiple executions.

Default:

~~~text
A2 evidence bound to E1
!= A2 evidence for E2
~~~

---

## 10. Recovery Consequence

After restart:

~~~text
execution reconciliation evidence
and
equipment observation evidence
~~~

may be combined only according to declared relationships.

Examples:

### Current snapshot only

~~~text
ClampClosed = Satisfied
~~~

gives A0 current-state evidence.

It does not retroactively create A2 for a pre-crash Clamp.Close execution.

### Recovered ActionOutcome.Completed + current snapshot

Both facts may coexist:

~~~text
E1 lifecycle Completed
ClampClosed current Satisfied
~~~

but they still do not become A2 merely because they are consistent.

### Device-native execution-bound effect record

If the reconciler/device provides effect evidence explicitly bound through the same stable device execution identity, A2 may be reconstructed.

---

## 11. Evidence Strength Is Requirement-Relative

RFC-005 must not force every Operation to require A2.

Different requirements may need different strength:

~~~text
state requirement
    A0 may be enough

bounded response requirement
    A1 may be enough

per-command effect confirmation
    A2 required

actual-cause analysis
    outside RFC-005 base model / RFC-001 C3
~~~

This keeps the model device-independent and avoids unnecessary adapter burden.

---

## 12. Conclusion

**Hypothesis result: EXPLICIT EXECUTION-BOUND EFFECT EVIDENCE REQUIRED FOR PER-COMMAND ATTRIBUTION.**

Accepted distinction:

~~~text
A0 Shared Condition State
A1 Temporal Response Evidence
A2 Execution-Bound Effect Evidence
C3 Actual Causality (separate / stronger)
~~~

Current M14 observation + CorrelationSequence is sufficient for A0/A1-style state/temporal reasoning but not A2.

A2 requires an explicit authority-bearing identity relationship between effect evidence and ActionExecution.

`effect-evidence-for` is an evidence association, not a generic causal edge.

No hardware frame field, DeviceExecutionId schema, adapter API, log schema, Runtime change, or causal-analysis implementation is authorized.

---

## 13. Next RFC-005 Research Question

> What minimum physical-effect identity is needed when one ActionExecution can produce partial, repeated, continuous, or externally modified effects, and when is a single terminal `Completed` status insufficient to represent recoverable physical reality?

Use concrete action classes rather than inventing a universal effect object first.

Candidate classes:

~~~text
discrete idempotent set-state action
position/motion action
long-running process action
~~~

---

## 14. Reopening Conditions

Reopen RN-029 if a supported hardware contract can prove CorrelationSequence alone is a unique authority-bearing execution/effect identity, if every supported operation normatively defines state satisfaction as per-command effect confirmation, or if a representative device cannot expose any stable evidence association stronger than temporal proximity.