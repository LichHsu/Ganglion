# RN-010 — RFC-001 Research Closure Assessment

**Status:** Concluded — base execution-provenance direction is research-complete  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Purpose

RN-010 evaluates whether RFC-001 still has unresolved **semantic research** that should keep it in active convergence, or whether the remaining work belongs to later design/evidence-format decisions.

Evidence chain:

~~~text
RN-005
    provenance ≠ actual causality ≠ controller knowledge

RN-006
    query-semantic parity, not exact storage parity

RN-007
    minimum typed vocabulary + identity scope

RN-008
    WHY(ActionIntent) completeness + evidence frontiers

RN-009
    SemanticInput does not require a new canonical occurrence ID
~~~

---

## 2. Promotion-Criteria Assessment

RFC-001 originally requires:

> node/edge identity deterministic, normative versus derived causality explicit, snapshot/log retention defined, observer effects excluded, versioning impact known, and WHY(ActionIntent) plus causal-slice examples unambiguous.

### 2.1 Node/edge identity — SATISFIED AT RESEARCH LEVEL

Canonical semantic identities are distinguished from evidence-record identities and correlation tokens.

For the first positive WHY(ActionIntent) query:

~~~text
Root/generated Spike
    → Spike.Sequence

ActionIntent
    → ActionIntentId

SafetyDecision
    → SafetyDecisionId

ActionExecution
    → ActionExecutionId

ActionOutcome
    → ActionOutcomeId
~~~

Relations without independent semantic identity, such as arbitration result, need not be promoted into synthetic nodes.

SemanticInput does not require a new occurrence ID for the base query; the admitted root Spike is the canonical Runtime occurrence identity.

### 2.2 Normative versus derived causality — SATISFIED

The research boundary is explicit:

~~~text
F0 Execution Fact
P1 Direct Execution Provenance
D2 Derived Diagnostic Explanation
C3 Actual Causality / Counterfactual Analysis
K  Controller Knowledge / Epistemic Claim
~~~

Current CauseSequence / SpikeCausalityRecord semantics belong to execution provenance, not actual-cause proof.

Chronology and CorrelationSequence are not causal edges.

### 2.3 Snapshot/log retention — SATISFIED SEMANTICALLY; POLICY DEFERRED

The semantic behavior of incomplete retention is defined:

~~~text
Complete(scope)
Partial(scope, explicit frontier)
Unavailable
Invalid / Contradictory
~~~

Frontiers include:

~~~text
RuntimeRoot
RetentionBoundary
SchemaBoundary
TrustBoundary
AmbiguousIdentityBoundary
IntegrityBoundary
~~~

RFC-001 does not need to choose a concrete retention duration/profile to establish provenance semantics.

Exact retention policy belongs to later evidence/assurance design, especially RFC-007.

### 2.4 Observer effects — SATISFIED

Existing Ganglion rules already require passive diagnostics and logging.

Current CausalExplorer tests confirm that explanation queries do not mutate Runtime state.

RN-005 through RN-009 introduce no execution callback or control dependency.

### 2.5 Versioning impact — KNOWN

ExecutionLogSchemaVersion 1 does not directly preserve enough information for Complete(S1 SemanticIngress) WHY(ActionIntent), because it lacks at least:

- full multi-input SpikeCausalityRecord.CauseSequences;
- explicit admission evidence → allocated root Spike.Sequence linkage.

Therefore any future offline evidence capability that claims Complete(S1) must be introduced through an explicit compatible/versioned evidence evolution or companion evidence contract.

It must not silently reinterpret ExecutionLogSchemaVersion 1.

RN-010 does not select the mechanism.

### 2.6 WHY(ActionIntent) / causal slice — SATISFIED

The first canonical query is unambiguous:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

Minimal positive provenance:

~~~text
Ingress evidence/value
    admitted-from
Runtime RootSpike
    retained-contributor-of
Generated Spike(s)
    projected-as
ActionIntent
~~~

A Runtime-only answer may be Complete(S0) while an offline log answer may currently be Partial(S1).

Multiple roots are valid.

Completeness does not imply minimality, necessity, or actual causality.

---

## 3. Base RFC-001 Research Conclusion

The base direction is supported:

> Ganglion should model a typed Execution Provenance Graph as the factual substrate for causal diagnostics, with derived explanation, WHY-NOT, actual causality, and epistemic/physical-truth claims kept as separate semantic layers.

The term Causal Execution Model remains usable as the product/research umbrella.

Its base factual layer should not contain an unqualified generic caused edge.

---

## 4. Accepted Research Semantics

### Canonical first query

~~~text
WHY(ActionIntent)
~~~

### Target completeness scope

~~~text
S1 SemanticIngress
~~~

### Minimum base relation categories

~~~text
admitted-from
retained-contributor-of
projected-as
~~~

### Composable authority/lifecycle relations

~~~text
arbitrated-as
authorized-by / denied-by
dispatched-as
reported-for
encoded-as
~~~

subject to evidence availability.

### Explicitly outside base provenance

~~~text
WHY-NOT blocker semantics
actual-cause / counterfactual responsibility
physical-truth causal claims
epistemic/knowledge claims
physical-effect authority semantics
~~~

These remain owned by later research layers/RFCs.

---

## 5. Known Evidence Gaps Are Design Inputs, Not Semantic Blockers

Current immutable evidence cannot yet guarantee Complete(S1).

This is now a precise future design input rather than a reason to keep expanding causal semantics.

Known gaps include:

~~~text
full Runtime multi-input provenance in frozen evidence
admission evidence ↔ root Spike linkage
exact Outcome ↔ feedback relation in durable evidence
declared retention/evidence profile
run/evidence scope for cross-run comparison
~~~

The research model already defines how such gaps must be reported: explicit frontier, never guessed edge.

---

## 6. Why Further RFC-001 Semantic Expansion Should Stop

Continuing to research:

- provenance algebra;
- actual-causality algorithms;
- WHY-NOT;
- graph storage;
- query language;
- UI;
- counterfactual replay;
- physical-effect causality;

inside the base RFC-001 now would re-expand scope after the first decision target is resolved.

Those questions remain valid only when their owning decision target is activated.

This follows the research governance rule:

~~~text
Decision target
→ decision-changing uncertainty
→ minimum evidence
→ conclusion
~~~

---

## 7. Conclusion

**RFC-001 base research direction: ACCEPTED FOR FUTURE DESIGN, WITH EXPLICIT LIMITATIONS.**

This means:

- the semantic direction is sufficiently defined;
- the known evidence-format gaps are explicit;
- later design must preserve compatibility and version evidence changes;
- WHY-NOT, actual causality, physical-effect truth, and epistemic semantics are not silently included.

It does **not** authorize:

- SDD creation in this conversation;
- ExecutionLog schema changes;
- Runtime changes;
- new CausalGraph API;
- UI/tooling;
- implementation.

RFC-001 can leave active research and become dormant until design promotion or an explicit reopen trigger.

---

## 8. Reopening Conditions

Reopen RFC-001 base semantics if:

- later WHY-NOT/actual-causality research proves the typed provenance substrate insufficient;
- RFC-005 physical-effect semantics require a materially different base relation model;
- RFC-007 evidence requirements make S1 completeness impossible or semantically inconsistent;
- distributed execution introduces identity/order semantics that invalidate the current run-scoped model;
- evidence-cost research shows the accepted provenance guarantee is operationally unaffordable;
- implementation/design evidence exposes ambiguity in the accepted query semantics.

Do not reopen merely because a richer graph technology or diagnostic feature becomes interesting.
