# RN-001 — Sparse Event-Driven Control Hypothesis

**Status:** Researching  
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

## 11. Current Research Decision

**Hypothesis status: CONDITIONALLY SUPPORTED.**

Promote none of the performance optimization ideas to SDD yet.

The next evidence-producing step should be to extend the existing performance characterization design with E1–E9, beginning with:

1. model-size independence;
2. activity-density sweep;
3. same-time batching;
4. evidence tax.

These four experiments directly test the current core hypothesis without requiring a new product feature.

---

## 12. Empirical Validation Pass 1

A research-only benchmark PR was created separately from this documentation PR:

- PR #26 — `perf: validate sparse event-driven control hypothesis`
- benchmark branch: `research/sparse-event-benchmarks`
- measured commit: `b10b21f17a4eb5e8cacfa8c45bc0a08dc13c178b`
- Performance Characterization run: `35500082241`

The benchmark changes only `tools/Ganglion.Performance` and the performance workflow. Runtime product semantics are unchanged.

### Environment

The first comparable dataset was produced on:

~~~text
.NET 10.0.12
Ubuntu 24.04.5 LTS
x64
2 logical processors
Server GC = false
GitHub-hosted runner
~~~

Each research scenario reports the median of three measured executions after constructing and queueing its inputs outside the timed region.

These measurements are operational evidence only. Hosted-runner elapsed time remains noisy and is not a hard-real-time measurement.

### E1 — Model-size independence

The same active path and 8,192 input events were executed while total model size increased:

| Total neurons | Median elapsed | Allocated bytes/op | Evaluations | Trace records |
| ---: | ---: | ---: | ---: | ---: |
| 100 | 116.8205 ms | 2831.96 | 8192 | 24576 |
| 1,000 | 56.3151 ms | 2831.96 | 8192 | 24576 |
| 10,000 | 44.5423 ms | 2831.96 | 8192 | 24576 |
| 100,000 | 52.6859 ms | 2831.96 | 8192 | 24576 |

Interpretation:

- runtime allocation per processed input was byte-identical across all four model sizes;
- semantic work counts were identical;
- elapsed time did **not** grow with model size;
- elapsed time is not monotonic and sample ranges remain wide enough that exact latency comparisons are not trustworthy.

This is evidence against a whole-model scan cost in the measured execution path.

It supports H1 qualitatively:

> Large disconnected/unchanged model state does not create proportional steady-state event-processing work.

It does **not** yet prove strict latency independence from total model size.

### E2 — Same-time activity density

A fixed topology of 1,024 independent source/sink pairs processed approximately 4,096 active deliveries while the number of active sources per logical timestamp increased.

| Active sources / timestamp | Allocated bytes/op | Evaluations | Trace records |
| ---: | ---: | ---: | ---: |
| 1 | 2831.91 | 4096 | 12288 |
| 16 | 3308.80 | 4096 | 12288 |
| 128 | 3686.72 | 4096 | 12288 |
| 512 | 3926.81 | 4096 | 12288 |
| 1024 | 4062.21 | 4096 | 12288 |

From the sparsest to densest case, measured thread allocation increased by approximately **43.4% per operation** even though evaluation count and trace count remained the same.

Interpretation:

- semantic work count alone does not describe runtime cost;
- larger same-time bursts increase scheduler/queue/container pressure;
- event-driven execution has a real density-dependent bookkeeping cost.

Wall-clock elapsed medians were non-monotonic on the hosted runner, so this pass does not claim a reliable elapsed-time density curve.

This strongly supports H3: event-driven advantage is conditional on event/burst density and implementation overhead.

### E3 — Same-target fan-in batching

All cases processed 4,096 synaptic deliveries. The only semantic difference was whether fan-in arrived in same-time batches or at distinct timestamps.

| Fan-in | Same-time evals | Distinct-time evals | Allocation reduction | Same-time elapsed vs distinct |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 4096 | 4096 | 0.0% | -9.4% |
| 8 | 512 | 4096 | 29.0% | -12.4% |
| 64 | 64 | 4096 | 18.0% | +0.6% |
| 256 | 16 | 4096 | 10.1% | +17.1% |

Same-time batching also reduced trace records because one neuron-evaluation trace replaces many repeated evaluations:

~~~text
fan-in 8:
    12,288 -> 8,704 trace records

