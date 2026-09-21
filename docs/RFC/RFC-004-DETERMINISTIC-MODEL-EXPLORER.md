# RFC-004 — Deterministic Model Explorer

**Status:** Researching  
**Research ID:** R4  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Deterministic simulation reproduces known scenarios but does not systematically search bounded input orderings, timing combinations, or injected faults for counterexamples.

## 2. Motivation

Ganglion already has deterministic runtime semantics, logical time, snapshot/restore, Simulation, Virtual Vendor, and fault injection.

Candidate workflow:

~~~text
Property
  ↓
Bounded Input / Fault Domain
  ↓
Deterministic Search
  ↓
Counterexample
  ↓
Replay Artifact
  ↓
Causal Explanation
~~~

## 3. Existing Ganglion Baseline

ReferenceRuntime, logical time/microsteps, Simulation journal/replay, complete snapshots, Virtual Vendor, deterministic fault injection, and M19 verification.

## 4. Prior Art to Compare

UPPAAL, Kind 2/model checking, property-based testing, exhaustive state exploration, and partial-order reduction.

The first Ganglion explorer should remain much smaller than a general model checker.

## 5. Initial Candidate Scope

Research bounded exploration using:

~~~text
snapshot state hashing
+
bounded event generation
+
deterministic search order
+
explicit logical-time windows
+
fault scenarios
~~~

Counterexamples should replay without rerunning the search.

## 6. Key Research Questions

- What is state identity for deduplication?
- Do pending external executions participate in state identity?
- How are large parameter spaces bounded?
- How are timestamps generated without arbitrary explosion?
- Can independent events be recognized as commuting?
- How is Safety context varied?
- How is minimal counterexample reduction defined deterministically?
- Can the production Runtime remain unchanged?

## 7. Determinism Requirement

Same artifact, initial state, exploration domain, properties, explorer version, and configuration must produce the same normalized result and selected counterexample.

## 8. Safety Boundary

Explorer output has no physical authority. Real vendor dispatch must not occur during exploration.

## 9. Non-goals

Custom SMT solver, unbounded proof, distributed exploration, GPU acceleration, or HIL exploration.

## 10. Cross-RFC Dependencies

RFC-003 supplies properties, RFC-001 supplies explanations, and RFC-005 supplies physical-effect/fault models.

## 11. Promotion Criteria

Bounded domains, state identity, deterministic search order, resource limits, replayable counterexamples, and at least one useful ordering/timing bug discovery must be demonstrated.

## 12. Current Recommendation

Continue RFC-004 in **Convergence** mode.

RN-034 selected RFC-004 as the next active P0 dependency after RFC-005 closure.

First locked question:

> What exact semantic state participates in explorer deduplication so two search nodes may be merged only when every future bounded behavior relevant to accepted RFC-003/RFC-005 properties is equivalent?

Do not begin search optimization, partial-order reduction, or counterexample minimization before state identity is fixed.

## 13. Decision

Not decided.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-034-POST-RFC005-NEXT-RESEARCH-SELECTION.md`

No explorer implementation, state-hash format, search algorithm, Runtime patch, or formal-tool integration is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-001 — Supervisor synthesis / controllability
- IDEA-006 — Compositional assume–guarantee reasoning
- IDEA-014 — Shield synthesis / reactive synthesis
- IDEA-016 — Petri-net liveness/deadlock analysis
- IDEA-018 — STL-style robustness/falsification concepts
- IDEA-019 — Fault-tree cut-set guidance

The explorer should reuse useful theory without becoming a general-purpose theorem prover.

## Optimization research hooks

Explicitly research:

- IDEA-054 — graph-optimization equivalence checks
- IDEA-058 — cycle/critical-path estimation under bounded scenarios
- IDEA-059 — differential exploration between reference and optimized execution

The Model Explorer may become a useful way to find counterexamples to claimed optimization equivalence.
