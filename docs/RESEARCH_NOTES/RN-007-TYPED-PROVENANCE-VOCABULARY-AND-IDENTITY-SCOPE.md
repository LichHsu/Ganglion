# RN-007 — Typed Provenance Vocabulary and Identity Scope

**Status:** Concluded — minimal positive-WHY vocabulary and identity classes established  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-005 separated execution provenance from actual causality.

RN-006 selected query-semantic parity plus explicit evidence frontiers rather than exact graph/storage parity.

RN-007 asks:

> What is the minimum typed provenance vocabulary and identity discipline required to support the first canonical positive query, WHY(ActionIntent), without inventing semantic identities that current Ganglion does not have?

A second concern is scope:

> Which identifiers name semantic occurrences, which name evidence records, and which are meaningful only inside one execution/evidence context?

---

## 2. Research Principles

The provenance model should follow four constraints.

### 2.1 Do not create graph nodes merely because a diagram looks cleaner

A first-class semantic node should have a stable identity appropriate to the claim being made.

If Ganglion only has a typed relationship tied to another object, the research model may keep it as a relation assertion rather than invent a new node identity.

### 2.2 Evidence identity is not semantic identity

Examples:

~~~text
RuntimeTraceRecord.TraceIndex
ExecutionLogRecord.Sequence
~~~

identify diagnostic/evidence records and their order.

They do not automatically identify the semantic occurrence described by those records.

### 2.3 Deterministic identity is not global uniqueness

Ganglion intentionally reproduces the same deterministic ActionIntentId after replay from a stale checkpoint so DispatchOrRecover can find an already-created external execution.

Therefore identity semantics must preserve the distinction:

~~~text
same semantic occurrence under deterministic replay
≠
globally unique occurrence across unrelated runs
~~~

### 2.4 Typed relations are preferable to a generic "cause" edge

A graph is useful only when its edge type says what the evidence actually proves.

---

## 3. Prior-Art Identity Lesson

W3C PROV distinguishes identified objects such as entities/activities from provenance relations, and its notation permits many relations to have optional identifiers.

Reference:

- W3C PROV-N, Identifiers and Attributes
- https://www.w3.org/TR/prov-n/

This is a useful structural lesson:

> not every provenance relation needs to be promoted into an independently identified node.

PROV also uses typed identifiers and constraints that prevent one identifier from being used indiscriminately for incompatible provenance kinds.

Reference:

- W3C PROV Constraints
- https://www.w3.org/TR/prov-constraints/

RN-007 does not adopt the PROV data model as Ganglion's schema.

---

## 4. Current Identity Inventory

### 4.1 Spike sequence

A Runtime spike has:

~~~text
Spike.Sequence : ulong
~~~

allocated deterministically within the Runtime execution state.

Snapshot/replay preserves/restores sequence state.

Classification:

> **run/execution-scoped semantic occurrence identity**

It should not be treated as a globally unique identifier across independent runs.

### 4.2 ActionIntentId

`ActionIntentId` is deterministically derived from:

~~~text
ActionBindingId
+
SourceSpikeSequence
~~~

Recovery explicitly relies on the same ActionIntentId reappearing when deterministic execution is replayed after a stale checkpoint.

Classification:

> **deterministic semantic identity intended to survive replay/recovery equivalence**

It identifies the same logical actuation request in that deterministic execution context.

It is not a random/global run discriminator.

### 4.3 SafetyDecisionId

The reference Safety Kernel derives SafetyDecisionId from:

~~~text
IntentId
PolicyVersion
ContextVersion
~~~

Classification:

> **deterministic semantic decision identity**

Its meaning is scoped by the underlying intent/policy/context identities.

It must not be assumed globally unique across independent identical runs.

### 4.4 ActionExecutionId

ActionExecutionId identifies an external execution within the dispatcher/vendor lifecycle.

The reference implementations may derive it deterministically from ActionIntentId, while the abstract contract primarily requires a valid execution identity and recovery consistency.

Classification:

> **external execution semantic identity within the adapter/deployment contract**

Do not assume all future vendors use the same derivation strategy.

### 4.5 ActionOutcomeId

ActionOutcomeId identifies an admitted external outcome occurrence under the action lifecycle.

Classification:

> **external lifecycle evidence identity**

Its authority/truthfulness remains bounded by the adapter/evidence trust model.

### 4.6 SemanticInput

