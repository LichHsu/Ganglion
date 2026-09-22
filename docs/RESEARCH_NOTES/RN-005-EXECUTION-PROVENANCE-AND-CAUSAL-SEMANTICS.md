# RN-005 — Execution Provenance and Causal Semantics Boundary

**Status:** Concluded — execution-provenance boundary established; actual causality and full frozen-log reconstruction remain separate research  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Decision

RFC-001 asks for one product-level causal model spanning:

~~~text
SemanticInput
→ Runtime computation
→ ActionIntent
→ Arbitration
→ Safety
→ Dispatch
→ Outcome
→ Feedback
~~~

RN-005 narrows the first decision:

> Which relationships can Ganglion already justify as deterministic execution/provenance facts, which relationships are derived diagnostic explanations, and which claims require a stronger counterfactual or epistemic model?

The purpose is to prevent one generic word — "cause" — from silently collapsing several different meanings.

---

## 2. Decision Target

RN-005 evaluates the following candidate separation:

~~~text
Execution Fact
    ↓
Execution Provenance
    ↓
Derived Diagnostic Explanation
    ↓
Actual Causality / Counterfactual Explanation

Controller Knowledge / Epistemic State
    = orthogonal claim dimension
~~~

A usable result must explain how current Ganglion evidence maps onto these levels and identify what cannot currently be claimed.

---

## 3. Prior-Art Boundary

### 3.1 Provenance is derivation/history information

W3C PROV describes provenance using entities, activities, generation/use, and derivation relationships involved in producing data or things.

Reference:

- W3C PROV Working Group publications
- https://www.w3.org/groups/wg/prov/publications/
- W3C PROV Constraints
- https://www.w3.org/TR/prov-constraints/

This is a useful analogy for Ganglion because it separates:

~~~text
what participated in producing an execution result
~~~

from:

~~~text
a philosophical / counterfactual judgment that one participant was an actual cause
~~~

### 3.2 Dynamic slicing is execution-specific dependence

Agrawal and Horgan's dynamic program slicing work defines a dynamic slice in terms of statements that affected an observed value for a particular execution/input and uses dynamic dependence information.

Reference:

- H. Agrawal, J. R. Horgan — Dynamic Program Slicing
- https://doi.org/10.1145/93542.93576

This resembles the useful Ganglion question:

> Which executed semantic events are in the backward dependence/provenance slice of this spike or ActionIntent?

It still does not by itself establish counterfactual actual causality.

### 3.3 Actual causality is stronger

Halpern and Pearl define actual causality using structural/counterfactual models: causal claims depend on what would happen under interventions or alternative variable values.

References:

- Joseph Y. Halpern, Judea Pearl — Causes and Explanations: A Structural-Model Approach
- https://arxiv.org/abs/cs/0011012
- Joseph Y. Halpern — Actual Causality
- https://www.cs.cornell.edu/home/halpern/papers/causalitybook-ch1-3.html

This is materially stronger than observing that event A participated in the actual execution that produced event B.

### 3.4 WHY-NOT is not ordinary reverse traversal

Database provenance literature treats WHY and WHY-NOT as distinct explanation problems. WHY-NOT requires representing failed derivations / negation context rather than merely traversing successful provenance backward.

References:

- Lee, Ludaescher, Glavic — PUG: Why & Why-Not Provenance
- https://arxiv.org/abs/1808.05752
- Lee, Koehler, Ludaescher, Glavic — Provenance Graphs for Queries with Negation
- https://arxiv.org/abs/1701.05699

This directly warns against defining Ganglion WHY-NOT as "run the causal graph backward from an event that never existed."

---

## 4. Repository Evidence — Runtime Provenance

### 4.1 External spikes

`ReferenceRuntime.InjectExternalSpike` creates a deterministic spike sequence.

An external spike has:

~~~text
Sequence
SourceId
Timestamp
Microstep = 0
Strength
CauseSequence = null
CorrelationSequence
~~~

The external occurrence is therefore a root of Runtime spike provenance unless another higher-level boundary supplies its origin.

### 4.2 Synaptic delivery

For each delivery, Runtime trace records the delivered source spike sequence as `CauseSequence`.

