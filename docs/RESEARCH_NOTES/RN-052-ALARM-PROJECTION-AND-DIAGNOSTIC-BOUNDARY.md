# RN-052 — Alarm Projection, Acknowledgement, and Diagnostic-Finding Boundary

**Status:** Concluded — Alarm is a product projection over authoritative semantic evidence; acknowledgement/clear never rewrite underlying control facts  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is an operational Alarm versus a Runtime/Safety/recovery fact or verifier/diagnostic finding, and how can Alarm lifecycle/history remain useful without becoming causal control state?

---

## 2. Alarm Is a Projection, Not a New Authority

Accepted direction:

~~~text
authoritative semantic evidence
    ↓
AlarmPolicy
    ↓
AlarmProjection
    ↓
AlarmInstance / AlarmHistory
~~~

Alarm does not create:

~~~text
Safety denial
Runtime fault
Equipment Condition
ActionOutcome
recovery ambiguity
verification finding
~~~

It projects those facts into an operator/product-facing lifecycle.

Therefore:

> control semantics remain correct even if the Alarm UI/database is unavailable.

---

## 3. Source Evidence Classes

Candidate alarm sources include existing accepted facts such as:

~~~text
ProductionHostFault / FaultRaised
SafetyDecision denied + reason(s)
ActionOutcome Failed
RFC-005 recovery Missing / Ambiguous
CommunicationLost Condition
Equipment/physical-effect mismatch evidence
resource-limit fault
RFC-003 Contract violation
RFC-007 Assessment / verifier finding
~~~

These source classes remain distinct.

Alarm projection must not flatten their semantic meaning into one generic `Fault = true` value.

---

## 4. Not Every Source Fact Is Automatically an Alarm

Examples:

~~~text
SafetyDenied
~~~

may be:

- a meaningful operator alarm;
- an expected rejected manual request;
- a normal guard during commissioning;
- a diagnostic event only.

Likewise:

~~~text
ActionOutcome.Failed
~~~

may or may not require a latched operator alarm depending on the Operation/equipment context.

Therefore:

> AlarmPolicy decides which semantic facts are promoted to operator-facing alarms.

Do not hard-code `every denial/finding = alarm`.

---

## 5. Alarm Definition / Policy

First research-level AlarmDefinition contains semantic policy such as:

~~~text
AlarmDefinition identity
source selector / predicate
subject scope
operator-facing category/message key
severity/classification
latching policy
clear criterion
acknowledgement requirement if any
~~~

Display localization/text is presentation metadata.

Severity is operational prioritization and must not be treated as Safety authority or evidence strength.

---

## 6. Alarm Instance Identity

AlarmInstance is one product occurrence/projection of one AlarmDefinition over a semantic subject/scope.

Conceptually:

~~~text
AlarmDefinition
+ subject identity
+ opening source-evidence occurrence/boundary
-> AlarmInstance
~~~

Repeated distinct openings create distinct history occurrences unless the declared latching/coalescing policy keeps the same instance active.

Exact ID encoding is not selected.

---

## 7. First Alarm Lifecycle

Minimal operator-facing lifecycle:

~~~text
Raised
Active
Acknowledged?   (orthogonal operator action)
Cleared
~~~

`Acknowledged` is deliberately orthogonal to whether the semantic condition remains active.

Examples:

~~~text
Safety-denial alarm Active + Acknowledged
    underlying SafetyDecision remains denied

CommunicationLost Active + Acknowledged
    CommunicationLost Condition remains active
~~~

Do not encode:

~~~text
Ack -> clear source fault
Ack -> allow action
Ack -> resume Procedure
~~~

---

## 8. Clear Must Be Evidence-Based

Alarm clear occurs only when its declared clear criterion is supported by semantic evidence.

Examples:

~~~text
CommunicationLost
    clear when communication-valid Condition is re-established under current epoch

RecoveryAmbiguous
    clear only after a new accepted recovery/reconciliation state makes the ambiguity no longer active

Host fault
    may require new host/session activation rather than an operator Ack
~~~

An operator `Clear` button cannot manufacture the underlying evidence.

If a product permits manual reset of a latched AlarmInstance after the source has cleared, that reset changes only Alarm projection state.

---

## 9. Latching

Latching belongs to AlarmPolicy, not source semantics.

~~~text
source becomes inactive
but alarm remains latched
until acknowledgement/reset condition
~~~

is valid product behavior.

