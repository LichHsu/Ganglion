# RN-030 — Minimal Physical-Effect Identity Across Action Classes

**Status:** Concluded — no universal PhysicalEffect instance is required; ActionExecution + semantic effect subject + evidence occurrence is sufficient for the first action classes  
**Research parent:** RFC-005 — Physical Effect / Recovery Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum physical-effect identity is needed when one ActionExecution can produce partial, repeated, continuous, or externally modified effects, and when is a single terminal `Completed` status insufficient to represent recoverable physical reality?

Concrete classes:

~~~text
A. discrete idempotent set-state action
B. position / motion action
C. long-running process action
~~~

---

## 2. Reject a Universal PhysicalEffect Object

The first model does not require:

~~~text
PhysicalEffectId
PhysicalEffect lifecycle object
one effect instance per command
~~~

for all operations.

Existing accepted identities already provide the minimum axes:

~~~text
ActionExecutionId
    identifies one external execution attempt

RFC-002 Observation / Condition identity
    identifies the physical/controller-known effect subject

evidence occurrence identity / boundary
    identifies a particular observation, lifecycle report, or effect-evidence fact
~~~

For A2 execution-bound evidence from RN-029, the minimum conceptual key is:

~~~text
ActionExecution
+ effect subject
+ evidence occurrence
~~~

not a second parallel execution object.

---

## 3. Effect Subject

An effect subject is the semantic thing about the equipment that matters to the requirement.

Prefer existing RFC-002 identities:

~~~text
Condition
Observation
~~~

Examples:

~~~text
ClampClosed
VacuumEstablished
AxisAt(Process)
AxisSettled
ProcessActive
TemperatureInRange
ProcessComplete
~~~

Do not create a new top-level Effect primitive when an existing Observation/Condition already names the relevant physical meaning.

---

## 4. Class A — Discrete Idempotent Set-State

Examples:

~~~text
Clamp.Close
Vacuum.Enable
Valve.Open
~~~

Typical effect semantics:

~~~text
requested operation
-> shared persistent level Condition
~~~

For example:

~~~text
Clamp.Close
-> ClampClosed
~~~

The physical state is shared equipment state, not naturally owned forever by one execution.

Repeated executions may converge on the same state:

~~~text
E1 Clamp.Close
E2 Clamp.Close
ClampClosed = Satisfied
~~~

No separate PhysicalEffectId is required.

Per-command confirmation, when required, uses A2:

~~~text
effect evidence X
    effect-evidence-for E1
    subject = ClampClosed
~~~

Current authoritative snapshot after restart can re-establish `ClampClosed` as A0 state evidence without retroactively attributing it to E1/E2.

---

## 5. Class B — Position / Motion

Example:

~~~text
TransferAxis.MoveTo(Process)
~~~

One ActionExecution may generate:

~~~text
motion started lifecycle evidence
multiple position observations
target-reached evidence
settled evidence
terminal lifecycle outcome
~~~

The recoverable physical reality may therefore include several semantic subjects:

~~~text
AxisPosition
AxisAt(Process)
AxisSettled
MotionFault
~~~

Partial motion is represented by observations/evidence over those subjects, scoped to the same ActionExecution when A2 authority exists.

No separate effect instance is needed merely because the evidence is repeated.

`Completed` alone is insufficient to prove target position or settled state unless an explicit adapter/Equipment contract declares that `Completed` is authoritative for those exact effect subjects.

---

## 6. Class C — Long-Running Process

Examples:

~~~text
PumpDown
HeatTo
ProcessRecipe
CoolDown
~~~

One execution may have:

~~~text
continuous measurements
intermediate thresholds
dwell intervals
temporary excursions
terminal lifecycle status
~~~

A final `Completed` status cannot reconstruct history-dependent requirements such as:

~~~text
temperature remained in range for 30 s
pressure crossed threshold before step B
process stayed active without interruption
~~~

Those requirements need retained observation/effect evidence or an authority-bearing summary/attestation whose semantics explicitly cover the required interval.

Again, multiple evidence occurrences over existing semantic subjects are sufficient; a universal PhysicalEffect object is not required.