This establishes an execution dependency:

~~~text
source spike
→ synaptic delivery
~~~

The relation is deterministic and directly supported by execution data.

### 4.3 Neuron retained contributors

For Accumulator and LeakyAccumulator, the Runtime retains contributing spike sequences while potential remains relevant.

When the neuron fires:

~~~text
SpikeCausalityRecord
    SpikeSequence
    CauseSequences[]
~~~

contains the retained spike contributors.

The Runtime snapshot also preserves:

~~~text
NeuronProvenanceSnapshot[]
SpikeCausalityRecord[]
KnownSpikes[]
~~~

so snapshot/restore preserves causal-diagnostic continuity.

### 4.4 Existing live causal explorer

`CausalExplorer.ExplainSpike` traverses `SpikeCausalityRecord.CauseSequences` recursively and returns:

~~~text
effect spike
ancestors
cause/effect edges
~~~

Existing tests explicitly verify that an accumulated firing exposes all retained contributing input spikes and that querying it has no observer effect.

This establishes a current **positive execution-provenance query**.

---

## 5. Critical Finding — Existing "Cause" Names Are Not Actual-Cause Semantics

The current names are stronger than the semantics they prove.

### 5.1 CauseSequences are retained execution contributors

For an ordinary Accumulator, every non-refractory delivered batch cause is added to the retained contributor set before the threshold result is known.

Therefore a contributor may be retained even when it is not necessary for firing.

Example:

~~~text
Threshold = 1.0

A = +1.2
B = +0.1
~~~

If A and B participate before firing, both may appear in retained provenance.

But removing B would still leave A = +1.2 and the firing would still occur.

Therefore:

~~~text
B ∈ CauseSequences
~~~

does not imply:

~~~text
B was a counterfactual / actual cause of firing
~~~

### 5.2 Provenance can include opposing influence

The Runtime stores contributors by spike identity, not by later causal-responsibility judgment.

For a same-time batch such as:

~~~text
A = +1.2
I = -0.1
Threshold = 1.0
~~~

the neuron still fires at 1.1 and both input spikes participate in the executed integration.

The inhibitory input is valid execution provenance, even though it opposed the firing.

Therefore the provenance set means approximately:

> these spike occurrences participated in the retained computation that produced this firing.

It does not mean:

> every member positively caused the firing.

### 5.3 Primary CauseSequence is a deterministic representative

`EmitSpike` normalizes cause sequences as:

~~~text
Distinct
→ OrderBy(sequence)
~~~

and assigns:

~~~text
primary CauseSequence = first ordered sequence
~~~

Therefore the scalar `CauseSequence` is deterministic and useful for continuity/backward compatibility.

It is not evidence that the selected sequence is:

- the strongest contributor;
- the latest contributor;
- a necessary contributor;
- the sole cause;
- the actual cause.

RN-005 therefore interprets current `CauseSequence` as:

> **deterministic primary provenance reference**

not as an actual-causality verdict.

---

## 6. Correlation Is Not Causality

`CorrelationSequence` provides continuity across boundaries.

It appears on:

- spikes;
- ActionIntent;
- dispatch receipts;
- ActionOutcome;
- SemanticInput feedback.

However, Runtime batching selects a deterministic correlation value when multiple inputs participate, and multiple records may share one correlation.

Therefore:

~~~text
same CorrelationSequence
~~~

means:

> records belong to a correlated execution context according to current contracts.

It does not mean:

> one record caused every other record with that correlation.

Correlation must never be converted into an untyped causal edge.

---

## 7. Repository Evidence — Strong Cross-Boundary Identity Relations

Several later control relations are stronger than generic chronological adjacency.

### 7.1 Spike → ActionIntent

`ActionIntent` contains:

~~~text
SourceSpikeSequence
CorrelationSequence
~~~

and its deterministic ID is derived from:

~~~text
ActionBindingId + SourceSpikeSequence
~~~

This directly supports:

~~~text
ActionIntent projected-from SourceSpike
~~~

### 7.2 ActionIntent → ArbitrationDecision

`ArbitrationDecision` carries the complete `ActionIntent` in memory and the immutable log records the same `intentId`.