`SemanticInput` currently contains:

~~~text
BindingId
SourceNeuronId
LogicalTimestamp
Strength
Kind
Quality
ConnectionGeneration
CorrelationSequence?
~~~

It has **no dedicated occurrence ID**.

A SemanticInput value can be deterministically described, but identical field values do not necessarily prove that two appearances are the same occurrence.

Classification:

> **semantic input value with no first-class occurrence identity**

Do not manufacture an occurrence identity by concatenating fields without an explicit semantic decision.

### 4.7 ArbitrationDecision

`ArbitrationDecision` currently contains:

~~~text
ActionIntent
Status
ReasonCode
~~~

It has no separate ArbitrationDecisionId.

The contract requires one decision per intent in a deterministic arbitration batch.

Classification:

> **typed relation/assertion over an identified ActionIntent**

A graph model does not need to invent an arbitration-decision node merely to represent:

~~~text
Intent I selected
Intent I rejected because ResourceConflict
~~~

### 4.8 Execution log record sequence

`ExecutionLogRecord.Sequence` is contiguous log-record order.

M18 explicitly states:

> log sequence is not Runtime spike sequence or hardware frame sequence.

Classification:

> **evidence-record identity/order**

It may be used as an evidence reference supporting a provenance assertion.

It must not masquerade as the semantic identity of the underlying spike, intent, decision, execution, or input.

### 4.9 Runtime trace index

`RuntimeTraceRecord.TraceIndex` is intentionally separate from semantic event/spike sequence allocation.

Classification:

> **diagnostic record identity/order**

Reading/enabling diagnostics must not create semantic identity.

---

## 5. Run / Evidence Scope

Current deterministic identities can repeat across intentionally equivalent runs.

The determinism harness expects two independent runs with the same deployment and explicit inputs to produce identical evidence.

Therefore a future cross-run tool must distinguish:

~~~text
Run A / Spike 17
Run B / Spike 17
~~~

even when both executions are semantically equivalent.

A safe conceptual identifier is therefore:

~~~text
ScopedIdentity
    EvidenceContext
    +
    LocalSemanticIdentity
~~~

RN-007 does not define the representation of `EvidenceContext`.

Potential evidence contexts may later include:

- immutable log/evidence-bundle identity;
- run root hash;
- explicit run identity if future governance introduces one.

Important limitation:

The current SessionStarted record does not contain a dedicated random/global SessionId.

This is not a defect for deterministic execution.

It means RFC-001 must not assume one already exists.

---

## 6. Node Versus Relation Rule

RN-007 adopts this research rule:

> Make something a canonical provenance node only when its independent identity is necessary to the supported query or downstream relation.

Otherwise prefer a typed relation/assertion.

This avoids artificial graph inflation.

### Good node candidates

Current strong candidates include:

~~~text
Spike
ActionIntent
SafetyDecision
ActionExecution
ActionOutcome
~~~

because they have meaningful stable identity and/or are referenced independently across boundaries.

### Relation/assertion candidates

Current strong candidates include:

~~~text
Arbitration selected/rejected
synaptic delivered-from
retained contributor relation
~~~

because the relation itself is what matters and current semantics do not require an independent object identity.

### Conditional node candidate

~~~text
SemanticInput occurrence
~~~

is semantically important but currently lacks a first-class occurrence identity.

It can participate in live explanation through the admission operation/evidence context, but a canonical cross-surface node identity is not currently established.

---

## 7. Minimum Vocabulary for WHY(ActionIntent)

The first canonical query is:

~~~text
WHY(ActionIntent I)?
~~~

The minimum semantic path is:

~~~text
Semantic input / provenance root
        ↓ admitted-as
External/root Spike
        ↓ retained-contributor / derived-from
Generated Spike(s)
        ↓ projected-as
ActionIntent
~~~

RN-007 narrows the minimum relation vocabulary to three conceptual categories.

### P1 — admitted-as

Concept:

~~~text
SemanticInput occurrence
    admitted-as
Runtime root Spike
~~~

Purpose:

- connect the semantic ingress boundary to Runtime provenance.

Current support:

- direct during live admission because RuntimeInputGateway returns the allocated Spike;
- not directly represented in immutable log v1.

The relation is required conceptually for end-to-end WHY(ActionIntent), but cross-surface identity remains an evidence gap.

### P2 — retained-contributor-of

Concept:

