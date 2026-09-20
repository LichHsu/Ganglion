# RN-009 — Semantic Ingress Provenance Root

**Status:** Concluded — SemanticInput does not require a new canonical occurrence ID for base WHY(ActionIntent) semantics  
**Research parent:** RFC-001 — Causal Execution Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-008 selected S1 SemanticIngress as the target completeness scope for the first product-level query:

~~~text
WHY(ActionIntent)
~~~

RN-007 identified an apparent blocker:

> SemanticInput has no dedicated occurrence ID.

RN-009 asks:

> Does S1 require inventing a new SemanticInput occurrence identity, or can the existing Runtime root Spike provide the canonical occurrence identity while the admitted SemanticInput remains typed ingress evidence?

---

## 2. Existing Admission Semantics

Current admission path already has a deterministic pairing.

At Hosting level:

~~~text
GanglionRuntimeSession.Submit(SemanticInput)
    → RuntimeInputGateway.Inject(...)
    → ReferenceRuntime.InjectExternalSpike(...)
    → returns allocated Spike
~~~

The returned Spike has a deterministic Sequence.

The lifecycle control session also exposes:

~~~text
Submit(SemanticInput) → Spike
~~~

Therefore, at the moment of admission, Ganglion already knows:

~~~text
SemanticInput value
+
allocated Runtime root Spike
~~~

without requiring a separate SemanticInput occurrence ID.

---

## 3. Canonical Root Identity

RN-009 selects:

> The Runtime root Spike is the canonical semantic occurrence identity for the admitted Runtime event.

The SemanticInput is the typed ingress evidence/value that explains how that root occurrence entered Runtime.

Conceptually:

~~~text
RootSpike S
    admitted-from
SemanticInput {
    BindingId
    SourceNeuronId
    LogicalTimestamp
    Strength
    Kind
    Quality
    ConnectionGeneration
    CorrelationSequence?
}
~~~

This direction reverses the illustrative relation wording used in earlier notes, but preserves the same semantic fact.

The important point is that:

~~~text
Spike S
~~~

has stable execution identity while:

~~~text
SemanticInput
~~~

currently has value semantics but no standalone occurrence identity.

---

## 4. Why a New SemanticInputId Is Not Required Yet

A new ID would only be justified if SemanticInput occurrence needs to be independently referenced beyond its admitted Runtime occurrence.

For the first canonical query:

~~~text
WHY(ActionIntent)
Scope = S1
~~~

the required question is:

> Which admitted semantic input produced this root Runtime occurrence?

The root Spike already identifies that occurrence uniquely inside the execution.

The relation can carry the complete SemanticInput value/evidence.

Therefore a standalone SemanticInputId is not necessary to express the S1 provenance fact.

This follows KISS/YAGNI:

~~~text
do not create a new identity domain
unless an independent semantic reference requires it
~~~

---

## 5. Repeated Identical Inputs

Two SemanticInput values may be field-equal.

Example:

~~~text
Input A at one admission
Input B at another admission

same binding
same value
same logical timestamp
same correlation
~~~

Value equality alone cannot prove they are the same occurrence.

Under the selected model, the occurrences remain distinct because they produce different root Spike.Sequence values whenever they are distinct admitted Runtime events.

Conceptually:

~~~text
RootSpike #17 admitted-from SemanticInput(value X)
RootSpike #18 admitted-from SemanticInput(value X)
~~~

No synthetic SemanticInput ID is required.

---

## 6. Replay and Recovery

Deterministic replay may reproduce the same semantic root Spike sequence and downstream ActionIntentId for the same logical execution.

That is desirable.

Therefore the provenance relation:

~~~text
RootSpike S admitted-from SemanticInput X
~~~

should reproduce under deterministic replay when the same logical input operation is replayed.

This supports semantic identity continuity rather than global uniqueness.

Cross-run comparison still requires an outer evidence/run scope as established by RN-007.

---

## 7. Evidence Record Identity Can Support the Relation

An immutable evidence surface may additionally identify the record that reports the admission.

Example conceptual assertion:

~~~text
Provenance fact:
    RootSpike #17 admitted-from SemanticInput X

SupportedBy:
    immutable evidence record #N
~~~

The evidence-record sequence distinguishes repeated logged admissions.

But:

~~~text
evidence record #N
~~~

remains evidence identity, not SemanticInput semantic identity.

The canonical semantic occurrence remains RootSpike #17.

---

