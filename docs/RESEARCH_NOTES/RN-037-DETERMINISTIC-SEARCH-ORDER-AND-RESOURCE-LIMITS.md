# RN-037 — Deterministic Search Order, Resource Limits, and Stable Counterexample Selection

**Status:** Concluded — first explorer uses deterministic breadth-by-decision-depth ordering with canonical successor order; incomplete exploration is never reported as satisfaction  
**Research parent:** RFC-004 — Deterministic Model Explorer  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What deterministic search order and resource-limit semantics should select one stable counterexample when multiple bounded counterexamples exist, while making exhaustion distinct from property satisfaction?

---

## 2. First Search Ordering

The first normative traversal order is conceptually:

~~~text
breadth by external decision depth
then canonical successor order
~~~

where an external decision is one declared branching choice from the bounded domain.

Deterministic internal Runtime execution between branch points does not create alternative search ordering.

---

## 3. Why Decision-Depth Breadth First

First counterexample priority should prefer fewer externally varied choices.

Benefits:

- simpler replay witness;
- easier engineering diagnosis;
- stable behavior independent of DFS implementation accidents;
- no need for heuristic scoring;
- bounded shallow failures are found before more elaborate scenarios.

This is not a claim that fewest decisions is the only useful notion of minimality.

Later counterexample reduction remains separate.

---

## 4. Canonical Successor Order

Within the same decision depth, successors use the RN-036 canonical transition ordering based on semantic fields such as:

~~~text
logical timestamp / time region
external operation kind
semantic subject identity
canonical parameter/value
fault kind
declared domain ordinal
~~~

Never use hash-table iteration, thread scheduling, random seeds, or discovery timing.

---

## 5. Stable Counterexample Selection

The selected counterexample is:

> the first violated node reached under the normative total traversal order.

This creates a deterministic default witness for identical:

~~~text
ExplorationContext
initial state
domain
properties
explorer semantic version
resource limits
~~~

If multiple violations occur at the same node, property/finding selection also uses canonical property identity/order.

---

## 6. Search Result Classes

First result semantics:

~~~text
CounterexampleFound
NoCounterexampleWithinDomain
IncompleteResourceLimit
InvalidExploration
~~~

### CounterexampleFound

A property violation was reached and a replayable witness exists.

### NoCounterexampleWithinDomain

The entire declared finite reachable domain was exhausted without violation.

This means only:

> no counterexample exists within this exact bounded model/domain.

It is not an unbounded proof.

### IncompleteResourceLimit

Exploration stopped before exhausting the declared domain.

It must never be rendered as PASS / property satisfied.

### InvalidExploration

The model/domain/property configuration is internally invalid or cannot be evaluated soundly.

---

## 7. Deterministic Resource Limits

Normative resource limits must be deterministic counters, not wall-clock duration.

First candidates:

~~~text
MaxExpandedStates
MaxGeneratedTransitions
MaxDecisionDepth
MaxVisitedStates
~~~

Logical-time horizon and occurrence/fault bounds belong to the domain itself, not resource exhaustion.

Wall-clock timeout, process memory pressure, operator cancellation, or infrastructure failure may abort a tool run operationally but cannot be interpreted as semantic search completion.

---

## 8. Limit Check Boundary

Resource limits must be checked at a defined deterministic boundary.

Conceptually:

~~~text
before expanding the next canonically selected node
~~~

or another single versioned rule selected by future design.

The important requirement is:

> identical input and limits must stop at the same semantic frontier.

RN-037 does not select implementation data structures.

---

## 9. Deduplication Interaction

RN-035 deduplication occurs before a state becomes a distinct future expansion target.

Counts used for normative resource limits must define whether they count:

~~~text
generated transitions
unique visited states
expanded states
~~~

independently and explicitly.

Do not allow an implementation optimization to silently change what `MaxExpandedStates=1000` means.

---

## 10. Violation Detection Order

At each reached normalized state:

~~~text
1. evaluate state/boundary properties whose semantics apply
2. record violation if any
3. only if no selected violation requires stop, generate successors
~~~

Transition-triggered properties are evaluated at their defined semantic transition boundary.

Exact evaluator staging is future design but must be versioned and deterministic.

---

## 11. Replay Witness Independence

The chosen counterexample must be replayable without rerunning search.

Search queue/frontier/visited-set internals are not part of the witness.

Witness needs only the exact selected path under the bound context.

This separation allows future search-engine optimization without changing replay semantics.

---

## 12. No Heuristic Ranking in First Version

Do not initially rank counterexamples by:

~~~text
severity score
ML likelihood
randomized fuzzing score
wall-clock discovery time
estimated physical probability
~~~

Those are additional analysis layers and would make default witness selection less reproducible.

---

## 13. Conclusion

**Hypothesis result: DETERMINISTIC BREADTH-BY-DECISION-DEPTH SEARCH SUPPORTED.**

First result contract:

~~~text
deterministic traversal
stable first counterexample
explicit finite-domain exhaustion
explicit incomplete/resource-limit outcome
~~~

`IncompleteResourceLimit` is never property satisfaction.

No search-engine implementation, queue structure, memory policy, parallel search, heuristic ordering, or CLI result schema is authorized.

---

## 14. Next RFC-004 Research Question

> What minimum replay artifact must accompany a counterexample so it can reproduce the violation without rerunning search, and what deterministic reduction is safe before replay equivalence has been established?

---

## 15. Reopening Conditions

Reopen RN-037 if breadth-by-decision-depth is shown operationally infeasible for representative bounded domains, if another deterministic order materially improves useful-bug discovery without reducing reproducibility, or if a property requires a different canonical violation-selection rule.