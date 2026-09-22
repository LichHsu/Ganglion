# RN-014 — RFC-006 Research Closure Assessment

**Status:** Concluded — first Engineering Diagnostics semantic layer is research-complete  
**Research parent:** RFC-006 — Engineering Diagnostics Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Purpose

RN-014 evaluates whether RFC-006 still has unresolved semantic research that should keep it active, or whether the remaining work belongs to later design, evidence realization, UI, or optional advanced diagnostics.

Evidence chain:

~~~text
RFC-001 / RN-005..RN-010
    positive WHY provenance substrate

RN-011
    WHY-NOT subject / blocker semantics

RN-012
    generation-absence failed-derivation semantics

RN-013
    replay-comparable FirstDivergence alignment
~~~

---

## 2. Promotion-Criteria Assessment

RFC-006 requires:

> WHY and WHY-NOT semantics, offline/live capability boundaries, blocker semantics, causal diff alignment, and several actionable equipment scenarios.

### 2.1 WHY semantics — SATISFIED

RFC-001 already accepts typed Execution Provenance as the factual substrate.

Canonical positive query:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

Diagnostics consume this model rather than inventing a second notion of causality.

### 2.2 WHY-NOT semantics — SATISFIED

RN-011 establishes:

~~~text
WHY-NOT
= explicit expected subject/progression
+ closed evaluation boundary
+ typed failed progression/derivation
or explicit evidence frontier
~~~

and separates:

~~~text
WN-P — known occurrence failed to progress
WN-G — expected occurrence was not generated
~~~

### 2.3 Blocker semantics — SATISFIED

Known-intent progression distinguishes:

~~~text
RejectedByArbitration
DeniedBySafety
FaultedBeforeDispatch
Dispatched
Partial / Unavailable
Invalid / Contradictory
~~~

Generation absence distinguishes Runtime-level failed derivations such as:

~~~text
NotYet
EvaluatedNoEmission
SuppressedByRefractory
TemporalAttemptSuperseded
RuntimeFaulted
NoObservedDerivationAttempt (coverage required)
~~~

`Missing prerequisite` is intentionally not a base Runtime blocker unless a higher-level semantic model proves that prerequisite relation.

### 2.4 Offline/live capability boundary — SATISFIED

Current evidence boundaries are explicit.

~~~text
Live Runtime / RuntimeSnapshot
    strong for positive Runtime provenance and WN-G retained history

Live control session
    strong for arbitration/Safety/dispatch blocker evidence

Immutable log v1
    strong for arbitration rejection / Safety denial / many lifecycle facts
    incomplete for full S1 positive WHY
    incomplete for general exact WN-G
    may be partial for intent-specific fault attribution
~~~

Missing evidence must produce an evidence frontier, not a guessed explanation.

### 2.5 Causal diff alignment — SATISFIED FOR FIRST CANONICAL SCOPE

RN-013 defines:

~~~text
C0 replay-equivalent
    same compatible initial state + same ordered external-operation journal
    → exact deterministic correspondence expected

C1 shared prefix
    same prefix, then changed external operation
    → first changed operation is root divergence

C2 structurally different runs/artifacts
    → explicit alignment model required
    → no universal canonical FirstDivergence
~~~

Evidence sequence/hash/trace index are not behavioral alignment keys.

### 2.6 Actionable equipment scenarios — SATISFIED

The accepted semantics map to existing concrete Ganglion scenarios.

#### Scenario A — Why was MoveAxis requested?

`examples/TransferCell.ganglion` contains a `MoveAxis` action projected from the generated `Move` source.

Diagnostic mapping:

~~~text
WHY(ActionIntent MoveAxis)
→ RFC-001 S1 provenance
→ admitted inputs / Runtime contributor chain
→ source spike
→ ActionIntent
~~~

#### Scenario B — Why was an action intent not dispatched because Safety denied it?

Existing Safety-gated tests exercise denied execution with reasons such as:

~~~text
RequiredFactFalse
MissingContext
~~~

Diagnostic mapping:

~~~text
WHY-NOT-DISPATCHED(I)
→ Arbitration Selected
→ Safety Denied
→ Safety reasons
~~~

#### Scenario C — Why was one same-resource intent not dispatched?

Existing arbitration tests exercise deterministic same-time resource conflict with one Selected and one Rejected intent.

Diagnostic mapping:

~~~text
WHY-NOT-DISPATCHED(I)
→ RejectedByArbitration(ResourceConflict)
~~~

