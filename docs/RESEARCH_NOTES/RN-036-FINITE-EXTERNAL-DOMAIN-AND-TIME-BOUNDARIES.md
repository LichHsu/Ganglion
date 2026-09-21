# RN-036 — Finite External Domain and Logical-Time Boundary Generation

**Status:** Concluded — exploration time is generated from semantic change boundaries, not arbitrary timestamp enumeration  
**Research parent:** RFC-004 — Deterministic Model Explorer  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> How should bounded external input/fault/time domains be generated so exploration is finite and deterministic without arbitrary timestamp enumeration or hiding meaningful event-order races?

---

## 2. Bounded Domain Must Be Explicit

Every exploration declares finite bounds for the dimensions it varies.

Minimum domain inputs:

~~~text
logical-time horizon
maximum external input occurrences
finite value/parameter choices
maximum injected fault occurrences
allowed external operation kinds
allowed physical/outcome model transitions
~~~

An explorer run makes no claim outside those bounds.

---

## 3. Do Not Enumerate Every Nanosecond

`NcsTime` is discrete but potentially enormous.

Enumerating:

~~~text
T
T+1ns
T+2ns
...
horizon
~~~

is rejected.

Candidate times are generated from boundaries where accepted semantics can change.

---

## 4. Critical Logical-Time Boundaries

First candidate boundary set is the canonical union of:

~~~text
current logical time
scheduled Runtime event timestamps
RFC-003 ResponseWithin / bounded-await deadlines
Condition/watchdog/debounce/freshness thresholds
explicit scenario/input window endpoints
modeled external execution/effect transition times
fault-window endpoints
exploration horizon
~~~

Only boundaries relevant to the active artifact/model/domain participate.

---

## 5. Before / At / After Representatives

When semantics distinguish strict ordering around a boundary `B`, explore representatives for the regions:

~~~text
before B
at B
after B
~~~

For integral NcsTime this may conceptually use:

~~~text
B - 1 ns
B
B + 1 ns
~~~

when those values are valid and inside the declared domain.

This is a semantic region representative rule, not a requirement that the implementation literally materialize ±1 for every boundary.

Do not generate adjacent representatives when the active semantics cannot distinguish them.

---

## 6. Same-Timestamp External Ordering

Ganglion forbids injection into a timestamp whose execution has already begun.

Therefore same-timestamp exploration uses the externally visible operation journal:

~~~text
Inject external input(s) at T
then
execute/advance T
~~~

rather than inventing undefined mid-timestamp injection.

Multiple externally visible operations at the same timestamp remain explicitly ordered in the first explorer model because sequence/provenance identities may differ.

Commutativity reduction is deferred to a later research step.

---

## 7. Internal Event Times Are Not Rechosen

Runtime-scheduled deterministic events already have exact timestamps/microsteps.

The explorer does not branch over alternative internal scheduler times.

It branches only over declared external choices that can change the resulting deterministic schedule.

This preserves the ReferenceRuntime as semantic authority.

---

## 8. Fault Injection Uses Semantic Anchors

Faults should be generated at named semantic boundaries where possible.

Examples:

~~~text
before dispatch
after dispatch / before lifecycle outcome
during pending execution
before authoritative snapshot
between snapshot and incremental frame
before recovery reconciliation result
~~~

Do not default to arbitrary wall-clock/random fault times.

If a fault is explicitly time-based, its candidate times are generated from the same logical-time boundary rules.

---

## 9. Physical / External Model Timing

RFC-005 distinguishes external execution lifecycle, Equipment Condition, and effect evidence.

A bounded physical model may offer finite choices such as:

~~~text
condition already satisfied at dispatch
satisfy before deadline
satisfy exactly at deadline
satisfy after deadline
remain Unknown
execution Failed before condition
reconciliation Ambiguous
~~~

These are semantic timing classes.

The explorer does not need to enumerate every possible physical response timestamp inside a region unless another accepted semantic threshold distinguishes them.

---

## 10. Unknown Physical Timing

RFC-011 physical timing remains deferred pending target evidence.

Therefore RFC-004 may explore declared logical-time models but must not claim coverage of real machine timing outside the supplied model.

Exploration result scope must bind:

~~~text
the exact timing/domain assumptions used
~~~

rather than presenting bounded logical exploration as a physical WCET guarantee.

---

## 11. Domain Generator State

Per RN-035, generator state belongs in node identity when it changes legal future choices.

Examples:

~~~text
remaining input occurrence budget
remaining fault budget
already-selected parameter alternatives
current scenario phase
remaining horizon/depth allowance where it restricts successors
~~~

Two identical Runtime states with different remaining external choices are not the same exploration node.

---

## 12. Deterministic Candidate Ordering

Generated choices need a canonical order independent of hash/dictionary/process scheduling.

First ordering key concept:

~~~text
logical timestamp
external operation kind
semantic subject/identity
canonical parameter/value representation
fault kind
declared domain ordinal
~~~

Exact serialization/order encoding is design work.

---

## 13. Coverage Statement

Every result must be interpreted as:

~~~text
property holds / counterexample exists
within this exact finite exploration domain
~~~

not:

~~~text
property proven for all physical behavior
~~~

unless a later formal export/proof establishes that stronger claim.

---

## 14. Conclusion

**Hypothesis result: SEMANTIC BOUNDARY GENERATION SUPPORTED.**

First finite-domain model:

~~~text
explicit finite external/fault/value bounds
+ logical-time semantic boundaries
+ before/at/after representatives when meaningful
+ explicit same-time operation-journal ordering
+ finite RFC-005 external/physical timing classes
~~~

Internal scheduler time remains deterministic and is never fuzzed independently.

No explorer generator implementation, timestamp-region algorithm, POR, physical timing model, or search engine is authorized.

---

## 15. Next RFC-004 Research Question

> What deterministic search order and resource-limit semantics should select one stable counterexample when multiple bounded counterexamples exist, while making exhaustion distinct from property satisfaction?

Resolve search result semantics before minimal-counterexample reduction.

---

## 16. Reopening Conditions

Reopen RN-036 if a representative property changes within a time region currently treated as equivalent, if continuous/hybrid dynamics require additional region semantics, if same-time external operation order is proven observationally irrelevant and can be safely reduced, or if target timing evidence introduces new physical boundaries.