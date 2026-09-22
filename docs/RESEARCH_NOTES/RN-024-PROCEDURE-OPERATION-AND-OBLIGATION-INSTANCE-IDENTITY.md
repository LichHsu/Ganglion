# RN-024 — Procedure, Operation, and Obligation Instance Identity

**Status:** Concluded — CorrelationSequence remains context only; Procedure/Operation/obligation instances require explicit semantic occurrence identity  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> When multiple Procedure/Operation executions repeat or overlap, what minimum identity prevents `within`, `before`, and WHY-NOT from matching evidence from the wrong instance?

Target chain:

~~~text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecution
-> obligation / Condition evaluation
~~~

RN-024 tests whether existing `CorrelationSequence` is sufficient or whether RFC-003 needs higher-level semantic occurrence identity.

---

## 2. Existing CorrelationSequence Semantics

Current Runtime behavior:

~~~text
external root Spike
    CorrelationSequence = supplied value
    or root Spike.Sequence when omitted

generated Spikes
    propagate CorrelationSequence

ActionIntent
    copies source Spike.CorrelationSequence

ActionDispatchReceipt / ActionOutcome
    preserve the same correlation

OutcomeFeedbackAdapter
    copies ActionOutcome.CorrelationSequence into feedback SemanticInput
~~~

This makes CorrelationSequence useful for carrying one execution context through Runtime -> Action -> Outcome -> feedback.

But RFC-001 already establishes:

~~~text
semantic identity
!= evidence-record identity
!= correlation token
!= run/evidence scope
~~~

and explicitly states that correlation does not create causal edges.

---

## 3. CorrelationSequence Is Not Sufficient

### 3.1 One correlation may cover multiple semantic occurrences

One root input may fan out into multiple generated spikes and multiple ActionIntents while preserving one CorrelationSequence.

Therefore:

~~~text
same CorrelationSequence
does not imply
same OperationInvocation
~~~

### 3.2 One Procedure may contain multiple Operations

A Transfer instance may request:

~~~text
Clamp.Close
ChuckVacuum.Enable
TransferAxis.MoveTo(Process)
~~~

All may legitimately share one broad transaction/context correlation while remaining different Operation invocations.

### 3.3 One Operation may repeat within one Procedure

Future retry, repeated move, or repeated sampling semantics may invoke the same Operation definition multiple times.

A grouping token cannot distinguish:

~~~text
MoveTo(Process) attempt 1
from
MoveTo(Process) attempt 2
~~~

### 3.4 Caller-supplied correlation may be reused

External inputs may supply a correlation explicitly.

RFC-003 cannot assume every external integrator uses it as a globally unique Procedure instance key.

Therefore CorrelationSequence remains:

> useful context/grouping evidence, not canonical Procedure/Operation occurrence identity.

---

## 4. Prior-Art Check

OpenTelemetry makes a similar distinction between a broad TraceId and individual SpanId values: one trace groups related work while each span identifies a particular operation occurrence.

References:

- https://opentelemetry.io/docs/specs/otel/trace/api/
- https://opentelemetry.io/docs/specs/otel/overview/

Workflow/message systems such as Camunda likewise require correlation to select the intended active process/message subscription and warn that duplicate ambiguous subscriptions can produce non-deterministic matching.

References:

- https://docs.camunda.io/docs/components/concepts/workflow-patterns/
- https://docs.camunda.io/docs/components/concepts/messages/

RN-024 does not adopt tracing or BPMN identity models. The relevant lesson is only:

> grouping context and individual execution-instance identity are different responsibilities.

---

## 5. Minimum Semantic Identity Chain

### P1 — ProcedureInstance

A deterministic semantic occurrence of invoking one Procedure definition.

Conceptually:

~~~text
ProcedureDefinition Transfer
    -> ProcedureInstance P
~~~

`ProcedureInstance` scopes:

- ordered Procedure progression;
- active `await` steps;
- subordinate Operation invocations;
- Procedure terminal result;
- Procedure-level diagnostics.

It is a semantic occurrence identity, not a random globally unique run identifier.

Recovery/replay may intentionally reproduce the same deterministic semantic identity under the same execution history.

Outer evidence/run scope still disambiguates separate executions where necessary.

### P2 — OperationInvocation

