# Ganglion Research Handoff — 2026-09-20

## Purpose

This document is the continuity handoff for the post-M20 Ganglion definition/research phase.

It captures the current architecture direction, research governance, confirmed decisions, empirical findings, active branches/PRs, and the exact next unresolved task.

Do not treat this document as an implementation commitment.

---

## 1. Project First Principles

Ganglion is first and foremost an **equipment-control platform**.

Its core product viability requires all of the following:

~~~text
correct control semantics
+
deterministic execution
+
safe physical authority
+
sufficient Job-level performance
+
maintainable engineering
~~~

Causality, recovery, evidence, replay, and independent verification are differentiators built on top of that equipment-control viability floor.

The performance goal is **not maximum language/microbenchmark speed**.

The performance goal is:

> Keep Ganglion control overhead predictably below the point where software becomes a meaningful machine-cycle / Job-throughput bottleneck.

Physical motion, settling, vacuum/pressure establishment, heating/cooling, process dwell, and similar physical waits often dominate equipment cycle time.

Evaluate optimization primarily against:

- Job critical path;
- machine cycle / takt / UPH;
- control tax;
- tail latency / jitter where relevant;
- CPU / memory / allocation;
- evidence/observability overhead;
- overload behavior.

---

## 2. Implementation-Language Decision

C#/.NET remains the primary implementation stack.

The Rust / second-language implementation path is explicitly rejected as a current/planned direction:

- IDEA-035 — Second-Language / Rust Implementation Path — Rejected.

Reasoning:

- target equipment is Job/machine-cycle oriented;
- marginal language benchmark gains are unlikely to materially improve physical cycle time;
- C#/.NET has stronger project maintenance fit;
- a second language adds tooling, staffing, FFI/IPC, deployment, security-update, duplicated-semantics, and conformance costs.

Only reopen this if a concrete required deployment cannot meet an explicit equipment-level requirement in C#/.NET and the machine-level benefit clearly exceeds maintenance cost.

Useful type/safety concepts originally discovered through Rust research were retained but made language-neutral:

- ownership / affine resource semantics;
- explicit trusted boundary;
- marker capabilities;
- exhaustive result/state modeling;
- minimal runtime/allocation discipline;
- explicit fatal-failure policy;
- trusted-boundary analyzers;
- assured-subset/toolchain governance.

---

## 3. Research Governance

Current governance:

> Ideas enter through the backlog. Directions change through RFC/ADR. Implementation enters through SDD + Acceptance.

Research lifecycle:

~~~text
Collect
→ Understand
→ Map
→ Compare
→ Hypothesis
→ Evidence
→ Finding
→ RFC conclusion
→ only then SDD / Acceptance / implementation
~~~

Important user directive:

> During research, do not prematurely discard useful concepts merely because they overlap. Collect broadly first, then converge using evidence.

The project has now moved from broad concept collection toward **Hypothesis Validation**.

Do not resume uncontrolled IDEA-number expansion unless a genuinely new concept is required by evidence.

---

## 4. Active Documentation Research PR

Draft PR:

- PR #25 — `docs: establish research governance and split evolution RFCs`
- branch: `docs/research-framework`
- current branch head at handoff: `8069b87ec0f2e8c44bd2e62482d60d3d11c0b1ac`
- URL: https://github.com/LichHsu/Ganglion/pull/25

Important docs:

- `docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md`
- `docs/RESEARCH.md`
- `docs/RESEARCH_BACKLOG.md`
- `docs/RFC/README.md`
- `docs/RFC/RFC_TEMPLATE.md`
- RFC-001 through RFC-011
- `docs/RESEARCH_NOTES/RN-001-SPARSE-EVENT-DRIVEN-CONTROL.md`

R11 / RFC-011 is currently **Researching**.

RFC-011 — Execution Performance and Physical Timing — is a foundational viability track, not an optional optimization appendix.

---

## 5. Performance Research Model

The key optimization principle is:

> Reduce or relocate work before making individual instructions faster.

Preferred ordering:

~~~text
1. do not compute what cannot affect the result
2. recompute only affected state
3. precompute invariant work
4. remove unreachable/redundant work
5. move work out of the critical path
6. overlap independent work with physical dwell
7. only then micro-optimize hot instructions/data structures
~~~

Two optimization domains must remain distinct.

### Execution Efficiency

Same semantics, less work:

- incremental evaluation;
- dependency slicing;
- partial evaluation;
- constant folding;
- graph simplification;
- precomputed routing;
- allocation/data-layout optimization.

These must preserve deterministic reference-observable semantics.

### Equipment Throughput Optimization

Same production objective, potentially different explicit Job plan:

- intra-Job critical-path optimization;
- inter-Job pipelining;
- physical-dwell hiding;
- resource-aware scheduling;
- station utilization;
- design-time cycle estimation.

These may intentionally change Job ordering/overlap, but only under explicit Job/resource/safety contracts.

Do not hide Job scheduling policy inside Runtime optimization.

---

## 6. SNN / Event-Native Interpretation

Do **not** frame Ganglion as:

> SNN is faster than PLC.

Current technically defensible interpretation:

