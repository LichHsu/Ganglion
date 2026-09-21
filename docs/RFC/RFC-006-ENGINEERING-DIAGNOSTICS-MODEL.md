# RFC-006 — Engineering Diagnostics Model

**Status:** Accepted  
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

### Resolved in RN-012

- WN-G starts from a candidate derivation plus a closed boundary, not a missing node.
- Exact WN-G requires subject definition, boundary closure, emission status, failed-derivation witness, and evidence coverage.
- Runtime-level distinctions include evaluated-no-emission, refractory suppression, stale temporal wakeup, temporal not-yet, Runtime fault, and coverage-proven no-attempt.
- Full evaluation-history retention is not semantically required if a future representation preserves decision-sufficient failed-derivation information plus coverage.
- "Missing prerequisite" is not a Runtime fact unless higher-level semantic dependencies prove the prerequisite relation.
- Immutable log v1 is not sufficient for general WN-G because it omits non-emitting Runtime evaluation evidence.

### Resolved in RN-013

- Canonical `FirstDivergence` is defined only for replay-comparable runs.
- C0 identical journal + compatible initial state expects exact deterministic correspondence.
- C1 identical prefix followed by a changed external operation treats that changed operation as the root divergence.
- Raw log record sequence/hash and trace index are evidence identities, not behavioral alignment keys.
- Run-scoped semantic IDs are reliable for replay-equivalent runs but not universal cross-scenario correspondence keys.
- Structurally different scenarios/artifacts require an explicit alignment policy/model; there is no universal canonical FirstDivergence.
- Evidence coverage must be comparable before claiming that behavior matched through a boundary.

### Active next

- Perform an RFC-006 closure assessment: are positive WHY, WN-P, WN-G, evidence frontiers, and replay-comparable FirstDivergence sufficient for the first Engineering Diagnostics research conclusion?
- Activate counterfactual WHAT-IF only if that closure assessment identifies a decision-bearing semantic gap.

### Deferred

- broad counterfactual execution / WHAT-IF unless required by closure;
- UI and timeline interaction design;
- arbitrary cross-artifact causal diff without a semantic correspondence model.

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

RFC-006 first-phase diagnostics research is complete.

Use RFC-001 typed Execution Provenance as the factual substrate and preserve the following diagnostic separation:

~~~text
historical fact
≠ derived explanation
≠ evidence gap
≠ counterfactual result
≠ actual-cause claim
~~~

Accepted first-layer diagnostic semantics:

~~~text
WHY(ActionIntent)
WHY-NOT-DISPATCHED(ActionIntentId)
WHY-NOT-EMITTED(target, boundary)
FirstDivergence for replay-comparable runs
~~~

Counterfactual WHAT-IF, arbitrary cross-artifact alignment, and UI/timeline design remain dormant until a separate decision target makes them necessary.

## 12. Decision

**Accepted — first Engineering Diagnostics semantic direction.**

Accepted boundary:

~~~text
Positive WHY
    → RFC-001 execution provenance

WN-P
    → known occurrence failed to progress

WN-G
    → candidate derivation + closed boundary
      + failed-derivation witness + coverage

FirstDivergence
    → canonical only for replay-comparable C0/C1 runs

Evidence gaps
    → explicit frontier; never guessed blocker
~~~

Evidence chain:

- `docs/RESEARCH_NOTES/RN-011-WHY-NOT-SUBJECT-AND-BLOCKER-SEMANTICS.md`
- `docs/RESEARCH_NOTES/RN-012-GENERATION-ABSENCE-FAILED-DERIVATION-WITNESS.md`
- `docs/RESEARCH_NOTES/RN-013-DETERMINISTIC-RUN-ALIGNMENT-AND-FIRST-DIVERGENCE.md`
- `docs/RESEARCH_NOTES/RN-014-RFC-006-RESEARCH-CLOSURE-ASSESSMENT.md`

Known current evidence limitations:

- immutable log v1 cannot guarantee Complete(S1) positive WHY;
- immutable log v1 cannot generally provide exact WN-G;
- some frozen pre-dispatch faults lack intent-specific linkage;
- arbitrary cross-artifact causal diff has no canonical alignment model yet.

These are future evidence/design inputs, not unresolved base diagnostic semantics.

Counterfactual WHAT-IF is explicitly deferred. It is not required for the first RFC-006 conclusion.

No SDD, Acceptance contract, diagnostic API, Runtime/log change, diff engine, counterfactual engine, or UI is authorized by this conclusion.

### Reopen conditions

Reopen RFC-006 base semantics if:

- RFC-002/RFC-003 semantic dependencies materially change blocker interpretation;
- RFC-007 evidence design cannot support the accepted completeness/frontier model;
- real equipment diagnostics expose a blocker class not representable here;
- distributed execution invalidates replay-comparable alignment;
- a concrete product decision requires counterfactual WHAT-IF or actual-cause analysis;
- design/implementation evidence exposes ambiguity in the accepted semantics.

Do not reopen merely because a richer debugger, trace UI, process-mining algorithm, or counterfactual framework becomes available.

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