# RN-006 — Provenance Evidence-Surface Parity

**Status:** Concluded — require query-semantic parity for bounded positive WHY queries; exact storage/trace parity is unnecessary  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-005 established:

~~~text
Execution Provenance
≠ Derived Explanation
≠ Actual Causality
≠ Controller Knowledge
~~~

and identified evidence gaps between live Runtime state, snapshots/checkpoints, and immutable execution logs.

RN-006 asks:

> What form of parity should RFC-001 require across those evidence surfaces?

Candidate choices:

~~~text
A. live-only explanation

B. exact graph/storage parity
   every surface preserves the same internal graph/details

C. query-semantic parity
   supported queries return the same justified semantic answer
   or explicitly report an evidence gap
~~~

---

## 2. Product Constraint

Ganglion's directional thesis requires that important physical actions remain explainable after execution, recovery, and independent verification.

The baseline also requires the causal/provenance model to be:

- deterministic;
- queryable;
- bounded by explicit retention rules;
- snapshot/replay compatible;
- suitable for offline reconstruction where possible;
- stable enough to appear in execution evidence.

Therefore:

> live-only provenance is insufficient as the long-term product boundary.

A production incident, audit, or offline verifier cannot depend on a still-running in-memory Runtime object.

However, the baseline does **not** require that every evidence surface serialize every internal Runtime diagnostic record byte-for-byte.

---

## 3. Why Exact Graph/Storage Parity Is Too Strong

Exact parity would mean that:

~~~text
live Runtime
snapshot/checkpoint
immutable log
future Evidence Bundle
~~~

all retain the same nodes, edges, internal evaluations, and diagnostic details.

That requirement is unnecessarily strong for the current decision.

Reasons:

1. Runtime state exists partly to resume execution, not to be a historical evidence format.
2. Immutable logs intentionally record stable execution facts rather than every internal trace detail.
3. Recovery checkpoints retain restart-critical state, not necessarily every historical arbitration/Safety decision.
4. Observability/evidence cost is a known platform-tax concern from RFC-011 research.
5. Retention policy is explicitly expected to be bounded.
6. Different representations can carry equivalent semantic information without identical syntax or storage.

W3C PROV provides a useful analogy: provenance instances can have different representations and can be compared for semantic equivalence after normalization; representation identity is not the same as information equivalence.

Reference:

- W3C PROV Constraints
- https://www.w3.org/TR/prov-constraints/

RN-006 does not adopt W3C PROV as Ganglion's schema. The relevant lesson is separation of provenance meaning from one concrete serialization.

---

## 4. Snapshot Parity Is Only Partial Today

RN-005 initially identified Runtime snapshot preservation as strong evidence.

A finer repository audit shows that this applies primarily to the **Runtime provenance layer**.

`RuntimeSnapshot` preserves:

~~~text
KnownSpikes
SpikeCausality
NeuronProvenance
Evaluations
Trace
~~~

and therefore supports strong continuity for spike-level positive provenance.

But `ActionLifecycleRecoveryCheckpoint` preserves:

~~~text
RuntimeSessionCheckpoint
ExecutionLedger
AcceptedOutcomes
~~~

and does not persist the complete historical:

~~~text
ArbitrationDecision[]
SafetyDecision[]
~~~

even though those histories exist in a live control session.

Therefore:

> "snapshot parity" cannot be treated as one whole-system guarantee.

Evidence parity must be defined **per supported query**, not per storage object.

---

## 5. Query-Semantic Parity

RN-006 selects **query-semantic parity** as the correct research target.

Definition:

> For a supported provenance query, two evidence surfaces are semantically equivalent when they produce the same typed facts/relations relevant to that query, with the same stable identities and deterministic ordering, or when the less-complete surface explicitly reports that required evidence is unavailable.

This does **not** require identical:

- serialized bytes;
- internal graph representation;
- trace verbosity;
- storage layout;
- transient implementation records.

It does require that missing evidence never be silently reconstructed from weak hints such as chronology or correlation alone.

---

## 6. Evidence Completeness Must Be Part of the Answer

A provenance answer must distinguish:

~~~text
Complete
    all evidence required by the supported query is present

