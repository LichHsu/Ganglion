# RN-012 — Generation-Absence Failed-Derivation Witness

**Status:** Concluded — WN-G requires candidate-derivation evidence plus explicit coverage; full evaluation-history retention is not semantically required  
**Research parent:** RFC-006 — Engineering Diagnostics Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-011 separates known-occurrence progression failure (WN-P) from generation absence (WN-G).

RN-012 asks:

> What minimum failed-derivation evidence is needed to explain why an expected Runtime/semantic occurrence was not generated, without retaining every Runtime evaluation forever?

Prior WHY-NOT provenance work models missing results through relevant failed derivations rather than reverse-traversing a nonexistent result.

References:

- Lee et al. — Efficiently Computing Provenance Graphs for Queries with Negation — https://arxiv.org/abs/1701.05699
- Lee et al. — PUG: Why & Why-Not Provenance — https://arxiv.org/abs/1808.05752
- Agrawal, Horgan — Dynamic Program Slicing — https://doi.org/10.1145/93542.93576

---

## 2. Candidate Derivation

A WN-G query has no emitted occurrence to use as a provenance root.

It must start from a candidate derivation defined by the active artifact/model:

~~~text
target generated NeuronId
+ Artifact / NetworkVersion
+ closed logical-time boundary
~~~

A source-level symbol may be used only when the compiled SymbolMap resolves it to the relevant generated definition/role.

The compiler already records SourceSymbol, SourceKind, GeneratedKind, GeneratedId, and Role. A source symbol may map to multiple generated definitions, so diagnostics must not assume one source symbol equals one Runtime neuron unless the artifact proves it.

---

## 3. Expectation Maturity

Before diagnosing non-generation, the system must determine whether the expectation had matured by the requested boundary.

For example, if a valid temporal wakeup is scheduled after the requested boundary, the correct result is:

~~~text
NotYet
~~~

not Blocked.

An arbitrary user-selected time must not become a false negative diagnosis.

---

## 4. Minimum Evidence Dimensions

An exact WN-G answer needs five semantic dimensions:

~~~text
E1 Subject definition
    target identity, artifact/network version, neuron kind/parameters

E2 Closed boundary
    evidence that execution was evaluated through the requested boundary

E3 Emission status
    whether the target emitted within the query scope

E4 Failed-derivation witness
    evidence supporting each blocker class reported

E5 Coverage
    evidence that omitted history cannot contain an unreported
    derivation outcome that would change the answer
~~~

E5 is essential. Without coverage, absence of an evaluation record means only that no evaluation is visible in this evidence set; it does not prove that no evaluation happened.

---

## 5. Runtime-Level Failed-Derivation Classes

### G1 — EvaluatedNoEmission

Current NeuronEvaluationRecord can establish an evaluation where Fired=false and the attempt was neither refractory nor a stale temporal wakeup.

For threshold-style neurons, PotentialAfterIntegration and the active threshold can explain that the attempt did not reach emission.

Do not flatten every NeuronKind into one arithmetic rule.

### G2 — SuppressedByRefractory

Evidence:

~~~text
IgnoredByRefractory = true
~~~

Meaning: an evaluation attempt occurred while the target was refractory and therefore did not integrate/fire under current Runtime semantics.

### G3 — TemporalAttemptSuperseded

Evidence:

~~~text
IgnoredAsStaleTemporalWakeup = true
~~~

Meaning: a previously scheduled temporal derivation no longer matched the active generation and therefore did not emit.

### G4 — TemporalPendingBeyondBoundary

A valid pending temporal event after the query boundary means the active derivation has not matured.

Result:

~~~text
NotYet
~~~

### G5 — RuntimeFaultBeforeBoundary

A Runtime/SemanticFault before the boundary means normal derivation semantics did not complete through that boundary.

This is a faulted/partial diagnostic, not a failed predicate.

### G6 — NoObservedDerivationAttempt

No relevant evaluation/wakeup attempt is visible.

This can be reported as a strong execution fact only when E5 coverage is established. Without coverage, return Partial/Unavailable.

---

## 6. Missing Prerequisite Is Not Yet a Runtime Fact

Runtime can establish configured topology, observed deliveries, evaluations, state transitions, and missing emissions.

It cannot automatically conclude that one absent incoming source was a semantic prerequisite.

