# RN-001 — Sparse Event-Driven Control Hypothesis

**Status:** Concluded — conditionally supported  
**Date:** 2026-09-20  
**Primary RFC:** RFC-011 — Execution Performance and Physical Timing  
**Related RFCs:** RFC-001, RFC-002, RFC-004  
**Code baseline inspected:** `main@4c620a06dae50e59d34ebbe75c467c48c84ba522`  
**Implementation commitment:** None

---

## 1. Research Question

Does Ganglion's SNN/event-native execution model materially reduce repeated control computation by replacing broad sequence/scan checking with:

~~~text
sparse event propagation
+
affected-subgraph execution
+
same-time stimulus aggregation
+
stateful integration
+
threshold / inhibition
~~~

and, if so, under what workload conditions does that advantage hold?

The first-principles analogy is:

~~~text
1 + 2 + ... + 100
~~~

can be computed by repeated addition, or by exploiting structure and doing far less work.

For Ganglion, the corresponding question is not:

> Is a neuron operation faster than an if statement?

It is:

> Can the control representation and execution model avoid computations that a broad cyclic/procedural evaluation would repeatedly perform?

---

## 2. Working Hypotheses

### H1 — Sparse activation

If only a small part of the equipment state changes, runtime work should scale primarily with the affected event/synapse subgraph rather than with total model size.

Expected shape:

~~~text
large model
+
small active region
    ↓
small amount of runtime work
~~~

### H2 — Same-time aggregation

Multiple synaptic contributions reaching one target at the same logical timestamp and microstep should be integrated as one semantic neuron evaluation.

Expected shape:

~~~text
K same-tag deliveries
    ↓
one target evaluation
~~~

rather than K intermediate threshold evaluations.

### H3 — Event-driven advantage is conditional

The sparse/event-driven model should be advantageous when activity is sparse enough that avoided work exceeds queue/bookkeeping cost.

It may lose its advantage when:

- activity becomes dense;
- fanout is high;
- event bursts are large;
- zero-delay chains are deep;
- event-queue operations dominate;
- trace/provenance work dominates;
- memory allocation/GC dominates.

### H4 — SNN is not the sole source of the optimization

Sparse event-driven execution is shared with discrete-event simulation, dataflow/reactive execution, IEC 61499, and incremental computation.

The SNN-inspired contribution is better characterized as:

~~~text
temporal evidence integration
+
threshold
+
inhibition
+
stateful accumulation
~~~

which gives Ganglion a natural way to express control conditions as incremental evidence rather than repeated procedural checking.

---

## 3. Current Ganglion Implementation Evidence

### 3.1 Source-local sparse propagation already exists

`ReferenceRuntime` builds `outgoing` only from enabled synapses, grouped by source neuron.

`ScheduleOutgoing` immediately returns when a spike source has no outgoing synapses and otherwise schedules only that source's enabled outgoing edges.

Therefore the runtime does **not** iterate every neuron or every synapse after each spike.

Current implementation path:

~~~text
Spike(source)
    ↓
outgoing[source]
    ↓
only connected enabled synapses
    ↓
ScheduledEvent per affected edge
~~~

This is direct implementation evidence for dependency-local execution.

Relevant files:

- `src/Ganglion.Runtime/ReferenceRuntime.cs`
- `src/Ganglion.Runtime/ReferenceRuntime.Propagation.cs`

### 3.2 Same-target same-tag batching already exists

`ProcessDeliveryBatch` groups `SynapticDelivery` events while all of the following match:

~~~text
Timestamp
Microstep
TargetId
~~~

The runtime then:

1. dequeues each delivery;
2. records each delivery trace;
3. sums all contributions into `inputSum`;
4. collects causes;
5. invokes exactly one target-neuron batch processor.

For an accumulator, the threshold decision is therefore performed once against:

~~~text
previous potential + sum(batch contributions)
~~~

not once after each contribution.

Relevant files:

- `src/Ganglion.Runtime/ReferenceRuntime.Execution.cs`
- `src/Ganglion.Runtime/ReferenceRuntime.Neurons.cs`