fan-in 64:
    12,288 -> 8,256

fan-in 256:
    12,288 -> 8,208
~~~

Interpretation:

- H2 is empirically confirmed at the semantic-work level;
- batching can eliminate 87.5% to 99.6% of target evaluations in these workloads;
- batching materially reduces allocation;
- however, evaluation reduction does **not** translate monotonically into lower elapsed time;
- at fan-in 256, the batched case used less allocation and only 16 target evaluations, yet was about 17% slower in median elapsed time than the 4,096-evaluation distinct-time case.

This is the most important result from the first empirical pass.

It suggests that at large bursts the current cost is shifting away from neuron evaluation and toward work such as:

~~~text
priority-queue pressure
per-delivery enqueue/dequeue
batch-list construction
cause collection
Distinct / ordering / array materialization
trace/provenance bookkeeping
~~~

This is a stronger and more useful conclusion than merely saying "batching is faster."

### E4 — Firing / causality-retention proxy

Both cases processed 8,192 inputs and 8,192 neuron evaluations.

Non-firing case:

~~~text
generated spikes     0
causality records    0
trace records        24,576
allocation/op        2,831.96 bytes
~~~

Firing case:

~~~text
generated spikes     8,192
causality records    8,192
trace records        32,768
allocation/op        3,844.73 bytes
~~~

The firing path increased allocation by approximately **35.8% per input**.

Wall-clock medians were too close/noisy to claim a reliable elapsed-time difference.

This is not a pure "evidence on/off" A/B test because firing also performs real semantic spike-emission work. It is evidence that causality/output retention has a significant allocation footprint that must be included in the control-performance budget.

---

## 13. Empirical Finding Update

After the first measured pass:

### H1 — Sparse activation

**Supported structurally and partially supported empirically.**

No proportional model-size cost appeared in processing allocation/work counts from 100 to 100,000 neurons with the active path held constant.

### H2 — Same-time aggregation

**Confirmed.**

Same-target same-tag deliveries collapse to one target evaluation per batch and materially reduce trace/allocation work.

### H3 — Event-driven advantage is conditional

**Confirmed as a serious engineering constraint.**

Dense/synchronous bursts increase allocation pressure, and large fan-in batching can become slower in wall-clock time despite dramatically fewer semantic evaluations.

### H4 — SNN is not the sole source

**Unchanged / supported by prior art.**

The data validates Ganglion's event-driven/batching behavior, not a claim that SNN is inherently faster than other control representations.

---

## 14. Next Empirical Questions

The next experiment should focus on the newly exposed crossover rather than adding unrelated benchmarks.

### E10 — Batch-size / queue-pressure crossover

Hold total deliveries, topology, and target constant.

Sweep batch size:

~~~text
1
2
4
8
16
32
64
128
256
~~~

Measure:

- evaluations;
- trace records;
- allocation;
- elapsed time;
- batch count.

Goal:

> Identify the point where reduced target evaluation stops compensating for burst queue/batch bookkeeping.

### E11 — Cause/provenance aggregation cost

Compare equivalent fan-in with controlled cause-set sizes to isolate:

- `Distinct`;
- ordering;
- `ToArray`;
- contributor maintenance.

No product semantic change is implied.

### E12 — Fair execution-model baseline

Compare equivalent control logic implemented as:

1. full cyclic recomputation;
2. dependency-aware incremental recomputation;
3. Ganglion event/SNN execution.

This is required before making any comparative performance claim about the execution model.

### E13 — Repeated/dedicated-host validation

Repeat the benchmark matrix on a stable dedicated host or across multiple comparable runs.

Hosted-runner timing is sufficient to discover qualitative effects, but not to establish tight latency ratios or regression thresholds.

---

## 15. Revised Research Decision

**Hypothesis status remains: CONDITIONALLY SUPPORTED, with first empirical confirmation.**

The strongest current evidence is:

> Ganglion already avoids whole-model semantic reevaluation and same-time batching can remove nearly all repeated target evaluations for high fan-in.

The strongest current warning is:

> Reducing semantic evaluation count alone is insufficient; event queue, burst handling, cause aggregation, and evidence retention can become the dominant cost.

Therefore the next performance work should target **work elimination below the neuron-evaluation layer**, not merely faster threshold evaluation.

