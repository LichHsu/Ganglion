# RFC-011 — Execution Performance and Physical Timing

**Status:** Deferred — awaiting target/deployment evidence  
**Research ID:** R11  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Ganglion is an equipment-control platform. Its deterministic, safe, replayable, and verifiable semantics are valuable only if supported equipment workloads can meet required machine latency and throughput.

The current architecture has strong semantic contracts but no single research specification for runtime performance, tail latency, throughput, resource usage, assurance overhead, overload behavior, or deployment-specific timing claims.

## 2. First-Principles Requirement

The platform must satisfy both:

~~~text
Control correctness
AND
Operational viability
~~~

A system that is safer or more explainable but cannot meet the machine's required cycle time is not an acceptable control solution.

Performance is therefore not merely implementation polish. It is a product constraint.

However, performance optimization must follow the actual equipment critical path. The unit of value is the Job/machine cycle, not the language microbenchmark. Physical stabilization and process time often dominate elapsed time, so Ganglion only needs to be fast enough that its software overhead remains predictably non-dominant.

### Research decision target

RFC-011 exists to answer one project-level question:

> Given representative equipment workloads, can Ganglion keep its synchronous control-path cost small and predictable enough that machine-cycle / Job throughput is governed primarily by equipment and process constraints rather than by the control platform itself, while preserving deterministic semantics, Safety authority, required recovery/evidence guarantees, and the single-stack C#/.NET maintainability boundary?

This is a **viability decision**, not an optimization contest.

The research target is not to minimize every Runtime cost term. It is to determine whether current control-platform overhead is operationally material, and only then identify which uncertainty is worth deeper research.

A useful RFC-011 conclusion must distinguish at least these outcomes:

~~~text
A. control tax is operationally non-material
   → defer deeper Runtime performance research

B. control tax is material and attributable
   → continue only on the dominant decision-changing cost category

C. average control tax is acceptable but tail / overload behavior is not
   → continue only on timing-stability / capacity uncertainty

D. equipment / process / resource constraints dominate
   → Runtime micro-optimization is not the current performance priority

E. representative workloads cannot meet required viability while preserving required semantics
   → architecture-level concern; do not disguise it as a micro-optimization problem
~~~

No outcome in this section authorizes implementation.

## 3. Performance Is Multidimensional

Research must keep throughput, latency, tail latency, jitter, CPU efficiency, memory footprint, allocation/GC behavior, startup time, recovery time, evidence overhead, and physical deadline assurance distinct.

A benchmark result reporting only average operations per second is insufficient.

## 4. Candidate Control-Path Budget

~~~text
Physical event
    ↓
Vendor / hardware ingress
    ↓
SemanticInput normalization
    ↓
Runtime scheduling / propagation
    ↓
ActionIntent production
    ↓
Arbitration
    ↓
Safety authorization
    ↓
Recovery-safe dispatch
    ↓
Vendor egress
    ↓
Physical command
~~~

Each stage should have measurable physical elapsed-time cost while preserving the distinction from logical time.

## 5. Job-Level Machine Throughput Connection

Ganglion performance should ultimately be evaluated at the equipment Job / operation / machine-cycle level.

A Job may contain:

~~~text
software decision
motion
settling
vacuum / pressure establishment
heating / cooling
process dwell
inspection / measurement
software decision
~~~

The physical segments can dominate by orders of magnitude. Therefore Ganglion should optimize software only where software is a material part of the Job critical path.

Research a control-tax concept:

~~~text
Ganglion critical-path control overhead
----------------------------------------  × 100%
Job critical-path cycle time
~~~

The model must account for computation that overlaps physical work.

The target is not zero control tax. The target is a small, predictable tax that does not constrain required equipment throughput.

## 6. Optimization Strategy — Reduce Work Before Making Work Faster

Ganglion should prefer structural optimization in this order:

~~~text
1. Do not compute what cannot affect the result.
2. Precompute what is invariant.
3. Remove unreachable or redundant control structure.
4. Move non-critical work out of the Job critical path.
5. Overlap independent work with unavoidable physical dwell.
6. Only then micro-optimize hot instructions/data structures.
~~~

This is the control-system equivalent of replacing repeated arithmetic with an equivalent closed-form solution.

### Execution Efficiency

These optimizations must preserve the same reference semantics:

- incremental evaluation;
- dependency slicing;
- partial evaluation;
- constant folding;
- dead-path elimination;
- graph simplification;
- precomputed routing/dependency tables;
- batching that preserves same-time semantics;
- data-layout/hot-path optimization.

Conceptually:

~~~text
same semantic input/history
        ↓