## 8. Current Immutable Log Gap Becomes Smaller and More Precise

RN-005/006 described the lack of SemanticInput occurrence identity as part of the frozen-log gap.

RN-009 refines that conclusion.

The missing requirement is **not**:

~~~text
invent SemanticInputId
~~~

The missing semantic information for S1 parity is only:

> a trustworthy relation between each admitted SemanticInput evidence occurrence and the allocated Runtime root Spike.Sequence.

Current ExecutionLogSchemaVersion 1 records SemanticInputAccepted but not that allocated root spike sequence.

Therefore the current gap can be stated precisely as:

~~~text
SemanticInputAccepted evidence
    ? admitted-as ?
Runtime root Spike.Sequence
~~~

No design solution is selected.

---

## 9. Hardware Observation Scope Remains Separate

At S2, the provenance path may need:

~~~text
Hardware frame/snapshot
→ SemanticInput
→ RootSpike
~~~

Hardware frames already have identities such as:

~~~text
ConnectionGeneration
Sequence
SignalId
~~~

depending on frame type.

Whether these form the canonical observation-evidence occurrence identity belongs to the adapter/physical evidence boundary and RFC-005/RFC-007 research.

RN-009 does not promote hardware-frame identity into RFC-001 base semantics.

---

## 10. Outcome Feedback Uses the Same Principle

ActionOutcome feedback currently produces a SemanticInput value through OutcomeFeedbackAdapter.

The live ingress operation knows the ActionOutcome and returned FeedbackInput together.

A future provenance relation can conceptually be:

~~~text
ActionOutcome O
    encoded-as
SemanticInput value
    admitted-as
RootSpike S
~~~

Again, the SemanticInput does not necessarily need an independent node identity.

The durable evidence gap is the missing unique relation across these facts, not the absence of a SemanticInput UUID.

---

## 11. Revised Minimal S1 Model

The minimum S1 positive provenance path can now be represented as:

~~~text
Ingress evidence/value
        |
        | admitted-from
        v
Runtime RootSpike
        |
        | retained-contributor-of
        v
Generated Spike(s)
        |
        | projected-as
        v
ActionIntent
~~~

Canonical identified semantic nodes required for the first query:

~~~text
Spike
ActionIntent
~~~

SemanticInput participates as typed ingress evidence attached to the root-spike provenance assertion.

This is materially smaller than requiring every input, delivery, evaluation, and arbitration step to become a first-class graph node.

---

## 12. Promotion-Criteria Impact

RFC-001 originally requires deterministic node/edge identity before promotion.

RN-009 resolves the SemanticInput identity concern at the semantic level:

- canonical Runtime occurrence identity = Spike.Sequence;
- ActionIntent identity = ActionIntentId;
- provenance relation is typed and deterministically derived from admission;
- supporting evidence record may have its own separate evidence identity;
- no standalone SemanticInputId is required for the first query.

This does not mean current immutable log v1 already satisfies S1 query parity.

It means the semantic model no longer needs a new identity concept merely to close that gap.

---

## 13. Conclusion

**Hypothesis result: SUPPORTED.**

For base WHY(ActionIntent) semantics:

> SemanticInput should not be forced into a new canonical occurrence-ID domain.

The admitted Runtime root Spike is sufficient as the semantic occurrence identity.

SemanticInput remains the typed ingress evidence/value associated with that root occurrence.

The current frozen-log gap is therefore a missing **relation/evidence linkage**, not a missing global SemanticInput identity.

This keeps the base provenance model smaller and preserves deterministic replay semantics.

No schema or implementation change is authorized.

---

## 14. Remaining RFC-001 Closure Question

After RN-009, the semantic blockers identified in RN-005 through RN-008 are resolved or explicitly bounded.

The remaining closure task is to assess RFC-001 promotion criteria and decide:

~~~text
Research conclusion
    supported / unsupported / needs further semantic research
~~~

without selecting the future evidence-format realization.

---

## 15. Reopening Conditions

Reopen RN-009 if:

- SemanticInput must later be independently referenced outside its Runtime admission occurrence;
- one SemanticInput can legitimately produce multiple independently meaningful Runtime root occurrences requiring separate semantics;
- ingress deduplication/identity becomes a product-level requirement;
- distributed ingress requires an identity independent of Runtime Spike.Sequence;
- RFC-005/RFC-007 introduces a stronger canonical external-observation identity model.

Do not reopen merely because adding a UUID would make a graph schema mechanically easier.
