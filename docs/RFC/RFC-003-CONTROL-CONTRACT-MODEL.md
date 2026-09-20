# RFC-003 — Control Contract Model

**Status:** Proposed  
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

- Which temporal operators are deterministic and bounded over frozen logs?
- Which can also be checked statically or by bounded exploration?
- How are correlations typed?
- How are semantic states referenced without mutable runtime internals?
- How do control contracts differ from Safety Kernel policy?
- How are unknown or missing observations handled?
- What makes explorer and verifier interpretations identical?
- How should existing M19 pattern compatibility work?

## 7. Important Separation

~~~text
Control Contract
≠ Safety Certification
≠ Arbitrary Script
≠ Runtime Callback
~~~

A verifier contract cannot retroactively authorize a physical action.

## 8. Must Preserve

Pattern/contract blindness of ordinary execution unless a future SDD explicitly changes it, no arbitrary scripts/plugins, canonical representation, deterministic findings, exact target binding where required, and verifier independence.

## 9. Non-goals

Replacing Safety, creating a general programming language, proving arbitrary mathematics, or implementing an SMT solver.

## 10. Cross-RFC Dependencies

RFC-002 supplies equipment-level names. RFC-004 consumes properties. RFC-007 packages contract identity.

## 11. Promotion Criteria

Operator semantics, boundedness, missing-data behavior, runtime/offline applicability, M19 compatibility, and at least five real equipment properties must be clear.

## 12. Current Recommendation

Research an evolution from analysis pattern toward control contract while preserving M19 black-box independence.

## 13. Decision

Not decided.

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