Partial
    some justified facts exist, but one or more required links are absent

Unavailable
    evidence surface cannot answer this query

Contradictory / Invalid
    evidence is inconsistent or fails integrity/identity constraints
~~~

These names are research vocabulary, not approved public types.

The key principle is:

> Absence of evidence is not evidence of absence, and missing provenance must not be converted into a guessed edge.

This aligns with RFC-006's requirement that uncertainty be exposed rather than guessed and RFC-007's question of how partial evidence is represented.

---

## 7. First Canonical Query Should Be Positive WHY(ActionIntent)

RFC-001 should not try to guarantee parity for every future diagnostic query at once.

The minimum canonical query is:

~~~text
WHY(ActionIntent I)
~~~

because:

- ActionIntent is the authority boundary between Runtime intent and downstream control;
- it already carries deterministic `SourceSpikeSequence`;
- the product thesis explicitly needs to explain why an action was requested;
- it does not require WHY-NOT semantics;
- it does not require actual-cause counterfactual semantics;
- it can be evaluated using current deterministic execution provenance.

---

## 8. Semantic Shape of WHY(ActionIntent)

RN-006 does not define a public API, but it identifies the semantic answer that parity research should target.

For a produced ActionIntent:

~~~text
ActionIntent I
    projected-from
SourceSpike S
    retained-contributor
Spike A
Spike B
...
    recursively until
external provenance roots / explicit evidence frontier
~~~

The answer should preserve typed distinctions.

It must not rewrite:

~~~text
retained-contributor
~~~

as:

~~~text
actual-cause
~~~

### Separate authority context

For a later dispatched physical action, additional questions are distinct:

~~~text
WHY was I selected?
WHY was I permitted?
WHY was execution E created?
WHAT outcome was reported?
~~~

These should use typed relations:

~~~text
selected-by
authorized-by
dispatched-as
reported-for
~~~

rather than being flattened into one generic "because" edge.

---

## 9. Evidence Frontier

Every provenance explanation should terminate at one of:

~~~text
Known root
    e.g. an admitted external semantic input / root spike

Retention boundary
    evidence intentionally no longer retained

Schema boundary
    current evidence format did not record the required link

Trust boundary
    external observation exists but truthfulness is outside Ganglion's proof

Unknown / ambiguous boundary
    the platform cannot establish one unique relation
~~~

This concept prevents an explanation from appearing complete merely because traversal stopped.

The exact representation remains future design work.

---

## 10. Current Surface Assessment for WHY(ActionIntent)

### Live Runtime / live control session

Strongest current surface.

It has:

- full current spike provenance;
- `SourceSpikeSequence` on ActionIntent;
- arbitration/Safety histories;
- dispatch/outcome state while retained.

Positive WHY(ActionIntent) is closest to complete here.

### Runtime snapshot

Strong for the Runtime portion:

~~~text
SourceSpike
→ ancestor spikes
~~~

provided the relevant ActionIntent identity/source spike is available from the surrounding session state.

It is not a complete historical control-evidence archive.

### Recovery checkpoint

Strong for:

- Runtime checkpoint;
- ActionIntent within execution ledger;
- external execution identity;
- accepted outcome lifecycle needed for recovery.

Weak for historical:

- arbitration decisions;
- Safety decisions.

It is therefore a recovery artifact, not a substitute for an audit provenance archive.

### Immutable execution log v1

Strong for cross-boundary identity facts:

~~~text
ActionIntent
Arbitration
Safety
Dispatch
Outcome
Feedback ordering
~~~

but weak for full Runtime provenance because:

- full multi-input `SpikeCausalityRecord.CauseSequences[]` is absent;
- SemanticInput → allocated external spike sequence is not directly recorded;
- exact Outcome → FeedbackInput identity is not directly recorded.

Therefore:

> ExecutionLogSchemaVersion 1 cannot currently guarantee complete positive WHY(ActionIntent) parity with live Runtime provenance.

---

## 11. Why Deterministic Re-execution Is Not Automatically Equivalent to Evidence Parity

It may be tempting to say:

> If Ganglion is deterministic, just rerun the Runtime from the log.

RN-006 rejects that as an unproven shortcut.