This supports the "batch stimulation + threshold evaluation" model discussed in research.

### 3.3 Batching currently reduces evaluations, not delivery bookkeeping

The present implementation still creates one `ScheduledEvent` for every propagated synapse delivery.

Each delivery still incurs work for:

- event construction;
- priority-queue enqueue;
- priority-queue dequeue;
- processed-event accounting;
- `SynapticDelivery` trace recording;
- batch-list insertion.

The batch is constructed with a new `List<ScheduledEvent>`.

Additional per-batch/per-firing work includes operations such as:

- `Distinct`;
- `OrderBy`;
- `ToArray`;
- cause/contributor maintenance.

Therefore:

> Current same-time batching reduces neuron-evaluation churn, but does not yet collapse K same-target deliveries into one scheduler/evidence item.

This distinction is important for the performance hypothesis.

### 3.4 Diagnostic/evidence retention is part of the cost model

The reference runtime retains collections including:

- known spikes;
- generated spikes;
- spike causality;
- neuron evaluations;
- runtime trace;
- per-neuron causal contributors.

These features support deterministic diagnostics and snapshot/replay, but their sustained allocation/memory/copy cost must be included in performance research.

The current hypothesis must therefore measure both:

~~~text
semantic computation cost
and
evidence/provenance cost
~~~

### 3.5 The existing performance harness does not test the hypothesis

Current `reference-runtime-events` scenario uses:

~~~text
2 neurons
1 enabled synapse
1 external event per distinct timestamp
very high sink threshold
~~~

For N external events it expects exactly N neuron evaluations.

This is a useful per-event baseline but it does **not** exercise:

- model-size independence;
- sparse affected-subgraph scaling;
- same-time fan-in batching;
- dense activity;
- high fanout;
- deep zero-delay propagation;
- causal/evidence-heavy firing;
- tail latency;
- long-run retention effects.

Therefore no conclusion about "SNN/event execution is faster than scan/sequence control" can currently be drawn from the existing performance harness.

Relevant files:

- `tools/Ganglion.Performance/Program.cs`
- `tools/Ganglion.Performance/README.md`

---

## 4. External Evidence

### 4.1 Event-driven SNN simulation supports the sparse-work hypothesis

Brette et al., *Simulation of networks of spiking neurons: A review of tools and strategies* (2007), describes event-driven algorithms as potentially faster because they avoid many small update steps for neurons that receive no event, while also noting that event-driven approaches are more complex and less universal.

Source:

- https://pmc.ncbi.nlm.nih.gov/articles/PMC2638500/

This supports H1 but explicitly warns against treating event-driven execution as universally faster.

### 4.2 Dense activity can erase the advantage

The SHIP simulation paper reports that event-driven approaches perform work only where events occur, but scale poorly for dense spiking because each event carries substantial localized update/event-list overhead. It summarizes event-driven algorithms as generally suitable for sparse spiking.

Source:

- https://pmc.ncbi.nlm.nih.gov/articles/PMC10804805/

A 2017 event/time-driven comparison similarly reports that event-driven performance falls as propagated spike count rises, while synchronous event-driven approaches help at higher simultaneous activity and time-driven approaches can win at high activity.

Source:

- https://www.frontiersin.org/journals/neuroinformatics/articles/10.3389/fninf.2017.00007/full

This strongly supports H3.

### 4.3 Reuse and pre-filtering matter in addition to event-driven execution

EvtSNN explicitly states that event-driven simulation exploits sparse spikes/connections, but its prior event-driven implementation was still limited by expensive per-neuron/per-event updates. Its optimizations reuse intermediate results and pre-filter unnecessary calculations.

Source:

- https://pmc.ncbi.nlm.nih.gov/articles/PMC9560128/

This directly supports Ganglion's broader strategy:

~~~text
event-driven execution
+
reduce event work
+
reuse invariant/intermediate work
+
skip unnecessary calculation
~~~

rather than assuming the event model alone is sufficient.

### 4.4 Incremental computation is a general computer-science principle

Self-adjusting computation maintains dependency information and re-executes only computation affected by a change. Experimental work also warns that change propagation is not always faster than recomputation; benefit depends on how much execution can actually be reused.