optimized execution
        ↓
same normative semantic result
with less work
~~~

### Equipment Throughput Optimization

These optimizations operate above the Runtime execution semantics and may intentionally change Job scheduling:

- intra-Job overlap;
- look-ahead preparation;
- critical-path reduction;
- inter-Job pipelining;
- physical-dwell hiding;
- resource-aware scheduling;
- station-utilization improvement.

Conceptually:

~~~text
same production objective
        ↓
different valid Job plan
        ↓
shorter equipment critical path
~~~

These two optimization classes must not be mixed silently.

## 7. Job, Resource, and Critical-Path Model

To support equipment-level optimization, research whether the future Equipment Semantic Model needs explicit concepts for:

~~~text
Job
Operation
Dependency
Resource
Reservation / ownership
Expected physical duration
Completion condition
Earliest safe start
Deadline / timeout
Concurrency compatibility
~~~

Ganglion should not become a generic APS/job-shop optimizer by default.

Its advantage would be using the same semantic state, resource, safety, temporal, recovery, and evidence model already needed for equipment control.

## 8. Physical-Dwell Hiding

Physical waits may create useful scheduling windows:

~~~text
Job A: Process / Cool / Settle
          │
          └──── resource R is idle

Job B:    Prepare / Load / Align using R
~~~

Research should determine whether such overlap is:

- safe;
- resource-compatible;
- deterministic;
- recoverable;
- beneficial to actual Job cycle time.

The system must never infer that two operations can overlap merely because the CPU is idle.

## 9. Optimization Equivalence Boundary

Execution optimization and Job scheduling optimization require different correctness criteria.

### Execution optimization

Must be observationally equivalent to the deterministic reference semantics.

### Job scheduling optimization

May intentionally produce a different event ordering, but only through an explicit accepted Job/operation scheduling contract while preserving:

- safety constraints;
- resource exclusivity;
- operation preconditions;
- recovery semantics;
- required control contracts;
- physical-effect accountability.

An optimizer must never silently turn scheduling policy into hidden Runtime semantics.

## 10. Benchmark Corpus

A future versioned benchmark suite should include both runtime stress tests and complete Job-level scenarios: small sparse networks, medium production-like networks, large networks, high fanout, same-time bursts, deep zero-delay microstep chains, timer/watchdog-heavy workloads, ActionIntent/Safety bursts, hardware-frame ingress bursts, checkpoint/restore, reconciliation, causal/evidence-heavy execution, long steady-state soak, overload/queue-pressure cases, and representative Jobs containing realistic physical dwell/settling/cooling/heating/vacuum timings.

## 11. Metrics

Candidate metrics include:

- semantic inputs/events/spikes per second;
- ActionIntents per second;
- end-to-end input-to-intent latency;
- intent-to-authorization latency;
- authorization-to-dispatch latency;
- P50/P95/P99/P99.9 elapsed latency;
- jitter;
- max and steady queue depth;
- allocation bytes per control event;
- GC pause contribution;
- CPU utilization;
- working set;
- activation time;
- checkpoint/restore/reconciliation time;
- evidence/log bytes per control event;
- performance delta with observability/evidence enabled.

Final metrics must be workload-relevant.

## 12. Performance Profiles

Performance claims should bind to explicit environment identity: Ganglion version, artifact/workload identity, OS, CPU/architecture, memory, .NET/runtime version, JIT or Native AOT, GC configuration, process topology, observer/evidence configuration, and vendor simulation/real boundary.

Possible future profile names are intentionally not fixed yet.

## 13. .NET Runtime Research

Measure the current .NET implementation before any rewrite decision.

Research workstation versus server GC, background GC, latency modes, carefully bounded NoGCRegion use where justified, steady-state allocation reduction, Native AOT, JIT warmup, process-separation overhead, and other runtime settings that materially affect the workload.

Native AOT must not be assumed to solve steady-state control latency merely because it improves startup or memory.

## 14. Implementation-Language and Maintainability Policy

C#/.NET remains the primary implementation stack.

Do not introduce Rust or another second language for theoretical or microbenchmark performance advantages.

The decision must be evaluated at the Job/machine-cycle level. If software execution is already a small fraction of a cycle dominated by motion, settling, cooling/heating, vacuum/pressure stabilization, or process dwell, a faster language does not materially improve throughput.

A second language also creates persistent costs:

- smaller or different engineering talent pool;
- second build/toolchain lifecycle;
- duplicated diagnostics and deployment practices;
- FFI/IPC boundaries;
- cross-language semantic conformance;
- additional security/update surface;
- more difficult long-term ownership.

Performance work should first exhaust measured C#/.NET improvements that preserve maintainability.

