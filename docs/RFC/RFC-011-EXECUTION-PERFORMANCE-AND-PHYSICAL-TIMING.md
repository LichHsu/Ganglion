# RFC-011 — Execution Performance and Physical Timing

**Status:** Proposed  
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

## 5. Machine Throughput Connection

Ganglion performance should ultimately relate to equipment metrics such as cycle time, takt time, and units per hour.

Research a control-tax concept: Ganglion control overhead as a fraction of total machine cycle time, while accounting for physical work that can overlap computation.

## 6. Benchmark Corpus

A future versioned benchmark suite should include small sparse networks, medium production-like networks, large networks, high fanout, same-time bursts, deep zero-delay microstep chains, timer/watchdog-heavy workloads, ActionIntent/Safety bursts, hardware-frame ingress bursts, checkpoint/restore, reconciliation, causal/evidence-heavy execution, long steady-state soak, and overload/queue-pressure cases.

## 7. Metrics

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

## 8. Performance Profiles

Performance claims should bind to explicit environment identity: Ganglion version, artifact/workload identity, OS, CPU/architecture, memory, .NET/runtime version, JIT or Native AOT, GC configuration, process topology, observer/evidence configuration, and vendor simulation/real boundary.

Possible future profile names are intentionally not fixed yet.

## 9. .NET Runtime Research

Measure the current .NET implementation before any rewrite decision.

Research workstation versus server GC, background GC, latency modes, carefully bounded NoGCRegion use where justified, steady-state allocation reduction, Native AOT, JIT warmup, process-separation overhead, and other runtime settings that materially affect the workload.

Native AOT must not be assumed to solve steady-state control latency merely because it improves startup or memory.

## 10. Rust / Native Edge Research

Rust may be valuable for selected components when there is a measured reason: memory-safety needs, no-GC tail-latency requirements, embedded/no_std targets, hardware integration, harder real-time deployments, or FFI-boundary reduction.

Any alternative implementation must preserve Ganglion semantic contracts and pass black-box conformance against the deterministic reference implementation.

“Rust is faster” is not sufficient justification.

## 11. Allocation and Memory Discipline

Research zero or near-zero steady-state allocation, preallocated bounded structures, value-oriented layouts, contiguous state storage, and bounded queues where measurements justify the added complexity.

## 12. Observability / Evidence Cost

For causal provenance, immutable logging, hashing, snapshots, diagnostics, and observer fanout, measure synchronous work, bufferable work, memory/serialization/I/O cost, backpressure, and failure semantics.

Assurance must have an explicit performance budget.

## 13. Overload Semantics

When arrival rate exceeds sustainable capacity, behavior must be explicit.

Research bounded queues, stale-event detection, drop/coalesce eligibility, overload faults, admission control, priority, safe stop/degraded mode, and evidence of rejected/lost work.

Unbounded queue growth is not an acceptable default.

## 14. Parallelism

The current single-logical-thread engine remains the semantic reference.

Parallel execution is only worth pursuing if real workloads require it. Any parallel implementation must preserve the specified observable order and deterministic outputs or explicitly introduce a new semantics/version boundary.

## 15. Physical Timing Assurance

Ganglion must keep:

~~~text
Logical deadline
≠
Measured elapsed time
≠
Provable physical deadline
~~~

For hard physical deadlines, benchmarking is insufficient. Deployment-specific WCET, schedulability, OS/runtime, fieldbus, and hardware guarantees become part of the assurance case.

## 16. Performance Regression Governance

A future release process should be able to reject a behavior-preserving change if it breaks an approved workload envelope.

Research benchmark baselines, dedicated hardware runners, noise/error bands, absolute versus relative gates, soak-test gates, and release performance reports.

## 17. Key Research Questions

- What representative machine workloads should define the first benchmark corpus?
- Which latency and throughput dimensions matter most for targeted equipment classes?
- What is an acceptable control tax?
- How much overhead do current logs/evidence impose?
- Where are current Runtime hot spots?
- Does GC materially affect tail latency at realistic allocation rates?
- Does Native AOT improve the metrics Ganglion actually cares about?
- At what scale does the single logical thread become limiting?
- When, if ever, is a Rust/native implementation justified?
- Can activation validate capacity/profile compatibility?
- What happens safely under overload?

## 18. Must Preserve

- deterministic semantic outputs;
- scheduler ordering semantics;
- logical-time independence from wall-clock scheduling;
- Safety authority separation;
- restart recovery guarantees;
- evidence integrity;
- explicit distinction between measured performance and proven hard-real-time guarantees.

## 19. Non-goals

This RFC does not declare a universal latency target, claim hard real-time on general-purpose .NET hosts, mandate Rust, mandate Native AOT, mandate zero allocation everywhere, authorize parallel Runtime execution, or trade determinism/safety for benchmark numbers.

## 20. Cross-RFC Dependencies

- RFC-001 — causality/evidence overhead and deterministic parallel equivalence;
- RFC-003 — future capacity/performance contracts;
- RFC-004 — explorer throughput;
- RFC-005 — end-to-end physical-effect timing and overload behavior;
- RFC-006 — diagnostics overhead;
- RFC-007 — performance profile/evidence identity;
- RFC-008 — machine cycle/throughput requirements;
- RFC-010 — WCET, Rust/native deployment, runtime/toolchain assurance.

Related backlog ideas: IDEA-026, IDEA-031, IDEA-035, IDEA-036 through IDEA-049.

## 21. Promotion Criteria

Before any performance SDD:

- representative workloads are versioned;
- benchmark methodology is reproducible;
- latency/throughput/resource metrics are explicit;
- tail latency and long-run behavior are measured;
- observability/evidence cost is quantified;
- overload behavior is defined;
- environment identity is captured;
- reference semantic equivalence tests exist for optimized implementations;
- any hard-real-time claim is backed by deployment-specific timing evidence.

## 22. Current Recommendation

Treat execution performance as a foundational parallel research track.

First measure the current .NET reference implementation under production-like workloads. Optimize based on evidence. Consider alternative runtime/language targets only where measurements demonstrate a concrete gap.

## 23. Decision

Not decided.