This supports typed relations:

~~~text
Intent selected-by ArbitrationDecision
Intent rejected-by ArbitrationDecision
~~~

It does not mean arbitration created the intent.

### 7.3 ActionIntent → SafetyDecision

`SafetyDecision` explicitly contains:

~~~text
IntentId
Allowed / Denied
PolicyVersion
ContextVersion
Reasons
~~~

This supports:

~~~text
Intent authorized-by SafetyDecision
Intent denied-by SafetyDecision
~~~

Safety authorization is an authority/precondition relation, not the semantic production cause of the intent.

### 7.4 Intent → Dispatch / Execution

`ActionDispatched` records:

~~~text
ExecutionId
IntentId
CorrelationSequence
~~~

M19 independently checks that dispatch has prior Selected arbitration and allowed Safety for the same intent.

This supports:

~~~text
Intent dispatched-as Execution
~~~

subject to the recorded control facts.

### 7.5 Execution → Outcome

`ActionOutcome` explicitly contains:

~~~text
ExecutionId
IntentId
Status
CorrelationSequence
~~~

and M19 validates identity/correlation consistency against prior dispatch.

This supports:

~~~text
Outcome reported-for Execution
~~~

It is evidence about the reported physical/external lifecycle state under existing contracts.

It is not by itself proof that the physical world is truthful.

---

## 8. Frozen Execution Log v1 Has Provenance Gaps

A major RFC-001 requirement is whether frozen evidence can answer the same causal queries as a live session.

Current evidence says:

> **Not for the full positive provenance graph using log facts alone.**

### 8.1 Full multi-input Runtime provenance is not logged

The Runtime has:

~~~text
SpikeCausalityRecord.CauseSequences[]
~~~

but M18 `SpikeEmitted` records only:

~~~text
spikeSequence
sourceNeuronId
microstep
strength
causeSequence
correlationSequence
~~~

The full contributor set is absent.

Therefore a log-only reader cannot directly recover the same multi-input spike explanation returned by live `CausalExplorer`.

### 8.2 SemanticInput → external spike identity is not directly logged

`SemanticInputAccepted` records the semantic binding/source/correlation information.

It does not record the external Runtime spike sequence allocated when that input is injected.

Therefore frozen log v1 lacks a direct identity edge:

~~~text
SemanticInputAccepted
→ Runtime external spike sequence
~~~

### 8.3 Outcome → FeedbackInput identity is not directly preserved

During live outcome ingress, Ganglion returns an `ActionOutcomeIngressResult` containing both:

~~~text
Outcome
FeedbackInput
~~~

and the feedback adapter deterministically encodes the outcome status into SemanticInput.

But `SemanticInput` does not carry `OutcomeId`, and `FeedbackInputAccepted` logs correlation rather than a unique originating outcome ID.

M19 can enforce:

> correlated feedback is not observed before outcome evidence.

It cannot necessarily identify one unique:

~~~text
OutcomeId
→ FeedbackInputAccepted
~~~

edge when correlation is shared.

### 8.4 Execution log is not the Runtime replay journal

`EXECUTION_SEMANTICS.md` requires deterministic replay to preserve the order of externally visible simulation operations, because interleaving of injection and generated execution can affect sequence allocation.

M18 execution log is specified as an immutable fact log, not as the Runtime `SimulationOperation` replay journal.

Therefore RN-005 does not assume that missing provenance can always be regenerated by simply replaying M18 log records.

Whether artifact + frozen log contains enough information for an independent reconstruction algorithm is a separate research question.

---

## 9. Evidence Classes

RN-005 proposes the following research classification.

### F0 — Execution fact

A directly recorded/returned fact under an existing contract.

Examples:

~~~text
spike S emitted
intent I produced
SafetyDecision D allowed I
execution E dispatched for I
outcome O reported for E
~~~

### P1 — Direct execution provenance

A typed relation justified by stable identity/reference fields or Runtime dependency bookkeeping.

Examples:

~~~text
delivery derived-from source spike
firing retained-contributor spike
intent projected-from source spike
decision evaluated intent
execution dispatched-from intent
outcome reported-for execution
~~~

