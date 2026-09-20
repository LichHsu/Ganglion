# RFC-001 — Causal Execution Model

**Status:** Accepted  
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

## 5. Accepted Research Model

RFC-001 converges on a typed **Execution Provenance** substrate rather than one undifferentiated generic-cause graph.

Research layers:

~~~text
F0 — Execution Fact
P1 — Direct Execution Provenance
D2 — Derived Diagnostic Explanation
C3 — Actual Causality / Counterfactual Analysis
K  — Controller Knowledge / Epistemic Claim
~~~

The base product graph uses F0/P1 facts and typed relations.

For the first canonical positive query:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

the minimum provenance shape is:

~~~text
Ingress evidence/value
    admitted-from
Runtime RootSpike
    retained-contributor-of
Generated Spike(s)
    projected-as
ActionIntent
~~~

Authority/lifecycle relations compose separately:

~~~text
arbitrated-as
authorized-by / denied-by
dispatched-as
reported-for
encoded-as
~~~

The base layer must not use an unqualified generic `caused` relation.

Completeness is query- and scope-relative. Evidence gaps terminate at an explicit frontier rather than being guessed.

## 6. Research Conclusions

RN-005 through RN-010 establish the following:

- current `CauseSequence` / `SpikeCausalityRecord` semantics are execution provenance, not actual-cause proof;
- chronology and `CorrelationSequence` do not create causal edges;
- query-semantic parity is required; exact storage/graph parity is not;
- semantic identity, evidence-record identity, correlation, and run/evidence scope are distinct;
- a standalone SemanticInput occurrence ID is not required for base S1 semantics; the Runtime root Spike is the canonical admitted Runtime occurrence;
- `WHY(ActionIntent)` targets S1 SemanticIngress completeness;
- Runtime-only explanations may be complete at S0 while frozen evidence may be partial at S1;
- missing retention/schema/trust/identity evidence must be exposed through an explicit frontier;
- WHY-NOT, actual causality, controller knowledge, and physical-effect truth remain separate research layers.

Known current evidence limitation:

> ExecutionLogSchemaVersion 1 cannot by itself guarantee Complete(S1) WHY(ActionIntent), because full multi-input Runtime provenance and the SemanticInput-admission → root-Spike linkage are not directly represented.

This is a future versioned evidence/design input, not a reason to reopen the base causal semantics.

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

RFC-001 base research is complete.

Use the accepted Execution Provenance model as the semantic dependency for later diagnostics/evidence research.

Do not expand RFC-001 into WHY-NOT, counterfactual actual causality, physical-effect truth, graph storage, UI, or query-language design without a separate decision target or explicit reopen trigger.

Any future evidence realization that claims Complete(S1) offline WHY(ActionIntent) must preserve compatibility through an explicit versioned evidence contract. It must not silently reinterpret ExecutionLogSchemaVersion 1.

## 12. Decision

**Accepted — base execution-provenance direction.**

Accepted research boundary:

~~~text
Execution Provenance
≠ Derived Explanation
≠ Actual Causality
≠ Controller Knowledge
~~~

Canonical first query:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

Accepted behavior:

~~~text
typed provenance relations
+ deterministic scoped identity
+ query-semantic parity
+ explicit evidence completeness/frontiers
~~~

Explicitly deferred:

- WHY-NOT / blocker semantics → RFC-006 research;
- physical-effect truth/evidence authority → RFC-005 research;
- Evidence Bundle / retention profile / offline evidence realization → RFC-007 research;
- actual-cause / counterfactual responsibility → reopen only under an explicit decision target;
- UI/Causal Twin representation → RFC-009.

Active evidence chain:

- `docs/RESEARCH_NOTES/RN-005-EXECUTION-PROVENANCE-AND-CAUSAL-SEMANTICS.md`
- `docs/RESEARCH_NOTES/RN-006-PROVENANCE-EVIDENCE-SURFACE-PARITY.md`
- `docs/RESEARCH_NOTES/RN-007-TYPED-PROVENANCE-VOCABULARY-AND-IDENTITY-SCOPE.md`
- `docs/RESEARCH_NOTES/RN-008-WHY-ACTIONINTENT-COMPLETENESS-AND-EVIDENCE-FRONTIER.md`
- `docs/RESEARCH_NOTES/RN-009-SEMANTIC-INGRESS-PROVENANCE-ROOT.md`
- `docs/RESEARCH_NOTES/RN-010-RFC-001-RESEARCH-CLOSURE-ASSESSMENT.md`

This RFC conclusion does not authorize SDD creation, schema changes, Runtime changes, API design, or implementation in this research conversation.

### Reopen conditions

Reopen RFC-001 if later evidence shows that:

- the typed provenance substrate cannot support required diagnostics;
- RFC-005 physical-effect semantics require a materially different base relation model;
- RFC-007 evidence constraints make the S1 guarantee semantically inconsistent or operationally unaffordable;
- distributed execution invalidates the current scoped identity/order model;
- design/implementation evidence exposes ambiguity in the accepted semantics.

Do not reopen merely because a new graph technology or diagnostic feature becomes available.

## Cross-domain research hooks

The following backlog concepts are explicitly in scope for research and must not be discarded merely because they overlap this RFC:

- IDEA-003 — Epistemic state / knowledge versus truth
- IDEA-005 — Structural actual causality / counterfactual intervention
- IDEA-009 — Multiple time semantics / late evidence
- IDEA-024 — Event Calculus / action-and-change reasoning
- IDEA-025 — Provenance algebra / semiring provenance

The accepted RFC-001 research boundary is:

~~~text
Execution Provenance
≠
Actual Causality
≠
Controller Knowledge
~~~

The base model defines execution provenance only. Actual causality and epistemic semantics require separate decision targets before activation.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-027 — ownership/affine resource semantics for mutable runtime and causal state
- IDEA-029 — transfer/sharing marker capabilities for safe transfer/share/replay

These are enforcement inspirations, not changes to logical-time semantics.