Sources:

- https://csd.cs.cmu.edu/academics/doctoral/degrees-conferred/umut-a-acar
- https://www.cs.cmu.edu/~blelloch/papers/ABBHT09.pdf

This is a close theoretical match for IDEA-052 Incremental Evaluation / Dependency Slicing.

### 4.5 Industrial-control research already explored selective execution

PLC research has proposed event-driven/event-sensitive execution where only program blocks whose triggering inputs changed are executed.

Examples:

- *Compact PLC with Event-Driven Program Tasks Execution* (2006)
- *An Idea of Event-Driven Program Tasks Execution* (2009)

Sources:

- https://www.sciencedirect.com/science/article/pii/S147466701635251X
- https://www.sciencedirect.com/science/article/abs/pii/S1474667016324375

A later PLC architecture study combined "verify to execute" and memoization-like "search to execute" techniques; its simulated architectures reported substantial scan-time reductions for the tested workloads.

Source:

- https://www.sciencedirect.com/science/article/pii/S0141933119304193

This is important prior art. Ganglion must not claim selective event-driven control evaluation as unique.

### 4.6 IEC 61499 is event-triggered industrial-control prior art

IEC 61499 function blocks separate event and data interfaces, and an input event triggers the function block's execution control.

Source:

- https://eclipse.dev/4diac/doc/intro/iec61499.html

Again, the event-driven part is not Ganglion's unique differentiator.

### 4.7 Ptolemy DE provides close same-time batching prior art

Ptolemy's discrete-event director selects events at the earliest timestamp and groups simultaneous events with the same destination actor before firing that actor.

Sources:

- https://ptolemy.berkeley.edu/publications/papers/99/HMAD/html/de.html
- https://ptolemy.berkeley.edu/ptolemyII/ptII11.0/ptII11.0.1/ptolemy/domains/de/doc/main.htm

Ganglion's deterministic same-target batching is therefore conceptually aligned with mature discrete-event practice.

---

## 5. Current Synthesis

### Finding F1 — Supported

Ganglion already implements genuine event-local execution.

Its runtime work is driven by scheduled events and enabled outgoing edges rather than by periodically walking the entire network.

### Finding F2 — Supported

Ganglion already implements genuine same-time fan-in aggregation before neuron evaluation.

This is not merely documentation; it is present in `ProcessDeliveryBatch`.

### Finding F3 — Important correction

The performance mechanism is **event-driven incremental computation**, not SNN by itself.

SNN-style primitives contribute a useful semantic representation:

~~~text
multiple events
    ↓ weighted excitation / inhibition
stateful accumulation
    ↓
threshold crossing
    ↓
new event
~~~

That representation may reduce procedural condition-checking structure, but it must be benchmarked against equivalent control models.

### Finding F4 — Conditional

Sparse/event-driven execution should have its strongest advantage when:

~~~text
active subgraph << total graph
and/or
same-tag fan-in is high enough to amortize one neuron evaluation
~~~

The advantage can disappear when event density or bookkeeping dominates.

### Finding F5 — Existing benchmark gap

The existing Ganglion performance harness cannot validate the hypothesis because its runtime scenario contains no sparse-vs-dense dimension and no same-time batching dimension.

---

## 6. Proposed Cost Model

Do not use this as a normative complexity guarantee. It is a research model.

Let:

~~~text
N = total model size
A = active source events/spikes
F = propagated active synapse deliveries
B = unique (timestamp, microstep, target) delivery batches
Q = event-queue pressure
T = trace/provenance work
~~~

A scan-oriented model tends toward work coupled to repeatedly evaluated control structure.

Ganglion's present event path is more closely coupled to:

~~~text
A
+
F scheduler/delivery work
+
B neuron evaluations
+
T evidence work
~~~

The key expected property is:

> Adding large amounts of disconnected or unchanged model state should have little effect on steady-state event-processing cost, except for memory/initialization/snapshot effects.

Same-time batching reduces:

~~~text
F potential neuron evaluations
~~~

toward:

~~~text
B neuron evaluations
~~~

but **does not currently eliminate the F delivery queue/trace operations**.

That is the most important implementation nuance discovered in this research pass.

---

## 7. Experiment Matrix Required

### E1 — Model-size independence under sparse activity

Create networks of increasing total size:

~~~text
100
1,000
10,000
100,000 neurons
~~~

Keep the same small active subgraph and same input stream.

Measure:

- elapsed time;
- allocation;
- processed scheduled events;
- evaluations;
- queue depth;
- trace/evidence growth.

Expected result if H1 holds:

> Event-processing cost changes far less than total model size.

### E2 — Activity-density sweep

Fix total topology size.

Vary the fraction of the network activated per input.

Example:

~~~text
0.1%
1%
10%
50%
100%
~~~

Find the break-even region where event-driven bookkeeping starts dominating.

### E3 — Same-time fan-in batching

Send K contributions to the same target:

~~~text
K = 1, 2, 4, 8, 16, 64, 256
~~~

Compare:

A. all same timestamp/microstep;  
B. different timestamps/microsteps.

Measure both:

- delivery count;
- neuron evaluation count;
- elapsed time/allocation.

Expected semantic result:

~~~text
same tag:
K deliveries
1 target evaluation
~~~

### E4 — Batch locality control

Compare K same-time deliveries:

- all to one target;
- evenly spread across K targets.

This isolates the benefit of target batching from generic event density.

### E5 — Fanout sweep

Fix spike count and vary outgoing fanout.

Measure how close cost tracks propagated active edges.

### E6 — Dense burst worst case

Exercise high same-time activity and large queue pressure to locate the region where sparse/event-driven design loses its advantage.

### E7 — Evidence tax

Quantify the cost attributable to:

- trace;
- evaluation records;
- known-spike retention;
- causality records;
- immutable production logging.

If runtime semantics do not currently permit disabling a feature, instrument a research-only harness rather than changing production semantics.

### E8 — Fair scan/sequence baseline

Build a deliberately simple equivalent control condition evaluator.

Do **not** compare to an intentionally bad implementation.

Compare at least:

- full cyclic recomputation;
- dependency-aware incremental recomputation;
- Ganglion event/SNN representation.

The purpose is to identify where the value comes from:

~~~text
event-driven execution?
dependency tracking?
batching?
threshold representation?
or merely implementation detail?
~~~

### E9 — Job-level significance

Map measured differences back to realistic equipment Job timelines.

If an optimization saves 200 microseconds inside a 6-second Job dominated by physical dwell, record it as a Runtime improvement but not a meaningful throughput improvement.

---

## 8. Potential Optimization Questions Exposed by the Research

These are research questions, not implementation recommendations.

### 8.1 Can delivery aggregation happen earlier?

Current runtime creates K delivery events and aggregates after dequeue.

Possible research direction:

~~~text
scheduler key:
(timestamp, microstep, target)
        ↓
aggregate contribution/cause payload
        ↓
one queued batch item?
~~~

Potential benefit:

- fewer queue operations;
- fewer temporary values;
- fewer batch-list operations.

Risk:

- current deterministic event sequence identities;
- per-synapse trace evidence;
- causal provenance;
- snapshot format;
- cycle/event-count semantics.

Therefore this cannot be implemented as a "performance-only" refactor without an explicit semantic-equivalence analysis.

### 8.2 Can provenance computation reuse batch structure?

Current cause processing includes distinct/sort/array operations.

Research whether canonical cause ordering can be maintained incrementally without changing observable evidence.

### 8.3 Can long-running diagnostic retention be bounded?

ReferenceRuntime accumulates diagnostic/evidence collections over its lifetime.

Research whether:

- production evidence can be streamed;
- online runtime only needs bounded active provenance;
- full history can be reconstructed from immutable log.

This connects directly to RFC-001 Causal Execution Model.

---

## 9. What Ganglion Should Not Claim Yet

Do not claim:

> SNN is faster than PLC.

Do not claim:

> Event-driven execution has lower complexity in all workloads.

Do not claim:

> Same-time batching removes all per-event cost.

