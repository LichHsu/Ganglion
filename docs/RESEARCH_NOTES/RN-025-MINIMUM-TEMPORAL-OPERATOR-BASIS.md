# RN-025 — Minimum Temporal Operator Basis from Five Equipment Properties

**Status:** Concluded — five bounded equipment-oriented contract forms are sufficient for the first property set; broad temporal-logic vocabulary is not justified  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum temporal operator basis actually required by five concrete equipment properties, and which existing M19 semantics can be reused without changing their meaning?

Concrete properties:

~~~text
P1. ClampClosed required before Vacuum.Enable
P2. VacuumEstablished within 1500 ms after Vacuum dispatch
P3. no MoveTo while DoorOpen
P4. no more than one active TransferAxis execution
P5. after ServoFault, no MoveTo until RecoveryEstablished
~~~

The goal is not to create a general temporal logic.

---

## 2. Prior-Art Check

Dwyer-style property specification patterns organize common requirements around small families such as precedence, response, absence/universality, and explicit scopes such as global, after, between, and after-until.

Reference:

- https://www.cs.colostate.edu/~france/CS614/Readings/Readings2011/PropPatterns2p411-dwyer.pdf

UPPAAL similarly distinguishes state predicates/invariants from leads-to response properties over a timed transition system.

References:

- https://docs.uppaal.org/language-reference/query-semantics/symb_queries/
- https://docs.uppaal.org/language-reference/system-description/semantics/

RN-025 does not adopt LTL/CTL/UPPAAL syntax. The prior-art lesson is only that a small pattern vocabulary plus explicit scope can cover many practical control properties.

---

## 3. Why M19 Operators Cannot Simply Become Equipment Operators

M19 v1 operates on immutable log-record occurrences:

~~~text
Forbid
RequireCount
Before
EventuallyAfter
MaxOpen
~~~

RFC-003 now has richer Equipment semantics:

~~~text
persistent three-valued level Conditions
occurrence Conditions
Procedure/Operation/obligation instance identity
dispatch-anchored deadlines
~~~

Therefore identical-looking words do not always have identical semantics.

### `Before` is not sufficient for P1

Suppose:

~~~text
T1 ClampClosed becomes Satisfied
T2 ClampClosed becomes Unsatisfied
T3 Vacuum.Enable is requested
~~~

M19 `Before(ClampClosedOccurrence, Vacuum.Enable)` can find a prior satisfied occurrence and pass.

But the Equipment requirement must fail because ClampClosed is not Satisfied at T3.

Therefore P1 is a **state-at-boundary** property, not merely historical precedence.

### `EventuallyAfter` is not sufficient for P2

RN-023 permits:

~~~text
VacuumEstablished already Satisfied at dispatch
-> bounded wait succeeds immediately
~~~

M19 `EventuallyAfter` requires a later target occurrence.

Therefore Equipment bounded response over a persistent level is not identical to occurrence-to-occurrence EventuallyAfter.

### `Forbid` is not sufficient for P3

`Forbid(MoveTo)` is too strong.

P3 forbids MoveTo only while a level Condition has a particular truth value.

### `MaxOpen` does match P4

The semantic shape:

~~~text
begin -> active instance
end -> close instance
count active instances
maximum = 1
~~~

is already the correct abstraction once begin/end and instance identity are lifted from raw log attributes to RFC-003 semantic occurrences.

### M19 has no direct P5 interval-exclusion rule

P5 requires a scope opened by one occurrence and closed by another, during which a third occurrence is forbidden.

---

## 4. Accepted First Operator Basis

The first canonical Contract basis contains five constrained forms.

### O1 — RequireAt

~~~text
RequireAt(
    trigger occurrence,
    level Condition)
~~~

Meaning:

> whenever the trigger occurs, the Condition must be Satisfied at that exact semantic boundary.

Truth handling:

~~~text
Condition = Satisfied
    -> satisfied

Condition = Unsatisfied
    -> violated

Condition = Unknown
    -> unresolved / not conformant
       preserve epistemic reason

evidence cannot reconstruct Condition at boundary
    -> Partial / Unavailable
~~~

P1:

~~~text
RequireAt(
    Vacuum.Enable invocation boundary,
    ClampClosed)
~~~

This is not equivalent to historical `Before`.

---

### O2 — ResponseWithin

~~~text
ResponseWithin(
    trigger occurrence,
    level Condition,
    duration D)
~~~

Meaning:

> at the trigger boundary the Condition may already be Satisfied; otherwise it must become Satisfied no later than trigger time + D in the declared time domain.

For the first physical-response form, RN-022 fixes:

~~~text
trigger = validated ActionDispatched
time domain = Ganglion logical time
target = RFC-002 Condition satisfaction
~~~

P2:

~~~text
ResponseWithin(
    Vacuum ActionExecution dispatch,
    VacuumEstablished,
    1500 ms)
~~~

At deadline:

~~~text
Satisfied
    -> satisfied

Unsatisfied
    -> violated deadline

Unknown
    -> violated deadline
       terminal knowledge = Unknown

evidence gap
    -> Partial / Unavailable
~~~

`ResponseWithin` may reduce to M19 `EventuallyAfter` only for a fresh occurrence target whose semantics explicitly require a later occurrence. It is not generally equivalent for persistent level Conditions.

---

### O3 — ForbidWhile

~~~text
ForbidWhile(
    level Condition,
    target occurrence)
~~~

Meaning:

> the target occurrence is forbidden at any boundary where the Condition is Satisfied.

Truth handling when target occurs:

~~~text
Condition = Satisfied
    -> violated

Condition = Unsatisfied
    -> no violation

Condition = Unknown
    -> unresolved / not provably conformant

evidence gap
    -> Partial / Unavailable
~~~

P3:

~~~text
ForbidWhile(
    DoorOpen,
    TransferAxis.MoveTo invocation)
~~~

Important:

> `no MoveTo while DoorOpen` is weaker than `MoveTo requires known DoorClosed`.

If the product requirement is the stronger rule, it should be represented explicitly with `RequireAt(MoveTo, DoorClosed)` rather than silently changing P3.

---

### O4 — MaxOpen

~~~text
MaxOpen(
    begin occurrence,
    end occurrence,
    instance relation,
    maximum N)
~~~

Meaning:

> at every semantic boundary, the number of active begin-without-corresponding-end instances must not exceed N.

P4:

~~~text
MaxOpen(
    TransferAxis ActionExecution dispatched,
    corresponding terminal execution outcome,
    ActionExecution identity,
    1)
~~~

This is the one first-layer operator whose semantic shape can be carried forward directly from M19.

RFC-003 upgrades only the subject/instance identity from raw verifier attributes to canonical semantic occurrences.

---

### O5 — ForbidUntil

~~~text
ForbidUntil(
    opening occurrence,
    closing occurrence / recovery satisfaction,
    forbidden target occurrence)
~~~

Meaning:

> after each opening occurrence, the target is forbidden until the corresponding closing boundary is established.

If the closing boundary never occurs, the prohibition remains open through the retained execution scope.

P5:

~~~text
ForbidUntil(
    ServoFault occurrence,
    RecoveryEstablished occurrence/satisfaction,
    TransferAxis.MoveTo invocation)
~~~

This is a scoped absence property.

The opening and closing occurrences must be instance/correlation-correct under RN-024.

---

## 5. Why `Until` Is Kept Instead of Inventing `FaultActive`

P5 could theoretically be rewritten by defining a persistent RFC-002 Condition:

~~~text
ServoFaultActive
    set by ServoFault
    reset by RecoveryEstablished

ForbidWhile(ServoFaultActive, MoveTo)
~~~

But forcing every interval-scoped Contract into a new Equipment Condition would move verifier scope state into the Equipment model merely to reduce the operator count.

RN-025 therefore keeps `ForbidUntil` as a Contract-scoped interval operator.

If `ServoFaultActive` is independently meaningful to equipment control, the Equipment model may still define it, and `ForbidWhile` becomes an equivalent higher-level expression.

---

## 6. Operators Not Justified Yet

The five properties do **not** justify adding standalone first-layer operators for:

~~~text
always
eventually (unbounded)
unless
while as a general expression form
for at least
forall / arbitrary quantification
nested boolean temporal expressions
general LTL / CTL syntax
~~~

`always` is implicit in Contract rule evaluation over every applicable trigger/scope.

Unbounded `eventually` is deliberately excluded from the first basis because it complicates finite-log closure and bounded exploration without being required by the five properties.

---

## 7. M19 Compatibility Matrix

~~~text
RFC-003 form       M19 v1 relation
------------------------------------------------------------
RequireAt           not equivalent to Before
ResponseWithin      conditional specialization/extension of
                    EventuallyAfter; not equivalent for
                    already-Satisfied level Conditions
ForbidWhile          no direct M19 v1 equivalent
MaxOpen              semantic shape directly reusable
ForbidUntil          no direct M19 v1 equivalent
~~~

Existing M19 operators remain valid for their original raw-evidence semantics.

RFC-003 must not redefine them retroactively.

A later verifier design may:

- compile an RFC-003 form to an existing M19 primitive when semantics are exactly preserved;
- use a new semantic pattern representation when state reconstruction or interval scope is required.

RN-025 does not authorize a new pattern schema.

---

## 8. Procedure Versus Contract Applicability

Not all five Contract forms are Procedure execution primitives.

### Shared semantic kernel

Procedure evaluation, Contract verification, and bounded exploration can share:

~~~text
Condition truth at a semantic boundary
occurrence/instance identity
logical-time window arithmetic
interval open/close semantics
active-instance counting
~~~

### Procedure first-layer primitives remain smaller

From RN-021:

~~~text
invoke
await
ordered progression
bounded await
terminal progression result
instance/correlation scope
~~~

`ResponseWithin` shares anchor/Condition/deadline semantics with bounded Procedure `await`, but Procedure adds causal progression and failure results.

`RequireAt` may correspond to Procedure structure such as:

~~~text
await ClampClosed
invoke Vacuum.Enable
~~~

but the observational Contract rule does not itself drive that progression.

`ForbidWhile`, `MaxOpen`, and `ForbidUntil` remain observational/exploration constraints in the first model unless a later decision explicitly gives a Procedure construct equivalent causal semantics.

---

## 9. Boundedness

The first basis is finite-evidence friendly.

~~~text
RequireAt
    local boundary check

ResponseWithin
    explicitly bounded by D

ForbidWhile
    local boundary check using reconstructed level

MaxOpen
    finite active-instance state

ForbidUntil
    finite open-scope state over the retained execution
~~~

No operator requires waiting forever to decide a completed frozen execution.

For an incomplete/truncated evidence surface, existing evidence-frontier semantics apply instead of silently declaring PASS.

---

## 10. Five Property Mapping

~~~text
P1 ClampClosed required before Vacuum.Enable
    -> RequireAt(Vacuum.Enable, ClampClosed)

P2 VacuumEstablished within 1500 ms after dispatch
    -> ResponseWithin(Vacuum dispatch, VacuumEstablished, 1500 ms)

P3 no MoveTo while DoorOpen
    -> ForbidWhile(DoorOpen, MoveTo)

P4 no more than one active TransferAxis execution
    -> MaxOpen(Axis dispatch, Axis terminal, ExecutionId, 1)

P5 after ServoFault, no MoveTo until RecoveryEstablished
    -> ForbidUntil(ServoFault, RecoveryEstablished, MoveTo)
~~~

Every first-basis operator is therefore justified by at least one concrete equipment property.

---

## 11. Model Exploration Requirement

A bounded model explorer need not use the same storage representation as the offline verifier, but it must interpret the five forms with the same semantic kernel.

For example:

~~~text
RequireAt
    evaluates Condition truth at the target state boundary

ResponseWithin
    explores until Condition satisfaction or logical deadline

MaxOpen
    tracks active semantic instances
~~~

An explorer result is invalid if it treats generated graph occurrence order as a substitute for RFC-002/RFC-003 semantic Condition or instance identity.

---

## 12. Conclusion

**Hypothesis result: BROAD TEMPORAL OPERATOR CATALOG REJECTED.**

The first canonical equipment Contract basis is:

~~~text
RequireAt
ResponseWithin
ForbidWhile
MaxOpen
ForbidUntil
~~~

Only `MaxOpen` is directly semantically reusable from M19 v1.

M19 `Before` and `EventuallyAfter` remain useful occurrence-level verifier primitives but do not define the richer persistent-Condition Equipment semantics.

Procedure, offline Contract verification, and bounded model exploration share the underlying truth/time/instance/interval semantics while preserving different execution authority.

No contract syntax, M19 schema change, verifier implementation, explorer, Procedure engine, Runtime change, or Safety change is authorized.

---

## 13. Next RFC-003 Research Question

With the first operator basis fixed, the next narrow question is promotion/closure readiness:

> Are RN-021 through RN-025 sufficient to close the first RFC-003 Control Contract research direction, including boundedness, missing-data behavior, runtime/offline applicability, M19 compatibility, and five equipment properties; or is one decision-bearing semantic gap still blocking closure?

Do not add more operators during closure assessment unless one of the existing promotion criteria demonstrably cannot be answered.

---

## 14. Reopening Conditions

Reopen RN-025 if a representative equipment requirement cannot be expressed by the five forms, if finite evidence cannot decide one of the forms under the accepted evidence-frontier model, if Procedure/model-explorer semantics prove incompatible with the shared semantic kernel, or if a concrete requirement needs an operator currently deferred.

Do not reopen merely because a temporal-logic formalism offers more operators.