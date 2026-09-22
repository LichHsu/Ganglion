# RN-021 — Procedure Progression Versus Control Contract Semantics

**Status:** Concluded — executable procedure progression and observational contract obligations must remain distinct semantic layers  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum semantic model required to express:

~~~text
Close Clamp
-> wait for ClampClosed
-> Enable Vacuum
-> require VacuumEstablished within 1500 ms
-> MoveTo(Process)
~~~

over RFC-002 Equipment identities without introducing a second execution engine or weakening Safety authority?

The first issue is whether one Control Contract concept can both drive this progression and remain independently verifiable.

---

## 2. Repository Constraint

M19 currently establishes a strong black-box rule:

~~~text
the NCS never knows that an analysis pattern exists
~~~

Current M19 patterns are evaluated over frozen immutable logs and cannot influence ordinary execution.

They can express properties such as:

~~~text
Before
EventuallyAfter(..., maxLogicalNanoseconds)
Forbid
RequireCount
MaxOpen
~~~

but cannot:

~~~text
request Clamp.Close
wait and then emit Vacuum.Enable
choose the next Operation
cause timeout recovery behavior
~~~

Therefore an execution-blind contract cannot by itself implement the Transfer procedure.

---

## 3. Existing Execution Constraint

Ganglion already has causal execution semantics through:

~~~text
NetworkDefinition
SensoryBinding
ActionBinding
Runtime
Control
Safety
~~~

Existing source-level `sequence` is compiled into deterministic Runtime circuitry and therefore can cause later generated events.

ActionIntent then remains independently subject to arbitration and Safety.

This establishes the architectural direction:

> procedure progression that causes new control requests must lower into the existing executable semantics; it cannot live only in an external verifier.

---

## 4. Prior-Art Check

ISA-88 distinguishes equipment/control structure from procedural control and recipe structure rather than treating all sequencing as equipment state. Its scope explicitly separates physical and functional models and identifies sequential control as a distinct control concern.

References:

- https://www.isa.org/standards-and-publications/isa-standards/isa-standards-committees/isa88
- https://www.isa.org/standards-and-publications/isa-standards/isa-88-standards

SCADE One likewise distinguishes control-flow automata, whose transitions determine active execution state, from assumptions/guarantees used as assertions/contracts.

References:

- https://ansyshelp.ansys.com/public/Views/Secured/ScadeOne/v252/en/ScadeOne/techdoc_en-US/references/language/scope.html
- https://ansyshelp.ansys.com/public/Views/Secured/ScadeOne/v252/en/ScadeOne/techdoc-en-US/references/language/lr_automaton.html

RN-021 does not adopt ISA-88 or SCADE syntax. The relevant lesson is only that executable progression and verification obligations can share subjects while remaining semantically distinct.

---

## 5. Accepted Two-Layer Boundary

### P — Procedure Progression

Procedure semantics are **causal**.

They determine when a later Operation request becomes eligible to be produced.

Conceptual minimum for the TransferCell target:

~~~text
invoke Operation(args)
await Condition
ordered progression
bounded await / deadline
terminal progression result
procedure-instance correlation
~~~

Procedure semantics must deterministically lower to the existing executable model.

They do not bypass:

~~~text
ActionIntent
Arbitration
Safety
Dispatch
physical-effect evidence
~~~

### C — Control Contract

Contract semantics are **observational obligations**.

They state what must or must not be true of an execution/evidence history.

Examples:

~~~text
Vacuum.Enable request
    -> VacuumEstablished eventually within 1500 ms

MoveTo(Process)
    requires prior VacuumEstablished

no MoveTo while DoorOpen
~~~

A Contract does not itself emit Operations or authorize physical actions.

It may be checked by offline verification, bounded exploration, or another explicitly defined analysis surface.

---

## 6. Same Temporal Phrase, Different Authority

The phrase:

~~~text
VacuumEstablished within 1500 ms
~~~

may appear in both layers but means different things.

### Procedure usage

~~~text
await VacuumEstablished within 1500 ms
~~~

affects progression.

If the deadline closes without satisfaction, the procedure must enter an explicitly defined non-success result or branch.

That behavior is causal and therefore must lower to executable Ganglion semantics.

### Contract usage

~~~text
after Vacuum.Enable, VacuumEstablished must occur within 1500 ms
~~~

does not alter the run.

It only produces a conformance result/finding from evidence.

Therefore:

~~~text
same temporal predicate
!=
same execution authority
~~~

---

## 7. Safety Authority Remains Independent

`invoke Clamp.Close` or `invoke TransferAxis.MoveTo(Process)` means:

> the procedure requests the RFC-002 Operation.

For a leaf physical Operation the request eventually projects to ActionIntent.

It does **not** mean:

~~~text
authorized
dispatched
physically completed
safe
~~~

Arbitration and Safety remain independent mandatory boundaries.

A Procedure cannot encode a contract that retroactively or implicitly authorizes an ActionIntent.

A Contract cannot authorize one either.

---

## 8. Completion Is Evidence-Based, Not Command-Based

The Transfer example must not advance merely because an Operation was requested.

Conceptually:

~~~text
invoke Clamp.Close
-> ActionIntent / authority / dispatch