~~~text
Spike A
    retained-contributor-of
Spike B
~~~

where B is an emitted spike and A is one of B's directly retained contributors under current Runtime semantics.

Purpose:

- represent the actual Runtime dependency/provenance bookkeeping without claiming counterfactual causality.

Current support:

- strong in live Runtime and Runtime snapshot through SpikeCausalityRecord;
- incomplete in immutable log v1.

### P3 — projected-as

Concept:

~~~text
Source Spike
    projected-as
ActionIntent
~~~

Purpose:

- connect Runtime semantic output to the explicit control authority boundary.

Current support:

- strong through ActionIntent.SourceSpikeSequence;
- preserved in immutable ActionIntentProduced evidence.

These three relation categories are sufficient to define the minimal positive provenance shape for WHY(ActionIntent).

They are research vocabulary, not approved names.

---

## 8. Authority / Physical-Lifecycle Extension Vocabulary

The following relations are important for the broader question:

> Why did this physical action occur?

but are not required to answer why the ActionIntent was **requested**.

### A1 — arbitrated-as

~~~text
ActionIntent
    arbitrated-as Selected | Rejected
    reason = ...
~~~

Current semantics support this naturally as a relation assertion.

No separate ArbitrationDecision node is required for the base provenance model.

### A2 — authorized-by / denied-by

~~~text
ActionIntent
    authorized-by SafetyDecision
~~~

or:

~~~text
ActionIntent
    denied-by SafetyDecision
~~~

SafetyDecision remains a meaningful node because it has independent identity, policy/context identity, reasons, and audit value.

### A3 — dispatched-as

~~~text
ActionIntent
    dispatched-as
ActionExecution
~~~

### A4 — reported-for

~~~text
ActionOutcome
    reported-for
ActionExecution
~~~

### A5 — encoded-as

~~~text
ActionOutcome
    encoded-as
SemanticInput
~~~

Current live control flow knows this pairing.

Current durable evidence does not establish a unique cross-surface identity for every encoded feedback input.

This remains an evidence-gap relation.

---

## 9. Relations Explicitly Deferred From the Base Vocabulary

Do not place the following in the F0/P1 base model yet:

### satisfied

This is usually a derived interpretation of multiple state/condition facts.

Classification:

> D2 diagnostic/semantic explanation candidate.

### blocked

An event did not occur, so "blocked" requires a definition of candidate derivation, expected condition, or failed alternative.

Classification:

> WHY-NOT / D2 research.

### caused

Too ambiguous between provenance, actual causality, authority, and physical causation.

Classification:

> prohibited as an unqualified base relation.

### recovered-as

Recovery may involve identity continuity, adoption of existing execution, reconciliation evidence, and newly admitted feedback.

Classification:

> defer precise semantics to RFC-005 / recovery research before fixing a base edge.

### effect-evidence

This depends on the still-Proposed Physical Effect model in RFC-005.

Classification:

> defer until physical-effect evidence authority is clearer.

---

## 10. Minimal Explanation Decomposition

One user-facing question should not flatten different semantic questions.

RN-007 recommends thinking in composable query layers.

### WhyRequested

~~~text
WHY was ActionIntent I requested?

SemanticInput/root provenance
→ Spike provenance
→ SourceSpike
→ ActionIntent
~~~

### WhySelected

~~~text
WHY was I selected/rejected?

ActionIntent
+ competing intents/resource context
→ arbitration assertion
~~~

### WhyPermitted

~~~text
WHY was I allowed/denied?

ActionIntent
+ Safety policy/context facts
→ SafetyDecision
~~~

### WhatExecution

~~~text
WHAT external execution corresponds to I?

ActionIntent
→ ActionExecution
~~~

### WhatOutcomeIsKnown

~~~text
WHAT outcome evidence is known for E?

ActionExecution
← ActionOutcome(s)
~~~

These can later compose into a broader physical-action explanation without pretending every edge means the same kind of causality.

---

## 11. Identity Strength Matrix