A deterministic semantic occurrence of requesting one RFC-002 Operation.

Conceptually:

~~~text
ProcedureInstance P
    -> OperationInvocation O1 = Clamp.Close
    -> OperationInvocation O2 = ChuckVacuum.Enable
    -> OperationInvocation O3 = MoveTo(Process)
~~~

Repeated invocations of the same Operation definition require distinct OperationInvocation identities.

### P3 — ActionIntent

For a leaf physical Operation, lowering explicitly projects an OperationInvocation to one or more lower-level ActionIntent occurrences as defined by the Operation lowering contract.

Current ActionIntentId remains the lower-level request identity.

It is not promoted to the high-level OperationInvocation identity because:

- composite Operations may have no single ActionIntent;
- one high-level invocation may lower differently across compiler versions;
- high-level identity must survive compiler topology changes.

### P4 — ActionExecution

After validated dispatch:

~~~text
ActionExecutionId
~~~

is the external execution identity for the dispatched ActionIntent.

It remains distinct from OperationInvocation.

The required relationship is typed projection/correspondence, not identity equality.

---

## 6. Obligation Instance Identity

`within`, `before`, `await`, and similar semantics create obligation occurrences.

RN-024 does not require a random standalone ObligationInstanceId.

The minimum canonical identity may be represented semantically as:

~~~text
ObligationInstanceKey
    = ObligationDefinition
    + TriggerOccurrenceIdentity
~~~

Examples:

~~~text
Procedure await-step
    = ProcedureInstance
      + canonical step/obligation definition
      + activation occurrence when repetition is possible

dispatch-response Contract
    = ContractRuleId
      + ActionExecutionId / dispatch occurrence
~~~

The representation remains future design.

The semantic requirement is:

> two concurrently open obligations must never be indistinguishable merely because they reference the same Condition or share CorrelationSequence.

---

## 7. Level Condition Evidence Does Not Need Invocation Ownership

This is an important limitation.

For a persistent level Condition such as:

~~~text
VacuumEstablished
ClampClosed
DoorClosed
~~~

RN-023 defines a current valid controller-known level.

An obligation evaluates that level within its own boundary/window.

Therefore:

~~~text
Condition evidence
does not automatically belong to one OperationInvocation
~~~

and the same valid level may legitimately satisfy multiple simultaneous obligations.

Example:

~~~text
VacuumEstablished already Satisfied

OperationInvocation A opens await VacuumEstablished
OperationInvocation B opens await VacuumEstablished

both may complete immediately
~~~

under the current plain level semantics.

This is not cross-instance mis-correlation; it is the declared meaning of a shared level Condition.

---

## 8. Fresh / Per-Invocation Effect Requires Stronger Correlation

A stronger requirement such as:

~~~text
the VacuumEstablished occurrence caused by this Enable invocation
~~~

or:

~~~text
VacuumEstablished must transition after this dispatch
~~~

cannot be satisfied merely by reading the global level.

It requires explicit occurrence/effect semantics and a trustworthy relation such as:

~~~text
ConditionOccurrence
    related-to ActionExecutionId
or
    related-to OperationInvocationId
~~~

when the evidence source can actually justify that relation.

RFC-003 must not infer such ownership from:

- temporal proximity;
- equal CorrelationSequence alone;
- matching equipment name;
- generated Runtime topology.

If the physical/evidence boundary cannot establish the relation, the result must remain weaker or reach an evidence frontier.

Actual physical-effect authority remains related to RFC-005.

---

## 9. Repeated / Overlapping Transfer Example

Assume:

~~~text
ProcedureInstance P1 = Transfer #1
ProcedureInstance P2 = Transfer #2
~~~

Each invokes:

~~~text
O1 = ChuckVacuum.Enable under P1
O2 = ChuckVacuum.Enable under P2
~~~

After dispatch:

~~~text
E1 = ActionExecution for O1
E2 = ActionExecution for O2
~~~

The two response obligations are:

~~~text
R1 = response rule + E1 dispatch
R2 = response rule + E2 dispatch
~~~

Even if:

~~~text
CorrelationSequence(P1 path) == CorrelationSequence(P2 path)
~~~

R1 and R2 remain distinct because their semantic trigger occurrences are distinct.