---

## 16. E10 Batch-Crossover Replication

E10 was then implemented on the separate research benchmark branch.

The experiment holds constant:

~~~text
topology fan-in = 256 sources
total synaptic deliveries = 4,096
same target
same Runtime semantics
~~~

and varies only the number of same-time deliveries per target evaluation:

~~~text
batch size:
1, 2, 4, 8, 16, 32, 64, 128, 256
~~~

Two independent GitHub-hosted processes were measured with the same benchmark code:

- run `35500254651`, commit `63788b12e737de2f854840143752a9afb6e6f9f4`;
- run `35500342067`, commit `c5719851007f1afe3974505e9b264e6b3b4e77e2`.

The second commit changed only performance-harness documentation, so the benchmark implementation was equivalent for the two runs.

### Allocation result — highly repeatable

Both independent processes produced the exact same allocation-per-delivery curve:

| Batch size | Target evaluations | Allocated bytes / delivery |
| ---: | ---: | ---: |
| 1 | 4096 | 2831.91 |
| 2 | 2048 | 2218.94 |
| 4 | 1024 | **1911.12** |
| 8 | 512 | 2010.42 |
| 16 | 256 | 2085.78 |
| 32 | 128 | 2202.45 |
| 64 | 64 | 2323.15 |
| 128 | 32 | 2448.55 |
| 256 | 16 | 2544.74 |

This is a clear U-shaped allocation curve.

Interpretation:

1. moving from batch size 1 to 4 removes enough repeated neuron-evaluation/trace work to reduce allocation by about **32.5%**;
2. after batch size 4, target evaluations continue falling, but allocation starts increasing;
3. therefore large-batch aggregation introduces increasing per-delivery structure/cause/burst cost that eventually outweighs the additional evaluation savings.

This is direct evidence that:

> **Minimum semantic evaluation count is not the same as minimum execution cost.**

### Elapsed-time result — useful qualitatively, not numerically stable

The two hosted runs did not reproduce identical elapsed-time ratios.

Run A:

| Batch size | Median elapsed |
| ---: | ---: |
| 1 | 8.4804 ms |
| 2 | 8.0123 ms |
| 4 | 7.3448 ms |
| 8 | 13.6268 ms |
| 16 | 7.0888 ms |
| 32 | 7.2006 ms |
| 64 | 7.7129 ms |
| 128 | 7.8522 ms |
| 256 | 8.4903 ms |

Run B:

| Batch size | Median elapsed |
| ---: | ---: |
| 1 | 15.0939 ms |
| 2 | 13.2412 ms |
| 4 | 7.0537 ms |
| 8 | 6.4826 ms |
| 16 | 6.8412 ms |
| 32 | 7.0249 ms |
| 64 | 11.8297 ms |
| 128 | 14.9872 ms |
| 256 | 20.4752 ms |

The first run's `batchSize=8` anomaly did not reproduce in the second process.

Therefore:

- single hosted-runner elapsed anomalies must not be treated as architecture facts;
- moderate batch sizes around 4–32 were consistently among the better regions;
- the largest possible batch was not consistently fastest;
- a stable dedicated host is required before selecting a wall-clock optimum.

### Stronger conclusion

The allocation result is more trustworthy than current wall-clock ratios because it reproduced exactly across independent processes.

The current implementation appears to contain two opposing cost curves:

~~~text
larger batch
    ↓
fewer neuron evaluations
fewer evaluation traces
    ↓
lower repeated-evaluation cost

but

larger batch
    ↓
larger batch structures
more cause aggregation per batch
burstier queue behavior
    ↓
higher aggregation/bookkeeping cost
~~~

The observed optimum is therefore an implementation trade-off, not a semantic law.

---

## 17. Updated Optimization Hypothesis

The next optimization question should no longer be:

> How can Ganglion evaluate thresholds faster?

It should be:

> **Can Ganglion preserve same-time semantic aggregation while eliminating more of the per-delivery queue, batch-materialization, and cause-processing work?**

Candidate research areas include:

- earlier aggregation keyed by `(timestamp, microstep, target)`;
- allocation-free/reused batch buffers;
- canonical cause accumulation without repeated `Distinct/OrderBy/ToArray`;
- separating semantic delivery identity from scheduler-container representation;
- streaming/retaining only evidence required by normative semantics.