## 15. Allocation and Memory Discipline

Research zero or near-zero steady-state allocation, preallocated bounded structures, value-oriented layouts, contiguous state storage, and bounded queues where measurements justify the added complexity.

## 16. Observability / Evidence Cost

For causal provenance, immutable logging, hashing, snapshots, diagnostics, and observer fanout, measure synchronous work, bufferable work, memory/serialization/I/O cost, backpressure, and failure semantics.

Assurance must have an explicit performance budget.

## 17. Overload Semantics

When arrival rate exceeds sustainable capacity, behavior must be explicit.

Research bounded queues, stale-event detection, drop/coalesce eligibility, overload faults, admission control, priority, safe stop/degraded mode, and evidence of rejected/lost work.

Unbounded queue growth is not an acceptable default.

## 18. Parallelism

The current single-logical-thread engine remains the semantic reference.

Parallel execution is only worth pursuing if real workloads require it. Any parallel implementation must preserve the specified observable order and deterministic outputs or explicitly introduce a new semantics/version boundary.

## 19. Physical Timing Assurance

Ganglion must keep:

~~~text
Logical deadline
≠
Measured elapsed time
≠
Provable physical deadline
~~~

For hard physical deadlines, benchmarking is insufficient. Deployment-specific WCET, schedulability, OS/runtime, fieldbus, and hardware guarantees become part of the assurance case.

## 20. Performance Regression Governance

A future release process should be able to reject a behavior-preserving change if it breaks an approved workload envelope.

Research benchmark baselines, dedicated hardware runners, noise/error bands, absolute versus relative gates, soak-test gates, and release performance reports.

## 21. Converged Research Questions

The active RFC-011 research scope is intentionally narrower than the complete performance backlog.

### Primary question

> For representative equipment Jobs, what fraction of the actual critical path is Ganglion synchronous control work, how predictable is that cost, and is it large enough to change machine throughput or timing viability?

### Minimum research path

Research should proceed in this order:

1. **Representative Job model** — identify a small set of equipment Job archetypes that expose materially different timing shapes, including fast discrete control, motion/settling-dominated work, and process/dwell-dominated work where applicable.
2. **Critical-path decomposition** — separate physical dwell, resource contention, vendor/hardware boundaries, Ganglion synchronous control work, and work that can overlap without weakening semantics.
3. **End-to-end control accounting** — measure the path from external observation through semantic ingress, Runtime execution, ActionIntent, arbitration, Safety authorization, recovery-safe dispatch, and vendor egress.
4. **Job-level control tax** — compare synchronous Ganglion critical-path cost with Job critical-path cycle time and throughput impact.
5. **Decision-specific continuation** — only if control tax or timing stability is materially problematic, continue into the specific dominant uncertainty such as evidence cost, allocation/GC, overload behavior, queueing/provenance, runtime profile, or deterministic parallelism.

This ordering prevents a visible microbenchmark hotspot from becoming a research priority before its equipment-level significance is established.

### Decision-changing unknowns

The current convergence needs to resolve only the following:

- which representative Job shapes are sufficient to test equipment-control viability rather than synthetic Runtime speed;
- which Ganglion work is necessarily synchronous before authorized dispatch and which work may occur outside the Job critical path;
- how control tax should be interpreted when physical operations overlap or stations execute concurrently;
- whether current platform tax materially affects machine cycle, takt, UPH, or required response timing;
- whether tail latency, jitter, sustained allocation/GC, or overload behavior changes that conclusion under representative load;
- whether the dominant performance limit is control computation, evidence/assurance work, vendor boundaries, physical dwell, or equipment/resource contention.

### Contingent questions, not active by default

The following remain valid backlog topics but do not independently justify new experiments until the minimum research path shows that they can change the RFC-011 decision:

- Runtime hot-path micro-optimization;
- JIT versus Native AOT comparison;
- GC profile tuning;
- data-layout redesign;
- deterministic parallel Runtime execution;
- exact performance regression thresholds;
- exact P95/P99/P99.9 targets;
- dedicated-host crossover measurements;
- Job scheduling optimization.

They may become active through the general reopening / continuation mechanism when evidence provides a decision-bearing trigger.

## 22. Must Preserve

- deterministic semantic outputs;
- scheduler ordering semantics;
- logical-time independence from wall-clock scheduling;
- Safety authority separation;
- restart recovery guarantees;
- evidence integrity;
- explicit distinction between measured performance and proven hard-real-time guarantees.

## 23. Non-goals

