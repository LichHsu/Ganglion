# RN-035 — Explorer Semantic State Identity and Deduplication Boundary

**Status:** Concluded — first explorer deduplication uses conservative future-relevant semantic state, not whole history and not graph-shape equivalence  
**Research parent:** RFC-004 — Deterministic Model Explorer  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What exact semantic state participates in explorer deduplication so two search nodes may be merged only when every future bounded behavior relevant to accepted RFC-003/RFC-005 properties is equivalent?

---

## 2. Governing Rule

A value belongs to first-version explorer state identity if changing it can change any of:

~~~text
the next legal transition set
the deterministic result of a future transition
future ActionIntent / execution / fault identity
future RFC-003 Contract evaluation
future RFC-005 recovery/effect classification
~~~

Pure search bookkeeping and append-only history that cannot affect continuation do not belong to semantic deduplication identity.

---

## 3. Exploration Context Is Outside Per-Node State

Every node is scoped by one immutable ExplorationContext containing at least:

~~~text
exact artifact / Network identity
canonical Equipment / semantic configuration identity when available
Contract/property set identity
explorer semantic version
bounded external-domain definition
fault-domain definition
fixed configuration/options
~~~

Nodes from different ExplorationContext values are never compared for deduplication.

These immutable values need not be repeated inside every per-node state hash.

---

## 4. Runtime Future-Relevant State

The current RuntimeSnapshot proves future execution depends on more than neuron values.

First explorer state must preserve at least the semantic equivalent of:

~~~text
CurrentTime
CurrentMicrostep
NextSequence
EventsProcessedAtCurrentTimestamp
HasProcessedEventAtCurrentTimestamp
RuntimeConfiguration
NeuronStates
PendingEvents in deterministic order
processed generated-spike / action-projection frontier
future-relevant provenance carried by neuron/pending state
~~~

`NextSequence` is required because future spike and ActionIntent identities are deterministic sequence-derived observables.

Pending delayed/temporal events are mandatory because equal neuron state with different pending events has different continuation.

---

## 5. Do Not Hash the Whole RuntimeSnapshot Blindly

RuntimeSnapshot also retains append-only diagnostic/history surfaces such as:

~~~text
GeneratedSpikes history
Evaluations
Trace
SpikeCausality history
KnownSpikes history
~~~

Some history may be needed to interpret future provenance, but hashing the entire append-only history would make cycle/state deduplication nearly useless.

First semantic rule:

> retain only history/provenance information that can affect future execution or future accepted semantic evidence; retain the full witness history separately from the deduplication key.

Exact minimal provenance closure is a later implementation/design problem.

Do not erase provenance that is still referenced by active neuron/pending-event causal state.

---

## 6. RuntimeSession Projection Frontier

`RuntimeSessionCheckpoint` contains:

~~~text
ProcessedGeneratedSpikeCount
~~~

because generated spikes not yet projected to ActionIntent can change continuation.

Explorer state identity therefore needs the semantic equivalent of:

~~~text
unconsumed generated-spike / ActionIntent projection frontier
~~~

Processed historical outputs need not be retained merely because their array indices are large.

---

## 7. Pending External Executions Are State

RFC-004's original question is resolved:

~~~text
pending external executions participate in state identity
~~~

because future outcomes/recovery choices depend on:

~~~text
ActionExecutionId
Intent identity
last lifecycle status
terminal/non-terminal status
accepted outcome identities needed for idempotence
~~~

Two Runtime states with different pending external executions are not explorer-equivalent.

---

## 8. RFC-005 Physical / Recovery Model State

When physical/recovery scenarios are in the exploration domain, state identity also includes the model-equivalent of:

~~~text
current authoritative Equipment Condition values/validity epoch
external execution model state
execution reconciliation disposition where modeled
execution-bound effect evidence required by the scenario
RecoveryReady components:
    ExecutionReady
    ObservationReady
~~~

and any modeled external physical state that can change future observation/effect outcomes.

Do not collapse:

~~~text
lifecycle Completed
current Equipment Condition
execution-bound effect evidence
~~~

into one explorer state bit.

---

## 9. Contract Monitor State Is State

Different histories may reach identical Runtime/Equipment state while carrying different open obligations.

Therefore RFC-003 monitor state participates in deduplication.

Examples:

~~~text
ResponseWithin open obligations + deadlines
ForbidUntil open scopes
MaxOpen active-instance sets/counts
instance-scoped obligation identity
~~~

`RequireAt` / `ForbidWhile` may be boundary-local, but any operator state needed for future verdicts must be included.

---

## 10. External-Domain Generator State Is Search State

Bounded exploration may constrain future choices by:

~~~text
remaining allowed input occurrences
remaining fault injections
parameter/domain choice already committed
scenario phase
explicit horizon/depth budget when it changes legal future choices
~~~

This state is not Ganglion Runtime state, but it participates in the exploration-node key when it changes the future successor set.

Search queue order, parent pointers, visited flags, statistics, and UI metadata do not.

---

## 11. Witness History Is Separate

Two search paths may reach the same future-relevant semantic state.

The explorer may merge the node while preserving one deterministic canonical witness predecessor for replay/counterexample output.

Historical provenance/log evidence that is not future-relevant remains attached to witness/replay material rather than forcing distinct search states.

This separation is necessary for useful deduplication.

---

## 12. First Equivalence Rule

First explorer version uses conservative exact equality of normalized future-relevant state:

~~~text
same ExplorationContext
+ same normalized semantic state
= deduplication-equivalent
~~~

Do not initially use:

~~~text
graph isomorphism
sequence-ID renaming
bisimulation quotienting
symmetry reduction
partial-order equivalence
approximate hashing
~~~

Those may improve search later but require separate proof/evidence.

---

## 13. Deterministic State Hash

A future implementation may content-hash a canonical normalized state representation.

Required property:

~~~text
same normalized state -> same bytes/hash
different future-relevant field -> different normalized content
~~~

Hash collision handling must not be treated as semantic equality without exact canonical-state equality or another sound collision strategy.

RN-035 does not select a serializer/hash algorithm.

---

## 14. Conclusion

**Hypothesis result: FUTURE-RELEVANT SEMANTIC STATE IDENTITY SUPPORTED.**

First explorer node identity conceptually contains:

~~~text
Runtime future state
+ ActionIntent projection frontier
+ external execution/recovery state
+ physical/Equipment modeled state
+ RFC-003 obligation monitor state
+ bounded external-domain generator state
~~~

under one immutable ExplorationContext.

Pending external executions are explicitly part of state identity.

Append-only witness/history is not included merely because it exists.

No explorer state schema, hashing implementation, Runtime snapshot change, provenance compaction, or search engine is authorized.

---

## 15. Next RFC-004 Research Question

> How should bounded external input/fault/time domains be generated so exploration is finite and deterministic without arbitrary timestamp enumeration or hiding meaningful event-order races?

Start with event/time boundary generation before search strategy or partial-order reduction.

---

## 16. Reopening Conditions

Reopen RN-035 if a future property depends on historical evidence currently classified as witness-only, if sequence/provenance canonicalization is required for viable deduplication, if physical model state cannot be represented without additional identity, or if a concrete counterexample proves two normalized-equal states have different accepted continuations.