> SNN-inspired primitives provide a deterministic temporal evidence-integration model that naturally fits sparse event-driven incremental control.

Important decomposition:

~~~text
event sparsity
→ local propagation
→ same-time aggregation
→ stateful temporal integration
→ threshold / inhibition
→ semantic control event
~~~

The performance mechanism is general **event-driven incremental computation**.

SNN-specific value is the representation:

- weighted excitation/inhibition;
- accumulation;
- temporal state;
- threshold crossing;
- event emission.

Prior art means event-driven/selective execution is not unique:

- IEC 61499;
- discrete-event simulation / Ptolemy;
- self-adjusting / incremental computation;
- event-driven PLC research;
- event-driven SNN simulation.

---

## 7. Current Runtime Evidence

Repository inspection confirmed the current ReferenceRuntime already has:

### Sparse outgoing propagation

`ScheduleOutgoing` processes only enabled outgoing synapses of the active spike source.

It does not scan all neurons/synapses for each spike.

### Same-target same-tag batching

`ProcessDeliveryBatch` groups `SynapticDelivery` when these match:

~~~text
Timestamp
Microstep
TargetId
~~~

It sums contributions and invokes one target-neuron batch evaluation.

Thus K same-time deliveries can become one target evaluation.

### Important implementation nuance

Batching currently reduces **neuron evaluations**, but does not eliminate all delivery-level work.

Each propagated synapse still creates work such as:

- ScheduledEvent;
- priority queue enqueue/dequeue;
- CountProcessedEvent;
- SynapticDelivery trace;
- batch-list entry.

Batch/cause processing also currently includes shapes such as:

- `Distinct`;
- `OrderBy`;
- `ToArray`;
- contributor maintenance.

Therefore:

> K deliveries → one threshold evaluation

does **not** currently mean:

> K deliveries → one scheduler/evidence operation.

---

## 8. Research Benchmark PR

Draft PR:

- PR #26 — `perf: validate sparse event-driven control hypothesis`
- branch: `research/sparse-event-benchmarks`
- current branch head at handoff: `b00efee663906bf1f7ace3c9bc87ebc9fce48ea1`
- URL: https://github.com/LichHsu/Ganglion/pull/26

The research PR is intended to remain isolated from product semantics.

Guardrails:

- no Runtime semantic change;
- no SemanticVersion change;
- no product feature;
- no hard-real-time claim;
- no benchmark pass/fail product gate;
- no source-runtime optimization authorized by research data.

Important benchmark commits:

- `15984cd3c7935bf90250c6565b516a7d4eadff1e` — initial research scenarios
- `4d51a570680a17bfb4ddf2d1b99e07dd9ba9b3ca` — stabilize workload sizes
- `b10b21f17a4eb5e8cacfa8c45bc0a08dc13c178b` — median-of-three samples
- `63788b12e737de2f854840143752a9afb6e6f9f4` — batch crossover
- `8ecb1bd5283810d2b0120441123432e21544f3c2` — E11/E12 scenarios
- `f12ea5b9c381f57658fb220bcbde6ec64073838f` — semantic checksum validation
- `b00efee663906bf1f7ace3c9bc87ebc9fce48ea1` — corrected execution-only E12 timing boundary

---

## 9. Empirical Findings So Far

### E1 — Model-size independence

With the same active path and 8,192 inputs, total model size increased:

~~~text
100
1,000
10,000
100,000 neurons
~~~

Measured processing allocation remained:

~~~text
2831.96 bytes / input
~~~

and evaluation/trace counts stayed identical.

Interpretation:

- strong evidence against whole-model scan work in the measured event path;
- supports sparse/local execution qualitatively;
- hosted-runner timing is too noisy to claim strict latency independence.

### E2 — Activity density

Fixed 1,024-pair topology, about 4,096 active deliveries.

Allocation per operation rose from approximately:

~~~text
2831.91 B/op
→
4062.21 B/op
~~~

as active sources per timestamp increased from 1 to 1,024.

Approximate increase: 43.4%.

Interpretation:

- same semantic evaluation count does not imply same runtime cost;
- same-time burst/queue/container pressure matters;
- event-driven benefit is workload-density dependent.

### E3 — Same-time fan-in

With 4,096 deliveries:

~~~text
fan-in 256, distinct timestamps:
4096 target evaluations

fan-in 256, same-time batches:
16 target evaluations
~~~

The semantic evaluation reduction is approximately 99.6%.

Batching also reduced trace/allocation work.

However maximum fan-in did not monotonically improve elapsed time.

Conclusion:

> fewer neuron evaluations is real, but evaluation count is not the whole cost model.

### E4 — firing / causality retention proxy

8,192 inputs:

~~~text
non-firing:
2831.96 B/input

firing + emitted spike + causality:
3844.73 B/input
~~~

Approximate allocation increase: 35.8%.

This is not a pure evidence-on/off A/B test because firing itself is semantic work.

It does establish that output/cause/evidence production belongs in the performance budget.

### E10 — batch-size crossover

Fixed:

~~~text
256-source topology
4096 total deliveries
one target
~~~

Sweep same-time batch size.

Two independent processes produced the exact same allocation curve:

