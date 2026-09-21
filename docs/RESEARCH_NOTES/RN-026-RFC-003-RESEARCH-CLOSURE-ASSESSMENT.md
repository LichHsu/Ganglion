# RN-026 — RFC-003 Research Closure Assessment

**Status:** Concluded — first Control Contract / Procedure semantic direction is research-complete  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Purpose

RN-026 assesses RFC-003 against its promotion criteria without adding new temporal operators.

Decision target:

> Are RN-021 through RN-025 sufficient to close the first RFC-003 research direction, or does one decision-bearing semantic gap still block promotion?

---

## 2. Important Correction to the Original RFC Framing

RFC-003 originally asked whether one bounded control-contract model could serve static analysis, model exploration, and offline evidence verification.

RN-021 shows that this wording must not be interpreted as:

~~~text
one artifact / one semantic object
that both drives execution and independently verifies it
~~~

That model is rejected.

The accepted interpretation is:

~~~text
one shared semantic kernel
    Condition truth / validity
    semantic occurrence identity
    logical-time windows
    interval scope
    active-instance counting

with two authority surfaces

Procedure
    causal progression
    lowers into existing Ganglion execution semantics

Control Contract
    observational obligation
    remains independent of ordinary execution
~~~

This correction preserves M19 black-box verification and avoids a second execution engine.

---

## 3. Promotion Criterion — Operator Semantics

**SATISFIED.**

RN-025 defines the first bounded Equipment Contract basis:

~~~text
RequireAt
ResponseWithin
ForbidWhile
MaxOpen
ForbidUntil
~~~

Each operator has:

- trigger/scope semantics;
- Condition/occurrence interpretation;
- instance-scoping requirements;
- deterministic treatment of Satisfied / Unsatisfied / Unknown;
- evidence-frontier behavior.

Broad LTL/CTL-style operator expansion is explicitly rejected without a concrete requirement.

---

## 4. Promotion Criterion — Boundedness

**SATISFIED.**

First-basis evaluation is finite-evidence friendly:

~~~text
RequireAt
    local semantic boundary

ResponseWithin
    explicit finite deadline D

ForbidWhile
    local boundary + reconstructed level

MaxOpen
    finite active-instance counter

ForbidUntil
    finite interval state over retained execution scope
~~~

No accepted operator requires an unbounded future wait to decide a completed frozen execution.

An open `ForbidUntil` interval at end-of-run does not itself require the closing event to occur; it only prohibits the target while the interval remains open.

---

## 5. Promotion Criterion — Missing-Data and Unknown Behavior

**SATISFIED.**

RN-023 and RN-025 distinguish three different cases.

### Semantic Unsatisfied

~~~text
complete evidence
+ Condition = Unsatisfied
~~~

The requirement is not satisfied at that boundary.

### Semantic Unknown

~~~text
complete evidence
+ Condition = Unknown
~~~

The controller lacks justified knowledge.

This does not assert physical false, but a requirement that demands known satisfaction is not conformant.

Diagnostics must retain the epistemic reason.

### Evidence Gap

~~~text
required retained evidence missing / truncated / unverifiable
~~~

Result reaches:

~~~text
Partial / Unavailable
~~~

rather than inferring Unsatisfied or Unknown from absence.

Exact report-enum naming remains design work; the semantic distinction is resolved.

---

## 6. Promotion Criterion — Runtime / Offline Applicability

**SATISFIED WITH AUTHORITY SPLIT.**

The same semantic kernel is applicable in different surfaces without making them the same authority.

### Runtime / Procedure

~~~text
invoke
await
ordered progression
bounded await
terminal result
instance scope
~~~

are causal Procedure semantics and must deterministically lower to existing:

~~~text
Network / SensoryBinding / ActionBinding / Runtime / Control / Safety
~~~

No separate Procedure interpreter is accepted.

### Offline Contract verification

Control Contracts evaluate retained semantic evidence independently of execution.

They cannot:

~~~text
emit Operations
authorize ActionIntents
change progression
repair the run
~~~

### Bounded model exploration

RFC-004 may consume the same Contract semantics over explored semantic states/traces.

It must interpret RFC-002/RFC-003 Condition and instance semantics rather than generated topology as authority.

Therefore runtime/offline applicability is clear without requiring one shared storage representation or executable artifact.

---

## 7. Promotion Criterion — M19 Compatibility

**SATISFIED.**

M19 remains unchanged and authoritative for its v1 raw-log pattern semantics.

Compatibility boundary:

~~~text
RFC-003 RequireAt
    != M19 Before

RFC-003 ResponseWithin(level Condition)
    != M19 EventuallyAfter in general

RFC-003 ForbidWhile
    no direct M19 v1 equivalent

RFC-003 MaxOpen
    semantic shape directly reusable

RFC-003 ForbidUntil
    no direct M19 v1 equivalent
~~~

A future verifier may lower an RFC-003 Contract into existing M19 primitives only when semantics are exactly preserved.

Otherwise a future versioned verifier representation is required.

RFC-003 does not retroactively redefine `.gngp` v1.

---

## 8. Promotion Criterion — Five Real Equipment Properties