These are the strongest current basis for a product-level graph.

### D2 — Derived diagnostic relation

A query result computed from F0/P1 facts.

Examples:

~~~text
backward provenance slice
transitive ancestor
first divergence
WHY(ActionIntent)
resource-conflict explanation
Safety denial explanation
~~~

The derivation algorithm and evidence completeness must be explicit.

### C3 — Actual causality

A claim involving interventions/counterfactual alternatives, necessity under contingencies, causal responsibility, or equivalent stronger semantics.

Example:

~~~text
"WaferDetected was an actual cause of MoveAxis"
~~~

This is **not** established merely because WaferDetected is in the execution provenance slice.

C3 requires a separately defined causal/intervention model.

### K — Controller knowledge / epistemic state

A claim about what the controller could know from admitted observations/evidence.

Example:

~~~text
"the controller knew VacuumEstablished"
~~~

This must be based on admitted observations and their authority/quality.

It must not be inferred merely from:

~~~text
"vacuum was physically established"
~~~

Physical truth, observed evidence, and controller knowledge are separate.

---

## 10. Candidate Product Rule

The base Ganglion graph should not contain one generic relation:

~~~text
caused
~~~

Instead, the base layer should use typed relations whose meaning is directly justified by execution contracts.

Research direction:

~~~text
Execution Provenance Graph
    = F0 facts + P1 typed relations

Causal Explanation
    = D2 derived query over that graph

Actual-Cause Analysis
    = optional C3 analysis with explicit counterfactual semantics

Epistemic Explanation
    = separate K analysis over admitted observations/evidence
~~~

The existing product phrase **Causal Execution Graph** may remain as a high-level concept, but its base edges should be execution-provenance relations rather than an undifferentiated assertion of actual causality.

---

## 11. Candidate Relation Vocabulary

The following vocabulary is useful for continued research but is not normative API syntax:

~~~text
observed-as
delivered-from
retained-contributor
projected-from
selected-by
rejected-by
authorized-by
denied-by
dispatched-as
reported-for
encoded-as
recovered-as
~~~

Avoid a base edge named only:

~~~text
caused
~~~

unless the corresponding causal semantics are explicitly defined.

---

## 12. WHY and WHY-NOT Boundary

### WHY

Positive WHY queries can begin from execution provenance.

For example:

~~~text
WHY ActionIntent I?
    I projected-from Spike S
    S retained-contributor A, B
    ...
~~~

The answer should initially be described as:

> provenance/dependency explanation

rather than:

> proof that every ancestor was an actual cause.

### WHY-NOT

WHY-NOT is structurally different.

Examples:

~~~text
Why was MoveAxis not dispatched?
Why did TransferReady not occur?
~~~

Possible explanations include:

- no semantic production path fired;
- threshold was not reached;
- inhibition/state prevented firing;
- refractory state ignored input;
- arbitration rejected resource conflict;
- Safety denied;
- fault stopped control;
- required physical observation never arrived.

An event that did not occur has no ordinary backward provenance chain.

WHY-NOT therefore needs explicit failed-derivation / blocker semantics and sufficient negative-state evidence.

It must not be defined as reverse traversal of the positive provenance graph.

---

## 13. Live / Snapshot / Frozen-Log Capability Matrix

| Query / relation | Live Runtime | Runtime snapshot | Immutable log v1 |
| --- | --- | --- | --- |
| Generated spike identity | Yes | Yes | Yes |
| Full direct spike contributor set | Yes | Yes | **No — scalar primary reference only** |
| Transitive spike provenance | Yes | Yes after restore | Not directly |
| Spike → ActionIntent | Yes | Yes through runtime/control state where retained | Yes |
| Intent → Arbitration | Yes | Control evidence where retained | Yes |
| Intent → Safety | Yes | Control evidence where retained | Yes |
| Intent → Execution | Yes | Recovery ledger | Yes |
| Execution → Outcome | Yes | Recovery ledger / accepted outcomes | Yes |
| Outcome → exact feedback input | Paired during ingress result | Not established as durable identity relation | **Not uniquely represented** |
| SemanticInput → external spike sequence | Runtime injection result | Potentially recoverable from runtime state only in context | **Not directly represented** |
| Full WHY(ActionIntent) parity | Partial/live positive path | Potentially strong | **Not established** |
| WHY-NOT | Not generally defined | Not generally defined | Not generally defined |
| Actual-cause query | Not defined | Not defined | Not defined |