This RFC does not declare a universal latency target, claim hard real-time on general-purpose .NET hosts, mandate Rust, mandate Native AOT, mandate zero allocation everywhere, authorize parallel Runtime execution, or trade determinism/safety for benchmark numbers.

## 24. Cross-RFC Dependencies

- RFC-001 — causality/evidence overhead and deterministic parallel equivalence;
- RFC-003 — future capacity/performance contracts;
- RFC-004 — explorer throughput;
- RFC-005 — end-to-end physical-effect timing and overload behavior;
- RFC-006 — diagnostics overhead;
- RFC-007 — performance profile/evidence identity;
- RFC-008 — machine cycle/throughput requirements;
- RFC-010 — WCET, runtime/toolchain assurance, and implementation-stack governance.

Related backlog ideas: IDEA-026, IDEA-031, IDEA-035 through IDEA-059.

## 25. Promotion Criteria

Before any performance SDD:

- representative workloads are versioned;
- execution-efficiency optimizations have an explicit semantic-equivalence criterion;
- Job scheduling optimizations have an explicit Job/resource/safety contract;
- benchmark methodology is reproducible;
- latency/throughput/resource metrics are explicit;
- tail latency and long-run behavior are measured;
- observability/evidence cost is quantified;
- overload behavior is defined;
- environment identity is captured;
- reference semantic equivalence tests exist for optimized implementations;
- any hard-real-time claim is backed by deployment-specific timing evidence.

## 26. Current Recommendation

The RFC-011 research framing has converged far enough that the next phase should be **deferred until prerequisite evidence exists**.

Completed research has established:

~~~text
timing archetypes
→ C1 TransferCell semantic skeleton
→ blocking control-tax / reaction-path model
→ evidence qualification
→ minimum-evidence interval decision model
~~~

The unresolved step requires target-specific information that the current project state does not yet possess:

~~~text
target equipment / deployment requirement
+
physical/vendor timing bounds
+
sufficiently complete end-to-end control path
~~~

Do not replace those missing inputs with invented "industry typical" values or additional generic Runtime benchmarks.

The default strategic direction remains one primary C#/.NET implementation stack. Architecture simplicity and maintainability should win over marginal language-level performance differences that do not change equipment throughput.

## 27. Decision

The **research framing is concluded; the deployment viability conclusion is deferred**.

Current state:

~~~text
RFC-011:
    Deferred — awaiting target/deployment evidence

Runtime optimization research:
    inactive by default

Runtime optimization implementation:
    not authorized
~~~

This is a prerequisite deferral, not a negative performance conclusion.

### Reopen triggers

Resume RFC-011 evidence collection when one or more of the following become true:

- a target equipment class or concrete deployment is selected;
- an equipment cycle / takt / throughput requirement exists;
- a deadline-bearing observation → action requirement exists;
- the project has a sufficiently complete end-to-end path from ingress through Runtime / ActionIntent / arbitration / Safety / dispatch to make elapsed measurement meaningful;
- a real or representative vendor adapter provides timing evidence;
- HIL, commissioning, or production traces become available;
- new evidence otherwise makes Job-level performance a project decision blocker.

On reopening, start with RN-004's minimum-evidence bounds. Do not restart broad performance exploration.

This deferral does not promote the RFC, create an SDD, define an implementation acceptance threshold, or authorize Runtime optimization.

## Research Evidence

Active evidence notes:

- `docs/RESEARCH_NOTES/RN-001-SPARSE-EVENT-DRIVEN-CONTROL.md`
- `docs/RESEARCH_NOTES/RN-002-JOB-TIMING-ARCHETYPES-AND-CONTROL-TAX.md`
- `docs/RESEARCH_NOTES/RN-003-C1-TIMING-EVIDENCE-QUALIFICATION.md`
- `docs/RESEARCH_NOTES/RN-004-MINIMUM-EVIDENCE-INTERVAL-DECISION-MODEL.md`

RN-001 is **concluded — conditionally supported with empirical confirmation**. Ganglion performs source-local propagation and same-target same-tag batching. Research benchmark PR #26 confirms that batching can eliminate most repeated target evaluations and substantially reduce allocation, while also showing a reproducible U-shaped allocation trade-off: beyond a moderate batch size, aggregation/bookkeeping cost rises even as evaluation count continues to fall. Hosted-runner wall-clock ratios remain too noisy for tight latency conclusions.

The research also distinguishes:

~~~text
Event-driven incremental computation
    = general execution principle

SNN-style integration / threshold / inhibition
    = one control representation that naturally exploits it
~~~

Ganglion should not claim that event-driven sparsity is unique to SNN.