Any such optimization must preserve:

- deterministic event identity where normative;
- exact trace/evidence semantics;
- snapshot/restore behavior;
- cycle-limit semantics;
- causal provenance;
- reference-observable equivalence.

No implementation change is authorized by this finding.

---

## 18. Replicated Retention Observation

The corrected 8,192-input retention proxy was also repeated in independent processes.

Both runs produced identical allocation counts:

~~~text
non-firing:
    2,831.96 bytes/input

firing + emitted spike + causality:
    3,844.73 bytes/input
~~~

This is approximately **35.8% more allocation per input**.

Unlike the earlier noisy pass, both later processes also showed materially higher elapsed time for the firing path:

~~~text
run A:
    31.639 ms -> 68.619 ms

run B:
    16.110 ms -> 37.375 ms
~~~

The absolute ratios are not suitable as product performance claims, but the direction is now repeatable.

The result still must not be called a pure "evidence tax," because firing itself adds legitimate semantic work. It does establish that output/cause/evidence production is large enough to deserve explicit optimization and budgeting.

---

## 19. E11 — Cause / Provenance Normalization Cost

A microbenchmark isolated the exact normalization shape currently used by `ProcessDeliveryBatch`:

~~~text
causes
    ↓
Distinct
    ↓
OrderBy(sequence)
    ↓
ToArray
~~~

The batch size was fixed at 256, with 2,048 repetitions (524,288 cause elements total). Only the number of unique causes changed.

| Unique causes in batch | Median elapsed | Allocated bytes / cause element |
| ---: | ---: | ---: |
| 1 | 10.7903 ms | 24.63 |
| 4 | 11.4334 ms | 26.09 |
| 16 | 12.7498 ms | 28.19 |
| 64 | 19.9351 ms | 37.66 |
| 256 | 34.9093 ms | 52.91 |

From 1 unique cause to 256 unique causes:

- elapsed time increased by about **3.2x**;
- allocation per input element increased by about **2.1x**.

This confirms that provenance **cardinality**, not merely delivery count, is a meaningful cost dimension.

### Why the ordering step is not obviously removable

The deterministic scheduler orders a same-time delivery key by:

~~~text
Timestamp
Microstep
Phase
TargetId
SourceId
Sequence
~~~

For one target batch, `SourceId` is therefore ordered before event `Sequence`.

That means the batch is deterministic, but spike cause sequences are not guaranteed to already be in ascending sequence order across different sources.

Therefore the current canonical:

~~~text
Distinct().OrderBy(sequence).ToArray()
~~~

has a semantic purpose.

It must not be deleted as a trivial micro-optimization unless another implementation can prove it produces exactly the same canonical cause array.

### External prior art relevance

Discrete-event simulation research treats event-list / priority-queue management as a potentially dominant runtime cost and shows that performance depends on the distribution of queued events, not only asymptotic complexity.

Relevant examples:

- Bahr & DeMara, *Smart priority queue algorithms for self-optimizing event storage*;
- Leinweber et al., *Enabling Cross-Event Optimization in Discrete-Event Simulation Through Compile-Time Event Batching*.

These reinforce the Ganglion finding that the next optimization layer is likely below neuron threshold evaluation, in scheduler/event-set/batch representation.

---

## 20. E12 — Fair Execution-Model Comparison

E12 compares three ways to maintain the same deterministic scalar control state under the same sequence of updates.

The workload is intentionally simple so the source of work is visible.

Each update changes one of N state elements by +1 or -1.

All three implementations must produce the same accumulated semantic checksum.

### Compared models

#### A. Full cyclic recomputation

After every change:

~~~text
update one state
    ↓
scan all N states
    ↓
recompute total
~~~

This represents broad scan/re-evaluation behavior.

#### B. Dependency-aware incremental

After every change:

~~~text
update one state
    ↓
total += delta
~~~

This is the minimal algorithmic baseline.

It intentionally has no scheduler, trace, causality, logical-time engine, or recovery machinery.

#### C. Ganglion event/SNN execution

Each changed state is represented as one external spike/delta through a source-to-accumulator edge.

Runtime processing includes:

~~~text
deterministic scheduler
event ordering
synaptic delivery
neuron evaluation
trace records
causal contributor maintenance
logical-time semantics
~~~