| Batch | Evaluations | B/delivery |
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

This is a reproducible U-shaped allocation curve.

Key finding:

> Minimum semantic evaluation count is not minimum execution cost.

Moderate batching first removes repeated evaluation/trace cost; larger batches then increase aggregation/cause/burst costs.

Hosted-runner wall-clock ratios varied across runs and should only be used qualitatively.

### E11 — Cause normalization isolation

Synthetic isolation of the current conceptual:

~~~text
Distinct
→ OrderBy
→ ToArray
~~~

shape, fixed batch=256:

| Unique causes | Elapsed | B/input |
| ---: | ---: | ---: |
| 1 | 17.7749 ms | 24.63 |
| 4 | 17.9889 ms | 26.09 |
| 16 | 19.0409 ms | 28.19 |
| 64 | 29.8282 ms | 37.66 |
| 256 | 72.9067 ms | 52.91 |

From 1 to 256 unique causes:

- isolated elapsed ~4.1x;
- allocation/input ~2.1x.

Interpretation:

> provenance cardinality is a material cost candidate.

This is an isolated proxy, not a full Runtime-method measurement.

---

## 10. E12 Status — IMPORTANT

E12 compares equivalent update workloads across:

1. full cyclic recomputation;
2. dependency-aware incremental recomputation;
3. Ganglion event/SNN execution.

The first E12 implementation was rejected as unfair because Ganglion's timed region included network construction/input preparation while synthetic baselines had different setup cost.

The corrected design at:

~~~text
b00efee663906bf1f7ace3c9bc87ebc9fce48ea1
perf: isolate execution-only model comparison
~~~

moves preparation outside the timed region and requires semantic checksum equivalence.

### Current workflow state at handoff

For corrected commit `b00efee...`:

- CI run `35504649730` — **SUCCESS**
- Performance Characterization run `35504649815` — **FAILURE**

Failure is a benchmark-harness compile issue, not Runtime/product behavior:

~~~text
ResearchExecutionModelScenarios.cs
CS0103:
The name 'MeasurePlatformTax' does not exist in the current context

lines reported:
118
125
132
~~~

No artifact was produced for corrected E12.

### Exact next task

Before doing any new research:

1. fetch the current `tools/Ganglion.Performance/ResearchExecutionModelScenarios.cs` on `research/sparse-event-benchmarks`;
2. locate the stale/missing `MeasurePlatformTax` calls;
3. either restore the intended helper or remove stale calls, preserving the corrected setup-excluded E12 design;
4. run CI + Performance Characterization;
5. only accept E12 data if semantic checksums match;
6. write corrected E12 findings back into RN-001.

Do not infer E12 comparative performance from the earlier invalid run.

---

## 11. Current Research Conclusion

RN-001 hypothesis status:

> **CONDITIONALLY SUPPORTED WITH EMPIRICAL CONFIRMATION**

Supported:

- Ganglion executes event-locally rather than whole-model scanning;
- same-time fan-in batching removes substantial repeated semantic evaluations;
- sparse/unchanged model regions do not produce proportional execution work in the measured path.

Confirmed constraints:

- density/burst pressure matters;
- queue/delivery bookkeeping matters;
- provenance/cause cardinality matters;
- evidence/output retention has material allocation cost;
- largest possible batch is not automatically optimal.

Current optimization question:

> Can Ganglion preserve same-time deterministic causal semantics while eliminating more per-delivery queue, batch-materialization, cause-normalization, and retention work?

Do not optimize threshold arithmetic first.

---

## 12. Research Boundaries

Do not claim:

- SNN is inherently faster than PLC;
- event-driven execution wins every workload;
- Ganglion cost scales only with active subgraph;
- same-time batching removes all per-event cost;
- GitHub-hosted elapsed ratios are production latency guarantees;
- Ganglion is hard real-time.

Do not change Runtime semantics based on benchmark data without SDD/Acceptance.

Do not introduce Rust / second runtime.

Do not turn Ganglion into a generic APS/job-shop scheduler.

---

## 13. Product Identity Direction

Current working direction:

**Verifiable Causal Control Platform**

or:

**Evidence-Native Deterministic Equipment Control**

North-star concept:

> For every physical action, Ganglion should be able to deterministically explain why it was requested, why it was permitted, what physical effect is known to have occurred, how that conclusion survived crashes/restarts, and whether an independent verifier accepts the evidence — while still meeting the equipment's required Job-level performance envelope.

---

## 14. Immediate Next Sequence

Recommended next conversation sequence:

~~~text
1. Read this handoff.
2. Inspect PR #26 branch head.
3. Fix MeasurePlatformTax benchmark-harness compile failure only.
4. Run corrected E12.
5. Analyze full cyclic vs dependency-aware incremental vs Ganglion.
6. Attribute differences:
      recomputation avoided
      scheduler/event cost
      trace/evidence cost
      causality/provenance cost
7. Update RN-001.
8. Decide whether RN-001 has enough evidence to close or whether one dedicated-host replication is required.
9. Only after RN-001 conclusion, choose the next research hypothesis.
~~~

Do not start implementation optimization before step 8.
