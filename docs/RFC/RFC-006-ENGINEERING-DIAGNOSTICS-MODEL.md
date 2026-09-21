# RFC-006 — Engineering Diagnostics Model

**Status:** Researching  
**Research ID:** R6  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Ganglion can trace and replay execution, but the engineering experience is not yet defined around causal questions.

Traditional logs and variable watches do not fully expose Ganglion's intended semantics.

## 2. Motivation

Target questions include:

~~~text
WHY did MoveAxis happen?
WHY NOT did TransferReady become true?
WHAT CAUSED VacuumTimeout?
WHAT BLOCKED this operation?
WHERE did two runs first diverge?
WHAT IF one input occurred earlier?
~~~

### Current research decision target

RFC-006 is currently narrowing WHY-NOT before expanding into causal diff or counterfactual tooling.

The first active question is:

> How should Ganglion explain a negative outcome without inventing a nonexistent event or collapsing rejection, Safety denial, fault, and missing evidence into one generic blocker?

RN-011 establishes that WHY-NOT requires an explicit expected subject/progression plus a closed evaluation boundary.

## 3. Existing Ganglion Baseline

Passive trace, retained causality, logical time, snapshot/replay, immutable execution logs, independent verifier, and LocalControl.

JohnnyArchive contributes product lessons from FlowExecuteTrace, Cycle Time, StepFlow debugger UX, and operational diagnostics.

## 4. Candidate Diagnostic Operations

Research conceptual operations such as:

~~~text
Why(entity)
WhyNot(predicate/action, logicalTime?)
CausalSlice(entity)
Blockers(predicate)
FirstDivergence(runA, runB)
Counterfactual(snapshot, modifiedInputs)
Timeline(range)
~~~

These are not API commitments.

## 5. Key Research Questions

### Resolved in RN-011

- WHY-NOT requires an explicit expectation/progression and closed evaluation boundary.
- Absence is not represented as a provenance node.
- Known-occurrence progression failure and generation absence are separate diagnostic classes.
- Rejected, denied, faulted, not-produced, not-yet, and evidence-gap are distinct semantics.
- The first canonical negative query is `WHY-NOT-DISPATCHED(ActionIntentId)`.

### Active next

- For generation absence, what minimum failed-derivation evidence is needed to distinguish below-threshold, refractory, stale/cancelled temporal path, missing prerequisite input, and evidence-unavailable?
- What can be reconstructed versus what must be retained for that query?
- How should RFC-002 high-level concepts map onto expected semantic occurrences once RFC-002 is researched?

### Deferred until the base WHY-NOT contract is stable

- causal diff run alignment;
- counterfactual execution;
- broad WHAT-IF semantics.

## 6. Product Principle

Diagnostics should return explanations, not merely raw log slices.

## 7. Must Preserve

Diagnostics remain passive, debugger activity does not change production ordering, historical and simulated facts stay distinct, and uncertainty is exposed rather than guessed.

## 8. Non-goals

UI framework choice, arbitrary production-state mutation, replacing operational logs, or debugger-controlled production scheduling.

## 9. Cross-RFC Dependencies

Requires RFC-001. Uses RFC-002 and RFC-004. Feeds RFC-009.

## 10. Promotion Criteria

WHY and WHY-NOT semantics, offline/live capability boundaries, blocker semantics, causal diff alignment, and several actionable equipment scenarios must be defined.

## 11. Current Recommendation

Continue in **Convergence** mode.

Use RFC-001 typed execution provenance as the factual substrate; do not create another causal model for diagnostics.

Start negative diagnostics with a progression question over an identified occurrence:

~~~text
WHY-NOT-DISPATCHED(ActionIntentId)
~~~

before attempting arbitrary missing semantic predicates.

Do not expand into causal diff, counterfactual execution, or UI until generation-absence semantics are bounded.

## 12. Decision

Not decided.

Current research result:

> WHY-NOT is expectation-scoped failed progression/derivation analysis, not reverse traversal of a nonexistent event.

First canonical negative query:

~~~text
WHY-NOT-DISPATCHED(ActionIntentId)
~~~

Current blocker distinctions:

~~~text
RejectedByArbitration
DeniedBySafety
FaultedBeforeDispatch
Dispatched
Partial / evidence frontier
Unavailable
Invalid / Contradictory
~~~

Active evidence note:

- `docs/RESEARCH_NOTES/RN-011-WHY-NOT-SUBJECT-AND-BLOCKER-SEMANTICS.md`

No diagnostic API, log expansion, Runtime change, or UI is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-002 — Diagnosability
- IDEA-003 — Epistemic state
- IDEA-005 — Actual causality
- IDEA-013 — Process mining / conformance alignment
- IDEA-015 — Model-based diagnosis / abduction
- IDEA-017 — Observer-specific opacity
- IDEA-024 — Event Calculus
- IDEA-025 — Provenance algebra

Diagnostics should keep fact, inference, hypothesis, counterfactual result, and mined pattern distinct.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-030 — exhaustive distinctions among fact, unknown, ambiguous, contradictory, and diagnostic hypothesis states

Diagnostics should avoid bool/null/exception shortcuts for semantically different outcomes.