Network construction and external-input queueing are excluded from the measured execution region for this comparison.

### Workload

~~~text
updates = 32,768
model sizes = 64, 1,024, 4,096
same update stream
same semantic checksum = 268,468,224
~~~

### Results

| Model size | Full cyclic | Bare incremental | Ganglion |
| ---: | ---: | ---: | ---: |
| 64 | 16.5901 ms | 1.0530 ms | 182.4847 ms |
| 1,024 | 260.9445 ms | 1.0272 ms | 177.0856 ms |
| 4,096 | 1,029.3123 ms | 0.9768 ms | 180.0460 ms |

Ganglion's processing allocation was essentially constant across model size:

~~~text
64:     2832.002 B/update
1024:   2831.999 B/update
4096:   2832.036 B/update
~~~

It also produced exactly:

~~~text
32,768 evaluations
98,304 trace records
0 output causality records
~~~

at every tested model size.

### Finding E12-F1 — Full cyclic cost tracks total model size

The full cyclic implementation performed:

~~~text
64:
    2,097,152 semantic recomputations

1,024:
    33,554,432

4,096:
    134,217,728
~~~

Its measured elapsed time followed the expected growth closely.

This is the strongest empirical evidence so far for the original first-principles argument:

> Replacing broad repeated checking with dependency-local incremental work changes the scaling model more than making each check marginally faster.

### Finding E12-F2 — Dependency-aware incremental is the real algorithmic baseline

The bare incremental model remained approximately 1 ms across all tested model sizes.

This matters because it prevents an incorrect conclusion:

> Ganglion is not fast merely because it is SNN-inspired.

A conventional dependency-aware incremental algorithm can exploit the same fundamental “only update what changed” principle and, when stripped of platform semantics, is dramatically cheaper than Ganglion's current ReferenceRuntime.

This is consistent with external self-adjusting/incremental-computation prior art.

### Finding E12-F3 — Ganglion preserves sparse scaling but currently pays a large platform tax

Ganglion remained approximately 177–182 ms across model sizes from 64 through 4,096 while full cyclic execution increased from about 17 ms to over 1 second.

Therefore:

~~~text
Ganglion execution work
    ~ active events

not

Ganglion execution work
    ~ total model size
~~~

for this workload.

However, compared with the bare incremental lower bound, Ganglion is roughly two orders of magnitude more expensive.

That overhead is not evidence that the architecture is wrong.

It means the performance question is now correctly decomposed:

~~~text
Minimal incremental computation
        +
deterministic scheduling
        +
logical-time/event identity
        +
trace/evidence
        +
cause/provenance
        +
snapshot/recovery-compatible state
        =
Ganglion ReferenceRuntime cost
~~~

### Finding E12-F4 — There is a scan/incremental crossover

At model size 64, full cyclic recomputation was much faster than Ganglion.

At model size 1,024, Ganglion was already faster than full cyclic.

At model size 4,096:

~~~text
full cyclic ≈ 1029 ms
Ganglion    ≈ 180 ms
~~~

or roughly a **5.7x** elapsed-time advantage for Ganglion in this synthetic scan comparison.

This does not mean a PLC implementation with 4,096 states would necessarily be 5.7x slower.

The full-cyclic implementation is a controlled algorithmic baseline, not a vendor PLC benchmark.

The important result is the existence of a crossover between:

~~~text
small model:
    simple scan can be cheaper

large sparse model:
    avoiding whole-model recomputation dominates
~~~

### Finding E12-F5 — Ganglion's current differentiator is not raw incremental speed

The stronger interpretation is:

> **Ganglion is a deterministic, evidence-bearing incremental control engine.**

The research objective should be to reduce the distance between:

~~~text
bare incremental lower bound
and
Ganglion ReferenceRuntime
~~~

without giving up the semantics that justify the platform.

---

## 21. Performance Tax Decomposition

E12 changes the next research question.

Do not optimize “SNN” as one black box.

Decompose the current cost into:

~~~text
Incremental semantic work
Scheduler tax
Event-representation tax
Batching tax
Cause/provenance tax
Trace/evidence tax
Snapshot/recovery compatibility tax
Allocation / GC tax
~~~

The target is not to reach the bare 1 ms synthetic baseline.

The target is to determine which costs are:

1. semantically necessary;
2. implementation artifacts;
3. movable off the Job critical path;
4. reducible by compile-time/precomputed structure;
5. retainable offline rather than indefinitely online.

---

## 22. Next Experiments After E11/E12

### E11B — Cause-normalization decomposition

For a fixed 256-cause batch, separately measure:

- `Distinct`;
- canonical ordering;
- materialization;
- contributor insertion.

Goal:

> Identify whether uniqueness filtering, sorting, array materialization, or contributor-set maintenance dominates high-cardinality cause cost.

### E12B — Scan/event crossover map

Add intermediate model sizes:

~~~text
64
128
256
512
1024
2048
4096
~~~

while holding the update stream fixed.

Goal:

> Locate the broad crossover region without overfitting to one hosted-runner timing.

### E12C — Platform-tax ladder

Construct increasingly capable incremental baselines:

~~~text
bare incremental
    ↓
+ deterministic record
    ↓
+ queue ordering
    ↓
+ trace
    ↓
+ cause/provenance
    ↓
ReferenceRuntime
~~~

Goal:

> Attribute Ganglion's ~180 ms execution cost to concrete guarantees instead of treating it as one opaque overhead number.

### E14 — Job-level significance

Only after the platform-tax decomposition should the measured Runtime cost be placed into representative equipment Job timelines.

A 100–200 ms synthetic batch-processing measurement cannot be interpreted as machine-cycle overhead until the workload shape, arrival timing, station concurrency, and physical dwell are realistic.

---

## 23. E11B — Cause-Normalization Stage Decomposition

The 256-unique-cause normalization path was decomposed into individual operations after warm-up.

Batch size remained 256 with 2,048 repetitions.

| Stage | Median elapsed | Allocated bytes / cause element |
| --- | ---: | ---: |
| `ToArray` materialization only | 0.6702 ms | 8.09 |
| `Distinct().ToArray()` | 9.5509 ms | 31.81 |
| `OrderBy().ToArray()` | 35.7312 ms | 29.19 |
| `Distinct().OrderBy().ToArray()` | 86.1431 ms | 52.91 |

Interpretation:

- plain array materialization is a minor part of the cost;
- uniqueness filtering is meaningful;
- canonical ordering is the dominant isolated CPU component;
- combining distinct + order has additional iterator/structure cost beyond either stage alone.

This does **not** mean ordering can be removed.

The Runtime scheduler's deterministic key is:

~~~text
Timestamp
Microstep
Phase
TargetId
SourceId
EventSequence
~~~

For a same-target batch, delivery order is therefore deterministic but ordered by `SourceId` before event sequence. That does not guarantee ascending cause-spike sequence across different sources.

Canonical cause ordering remains semantically meaningful.

---

## 24. E11C — Equivalent Canonicalization Alternatives

Four algorithms were compared while requiring exactly the same output contract:

~~~text
unique causes
+
ascending ulong order
~~~

The input batch size was fixed at 256.

### 64 unique causes

| Algorithm | Median elapsed | Allocated bytes / input element |
| --- | ---: | ---: |
| current LINQ `Distinct + OrderBy` | 29.8597 ms | 37.66 |
| copy + `Array.Sort` + in-place dedupe | 35.6742 ms | **10.19** |
| `HashSet` + array sort | **15.4879 ms** | 31.31 |
| `SortedSet` | 23.4336 ms | 23.34 |

### 256 unique causes

| Algorithm | Median elapsed | Allocated bytes / input element |
| --- | ---: | ---: |
| current LINQ `Distinct + OrderBy` | 48.0920 ms | 52.91 |
| copy + `Array.Sort` + in-place dedupe | **8.5584 ms** | **16.19** |
| `HashSet` + array sort | 13.1912 ms | 31.44 |
| `SortedSet` | 21.9159 ms | 65.47 |

All candidate algorithms were verified to return the exact same sorted unique sequence set before timing.

### Interpretation

There is clear optimization headroom in canonical cause normalization without changing the output contract.

However the preferred algorithm depends on cause distribution:

- dense-unique input strongly favors array sort + in-place dedupe in this experiment;
- duplicate-heavy input favored `HashSet + sort` for CPU;
- `Array.Sort + dedupe` consistently reduced allocation;
- `SortedSet` is not uniformly attractive and becomes allocation-heavy at high cardinality.