**SATISFIED.**

~~~text
P1 ClampClosed required before Vacuum.Enable
    -> RequireAt(Vacuum.Enable, ClampClosed)

P2 VacuumEstablished within 1500 ms after Vacuum dispatch
    -> ResponseWithin(Vacuum dispatch, VacuumEstablished, 1500 ms)

P3 no MoveTo while DoorOpen
    -> ForbidWhile(DoorOpen, MoveTo)

P4 no more than one active TransferAxis execution
    -> MaxOpen(Axis dispatch, Axis terminal, ActionExecution identity, 1)

P5 after ServoFault, no MoveTo until RecoveryEstablished
    -> ForbidUntil(ServoFault, RecoveryEstablished, MoveTo)
~~~

These cover:

~~~text
state-at-boundary prerequisite
bounded response
state-scoped prohibition
concurrency/cardinality
interval-scoped prohibition
~~~

without requiring a general temporal theorem language.

---

## 9. Supporting Semantic Foundations

RN-021 through RN-024 resolve the prerequisites needed for those operators to be meaningful.

### RN-021 — authority

~~~text
Procedure != Control Contract
~~~

### RN-022 — physical-response boundary

~~~text
validated ActionDispatched
-> Condition satisfaction
within Ganglion logical time D
~~~

### RN-023 — Condition truth

~~~text
Satisfied | Unsatisfied | Unknown

level Condition
    persistent last valid value
    no implicit time decay

occurrence
    temporally scoped
~~~

### RN-024 — occurrence identity

~~~text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecution
-> exact obligation trigger
~~~

`CorrelationSequence` remains context/grouping only.

---

## 10. What Is Not a Closure Blocker

The following are deliberately deferred because they are design/implementation choices or unsupported feature expansion:

- concrete source syntax;
- Contract/Procedure IR or serialization schema;
- exact ID encoding;
- Procedure engine implementation;
- compiler lowering implementation;
- Runtime/log schema changes;
- live/in-process Contract monitor;
- retry / compensation / arbitrary branching;
- concurrency syntax for Procedure authoring;
- automatic Procedure-to-Contract generation;
- general LTL/CTL/STL expression language;
- trusted physical wall-clock mapping;
- UI / Studio representation.

None is required to answer the current semantic decision.

---

## 11. Cross-RFC Dependencies

### RFC-002 supplies

~~~text
EquipmentRole
Observation
Condition
Operation
canonical semantic identity
~~~

RFC-003 does not redefine these.

### RFC-004 consumes

the accepted bounded Contract semantics for deterministic model exploration.

### RFC-005 owns

stronger physical-effect authority and recovery semantics when a Condition/effect must be tied to a specific physical action.

### RFC-006 consumes

Procedure/Operation instance identity and blocker semantics for instance-correct WHY-NOT diagnostics.

### RFC-007 must preserve

the semantic identities/evidence needed for offline Contract evaluation.

---

## 12. Accepted First RFC-003 Direction

~~~text
Shared semantic kernel
    RFC-002 Equipment identities
    Condition truth / validity
    semantic occurrence identity
    logical-time deadline semantics
    interval scope
    active-instance counting

Procedure
    causal
    invoke / await / ordered progression / bounded await
    deterministic lowering to existing execution semantics
    no Safety bypass

Control Contract
    observational
    RequireAt
    ResponseWithin
    ForbidWhile
    MaxOpen
    ForbidUntil
    independent of ordinary execution
~~~

---

## 13. Conclusion

**RFC-003 first research direction: ACCEPTED.**

All stated promotion criteria have research-level answers.

The original idea of one bounded model is retained only as a shared semantic kernel, not as one object with both causal and verifier authority.

This direction is sufficient to support later RFC-004 exploration, RFC-006 diagnostics, and RFC-007 evidence research without expanding the temporal vocabulary now.

Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.

No SDD, Acceptance contract, source syntax, Procedure engine, Contract runtime, verifier schema, compiler implementation, Runtime/log change, Safety change, or UI is authorized.

---

## 14. Next Research Topic

With RFC-002 and RFC-003 semantic foundations accepted, the next decision-bearing dependency should be selected from the remaining P0 chain rather than continuing to elaborate control-language syntax.

Current direct consumers include:

~~~text
RFC-004 Deterministic Model Explorer
RFC-005 Physical Effect / Recovery Model
RFC-007 Evidence / Assurance Model
~~~

Repository priority/governance should determine which one activates next.

---

## 15. Reopening Conditions

Reopen RFC-003 if:

- a representative equipment requirement cannot be expressed by the five accepted Contract forms;
- Procedure progression cannot be deterministically lowered to existing Ganglion execution semantics;
- RFC-004 cannot interpret the accepted operators with the same semantic kernel;
- physical-effect research requires a materially different deadline/Condition boundary;
- offline evidence cannot support instance-correct Contract evaluation;
- a target product requires live Contract monitoring as a decision-bearing authority change;
- implementation/design evidence reveals ambiguity in Condition truth, obligation identity, or finite-run closure.

Do not reopen merely because another temporal/formal language offers additional operators.