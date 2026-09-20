# RFC-006 — Engineering Diagnostics Model

**Status:** Proposed  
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

- What can be the subject of WHY-NOT?
- How is absence represented without inventing facts?
- How do "not reached", "blocked", "expired", and "denied" differ?
- What must be recorded versus reconstructed?
- How are two runs aligned for causal diff?
- How do RFC-002 high-level concepts appear in answers?
- How are retention gaps reported?
- How is counterfactual output distinguished from historical evidence?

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

Treat causal diagnostics as first-class product behavior, but define semantics before UI.

## 12. Decision

Not decided.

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