Weighted/threshold semantics may allow multiple sufficient combinations. Therefore:

~~~text
no delivery from source X
!=
X was the missing prerequisite
~~~

A statement such as:

~~~text
TransferReady did not occur because ClampClosed was missing
~~~

requires explicit higher-level dependency semantics from authoring/source meaning, RFC-002 equipment semantics, RFC-003 contracts, or later source-provenance research.

RN-012 therefore keeps the Runtime blocker vocabulary factual and defers named-prerequisite claims.

---

## 7. Current Evidence Surfaces

Live Runtime / RuntimeSnapshot currently retain Evaluations, Trace, generated spikes, neuron state, provenance, and pending events (in snapshot). They are substantially capable of distinguishing G1–G5 for retained history.

ExecutionLogSchemaVersion 1 does not record NeuronEvaluationRecord, refractory suppression, stale temporal wakeups, or pending Runtime events.

Therefore frozen log v1 cannot generally distinguish:

~~~text
never attempted
vs evaluated without emission
vs refractory
vs stale temporal wakeup
~~~

for a missing expected Runtime emission.

The correct offline result is Partial/Unavailable unless another evidence surface supplies the witness.

---

## 8. Full Evaluation History Is Not Required Semantically

WN-G needs decision-sufficient evidence, not necessarily every low-level evaluation forever.

A future evidence realization may use:

~~~text
A. retained detailed history
B. replay-complete historical evidence
C. semantically lossless failed-derivation summary + coverage witness
~~~

provided it preserves every distinction promised by the query contract.

A summary that collapses refractory, below-threshold, and stale-timeout cases into a generic did-not-fire result is not sufficient for an exact query that promises those distinctions.

Approximate/sampled evidence must declare approximation and cannot claim exact blocker completeness.

---

## 9. Coverage Is the Key Constraint

A strong NoObservedDerivationAttempt conclusion requires proof equivalent to:

> all derivation attempts relevant to target N within boundary B are represented by this evidence scope.

How this is realized is future design work. Possible mechanisms may later include detailed history, replay-complete evidence, bounded summaries, or evidence-bundle completeness declarations.

RN-012 selects none of them.

Without coverage, no visible attempt is only an evidence statement, not a conclusion that no attempt happened.

---

## 10. Multiple Failed Reasons Are Valid

A missing emission may have several relevant failed attempts, for example refractory suppression followed later by a below-threshold evaluation.

The diagnostic model must not force one privileged blocker when evidence supports several failed derivations.

---

## 11. First WN-G Contract

The first Runtime-level generation-absence query is:

~~~text
WHY-NOT-EMITTED(target generated neuron, closed logical boundary)
~~~

Research-level result space:

~~~text
Produced
NotYet
EvaluatedNoEmission(...)
SuppressedByRefractory(...)
TemporalAttemptSuperseded(...)
RuntimeFaulted(...)
NoObservedDerivationAttempt(coverage-proven)
Partial(frontier)
Unavailable
Invalid / Contradictory
~~~

These are semantic categories, not API types.

---

## 12. Conclusion

**Hypothesis result: SUPPORTED.**

WN-G can be defined without retaining every Runtime evaluation forever.

The semantic minimum is:

~~~text
candidate derivation
+ closed boundary
+ emission status
+ decision-sufficient failed-derivation witness
+ coverage/evidence-completeness proof
~~~

Current live Runtime/snapshot evidence is substantially capable of this analysis. Current immutable log v1 is not.

Most importantly, missing prerequisite is not a safe Runtime-level blocker label unless a higher-level semantic model proves that prerequisite relation.

No Runtime, snapshot, log, compiler, API, or UI change is authorized.

---

## 13. Next RFC-006 Research Question

With WN-P and WN-G semantics bounded, the next unresolved promotion criterion is:

> How should two deterministic runs be aligned for FirstDivergence / causal diff without confusing equal semantic identity, replay-equivalent identity, evidence-record order, and genuinely different execution?

Broad counterfactual WHAT-IF remains deferred.

---

## 14. Reopening Conditions

Reopen RN-012 if Runtime neuron semantics introduce a new non-emission class, explicit prerequisite semantics become normative, evidence coverage semantics materially change, distributed execution changes the derivation boundary, or exact WN-G proves to require information outside E1–E5.

Do not reopen merely because a future storage implementation chooses another compression strategy.