#### Scenario D — Why did an expected Runtime occurrence not emit?

Current Runtime semantics expose non-emitting evaluations, refractory suppression, and stale temporal wakeups.

Diagnostic mapping:

~~~text
WHY-NOT-EMITTED(target, boundary)
→ failed-derivation witnesses
→ coverage-qualified result
~~~

The TransferCell watchdog/debounce/accumulator-style constructs provide equipment-relevant temporal and evidence-integration shapes for this class without inventing new semantics.

#### Scenario E — Where did two deterministic executions first diverge?

Existing operation-journal replay tests and the cross-run determinism harness establish the replay-equivalent baseline.

Diagnostic mapping:

~~~text
FirstDivergence(A, B)
→ compare compatible initial state
→ align ordered external-operation prefix
→ classify first semantic divergence
~~~

These scenario classes are sufficient for the first diagnostics semantic conclusion. They do not claim that every future equipment diagnostic is solved.

---

## 3. Counterfactual WHAT-IF Is Not a Closure Blocker

RFC-006 lists conceptual operations including:

~~~text
Counterfactual(snapshot, modifiedInputs)
~~~

But the first Engineering Diagnostics product layer already has a coherent non-counterfactual contract:

~~~text
WHY
WHY-NOT
Blocker explanation
Evidence frontier
FirstDivergence for replay-comparable runs
~~~

Counterfactual questions are stronger because they create simulated alternative history rather than explain historical evidence.

They also interact with the RFC-001 boundary:

~~~text
historical provenance
!=
counterfactual result
!=
actual causality
~~~

No current promotion criterion requires counterfactual semantics to define the first diagnostics layer.

Therefore opening WHAT-IF now would expand scope rather than resolve a blocker.

---

## 4. Accepted First Diagnostics Boundary

The first research-complete Engineering Diagnostics layer is:

~~~text
Positive historical explanation
    WHY(ActionIntent)

Negative progression explanation
    WHY-NOT-DISPATCHED(ActionIntentId)

Negative generation explanation
    WHY-NOT-EMITTED(target, boundary)

Run comparison
    FirstDivergence for C0/C1 replay-comparable runs

Evidence semantics
    Complete / Partial / Unavailable / Invalid
    with explicit evidence frontier and coverage
~~~

All answers remain typed and must preserve:

~~~text
historical fact
derived diagnostic explanation
hypothesis
counterfactual result
actual-cause claim
~~~

as distinct categories.

---

## 5. Known Future Design Inputs

Research closure does not mean current storage surfaces implement every accepted query.

Known gaps include:

- immutable log v1 lacks full multi-input Runtime provenance for Complete(S1) WHY;
- immutable log v1 lacks general non-emission Runtime evaluation evidence for exact WN-G;
- LocalHost frozen fault evidence may lack intent-specific linkage for some pre-dispatch failures;
- evidence coverage/retention profiles are not yet selected;
- source-level named prerequisite explanations require stronger semantic dependency mapping;
- arbitrary cross-artifact diff requires explicit semantic correspondence.

These are future versioned evidence/design inputs, not reasons to keep expanding RFC-006 semantics.

---

## 6. Conclusion

**RFC-006 first diagnostics research direction: ACCEPTED FOR FUTURE DESIGN, WITH EXPLICIT LIMITATIONS.**

The semantic layer is sufficiently defined for:

~~~text
WHY
WHY-NOT progression
WHY-NOT generation absence
evidence incompleteness
replay-comparable FirstDivergence
~~~

Counterfactual WHAT-IF is not required for this first conclusion and remains dormant until a separate decision target justifies it.

No SDD, Acceptance contract, Runtime/log change, diagnostic API, diff engine, counterfactual engine, or UI is authorized.

---

## 7. Reopening Conditions

Reopen RFC-006 base semantics if:

- RFC-002/RFC-003 semantic dependencies materially change blocker interpretation;
- RFC-007 evidence design cannot support the accepted completeness/frontier model;
- real equipment diagnostics expose an important blocker class not representable here;
- distributed execution invalidates the current replay-comparable alignment boundary;
- a concrete product decision requires counterfactual WHAT-IF or actual-cause analysis;
- implementation/design evidence exposes ambiguity in the accepted diagnostic semantics.

Do not reopen merely because a richer debugger, trace UI, process-mining algorithm, or counterfactual framework becomes available.