Do not claim:

> Ganglion scales only with active subgraph size.

Those are empirical questions until the benchmark matrix is executed.

A defensible current statement is:

> Ganglion's reference runtime is architecturally event-driven: it propagates only from active sources through enabled outgoing edges and integrates same-target same-tag synaptic deliveries in one neuron evaluation. Established discrete-event, incremental-computation, PLC, and SNN literature supports the potential efficiency of this pattern for sparse activity, while also showing that dense activity and per-event bookkeeping can eliminate the advantage.

---

## 10. Revised Product/Technical Interpretation

The most useful interpretation of Ganglion's SNN heritage is currently:

> **SNN-inspired primitives provide a deterministic temporal evidence-integration model that naturally fits sparse event-driven incremental control.**

Not:

> **Ganglion is faster because it uses neural networks.**

The deeper stack is:

~~~text
event sparsity
    ↓
local propagation
    ↓
same-time aggregation
    ↓
stateful temporal integration
    ↓
threshold / inhibition
    ↓
semantic control event
~~~

This is technically more precise and easier to validate.

---

## 11. Empirical Validation Summary

The hypothesis-validation pass is complete for the narrow RN-001 question.

Research implementation remained isolated to:

~~~text
tools/Ganglion.Performance
~~~

No Runtime semantic change was required.

Accepted evidence:

| Experiment | Accepted finding |
| --- | --- |
| E1 — model size | With a fixed active path and 8,192 inputs, processing allocation remained 2,831.96 B/input from 100 through 100,000 neurons, while evaluation/trace counts stayed constant. This supports sparse/local execution. Hosted-runner timing does not establish strict latency independence. |
| E2 — activity density | Increasing active sources per timestamp from 1 to 1,024 increased allocation from about 2,831.91 to 4,062.21 B/op (+43.4%). Event/burst/queue pressure is a real cost. |
| E3 — same-time fan-in | 4,096 deliveries with fan-in 256 produced 4,096 target evaluations when distinct-time and 16 evaluations when same-time, a 99.6% reduction in target evaluations. Delivery-level bookkeeping remained. |
| E4 — firing / causality-retention proxy | 8,192 inputs measured 2,831.96 B/input non-firing versus 3,844.73 B/input firing with spike/causality retention (+35.8%). This is not a pure evidence toggle, but it establishes that output/causality work is material. |
| E10 — batch crossover | Fixed 4,096 deliveries and 256-source topology produced a reproducible U-shaped allocation curve with the minimum near batch size 4. Minimum neuron evaluation count is therefore not minimum execution cost. |
| E11 — provenance isolation | At batch size 256, increasing unique causes from 1 to 256 increased isolated elapsed time about 4.1x and allocation/input about 2.1x. Canonical provenance normalization is a material cost source. |
| E12 — corrected execution comparison | Full cyclic recomputation, dependency-aware incremental execution, and Ganglion event execution were measured with setup excluded and identical semantic checksum. Results are recorded below. |

These findings support the following cost model:

~~~text
avoided recomputation
    versus
scheduler / event bookkeeping
+ trace / evidence work
+ causality / provenance work
+ allocation / GC pressure
~~~

The relevant optimization question is not how to minimize neuron evaluations in isolation. It is how to minimize Job-critical-path control tax while preserving Ganglion's required semantics.

---

## 12. Corrected E12 — Execution-Only Model Comparison

### Method

The first E12 comparison was invalidated because its timing boundaries were not equivalent.

The corrected harness prepares all model/runtime state outside the measured region and measures only prepared-workload execution.

Compared models:

1. full cyclic recomputation;
2. dependency-aware incremental recomputation;
3. Ganglion event/SNN execution.

Common workload:

~~~text
updates = 32,768
model sizes = 64, 128, 256, 512, 1,024, 2,048, 4,096
expected semantic checksum = 268,468,224
~~~

Validation branch head:

~~~text
d2edb94ecd4b435e5a5deebd52088181fdd1ec2c
~~~

Validation workflows:

~~~text
CI:
35506844957
SUCCESS

Performance Characterization:
35506844974
SUCCESS
~~~

