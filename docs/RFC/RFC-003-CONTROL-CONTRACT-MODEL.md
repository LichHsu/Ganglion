# RFC-003 — Control Contract Model

**Status:** Researching  
**Research ID:** R3  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

M19 analysis patterns provide useful post-execution properties, but the current rule set is intentionally narrow and verifier-oriented.

Ganglion needs to research whether one bounded control-contract model can serve static analysis, model exploration, and offline evidence verification.

## 2. Motivation

Equipment requirements naturally contain temporal obligations:

~~~text
Move requires prior authorization.
VacuumOn must eventually produce VacuumEstablished within 1500 ms.
After ServoFault, no axis motion is allowed until recovery.
At most one action may own TransferAxis.
~~~

These should not require arbitrary embedded code.

## 3. Existing Ganglion Baseline

M19 currently defines Forbid, RequireCount, Before, EventuallyAfter, and MaxOpen.

Patterns are deterministic, self-contained, bound to an exact target artifact, execution-blind, and evaluated by an independent verifier.

## 4. Prior Art to Compare

Compare temporal logics, TeSSLa, Copilot, synchronous-language contracts, runtime verification monitors, and timed-automata property languages.

Prefer a constrained equipment-oriented model over a general theorem language unless a concrete need proves otherwise.

## 5. Candidate Vocabulary

Research concepts such as:

~~~text
always
never
before
after
until
eventually within
for at least
for every
while
unless
maximum concurrent
~~~

This is conceptual vocabulary, not approved syntax.

## 6. Key Research Questions

### Resolved in RN-021

- Executable Procedure progression and observational Control Contract obligations are distinct semantic layers.
- Procedure semantics are causal: they may request Operations, wait on Conditions, and determine later progression, but must lower into existing Ganglion execution semantics.
- Control Contracts remain observational: they state obligations over Equipment/execution evidence and must not emit Operations or authorize physical actions.
- Both layers consume canonical RFC-002 Equipment identities.
- The same temporal predicate may exist in both layers, but its execution authority must remain explicit.
- Requested Operation, Safety authorization, dispatch, Condition satisfaction, and physical completion remain distinct.
- A one-layer object that both drives execution and independently verifies it is rejected because it either breaks M19 black-box independence or cannot actually drive the procedure.

### Resolved in RN-022

- The first canonical physical-response deadline opens on validated `ActionDispatched` evidence.
- Request / ActionIntent / Arbitration / Safety are pre-dispatch authority stages and do not start the physical-response timer.
- `Accepted / Started / Completed` lifecycle outcomes do not automatically satisfy an Equipment Condition.
- The deadline closes successfully when the declared RFC-002 Condition is satisfied under its accepted evidence semantics.
- Arbitration rejection and Safety denial are pre-dispatch Procedure results, not response timeouts; a dispatch-triggered response Contract is not triggered.
- Dispatch failure/ambiguity is a dispatch/evidence fault, not a normal timeout.
- After dispatch, Failed/Cancelled may terminate Procedure progression early, while a pure observational dispatch-to-Condition Contract remains open unless lifecycle failure is explicitly part of the Contract.
- Explicit Unknown/Bad/stale condition evidence must remain epistemically distinct from physical false.
- Missing/truncated evidence produces Partial/Unavailable, not a violation inferred from absence.
- The first canonical deadline uses Ganglion logical time. Physical wall-clock deadline claims require a separate trusted time mapping/evidence boundary.

### Active next

- What is the minimum Condition truth/validity model required by Procedure and Contract evaluation?
- How should Satisfied / Unsatisfied / Unknown be represented at an evaluation boundary?
- What freshness/staleness semantics are necessary?
- How do level Conditions differ from event/occurrence Conditions without reintroducing a generic mutable physical-world State?

### Deferred until Condition validity semantics are fixed

- broad temporal-operator inventory;
- branching/concurrency/retry/compensation;
- automatic Procedure-to-Contract generation;
- concrete syntax;
- runtime/live verification;
- explorer/verifier implementation mechanics.

## 7. Important Separation

~~~text
Procedure Progression
≠ Control Contract
≠ Safety Authorization
≠ Physical Effect
≠ Arbitrary Script
~~~

Procedure progression is causal but must lower to the existing Network / Binding / Runtime execution model.

Control Contracts remain observational and independently checkable.

Neither Procedure nor Contract may bypass Arbitration or Safety, and neither may treat an Operation request as confirmed physical completion.

## 8. Must Preserve

Pattern/contract blindness of ordinary execution unless a future SDD explicitly changes it, no arbitrary scripts/plugins, canonical representation, deterministic findings, exact target binding where required, and verifier independence.

## 9. Non-goals

Replacing Safety, creating a general programming language, proving arbitrary mathematics, or implementing an SMT solver.

## 10. Cross-RFC Dependencies

RFC-002 supplies equipment-level names. RFC-004 consumes properties. RFC-007 packages contract identity.

## 11. Promotion Criteria

Operator semantics, boundedness, missing-data behavior, runtime/offline applicability, M19 compatibility, and at least five real equipment properties must be clear.

## 12. Current Recommendation

Continue RFC-003 in **Convergence** mode.

Use the RN-021 boundary:

~~~text
Procedure
    causal progression
    invoke Operation
    await Condition
    bounded wait / terminal progression
    deterministic lowering to existing execution semantics

Control Contract
    observational obligation
    independent of ordinary execution
    no operation emission
    no Safety authority
~~~

Do not begin with a broad temporal-logic feature survey.

The next decision-bearing question is the exact deadline/evidence semantics for the TransferCell vacuum step.

## 13. Decision

Not decided.

Current accepted research boundary:

> RFC-003 must keep executable Procedure progression distinct from independently checked Control Contract obligations, even when both refer to the same RFC-002 Equipment subjects and temporal predicates.

Active evidence notes:

- `docs/RESEARCH_NOTES/RN-021-PROCEDURE-VS-CONTROL-CONTRACT-SEMANTICS.md`
- `docs/RESEARCH_NOTES/RN-022-DISPATCH-ANCHORED-RESPONSE-DEADLINE-SEMANTICS.md`

RN-022 establishes the first canonical bounded physical-response obligation:

~~~text
validated ActionDispatched
    -> declared Equipment Condition satisfied
    within D Ganglion logical time
~~~

Pre-dispatch rejection/denial/fault is not response timeout. Lifecycle `Accepted / Started / Completed` is not automatically Condition satisfaction. Evidence gaps remain explicit.

The next active uncertainty is Condition truth/validity semantics.

No source syntax, procedure engine, timer implementation, Runtime/log change, contract runtime, compiler implementation, physical-clock claim, Safety change, or UI is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-001 — Supervisory Control Theory
- IDEA-004 — STPA / Unsafe Control Actions
- IDEA-006 — Assume–Guarantee contracts
- IDEA-014 — Shield / supervisor synthesis
- IDEA-018 — Signal Temporal Logic / robustness
- IDEA-019 — Fault Tree Analysis
- IDEA-024 — Event Calculus

The RFC should compare these traditions before fixing a Ganglion contract vocabulary.
