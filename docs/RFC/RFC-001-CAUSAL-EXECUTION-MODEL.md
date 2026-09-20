# RFC-001 — Causal Execution Model

**Status:** Researching  
**Research ID:** R1  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Ganglion retains causal information in several places, but does not yet define one product-level causal model spanning semantic input, network computation, ActionIntent, arbitration, safety, dispatch, outcomes, and feedback.

Without a stable causal model, future WHY/WHY-NOT tooling, causal diff, evidence reconstruction, and source-level explanation risk inventing incompatible notions of "cause".

## 2. Motivation

Ganglion's intended differentiation depends on answering:

> Why did this physical action happen?

The answer must be stronger than chronological logging. It must connect deterministic semantic provenance to authorization and physical-effect evidence without overstating what the evidence proves.

### Research decision target

RFC-001 is currently trying to answer:

> Can Ganglion define a minimal typed execution-provenance model that produces justified, deterministic WHY(ActionIntent) explanations while preserving the distinction between execution provenance, derived diagnostic explanation, actual causality, and controller knowledge?

The immediate decision is **not** graph storage or API shape.

The immediate decision is which evidence parity Ganglion actually needs:

~~~text
A. live Runtime ↔ snapshot provenance parity

B. live/snapshot ↔ frozen immutable-log provenance parity
~~~

RN-005 shows that A is close to current behavior while B has concrete evidence gaps in ExecutionLogSchemaVersion 1.

## 3. Existing Ganglion Baseline

Relevant concepts already include CauseSequence, CorrelationSequence, SpikeCausalityRecord, deterministic scheduler identities, ActionIntentId, SafetyDecision, ActionExecutionId, ActionOutcome, immutable execution logs, snapshot/restore, and replay.

Existing runtime semantics remain authoritative.

## 4. Prior Art to Compare

Research should compare program provenance/dynamic slicing, WHY/WHY-NOT debugging, event sourcing, distributed tracing terminology, and deterministic reactive systems such as Lingua Franca and Ptolemy.

The goal is to determine which causal relations are normative facts versus derived diagnostics.

## 5. Proposed Research Model

Study an explicit graph:

~~~text
CausalNode
  identity
  kind
  logical position
  source identity?
  artifact identity

CausalEdge
  from
  to
  relation
~~~

Candidate relations include:

~~~text
observed-as
contributed-to
triggered
satisfied
blocked
produced
selected-by
authorized-by
denied-by
dispatched-as
completed-by
fed-back-as
recovered-as
~~~

These names are research vocabulary only.

## 6. Key Research Questions

RN-005 narrows the active questions.

### Active now

- What is the minimum stable **typed execution-provenance** vocabulary?
- Which relations are direct execution facts versus derived diagnostic relations?
- Which evidence surfaces must support the same WHY(ActionIntent) result?
- Is live/snapshot parity sufficient, or is frozen immutable-log parity a product requirement?
- Which identities are semantic and which are observation/log identities?
- How must evidence incompleteness / retention gaps appear in an explanation?

### Explicitly separate

- What exactly does "blocked" mean for WHY-NOT?
- What counterfactual/intervention semantics would be required for actual-cause claims?
- What constitutes controller knowledge versus merely observed or physical truth?

These are valid later research layers, but they must not redefine the base execution-provenance vocabulary by accident.

## 7. Must Preserve

- no observer effect;
- deterministic identities and ordering;
- no wall-clock dependence;
- snapshot/replay equivalence;
- verifier independence;
- ActionIntent/Safety authority separation.

## 8. Non-goals

This RFC does not design a graphical timeline, distributed tracing system, graph database, new neuron behavior, or new safety policy.

## 9. Cross-RFC Dependencies

Strongly related to RFC-006 Engineering Diagnostics and RFC-007 Evidence / Assurance. RFC-002 provides high-level source meaning.

RFC-006 must consume this causal model rather than invent another one.

## 10. Promotion Criteria

Promote to SDD only when node/edge identity is deterministic, normative versus derived causality is explicit, snapshot/log retention is defined, observer effects are excluded, versioning impact is known, and WHY(ActionIntent) plus causal-slice examples are unambiguous.

## 11. Current Recommendation

Continue RFC-001 in **Convergence** mode.

Use RN-005's separation as the current research baseline:

~~~text
Execution Provenance
≠ Derived Explanation
≠ Actual Causality
≠ Controller Knowledge
~~~

Treat chronology and correlation as supporting context, not causal proof.

Do not add a public CausalGraph API, graph database, WHY-NOT engine, or counterfactual engine before the evidence-parity requirement is decided.

## 12. Decision

Not decided.

Current boundary:

> Establish the minimum typed provenance semantics and decide the required evidence-surface parity before considering any representation/API design.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-005-EXECUTION-PROVENANCE-AND-CAUSAL-SEMANTICS.md`

RN-005 concludes that existing `CauseSequence` / `SpikeCausalityRecord` semantics are deterministic execution provenance, not proof of actual causality. It also identifies concrete frozen-log gaps: full multi-input spike contributors are not recorded, SemanticInput does not directly bind to the allocated external spike sequence, and outcome feedback is not uniquely linked by outcome identity in ExecutionLogSchemaVersion 1.

No implementation or schema change is authorized by this finding.

## Cross-domain research hooks

The following backlog concepts are explicitly in scope for research and must not be discarded merely because they overlap this RFC:

- IDEA-003 — Epistemic state / knowledge versus truth
- IDEA-005 — Structural actual causality / counterfactual intervention
- IDEA-009 — Multiple time semantics / late evidence
- IDEA-024 — Event Calculus / action-and-change reasoning
- IDEA-025 — Provenance algebra / semiring provenance

A central research distinction is expected to be:

~~~text
Execution Provenance
≠
Actual Causality
≠
Controller Knowledge
~~~

No relationship among these concepts is normative yet.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-027 — ownership/affine resource semantics for mutable runtime and causal state
- IDEA-029 — transfer/sharing marker capabilities for safe transfer/share/replay

These are enforcement inspirations, not changes to logical-time semantics.