The Performance Characterization workflow ran from the PR merge ref containing the validated branch head.

### Semantic acceptance gate

Every E12 result reported:

~~~text
checksum = 268,468,224
expectedChecksum = 268,468,224
setupExcluded = 1
~~~

for all three execution models and all seven model sizes.

Therefore the corrected E12 dataset passes the semantic-checksum acceptance gate.

### Results

| Model size | Full cyclic | Dependency-aware incremental | Ganglion |
| ---: | ---: | ---: | ---: |
| 64 | 11.7434 ms | 0.9115 ms | 74.6352 ms |
| 128 | 21.5475 ms | 0.9149 ms | 71.9978 ms |
| 256 | 44.2258 ms | 0.8955 ms | 73.0122 ms |
| 512 | 84.9083 ms | 0.9229 ms | 75.0903 ms |
| 1,024 | 169.0884 ms | 0.8974 ms | 77.0174 ms |
| 2,048 | 334.1669 ms | 0.8918 ms | 78.4678 ms |
| 4,096 | 473.7068 ms | 0.7658 ms | 57.2844 ms |

Ganglion allocation was effectively identical for every model size:

~~~text
92,798,880 bytes / 32,768 updates
≈ 2,831.997 B/update
~~~

The dependency-aware and Ganglion models each performed 32,768 semantic recomputations.

Full cyclic semantic recomputations grew with model size:

~~~text
64:       2,097,152
128:      4,194,304
256:      8,388,608
512:     16,777,216
1,024:   33,554,432
2,048:   67,108,864
4,096:  134,217,728
~~~

### E12-F1 — Avoided recomputation is real

The full cyclic baseline grows with total model size because every update rescans the complete state vector.

Both dependency-aware incremental and Ganglion execution keep semantic recomputation count tied to changed work.

This supports the core sparse/incremental scaling hypothesis.

### E12-F2 — SNN is not the source of the fundamental scaling advantage

The dependency-aware incremental baseline exhibits the same model-size-independent recomputation shape while remaining much cheaper than the current ReferenceRuntime.

Across this run, Ganglion elapsed time was roughly 75x–88x the bare incremental baseline.

Therefore the architectural value must not be described as:

> SNN is faster than conventional code.

The defensible interpretation remains:

> SNN-inspired primitives provide a deterministic temporal evidence-integration model that naturally fits sparse event-driven incremental control.

### E12-F3 — Ganglion currently pays a material platform tax

The corrected comparison preserves the distinction between:

~~~text
minimal incremental semantic work
and
Ganglion deterministic / evidence-bearing execution
~~~

The measured gap is consistent with the other experiments:

- E2 shows event/burst/queue pressure increases cost;
- E3 shows batching removes target evaluations but not delivery-level work;
- E4 shows output/causality retention is material;
- E10 shows aggressive batching can increase total execution cost even when evaluation count falls;
- E11 shows cause-cardinality / provenance normalization is material.

The remaining platform tax should therefore be treated as a composition of scheduler/event, evidence, provenance, state-management, and allocation costs rather than as one "SNN cost".

### E12-F4 — Hosted-runner timing is not a product crossover threshold

For model sizes 64 through 2,048, Ganglion measured approximately 72–78 ms in this process while full cyclic time increased with model size.

The 4,096 Ganglion case dropped to 57.2844 ms, and the 4,096 full-cyclic sample range was also substantially wider than smaller cases.

This is consistent with process-order, Tiered JIT, Dynamic PGO, cache, and hosted-runner effects.

A scan/event crossover exists in this synthetic workload, but its exact model-size threshold is not accepted as a stable product claim.

The accepted evidence is the scaling shape and work/allocation counts, not a precise crossover number.

---

## 13. Cost Interpretation

The current evidence supports four distinct conclusions.

### 13.1 Recomputation avoided

Ganglion does not repeatedly evaluate the whole model for sparse activity.

Work follows active events and affected edges rather than total disconnected model size.

### 13.2 Scheduler / event overhead is material

Sparse execution is not free.

