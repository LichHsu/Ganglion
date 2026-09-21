# RN-013 — Deterministic Run Alignment and First Divergence

**Status:** Concluded — canonical FirstDivergence is defined only for replay-comparable runs; broader scenario alignment is model-relative  
**Research parent:** RFC-006 — Engineering Diagnostics Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

RN-011 and RN-012 bound WHY-NOT semantics. RFC-006 still requires causal-diff alignment.

RN-013 asks:

> How should Ganglion align two deterministic runs so FirstDivergence identifies the earliest behavioral difference rather than merely the earliest different log sequence, hash, or run-scoped ID?

Relevant prior art:

- Adriansyah, van Dongen, van der Aalst — Replaying history on process models for conformance checking and performance analysis — https://doi.org/10.1002/widm.1045
- de Leoni, Maggi, van der Aalst — An alignment-based framework to check the conformance of declarative process models and to preprocess event-log data — https://doi.org/10.1016/j.is.2013.12.005

The useful lesson is that deviations are meaningful only after observed behavior has been aligned to an explicit reference/model.

---

## 2. Repository Baseline

Ganglion already has two distinct determinism mechanisms.

### Cross-run determinism harness

`tools/Ganglion.Determinism` executes two independent LocalHost + Virtual Vendor runs from the same deployment and explicit input/reconnect sequence.

It currently requires exact equality of aggregate evidence such as:

~~~text
checkpoint digest / bytes
log digest / bytes
log root hash
log record count
health signature
external action create count
~~~

This proves repeatability for an identical scenario. It does not localize a divergence.

### Simulation operation journal

`SimulationOperation` records externally invoked simulation operations:

~~~text
Inject
AdvanceTo
RunUntilIdle
~~~

and deterministic replay preserves their interleaving.

Existing tests confirm that replaying the same ordered journal preserves Runtime snapshot content and sequence identities.

Therefore Ganglion already has a strong canonical comparison anchor for replay-equivalent simulation runs.

---

## 3. Identity Problem

RFC-001 established:

~~~text
semantic identity
!=
evidence-record identity
!=
correlation token
!=
global run identity
~~~

This matters for causal diff.

Examples:

~~~text
ExecutionLogRecord.Sequence
RuntimeTraceRecord.TraceIndex
record hash
~~~

are evidence ordering/integrity identities. They must not define behavioral correspondence.

Also, Runtime Spike.Sequence and deterministic ActionIntentId are scoped semantic identities. If one earlier input/event is inserted, later sequence-derived identities may shift even when later semantic structure is otherwise comparable.

Therefore:

> raw ID equality is valid inside replay-equivalent execution, but is not a universal cross-scenario alignment rule.

---

## 4. Comparison Classes

RN-013 separates three comparison classes.

### C0 — Replay-equivalent comparison

Preconditions:

~~~text
same semantic/runtime compatibility boundary
same artifact/network
same initial execution state
same ordered external-operation journal
same relevant evidence profile
~~~

Expected result:

~~~text
deterministically identical semantic execution
~~~

For C0, exact sequence/identity equality is meaningful because the runs are supposed to reproduce the same logical execution.

A mismatch is a determinism/evidence-consistency problem.

### C1 — Shared-prefix comparison

The runs share:

~~~text
same artifact + initial state
same external-operation prefix
~~~

and then their external operations differ.

The first differing external operation is already a legitimate root divergence.

Downstream differences after that point are consequences unless a later independent divergence is separately established.

### C2 — Model-relative alignment

Runs differ in scenario structure, input insertions/deletions, initial state, or artifact/model.

Examples:

~~~text
one run has an extra input
one run uses a changed network
two production logs have different external histories
~~~

There is no canonical FirstDivergence solely from run-local IDs or log positions.

Such comparison requires an explicit alignment policy/model, for example source-level correspondence or process/model alignment.

Results are derived diagnostic interpretations, not base execution facts.

---

## 5. Canonical FirstDivergence Scope

RFC-006 should initially define canonical FirstDivergence only for C0/C1 replay-comparable runs.

Conceptually:

~~~text
FirstDivergence(runA, runB)
requires:
    comparable initial state
    ordered external-operation histories
    declared compatibility boundary
~~~

The comparison proceeds by deterministic external-operation boundary.

For each aligned operation prefix:

~~~text
apply operation
→ compare semantic result/state projection
→ continue while equivalent
~~~

The earliest operation boundary whose semantic projection differs is the first behavioral divergence interval.

Within-operation evidence may then localize the difference further when coverage permits.

---

## 6. Why Operation Boundaries Are Better Than Raw Log Position

Immutable log sequence is contiguous evidence order, not semantic event identity.