Reasons:

1. `EXECUTION_SEMANTICS.md` requires replay to preserve externally visible operation interleaving.
2. M18 execution log is an immutable fact log, not the `SimulationOperation` journal.
3. M19 verification intentionally does not instantiate or rerun the Runtime.
4. Independent reconstruction would itself require a defined input/evidence completeness contract.
5. Reconstructed execution is a derived result and must be distinguishable from directly recorded historical evidence.

Therefore:

~~~text
determinism
≠
proof that any arbitrary historical log is a complete replay source
~~~

A future independent reconstruction model remains possible, but it must be researched explicitly.

---

## 12. Query Parity Matrix

| Query | Live | Runtime snapshot | Recovery checkpoint | Immutable log v1 |
| --- | --- | --- | --- | --- |
| WHY generated spike? | Strong | Strong | Runtime portion strong | Partial |
| WHY ActionIntent? | Strong | Runtime portion strong | Can retain intent/execution context | Partial |
| WHY selected? | Strong | No historical guarantee | No historical guarantee | Strong |
| WHY permitted? | Strong | No historical guarantee | No historical guarantee | Strong |
| WHY dispatched? | Strong | Not whole-path | Execution ledger supports existence | Strong |
| WHAT outcome? | Strong | Not whole-path | Strong for accepted outcomes | Strong |
| Exact Outcome → Feedback identity | Available during ingress operation | Not established | Not established | Partial |
| WHY-NOT | Not generally defined | Not generally defined | Not generally defined | Not generally defined |
| Actual cause | Not defined | Not defined | Not defined | Not defined |

"Strong" means the current surface carries the relevant direct evidence, not that a final public query contract exists.

---

## 13. Minimum Parity Requirement

RN-006 recommends the following research-level requirement for RFC-001:

> A future supported offline evidence surface should be able to answer the canonical positive WHY(ActionIntent) query with the same typed provenance meaning as a live session, or explicitly identify the first evidence frontier that prevents completion.

This is intentionally weaker than:

> serialize the entire live graph.

And stronger than:

> provide whatever log records happen to be available.

The parity target is semantic and query-scoped.

---

## 14. Why This Fits the North Star

The North Star asks whether Ganglion's differentiating guarantees are operationally affordable.

Query-semantic parity supports that goal because it permits:

~~~text
bounded evidence
+
stable semantic explanation
+
explicit incompleteness
~~~

without automatically requiring:

~~~text
all Runtime trace data forever
~~~

This keeps retention/performance cost open for later evidence-cost research while preventing misleading post-run explanations.

---

## 15. Consequence for RFC-001

The next active RFC-001 uncertainty becomes:

> What is the minimum typed provenance relation set needed to answer complete positive WHY(ActionIntent) at the selected evidence boundary?

This should be answered before considering:

- storage format;
- ExecutionLog schema changes;
- graph API;
- Evidence Bundle structure;
- WHY-NOT;
- counterfactual analysis.

The current implementation gaps are evidence for the research question, not authorization to patch them.

---

## 16. Conclusion

**Hypothesis result: SUPPORTED.**

RFC-001 should target:

~~~text
query-semantic parity
+
explicit evidence completeness/frontier
~~~

rather than exact graph/storage parity.

The first canonical query should be:

~~~text
WHY(ActionIntent)
~~~

using typed execution provenance only.

Current Runtime/live state is richer than immutable log v1 for positive multi-input spike provenance, while immutable log v1 is richer than recovery checkpoints for historical arbitration/Safety facts.

No one current surface is the complete product-level provenance record.

Therefore a future product-level explanation must be defined by semantic query requirements, not by declaring one existing storage object to be "the causal graph."

No implementation or schema change is authorized.

---

## 17. Reopening Conditions

Reopen RN-006 if:

- product direction no longer requires offline post-run WHY explanations;
- an existing evidence surface becomes demonstrably complete for the canonical query;
- evidence-cost measurements show that query-semantic parity is operationally unaffordable;
- retention/privacy requirements require a materially different parity model;
- future distributed execution invalidates the single-run evidence boundary.

Do not reopen merely because a new storage technology or graph database is proposed.