For a plain persistent `VacuumEstablished` level, one valid satisfied level may satisfy both.

For a fresh-per-dispatch requirement, each must instead match an explicitly correlated post-dispatch occurrence/effect relation.

---

## 10. WHY-NOT Consequence

Instance-correct diagnostics must ask:

~~~text
WHY-NOT did ProcedureInstance P1 progress?
~~~

not merely:

~~~text
WHY-NOT did Transfer progress?
~~~

Likewise:

~~~text
WHY-NOT did OperationInvocation O1 dispatch?
~~~

must not be answered using rejection/denial evidence for O2.

RFC-006 blocker semantics can be reused once the query is scoped to the correct semantic occurrence.

---

## 11. Offline Evidence Requirement

Future retained evidence sufficient for instance-correct Procedure/Contract diagnostics must expose or reconstruct the correspondence:

~~~text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecution after dispatch
-> obligation trigger / result
~~~

plus the Condition evidence needed by the selected Condition semantics.

Current ExecutionLogSchemaVersion 1 preserves:

~~~text
ActionIntentId
ActionExecutionId
CorrelationSequence
action lifecycle records
~~~

but has no RFC-003 ProcedureInstance / OperationInvocation / obligation identity because those semantics do not yet exist.

This is a future evidence/design input, not a reason to overload CorrelationSequence.

---

## 12. M19 Compatibility

M19 already supports:

~~~text
correlateBy[]
~~~

using exact attribute equality.

This demonstrates that independent frozen-log verification can evaluate instance-scoped rules when the required identity attributes exist.

Future RFC-003 contracts may therefore compile semantic instance identity into verifier-side correlation criteria without making ordinary execution consume the Contract.

However current M19 attributes do not by themselves create the missing high-level Procedure/Operation identity.

---

## 13. Identity Scope and Replay

ProcedureInstanceId and OperationInvocationId should follow the existing Ganglion semantic-identity discipline:

~~~text
deterministic semantic occurrence identity
!= random global run key
!= log sequence
!= trace index
!= CorrelationSequence
~~~

On deterministic replay of the same execution history, identities should reproduce consistently.

Across independent runs, evidence/run scope remains part of comparison and storage context.

RN-024 does not select the concrete ID encoding.

---

## 14. Conclusion

**Hypothesis result: CORRELATIONSEQUENCE-AS-INSTANCE-ID REJECTED.**

The minimum RFC-003 instance model is:

~~~text
ProcedureDefinition
    -> ProcedureInstance

Operation definition
    -> OperationInvocation scoped by ProcedureInstance

leaf OperationInvocation
    -> explicit projection to ActionIntent

validated dispatch
    -> ActionExecutionId

ObligationInstance
    -> obligation definition + exact trigger occurrence
~~~

`CorrelationSequence` remains useful propagated context/grouping but is not the semantic authority for any of these identities.

Persistent level Condition evidence remains shared state and does not require per-invocation ownership.

Per-invocation fresh/effect claims require explicit correlated occurrence/effect evidence and must never be inferred from proximity or correlation tokens alone.

No ID encoding, source syntax, log/schema change, Runtime field, procedure engine, or contract implementation is authorized.

---

## 15. Next RFC-003 Research Question

With Procedure/Operation/obligation instance scope fixed, the next narrow question is:

> What is the minimum temporal operator set actually required by the first five real equipment properties, and which operators can share identical semantics across Procedure evaluation, offline Contract verification, and bounded model exploration?

Start from concrete properties, not a general temporal-logic catalog.

Candidate concrete properties should include:

~~~text
1. ClampClosed required before Vacuum.Enable
2. VacuumEstablished within 1500 ms after Vacuum dispatch
3. no MoveTo while DoorOpen
4. no more than one active TransferAxis execution
5. after ServoFault, no MoveTo until RecoveryEstablished
~~~

Do not add an operator unless one of the concrete properties requires it.

---

## 16. Reopening Conditions

Reopen RN-024 if a concrete execution model proves CorrelationSequence is guaranteed unique per semantic invocation, if overlapping Procedure instances are forbidden by a stronger accepted architecture rule, if level Conditions must become per-invocation state, or if offline evidence cannot preserve the required semantic instance chain.

Do not reopen merely because a tracing or workflow framework uses a different identifier naming convention.