Therefore no single replacement should be selected from this microbenchmark alone.

The next design question is whether the Runtime can know or exploit expected cause cardinality without adding unacceptable complexity. KISS still applies.

---

## 25. E12B — Expanded Scan / Incremental Crossover

The equivalent execution-model workload was expanded to seven model sizes with 32,768 updates.

| Model size | Full cyclic | Bare incremental | Ganglion |
| ---: | ---: | ---: | ---: |
| 64 | 16.5160 ms | 1.0524 ms | 154.3914 ms |
| 128 | 32.1348 ms | 1.1059 ms | 161.8163 ms |
| 256 | 64.4939 ms | 1.0920 ms | 164.4001 ms |
| 512 | 128.0955 ms | 1.0955 ms | 158.0294 ms |
| 1,024 | 255.2586 ms | 1.0813 ms | 160.7411 ms |
| 2,048 | 509.0135 ms | 1.0708 ms | 87.6290 ms |
| 4,096 | 667.7990 ms | 0.7473 ms | 86.6304 ms |

The semantic checksum was identical for all models and all three implementations.

### Stable findings

The stable structural conclusion remains:

~~~text
full cyclic
    cost grows with total model size

bare incremental
    cost follows changed work

Ganglion
    work counts and allocation follow changed events,
    not total model size
~~~

Ganglion allocation remained approximately 2,832 bytes/update for every tested model size.

A broad crossover exists: full cyclic remains cheaper than Ganglion at 512 states in this synthetic workload, while at 1,024 states the full scan is already slower.

### Timing caveat — Tiered JIT / Dynamic PGO

The abrupt Ganglion elapsed-time reduction at 2,048/4,096 models and the change in bare-incremental timing indicate an important methodology effect.

The scenarios execute sequentially inside one .NET process. Later cases may benefit from:

- Tiered JIT;
- Dynamic PGO;
- hotter code/data paths;
- runner state.

Therefore:

> **Do not treat 512–1,024 as a precise product crossover threshold, and do not interpret the 2,048/4,096 timing drop as a model-size speedup.**

The data supports the scaling class, not a precise crossover point.

A dedicated-host and isolated-process campaign is required before publishing timing thresholds.

---

## 26. E12C — Warmed Platform-Tax Ladder

A synthetic lower-bound ladder was added to decompose costs above bare incremental computation.

All stages process the same 32,768-update workload at model size 1,024 and reproduce the same semantic checksum.

Each stage now performs two unmeasured warm-up runs before three measured samples.

### Results

| Stage | Median elapsed | Allocated bytes / update |
| --- | ---: | ---: |
| bare dependency-aware incremental | ~1.08 ms | ~0 |
| deterministic priority-queue/event stage | 21.7652 ms | ~0 |
| + trace/evaluation records | 26.9373 ms | 1359.99 |
| + cause normalization / contributor tracking | 46.9671 ms | 1895.99 |
| ReferenceRuntime | 160.7411 ms | 2832.13 |

The scheduler-only timing still had one hosted-runner outlier, but its median/min region was stable enough to establish scale. The later two warmed stages had much tighter sample ranges.

### What this does establish

Compared with the synthetic scheduler stage:

- records add about 5 ms of median CPU time in this workload;
- records add about **1.36 KB/update** allocation;
- synthetic cause/provenance handling adds about another 20 ms;
- cause/provenance handling adds about **536 B/update** beyond records.

Relative to ReferenceRuntime allocation:

~~~text
records:
    ~1,360 B/update

additional synthetic cause handling:
    ~536 B/update

remaining ReferenceRuntime gap:
    ~936 B/update
~~~

This is not exact ownership accounting, because the synthetic stages are intentionally simplified.

But it proves that a large fraction of the current allocation cost is attributable to evidence/provenance structures rather than arithmetic.

### What remains unexplained

Even after queue + records + synthetic cause handling:

~~~text
synthetic stage ≈ 47 ms
ReferenceRuntime ≈ 161 ms
~~~

Roughly 114 ms remains in Runtime-specific work in this comparison.

Likely contributors visible in the current implementation include:

- source-to-outgoing dictionary lookup;
- per-synapse scheduling;
- `ProcessDeliveryBatch` transient `List<ScheduledEvent>`;
- per-delivery trace;
- input-sum pass;
- batch cause projection/canonicalization;
- correlation `Min`;
- neuron definition/state dictionary lookups;
- immutable state replacement;
- contributor-set maintenance;
- processed-event/fault-limit accounting.

These must be measured rather than assumed.

---

## 27. Updated Research Interpretation

The empirical story is now clearer:

~~~text
1. Avoiding whole-model scan is real and important.
2. SNN is not the exclusive source of that advantage.
3. Bare dependency-aware incremental computation is extremely cheap.
4. Ganglion buys additional deterministic/evidence/recovery semantics.
5. The current cost of those guarantees is material.
6. Much of the next optimization opportunity sits below threshold arithmetic.
~~~

The product/performance thesis should therefore be:

> **Ganglion should preserve deterministic, evidence-bearing incremental control while systematically reducing the platform tax that separates it from minimal incremental computation.**

Not:

> SNN is inherently faster.

And not:

> Remove assurance features to win a microbenchmark.

---

## 28. Next Focus — Runtime-Shaped Delivery Batch Tax

The next measurement should isolate the current single-delivery hot path inside `ProcessDeliveryBatch`.

Specifically:

~~~text
new List<ScheduledEvent>
dequeue / count
delivery trace
batch.Add
inputSum loop
Select cause
Distinct
OrderBy
ToArray
Min correlation
definition/state lookup
contributor insertion
state update
evaluation trace
~~~

The goal is to determine how much of the remaining ReferenceRuntime gap is:

1. transient batch allocation;
2. LINQ/canonicalization;
3. state/dictionary work;
4. event queue work;
5. evidence recording.

Only after this decomposition should an optimization proposal be promoted.

---

## 19. E11 Cause-Normalization Isolation

A synthetic isolation scenario measured the current conceptual cause-normalization shape:

~~~text
causes
    ↓
Distinct
    ↓
OrderBy
    ↓
ToArray
~~~

with a fixed batch size of 256 and varying unique-cause count.

Measured run: `35502257853`.

| Unique causes / 256 | Median elapsed for 524,288 inputs | Allocated bytes / input |
| ---: | ---: | ---: |
| 1 | 17.7749 ms | 24.63 |
| 4 | 17.9889 ms | 26.09 |
| 16 | 19.0409 ms | 28.19 |
| 64 | 29.8282 ms | 37.66 |
| 256 | 72.9067 ms | 52.91 |

Interpretation:

- cost is not determined only by batch size;
- provenance cardinality matters materially;
- moving from 1 to 256 unique causes increased isolated elapsed time by roughly 4.1x and allocation per input by roughly 2.1x;
- this supports the E10 hypothesis that large fan-in can shift cost from threshold evaluation into canonical cause/provenance handling.

This is an isolated LINQ-shaped proxy, not a direct measurement of the full Runtime method. Its purpose is to identify whether cause cardinality is large enough to justify deeper profiling. The answer is yes.

---

## 20. E12 Execution-Model Comparison — Method Correction

The first E12 run compared:

1. full cyclic recomputation;
2. dependency-aware incremental recomputation;
3. Ganglion event/SNN execution.

All three produced the same semantic checksum.

However, review of the benchmark implementation found a fairness defect:

- the Ganglion timed region included network construction and input admission;
- the synthetic baselines had substantially smaller/different setup work inside their timed region.

Therefore the first E12 elapsed-time ratios are **not accepted as comparative evidence**.

The useful qualitative observation remains that dependency-aware incremental computation can be extremely cheap when it maintains exactly the dependency/aggregate state required by the workload. This reinforces the research distinction:

~~~text
incremental computation advantage
≠
Ganglion-specific advantage
~~~

Ganglion adds deterministic scheduling, logical-time semantics, trace/evidence, causal provenance, snapshot/recovery state, and neural integration semantics. Those capabilities have real cost and must be measured separately from the fundamental benefit of incremental recomputation.

A corrected harness was committed on the research benchmark branch:

~~~text
b00efee663906bf1f7ace3c9bc87ebc9fce48ea1
perf: isolate execution-only model comparison
~~~

The corrected design excludes model/runtime construction and input preparation from all three timed execution regions and retains semantic checksum validation.

No E12 comparative performance conclusion should be made until the corrected run is measured.