---

## 7. Partial Effects

`Failed` does not imply zero effect.

For any action class:

~~~text
ActionOutcome.Failed
~~~

may coexist with:

~~~text
some physical movement occurred
valve changed state
temperature increased
material partially processed
~~~

Therefore partial effect is represented by the evidence actually available for relevant effect subjects.

Do not encode:

~~~text
Failed -> no effect
~~~

as a generic rule.

---

## 8. Repeated / Continuous Evidence

Repeated or continuous evidence does not require repeated effect identities.

Conceptually:

~~~text
ActionExecution E1
effect subject AxisPosition

evidence X1 at T1
evidence X2 at T2
evidence X3 at T3
~~~

Each evidence occurrence has its own provenance/time/quality.

If A2 authority exists, each may be `effect-evidence-for E1`.

The stream is evidence about one execution and one semantic subject; it is not a chain of synthetic PhysicalEffect instances.

---

## 9. External Modification After Completion

Example:

~~~text
E1 Clamp.Close
ActionOutcome.Completed
ClampClosed = Satisfied

later manual intervention
ClampClosed = Unsatisfied
~~~

The later observation changes current Equipment Condition.

It does not rewrite:

~~~text
E1 lifecycle evidence
historical effect evidence for E1
~~~

Therefore recovery must preserve:

~~~text
historical execution/effect evidence
!=
current equipment state
~~~

This is another reason `Completed` cannot stand in for current physical reality.

---

## 10. When `Completed` Is Sufficient

`Completed` is sufficient for a physical-effect claim only when an explicit authority-bearing contract defines:

~~~text
Completed for operation O
    attests effect subject(s) S
    with defined extent / semantics
~~~

and the evidence remains recoverable under the deployment's reconciliation contract.

Without that declaration:

~~~text
Completed
    = E1 lifecycle evidence only
~~~

as established in RN-028.

---

## 11. Minimal Identity Model

The first cross-action-class model is:

~~~text
Operation definition
    defines / references relevant effect subjects

ActionExecution
    identifies one external execution

EffectSubject
    normally existing Observation / Condition identity

EffectEvidenceOccurrence
    carries time / quality / provenance

optional A2 relation:
    EffectEvidenceOccurrence
        effect-evidence-for ActionExecution
~~~

No universal PhysicalEffectId is required.

---

## 12. Recovery Consequence

Recovery questions separate into:

~~~text
Did this execution exist / what lifecycle evidence exists?
    -> execution reconciliation

What is the equipment known to be like now?
    -> authoritative observation reconciliation

What effect evidence is explicitly bound to this execution?
    -> A2 effect evidence reconciliation when supported
~~~

These may yield different answers and must not be collapsed.

---

## 13. Conclusion

**Hypothesis result: MINIMAL TUPLE MODEL SUPPORTED; UNIVERSAL PHYSICALEFFECT OBJECT REJECTED.**

Across the first three action classes:

~~~text
ActionExecution
+ existing semantic effect subject
+ evidence occurrence
+ optional effect-evidence-for relation
~~~

is sufficient to represent shared state, partial effects, repeated/continuous evidence, and execution-bound confirmation.

`Completed` is not a generic substitute for effect evidence or current Equipment Condition.

No EffectId schema, continuous-signal model, adapter API, log format, Runtime change, or operation profile implementation is authorized.

---

## 14. Next RFC-005 Research Question

> After restart, is execution reconciliation alone sufficient to reopen control, or must recovery readiness also require re-established Equipment observation validity for control-relevant level Conditions before new actuation can resume?

This should audit the current M15 ordering:

~~~text
restore
-> execution reconciliation
-> lifecycle Active / host Ready

while the hardware gateway may still be disconnected or awaiting a new authoritative snapshot.

---

## 15. Reopening Conditions

Reopen RN-030 if a representative action requires a recoverable physical entity that cannot be represented as execution + semantic subject + evidence occurrences, if a device exposes independently addressable physical-effect instances with lifecycle semantics material to recovery, or if typed continuous-valued semantics cannot fit the RFC-002 Observation/Condition boundary.