E11/E12 add a stronger empirical interpretation: Ganglion exhibits model-size-independent sparse execution on the tested workloads, but bare dependency-aware incremental computation is much cheaper. This establishes a measurable platform tax added by deterministic scheduling, event identity, trace/evidence, provenance, and recovery-compatible state.

That platform tax is **not automatically the next optimization target**. RFC-011 must first determine whether it is materially present on representative Job critical paths. Only a positive equipment-level significance result should reopen deeper cost-center research.

### RN-002 — Job timing archetypes / control-tax accounting

RN-002 concludes the initial workload-framing question with a deliberately small timing-coverage basis:

~~~text
J1 — Discrete / Short-Cycle Control
J2 — Motion / Settling Control
J3 — Process / Dwell Control
+
Concurrency / Resource Contention as an overlay
~~~

These are **timing archetypes**, not yet representative deployment workloads.

The note also separates:

~~~text
T_reaction
    causal observation → required dispatch boundary

T_G_blocking
    Ganglion synchronous work that actually lies on the Job critical path

T_Job_CP
    Job dependency/resource critical-path elapsed time

BlockingControlTax
    T_G_blocking / T_Job_CP
~~~

A low BlockingControlTax must never be used to dismiss a deadline-bearing observation→action edge. Reaction-path latency and Job-level throughput significance remain separate research dimensions.

The existing evolution baseline already provides a first canonical semantic skeleton: **C1 TransferCell**. It combines a motion/settling path with vacuum-establishment semantics and crosses SemanticInput → Runtime → ActionIntent → Arbitration → Safety → dispatch → physical-effect evidence.

However, the baseline's example timings (including the illustrative 1500 ms vacuum-response example) are semantic examples, not deployment timing evidence.

The next RFC-011 uncertainty is therefore workload **parameterization**: populate C1 with evidence-backed physical duration envelopes, vendor-boundary latency, actual dependency/concurrency assumptions, required synchronous evidence, target Job boundaries, and deadline-bearing edges.

Repository audit confirms that current TransferCell `10ms / 50ms / 1000ms` values are logical-time semantics, Virtual Vendor intentionally has no physical-time model, and current vendor conformance already requires HIL/field evidence for observed latency/jitter claims. No accepted numeric target for UPH/takt/cycle/physical latency/jitter/deadline was found in the repository.

RN-002 therefore adds a mathematical value bound:

~~~text
C = BlockingControlTax

Maximum possible relative throughput gain
if all blocking Ganglion time vanished
    = C / (1 - C)
~~~

This is a ceiling on cycle-time optimization value, not an acceptance threshold and not a deadline guarantee.

Do not open deeper Runtime optimization research until target-relevant parameterization makes a cost category decision-bearing.


### RN-003 — C1 timing evidence qualification

RN-003 tests whether public/vendor timing examples can substitute for target-equipment timing data.

Conclusion:

> They cannot support deployment-representative C1 viability claims.

Public data remains useful for sensitivity framing only. Vendor evidence itself shows strong configuration dependence: vacuum response depends on product/configuration, pneumatic operation depends on stroke/load/pressure/flow, and axis motion/settling depends on path, dynamics, machine properties, load, and tuning.

RFC-011 therefore must not invent an "industry typical TransferCell" by averaging unrelated catalog values.

### RN-004 — minimum-evidence interval decision model

RN-004 shows that RFC-011 does not need precise distributions for every timing term before deciding what to investigate.

For Job throughput:

~~~text
T_req
    target Job critical-path limit

B ∈ [B_min, B_max]
    non-Ganglion critical-path time

G ∈ [G_min, G_max]
    Ganglion blocking critical-path time
~~~

Key decision cases:

~~~text
B_min > T_req
    → Runtime optimization cannot solve the cycle problem

B_max + G_max <= T_req
    → bounded Job-cycle evidence does not justify deeper Runtime optimization

current interval crosses T_req
    → refine only the uncertainty that can move the decision
~~~

For a deadline-bearing response edge:

~~~text
D
    required deadline

V ∈ [V_min, V_max]
    non-Ganglion/vendor-boundary contribution

G_edge ∈ [G_edge_min, G_edge_max]
    Ganglion synchronous contribution
~~~

If:

~~~text
V_min > D
~~~

then Runtime optimization cannot repair that response path.

The current RFC-011 evidence request is therefore minimal and target-specific:

~~~text
Job throughput:
    T_req
    B bounds
    G bounds

deadline-bearing edge:
    D
    V bounds
    G_edge bounds
~~~

Only when those bounds leave Ganglion decision-relevant should RFC-011 activate hotspot attribution, tail/jitter, GC/AOT, parallelism, provenance, or dedicated-host research.
