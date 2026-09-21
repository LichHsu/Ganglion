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

### Resolved in RN-035

- First explorer deduplication uses conservative future-relevant semantic state under one immutable ExplorationContext.
- Pending external executions participate in state identity.
- Runtime identity includes logical time/microstep, next sequence, pending events, neuron state, runtime limits, and the unconsumed generated-spike/action-projection frontier.
- RFC-005 modeled physical/recovery state and RFC-003 open obligation/monitor state participate when they can change future behavior/verdicts.
- Bounded external-domain generator state participates when it changes the legal successor set.
- Whole append-only trace/evaluation/history is not hashed merely because it is retained; witness history is separated from semantic state.
- First equivalence uses exact normalized semantic-state equality, not graph isomorphism, ID renaming, bisimulation, symmetry reduction, or POR.

### Resolved in RN-036

- Exploration domains declare finite logical-time, occurrence, parameter/value, and fault bounds.
- Time candidates come from semantic change boundaries rather than arbitrary nanosecond enumeration.
- Before/at/after representatives are used only when accepted semantics distinguish those regions.
- Same-timestamp external ordering is represented by the external operation journal; no injection into an already-started timestamp is invented.
- Internal Runtime schedule times remain deterministic and are never independently fuzzed.
- RFC-005 physical/external behavior is explored through finite semantic timing classes.
- Domain-generator state participates in node identity when it changes legal future choices.
- Results are scoped to the exact declared finite domain and are not physical WCET/global proof claims.

### Resolved in RN-037

- First traversal is breadth by external decision depth, then canonical successor order.
- The selected counterexample is the first violation under that normative total order.
- Result classes distinguish `CounterexampleFound`, `NoCounterexampleWithinDomain`, `IncompleteResourceLimit`, and `InvalidExploration`.
- `IncompleteResourceLimit` is never PASS/property satisfaction.
- Normative resource limits are deterministic counters such as expanded/visited states, generated transitions, and decision depth; wall-clock timeout is not semantic completion.
- Search implementation internals are excluded from replay witness identity.

### Active next

- What exact replay artifact reproduces a selected counterexample without rerunning search?
- Is any additional counterexample minimization justified beyond shortest decision-depth selection?
- How is replay equivalence checked deterministically?

### Deferred until replay artifact semantics are fixed

- partial-order reduction / commuting events;
- deterministic minimal-counterexample reduction;
- search strategy/resource limits;
- explorer implementation mechanics;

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

RN-035 establishes the first explorer node identity:

~~~text
Runtime future state
+ ActionIntent projection frontier
+ external execution/recovery state
+ physical/Equipment modeled state
+ RFC-003 obligation monitor state
+ bounded external-domain generator state
~~~

under one immutable ExplorationContext.

RN-036 establishes finite semantic boundary generation for external inputs, faults, and logical time.

RN-037 fixes deterministic breadth-by-decision-depth traversal, explicit incomplete results, and stable first-counterexample selection.

The next active question is counterexample replay artifact and reduction semantics.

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