| Concept | Current identity | Identity class | Cross-run globally unique? | Base representation |
| --- | --- | --- | --- | --- |
| Spike occurrence | Sequence | semantic occurrence, run-scoped | No | Node |
| ActionIntent | ActionIntentId | deterministic semantic identity | No assumption | Node |
| Arbitration result | Intent + status/reason | relation assertion | N/A | Relation |
| Safety decision | SafetyDecisionId | deterministic semantic decision | No assumption | Node |
| Action execution | ActionExecutionId | external lifecycle identity | Vendor-contract scoped | Node |
| Action outcome | ActionOutcomeId | external lifecycle evidence identity | No general assumption | Node |
| SemanticInput occurrence | none | value/no stable occurrence ID | No | Conditional/root evidence |
| Runtime trace record | TraceIndex | diagnostic record | No | Evidence reference |
| Immutable log record | Sequence | evidence record | No | Evidence reference |
| Correlation | CorrelationSequence | context/grouping token | No | Attribute/context, not node identity |

---

## 12. Deterministic Replay Identity Rule

A crucial Ganglion property is:

~~~text
deterministic replay
→ same ActionIntentId
→ DispatchOrRecover can recognize existing execution
→ no duplicate physical command
~~~

Therefore RFC-001 must preserve:

> same deterministic semantic identity can legitimately appear again during replay/recovery of the same logical execution.

A provenance system must not "fix" this by replacing semantic identities with random per-observation UUIDs.

Cross-run disambiguation belongs in the evidence scope around the identity, not by destroying deterministic identity semantics.

---

## 13. Evidence Reference Rule

A provenance assertion may carry a reference to the evidence record that supports it.

Conceptually:

~~~text
Assertion:
    Spike S projected-as Intent I

SupportedBy:
    ExecutionLogRecord #42
~~~

But:

~~~text
ExecutionLogRecord #42
~~~

is not itself the semantic identity of the projection relation or ActionIntent.

This distinction is important for:

- independent verification;
- retention;
- redaction;
- cross-run comparison;
- future schema migration.

RN-007 does not define the representation of SupportedBy.

---

## 14. Consequence for Baseline Diagramming

The existing baseline uses illustrative chains such as:

~~~text
Move
→ ActionIntent
→ ArbitrationDecision
→ SafetyDecision
→ Execution
~~~

RN-007 refines the semantics behind such diagrams.

A more precise conceptual rendering is:

~~~text
Spike/semantic event
    projected-as
ActionIntent
    arbitrated-as Selected
    authorized-by
SafetyDecision
ActionIntent
    dispatched-as
ActionExecution
~~~

This is not a request to rewrite all diagrams immediately.

It is a warning that visual node/arrow syntax must not silently imply one universal causality relation.

---

## 15. Conclusion

**Hypothesis result: SUPPORTED.**

RFC-001 does not need a large universal graph vocabulary to answer its first product question.

For the minimal positive WHY(ActionIntent) path, the essential provenance concepts are:

~~~text
admitted-as
retained-contributor-of
projected-as
~~~

with authority/lifecycle extensions:

~~~text
arbitrated-as
authorized-by / denied-by
dispatched-as
reported-for
encoded-as
~~~

where evidence supports them.

Identity must be typed and scoped:

~~~text
semantic identity
≠ evidence-record identity
≠ correlation token
≠ global run identity
~~~

The absence of an independent ID does not force invention of one. Arbitration is currently better modeled as a typed relation assertion. SemanticInput occurrence identity remains a genuine evidence-surface gap.

Deterministic IDs must remain replay-stable; cross-run comparison should add evidence/run scope rather than mutate those identities.

No API, schema, log, snapshot, or Runtime change is authorized.

---

## 16. Next RFC-001 Research Question

RN-007 leaves one narrow question before the first RFC-001 research conclusion can be considered:

> What exact semantic completeness contract should WHY(ActionIntent) promise when an evidence frontier is encountered?

Examples:

- must the answer reach a SemanticInput root to be Complete?
- is reaching a root external Spike sufficient on Runtime-only surfaces?
- how should retained evidence that begins after a snapshot/checkpoint boundary be classified?
- can a query be Complete relative to a declared evidence scope while still not claiming full physical history?

This should be resolved semantically before any evidence-format change is considered.

---

## 17. Reopening Conditions

Reopen RN-007 if:

- a canonical SemanticInput occurrence identity is defined;
- arbitration gains an independent semantic decision identity with product meaning;
- identity requirements change for distributed execution;
- Evidence Bundle/run identity changes the scoping model;
- RFC-005 establishes physical-effect identities that alter the lifecycle vocabulary;
- counterfactual causal analysis requires stronger identity semantics.

Do not reopen merely because a graph storage engine prefers every edge or relation to have a synthetic ID.