But the AlarmHistory must still preserve:

~~~text
source-active interval
projection/latch interval
~~~

as separate concepts.

Do not make a latched alarm imply the underlying fault is still physically/control-semantically active.

---

## 10. Alarm History

AlarmHistory is append-only product evidence derived from:

~~~text
AlarmInstance raised/acknowledged/cleared transitions
+ source evidence references
+ actor identity for acknowledgement/reset where applicable
~~~

It is useful for operations/audit but remains downstream of control evidence.

Deleting/archiving AlarmHistory must not alter Runtime/Safety/equipment state.

---

## 11. Diagnostic Finding Versus Alarm

A diagnostic/verifier finding answers:

> what did an analyzer conclude from some evidence under a specific analysis contract?

An operational Alarm answers:

> what operator-facing condition/event does the configured product policy want surfaced for this equipment/run?

Therefore:

~~~text
Finding
!=
Alarm
~~~

One finding may:

- project to no alarm;
- project to one maintenance/engineering alarm;
- contribute to an incident/report only;
- be discovered long after the physical run ended.

---

## 12. Offline Verifier Findings Cannot Retroactively Affect Control

RFC-007 Assessments may be produced after the run.

If a verifier later reports:

~~~text
PROPERTY FAILED
~~~

the product may project this to:

~~~text
post-run quality/engineering alarm
incident
non-conformance record
~~~

but it cannot retroactively become a live control condition that should have blocked the already-completed run.

A live control interlock must exist in Runtime/Safety/Procedure semantics independently.

---

## 13. Operational Alarm Versus Evidence Completeness

An Alarm projection must preserve source evidence status.

Examples:

~~~text
RecoveryAmbiguous
    source knowledge itself is ambiguous

Verifier finding from Partial evidence
    finding/evidence frontier must remain visible
~~~

Alarm severity/acknowledgement must not erase RFC-007 Complete/Partial/Unavailable/Invalid distinctions.

---

## 14. Alarm Policy Changes

Changing AlarmPolicy may change what operators see without changing the historical control run.

Therefore AlarmPolicy has its own version/identity.

For one historical AlarmHistory entry, evidence should bind:

~~~text
AlarmDefinition/Policy identity
source evidence identity
projection result
~~~

Reprocessing the same historical run under a newer AlarmPolicy is a new derived projection/assessment, not mutation of old history.

---

## 15. Alarm Does Not Own Recovery

Rejected:

~~~text
operator clears RecoveryAmbiguous alarm
-> system assumes recovery succeeded
~~~

Accepted:

~~~text
recovery semantics produce new valid state/evidence
-> AlarmPolicy observes source no longer active
-> AlarmInstance may clear
~~~

Same applies to Safety denial, physical effect mismatch, and host faults.

---

## 16. Runtime/Product Boundary

Control path publishes/retains semantic facts.

Product Alarm subsystem may:

~~~text
project
prioritize
acknowledge
latch
historize
notify
~~~

but must not:

~~~text
change neuron/Procedure state
authorize ActionIntent
rewrite SafetyDecision
manufacture Equipment Condition
resolve recovery ambiguity
rewrite verifier findings
~~~

---

## 17. Conclusion

**Hypothesis result: ALARM-AS-EVIDENCE-PROJECTION SUPPORTED.**

Accepted first model:

~~~text
Semantic source evidence
    -> versioned AlarmPolicy
    -> AlarmInstance
       Raised / Active / Ack / Cleared
    -> append-only AlarmHistory
~~~

Alarm acknowledgement and clear are product projection actions, never substitutes for underlying semantic evidence or authority.

Verifier/diagnostic findings and operational alarms remain distinct, with explicit policy-based projection between them.

No Alarm API/schema/database, notification system, severity taxonomy, UI, or control integration is authorized.

---

## 18. Next RFC-008 Research Question

> Which product state must remain outside deterministic NCS semantics, and what exact admission boundary turns product-side Job/manual/alarm/recipe actions into control-relevant semantic inputs without coupling HMI/product service availability to machine execution?

After that boundary, validate one complete recipe + Job + commissioning + alarm scenario before RFC-008 closure.

---

## 19. Reopening Conditions

Reopen RN-052 if a representative operation requires alarm acknowledgement to participate directly in Safety/control semantics, if one source fact cannot support deterministic alarm instance lifecycle without additional semantic identity, or if target regulations require a stronger normative alarm state model.