Each propagated delivery still carries queue/event/trace bookkeeping, and E2/E10 show that burst shape and batching shape materially affect cost.

### 13.3 Trace / evidence overhead is material

The E4 proxy shows materially higher allocation when firing and causality-producing work is present.

This does not justify removing evidence.

It establishes that assurance features require an explicit performance budget and that work not required on the Job critical path should eventually be identified separately from synchronous semantic work.

### 13.4 Causality / provenance overhead is material

E11 isolates a strong relationship between distinct-cause cardinality and normalization cost.

The current conceptual:

~~~text
Distinct
    ↓
OrderBy
    ↓
ToArray
~~~

path is therefore a justified future optimization target, but no implementation change is authorized by RN-001.

Any replacement must preserve deterministic canonical provenance output.

---

## 14. RN-001 Conclusion

**Hypothesis result: CONDITIONALLY SUPPORTED.**

RN-001 is complete as a hypothesis-validation note.

The evidence supports:

~~~text
event sparsity
    ↓
local propagation
    ↓
same-time aggregation
    ↓
temporal accumulation
    ↓
threshold / inhibition
    ↓
semantic event
~~~

as a valid execution model for avoiding repeated broad recomputation under sparse activity.

The evidence also establishes important limits:

- event-driven incremental computation is not unique to SNN;
- dense/bursty activity increases event/bookkeeping cost;
- same-time batching does not eliminate delivery-level cost;
- minimum evaluation count does not imply minimum total execution cost;
- evidence and provenance are material parts of the current performance budget;
- bare dependency-aware incremental computation is substantially cheaper than the current ReferenceRuntime;
- hosted CI runners are insufficient for stable absolute latency/crossover claims.

No Runtime optimization implementation is authorized by this conclusion.

The next lifecycle step remains:

~~~text
Research evidence
    ↓
RFC conclusion
    ↓
SDD + explicit acceptance contract
    ↓
implementation
~~~

---

## 15. Dedicated-Host Replication Decision

Dedicated-host replication is **not required to close RN-001**.

RN-001 asks whether sparse event-driven incremental control avoids broad repeated computation and what cost terms limit that advantage. The combination of implementation inspection, repeatable work/allocation counts, batching behavior, density behavior, provenance isolation, and corrected semantic-equivalent E12 comparison is sufficient to answer that question conditionally.

Dedicated-host replication **is required before stronger physical-timing claims**, including:

- publishing stable absolute latency numbers;
- declaring a model-size crossover threshold;
- defining P95/P99/P99.9 control-path targets;
- establishing performance regression gates;
- comparing JIT / Native AOT / GC profiles;
- asserting a deployment-specific Job control-tax budget;
- making any hard physical deadline claim.

Those are RFC-011 concerns and remain open.

Therefore:

~~~text
RN-001:
    Concluded — conditionally supported

RFC-011:
    Researching

Runtime optimization implementation:
    Not authorized
~~~


---

## 16. Reopening Conditions

RN-001 is closed under the current evidence boundary, not permanently frozen.

Current closure assumptions include:

- the current ReferenceRuntime execution semantics;
- the tested sparse/dense workload shapes and corrected E12 comparison model;
- C#/.NET as the single implementation stack;
- the distinction between general event-driven incremental computation and SNN-inspired temporal integration semantics.

Reopen RN-001 only when an explicit trigger can change its hypothesis conclusion, for example:

- ReferenceRuntime execution semantics materially change;
- representative equipment workloads contradict the current sparsity/locality assumptions;
- new empirical evidence shows broad recomputation or a materially different scaling shape;
- a deployment requirement makes an assumption used by this note invalid;
- new prior art or implementation evidence directly contradicts the current interpretation of where the scaling advantage comes from.

Do **not** reopen RN-001 merely because a current cost center such as queueing, provenance normalization, tracing, allocation, or batching could be optimized. Those are separate questions unless new evidence shows that they invalidate the RN-001 hypothesis conclusion.

Any reopening must record the trigger, the invalidated assumption, the new decision target, and the minimum evidence needed before new experiments begin.

Until such a trigger exists:

> RN-001 remains concluded — conditionally supported.