await ClampClosed
-> progress only when the declared Condition is satisfied
~~~

This preserves RFC-002:

~~~text
Requested Operation != Confirmed Effect
~~~

`ClampClosed` and `VacuumEstablished` remain controller-known Conditions supported by admitted evidence, not assumptions created by issuing commands.

---

## 9. Minimal Transfer Procedure Semantics

At research level the target can be represented as:

~~~text
Procedure Transfer(instance)

  invoke Clamp.Close
  await ClampClosed

  invoke ChuckVacuum.Enable
  await VacuumEstablished within 1500 ms

  invoke TransferAxis.MoveTo(Process)
~~~

This is conceptual notation, not approved syntax.

Only these first primitives are justified by the target:

~~~text
invoke
await
ordered progression
bounded await
terminal result
instance/correlation scope
~~~

Loops, arbitrary branching, parallel blocks, exception syntax, compensation, and general scripting are not yet justified.

---

## 10. Minimal Contract Projection of the Same Requirement

An independent verification projection could conceptually contain obligations such as:

~~~text
Clamp.Close requested
    -> eventually ClampClosed

ChuckVacuum.Enable requested
    -> eventually VacuumEstablished within 1500 ms

TransferAxis.MoveTo(Process) requested
    -> prior VacuumEstablished required
~~~

Existing M19 `Before` and `EventuallyAfter` demonstrate that part of this observational shape is already feasible over frozen evidence.

However RFC-003 must later define the Equipment-level event subjects, correlation scope, missing-data behavior, and exact deadline anchor before claiming semantic equivalence between Procedure expectations and verifier Contracts.

---

## 11. Procedure and Contract May Share Predicates, Not Identity

It is useful for both layers to refer to the same canonical RFC-002 subjects:

~~~text
Operation Clamp.Close
Condition ClampClosed
Operation ChuckVacuum.Enable
Condition VacuumEstablished
Operation TransferAxis.MoveTo(location)
~~~

They may also share normalized temporal predicates where semantics match.

But their artifacts/identity must preserve role:

~~~text
Procedure
    causal executable specification

Contract
    observational obligation
~~~

A verifier-side Contract must never be treated as executable merely because its predicate resembles a Procedure guard.

---

## 12. Why One Unified Contract Object Is Rejected

A single object that both:

~~~text
drives progression
and
independently verifies the progression
~~~

creates circular authority.

If ordinary execution consumes the same verifier contract that later judges it, M19's black-box independence is lost.

If the contract remains execution-blind, it cannot drive the procedure.

Therefore:

> RFC-003 may coordinate the semantic relationship between Procedure and Contract, but must not collapse their execution authority.

---

## 13. Relationship to Existing `sequence`

The current authoring `sequence` proves Ganglion can lower ordered progression into existing Runtime semantics.

But it is not sufficient as the final Procedure model because it currently represents timed generated steps rather than:

~~~text
invoke typed RFC-002 Operation
await typed RFC-002 Condition
progress based on condition satisfaction
bind deadline to a precise semantic anchor
represent terminal procedure result
~~~

Therefore RFC-003 is not merely renaming `sequence`.

It must define the higher-level progression contract that a compiler could lower through existing semantics.

---

## 14. What Remains Unresolved

RN-021 intentionally does not decide:

- the exact deadline start anchor;
- whether `within 1500 ms` starts at request, authorization, dispatch, accepted execution, or another explicitly named event;
- the exact Condition satisfaction boundary under stale/Unknown evidence;
- Procedure failure/timeout outcome taxonomy;
- retry/compensation semantics;
- branching/concurrency;
- whether every executable Procedure obligation must also produce an independent Contract automatically;
- concrete syntax;
- Runtime/log/schema changes.

These are separate decision questions.

---

## 15. Conclusion

**Hypothesis result: ONE-LAYER CONTRACT MODEL REJECTED.**

The first RFC-003 semantic boundary is:

~~~text
Procedure Progression
    causal
    requests Operations
    waits on Conditions
    determines later progression
    lowers to existing executable Ganglion semantics

Control Contract
    observational
    states obligations over Equipment/execution evidence
    never authorizes or emits physical actions
    remains independently checkable
~~~

Both consume RFC-002 canonical Equipment identities.

This preserves M19 verifier independence, existing Runtime authority, and independent Safety gating while allowing the TransferCell procedure to be expressed above neuron topology.

No source syntax, procedure engine, Runtime callback, contract runtime, compiler implementation, or Safety change is authorized.

---

## 16. Next RFC-003 Research Question

The next narrow decision is deadline semantics:

> For `Enable Vacuum -> require VacuumEstablished within 1500 ms`, what exact event starts the deadline, what evidence closes it successfully, and how should Safety denial / no-dispatch / Unknown observation be classified without confusing procedure timeout with contract violation?

This must be answered before broad temporal-operator research.

---

## 17. Reopening Conditions

Reopen RN-021 if a representative control workflow cannot be expressed with separate Procedure and Contract semantics, if independent verification requires contracts to influence execution, or if existing Runtime semantics cannot deterministically lower the required Procedure progression.

Do not reopen merely because another language uses one syntactic notation for both control flow and assertions.