The table describes current evidence, not a required future storage design.

---

## 14. Key Research Conclusions

### R5-1 — Execution provenance is already real

Ganglion already has deterministic identity/dependency relations strong enough to form the base of a product-level execution provenance model.

### R5-2 — Existing Runtime "causality" is provenance, not actual causality

`CauseSequence` and `SpikeCausalityRecord` should be interpreted as deterministic execution-provenance mechanisms.

Their current semantics do not prove HP-style actual causality.

### R5-3 — Chronology and correlation are insufficient

~~~text
earlier-than
same correlation
same timestamp
~~~

must not automatically create causal edges.

### R5-4 — Authority relations must stay typed

~~~text
selected-by
authorized-by
dispatched-as
~~~

are not interchangeable with:

~~~text
produced-by / caused-by
~~~

This preserves the ActionIntent / arbitration / Safety authority architecture.

### R5-5 — Frozen-log parity is currently unsupported

M18 log v1 is sufficient for important cross-boundary conformance checks but does not directly preserve all data needed for the same full multi-input provenance query available in live Runtime/snapshot state.

Therefore RFC-001 must not currently claim:

> live causal query == frozen-log causal query

without additional evidence.

### R5-6 — WHY-NOT and actual causality are separate research layers

Positive execution provenance can be researched first.

WHY-NOT requires negative/failed-derivation semantics.

Actual causality requires explicit counterfactual/intervention semantics.

Neither should block establishing the base provenance model.

---

## 15. RFC-001 Research Direction After RN-005

The next RFC-001 research question is no longer:

> What does "cause" mean in general?

It is narrower:

> What is the minimum stable typed execution-provenance vocabulary and evidence boundary needed so that WHY(ActionIntent) can produce the same justified explanation across the evidence surfaces Ganglion chooses to support?

Before answering, distinguish two possible guarantees:

~~~text
A. live/snapshot provenance parity

B. frozen immutable-log provenance parity
~~~

A is already much closer to current behavior.

B has concrete evidence gaps identified in RN-005.

The project should decide which guarantee is necessary before researching storage/API changes.

---

## 16. What RN-005 Does Not Authorize

RN-005 does not authorize:

- renaming existing Runtime fields;
- changing snapshot format;
- changing ExecutionLogSchemaVersion;
- adding log records or attributes;
- adding a graph database;
- adding a public CausalGraph API;
- implementing WHY/WHY-NOT UI;
- implementing counterfactual execution;
- implementing structural actual-causality algorithms.

Those require later RFC conclusion and normal design governance if ever selected.

---

## 17. Conclusion

**Hypothesis result: SUPPORTED.**

A coherent first boundary is:

~~~text
Execution Provenance
≠
Derived Explanation
≠
Actual Causality
≠
Controller Knowledge
~~~

with chronology/correlation treated as supporting context rather than causal proof.

Ganglion's current implementation already provides substantial P1 execution provenance, especially inside Runtime and across ActionIntent → Safety → Dispatch → Outcome identity chains.

However, current immutable log v1 does not directly contain enough information to claim full parity with the live Runtime provenance graph.

RFC-001 should therefore build its next research step around **typed provenance semantics and evidence-surface parity**, not around a generic universal "caused" relation.

---

## 18. Reopening Conditions

Reopen RN-005 if:

- Runtime provenance semantics materially change;
- a later causal model intentionally gives `CauseSequence` stronger counterfactual semantics;
- immutable evidence begins preserving full multi-input Runtime provenance;
- an epistemic/physical-effect model establishes new evidence-authority semantics that change the F0/P1/K distinction;
- new prior art demonstrates that the chosen separation materially misclassifies a Ganglion use case.

Do not reopen merely because a graph API, UI, graph database, or causal-analysis algorithm becomes available.