One extra diagnostic/evidence record would shift later record positions without necessarily changing control behavior.

Hash chains amplify this: after one changed record, all later record hashes differ.

Therefore:

~~~text
first different log hash
!=
first behavioral divergence
~~~

Log/evidence differences are useful supporting evidence but must be projected back to semantic operations/facts before being labeled causal divergence.

---

## 7. Semantic Comparison Projection

RN-013 does not define serialization, but it distinguishes field classes.

### Behavioral semantic fields

Examples:

~~~text
logical timestamp / microstep where semantic
stable neuron/synapse/binding/resource IDs
values / strengths
Runtime state relevant to semantics
ActionIntent content
arbitration status/reason
Safety allow/deny/reasons
dispatch/outcome semantic state
artifact/network/policy/context versions
~~~

### Scoped semantic identities

Examples:

~~~text
Spike.Sequence
ActionIntentId
SafetyDecisionId
ActionExecutionId
ActionOutcomeId
~~~

In C0 these should reproduce exactly.

In C1/C2 they should only be compared after correspondence has been established; inequality alone is not the root cause.

### Evidence-only fields

Examples:

~~~text
ExecutionLogRecord.Sequence
RuntimeTraceRecord.TraceIndex
record hash / previous hash
file byte offset
~~~

These may diagnose evidence divergence but must not by themselves define control-behavior divergence.

---

## 8. Divergence Classes

Within the canonical C0/C1 scope, FirstDivergence should classify what first ceased to be equivalent.

Research vocabulary:

~~~text
ExternalOperationDivergence
RuntimeSemanticDivergence
ArbitrationDivergence
SafetyDivergence
DispatchOrOutcomeDivergence
EvidenceOnlyDivergence
EvidenceGap / Incomparable
~~~

These are not API enums.

`EvidenceOnlyDivergence` means retained/serialized evidence differs while the supported semantic projection remains equivalent.

That distinction prevents a logging-format difference from being reported as a control divergence.

---

## 9. Evidence Coverage Rule

A diff can only claim that semantic behavior matched through boundary B when both runs have sufficient evidence coverage for the compared projection through B.

If one side is truncated, retained differently, or lacks a required relation:

~~~text
Incomparable / Partial(frontier)
~~~

not:

~~~text
behavior diverged here
~~~

This reuses RFC-001/RFC-006 evidence-frontier semantics.

---

## 10. Cross-Artifact Comparison Is Not Canonical Yet

The compiler SymbolMap can map source symbols to generated definitions inside an artifact.

But a changed artifact may:

~~~text
split one source construct into multiple generated roles
change topology
change lowering
change stable IDs under legitimate semantic edits
~~~

Therefore cross-artifact causal diff requires an explicit source/semantic correspondence model.

RFC-006 should not currently claim one universal FirstDivergence across arbitrary versions.

That question belongs with source provenance / RFC-002 semantic identity when activated.

---

## 11. Consequence for the Existing Determinism Harness

The current determinism harness remains valid.

It answers:

> Are two intended-identical runs exactly repeatable?

It does not answer:

> Where did two non-identical runs semantically diverge?

RN-013 therefore does not reinterpret or weaken the existing exact-equality gate.

It adds a separate diagnostic semantic boundary for future causal diff.

---

## 12. Conclusion

**Hypothesis result: SUPPORTED.**

The first canonical FirstDivergence contract should be restricted to replay-comparable runs.

Alignment hierarchy:

~~~text
C0 same journal
    → exact deterministic correspondence

C1 same prefix then changed external operation
    → first changed operation is root divergence
    → localize downstream semantic divergence if useful

C2 structurally different runs/artifacts
    → requires explicit alignment model
    → no universal canonical FirstDivergence
~~~

The primary comparison anchor is the ordered external-operation history plus compatible initial state, not log sequence/hash or raw run-local IDs.

Evidence-only differences must remain distinguishable from behavioral divergence.

No diff engine, replay format, log change, API, or UI is authorized.

---

## 13. RFC-006 Impact

RFC-006 promotion criteria for basic causal-diff alignment are now semantically bounded.

The remaining major semantic area is counterfactual WHAT-IF, but RFC-006 does not need to activate it automatically.

Before opening counterfactual research, perform a closure assessment to determine whether WHY, WHY-NOT, evidence frontiers, and replay-comparable FirstDivergence are already sufficient for the first Engineering Diagnostics research conclusion.

---

## 14. Reopening Conditions

Reopen RN-013 if distributed execution changes the operation-order boundary, production evidence gains a canonical external-operation journal, cross-artifact semantic correspondence becomes normative, or a real diagnostic case proves C0/C1 insufficient.

Do not reopen merely because a generic sequence-diff or trace-alignment library becomes available.