# Ganglion Research Handoff — 2026-09-20

## Purpose

This document is the continuity handoff for the post-M20 Ganglion definition/research phase.

It captures the current architecture direction, research governance, confirmed decisions, empirical findings, active branches/PRs, and the exact next unresolved task.

### Continuity rule

A new research conversation should treat the repository documents on `docs/research-framework` as the continuity source of truth, not prior chat memory.

Recommended read order:

~~~text
docs/RESEARCH_HANDOFF_2026-09-20.md
→ docs/RESEARCH.md
→ owning RFC
→ referenced RN evidence chain
→ docs/RESEARCH_BACKLOG.md only when a reopen/new-topic decision requires it
~~~

When a newer repository conclusion conflicts with an earlier chat summary, the repository conclusion wins.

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

The broad post-M20 collection pass is complete. Active research is now **convergence-by-decision**.

Post-M20 Research North Star:

> Can Ganglion become a practical equipment-control platform whose differentiating guarantees are operationally affordable?

Research lifecycle:

~~~text
Exploration
→ Decision framing
→ Convergence
→ Evidence / conclusion
→ Dormant / monitor
        ↓
explicit evidence-bearing reopen trigger
        └────────────→ Exploration
~~~

Conclusions are evidence-bounded rather than permanent. A concluded, deferred, rejected, or dormant topic may be reopened when new evidence, requirements, architecture/runtime changes, operational failures, cross-RFC contradictions, or an inadequate framing can plausibly change the prior decision.

Curiosity alone is not a reopening trigger. A new technology, another paper, a visible hotspot, or a possible microbenchmark improvement does not justify renewed exploration unless it can change the research decision.

When reopening, record:

1. prior conclusion;
2. explicit trigger;
3. invalidated assumption/evidence boundary;
4. new decision target;
5. minimum additional evidence.

The project has therefore moved from broad collection into **Convergence / Hypothesis Validation**.

Do not resume uncontrolled IDEA-number expansion unless genuinely new evidence requires it.

---

## 4. Active Documentation Research PR

Draft PR:

- PR #25 — `docs: establish research governance and split evolution RFCs`
- branch: `docs/research-framework`
- convergence baseline before this handoff refresh: `83b2537f0361dd932dcf8d501e2a01254208056b`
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
- current branch head after corrected E12 validation: `d2edb94ecd4b435e5a5deebd52088181fdd1ec2c`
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
- `026df7b1bf84382392595e1e810f070d8a025c27` — remove stale platform-tax benchmark calls and orphan types
- `d2edb94ecd4b435e5a5deebd52088181fdd1ec2c` — align E12 reported checksum with semantic checksum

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

## 10. E12 Status — COMPLETED

E12 compares equivalent prepared workloads across:

1. full cyclic recomputation;
2. dependency-aware incremental recomputation;
3. Ganglion event/SNN execution.

The first E12 implementation remains rejected because its timing boundaries were not equivalent.

The accepted corrected lineage is:

~~~text
b00efee663906bf1f7ace3c9bc87ebc9fce48ea1
    corrected setup-excluded design
    but stale MeasurePlatformTax calls caused compile failure

026df7b1bf84382392595e1e810f070d8a025c27
    removed stale platform-tax calls / orphan types

d2edb94ecd4b435e5a5deebd52088181fdd1ec2c
    aligned reported checksum with semantic checksum
~~~

Validation:

- CI run `35506844957` — **SUCCESS**
- Performance Characterization run `35506844974` — **SUCCESS**
- artifact: `ganglion-performance-35506844974`
- all three models, all seven model sizes: checksum `268468224`
- all E12 scenarios: `setupExcluded = 1`

Accepted corrected E12 medians:

| Model size | Full cyclic | Dependency-aware incremental | Ganglion |
| ---: | ---: | ---: | ---: |
| 64 | 11.7434 ms | 0.9115 ms | 74.6352 ms |
| 128 | 21.5475 ms | 0.9149 ms | 71.9978 ms |
| 256 | 44.2258 ms | 0.8955 ms | 73.0122 ms |
| 512 | 84.9083 ms | 0.9229 ms | 75.0903 ms |
| 1,024 | 169.0884 ms | 0.8974 ms | 77.0174 ms |
| 2,048 | 334.1669 ms | 0.8918 ms | 78.4678 ms |
| 4,096 | 473.7068 ms | 0.7658 ms | 57.2844 ms |

Ganglion processing allocation remained effectively constant:

~~~text
≈ 2831.997 B/update
~~~

Interpretation:

- full cyclic work grows with total model size;
- dependency-aware and Ganglion semantic recomputation counts stay tied to changed work;
- Ganglion preserves the sparse/incremental scaling shape;
- Ganglion remains roughly 75x–88x more expensive than the bare incremental lower bound in this run;
- the gap is platform tax, not evidence that SNN itself provides raw computational speed;
- hosted-runner/JIT effects remain visible, especially in the 4,096 case, so no precise crossover threshold is accepted.

RN-001 was updated with the corrected results and concluded on docs commit:

~~~text
c68f0539da02f15313c2370c746b61a07cd3e192
docs: conclude sparse event-driven research note
~~~

Dedicated-host replication is not required to close RN-001. It remains required before publishing stable physical-timing/SLO/crossover claims.

---

## 11. Current Research Conclusion

RN-001 status:

> **CONCLUDED — CONDITIONALLY SUPPORTED WITH EMPIRICAL CONFIRMATION**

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

RN-001 is complete and has explicit reopening conditions.

RFC-011 remains **Researching**, but its research direction is now converged.

Current project state:

~~~text
Post-M20 research mode:
    Convergence by decision

RN-001 sparse event-driven hypothesis:
    concluded — conditionally supported
    dormant unless an explicit reopen trigger appears

RFC-011 execution performance / physical timing:
    Deferred — awaiting target/deployment evidence
    research framing concluded
    deployment viability conclusion deferred

Runtime optimization implementation:
    not authorized
~~~

RFC-011 decision target:

> Given representative equipment workloads, determine whether Ganglion's synchronous control-path cost is small and predictable enough that machine-cycle / Job throughput is governed primarily by equipment/process constraints rather than by the control platform, while preserving deterministic semantics, Safety authority, required recovery/evidence guarantees, and C#/.NET maintainability.

RN-002 has now completed the first workload-framing step:

- `docs/RESEARCH_NOTES/RN-002-JOB-TIMING-ARCHETYPES-AND-CONTROL-TAX.md`
- commit `37e886e8fed00f536f816c4527a11d2a5d33858b`

Selected minimal timing basis:

~~~text
J1 — Discrete / Short-Cycle Control
J2 — Motion / Settling Control
J3 — Process / Dwell Control
+
Concurrency / Resource Contention as an overlay
~~~

Important limitation:

> These are timing-coverage archetypes, not yet representative deployment workloads.

RN-002 also separates reaction latency from Job-level blocking control tax so that a long physical dwell cannot hide a missed deadline-bearing control path.

The next research step is **parameterization**, not another Runtime hotspot benchmark:

~~~text
1. choose the archetype(s) relevant to Ganglion's target equipment
2. bind an evidence-backed operation/dependency graph
3. attach physical duration envelope(s)
4. mark each synchronous Ganglion control boundary
5. identify required synchronous evidence/recovery work
6. identify any deadline-bearing observation → action edges
7. record resource/concurrency assumptions
8. only then define the minimum measurement needed for RFC-011
~~~

Prefer evidence in this order:

~~~text
target-equipment traces / requirements
→ commissioning data
→ vendor/device timing specifications
→ representative engineering measurements
→ published domain evidence
→ synthetic sensitivity values only
~~~

The existing baseline has now been audited and provides the first canonical semantic skeleton:

~~~text
C1 — TransferCell
    primary timing shape: J2 Motion / Settling
    includes: J3-style Vacuum Establishment segment
~~~

Known semantic path:

~~~text
WaferDetected / WaferStable
+ ClampClosed
+ VacuumEstablished
+ AxisReady
→ TransferReady
→ Move
→ ActionIntent
→ Arbitration
→ Safety
→ Dispatch / Execution
→ AxisAtProcess
~~~

The baseline's example `1500ms` vacuum timing remains illustrative semantic material, **not** target-equipment timing evidence.

Repository-wide timing audit additionally confirmed:

- `examples/TransferCell.ganglion` uses `10ms / 50ms / 1000ms` as logical-time semantics, not measured equipment timing;
- Virtual Vendor intentionally has no wall-clock/hardware-latency model;
- existing vendor conformance requires HIL/field evidence for real latency/jitter claims;
- no accepted numeric UPH/takt/cycle/physical-latency/jitter/deadline target is currently recorded.

RN-002 also establishes:

~~~text
C = BlockingControlTax

maximum possible relative throughput gain
if all blocking Ganglion time vanished
    = C / (1 - C)
~~~

This is an optimization-value upper bound only. Reaction-path deadline viability remains a separate axis.

RN-003 has now tested whether generic public/vendor timing can fill the C1 evidence gap.

Conclusion:

> Public/vendor timing is useful for sensitivity framing, but cannot substitute for target-equipment timing evidence.

Examples reviewed include SMC vacuum/pneumatic data and Beckhoff motion/settling documentation. These show material dependence on product family, stroke/path, load, pressure/flow, dynamics, machine properties, and tuning. Do not create an "industry typical TransferCell" and treat it as representative.

RN-004 then reduces the target-data request further through conservative interval reasoning.

For Job throughput:

~~~text
T_req
B_min / B_max
G_min / G_max
~~~

For each deadline-bearing reaction edge:

~~~text
D
V_min / V_max
G_edge_min / G_edge_max
~~~

Decision rules include:

~~~text
B_min > T_req
    → Runtime optimization cannot solve the Job-cycle problem

B_max + G_max <= T_req
    → bounded cycle evidence does not justify deeper Runtime optimization

V_min > D
    → Runtime optimization cannot repair the reaction deadline

interval crosses requirement
    → refine only the uncertainty capable of changing the decision
~~~

The immediate RFC-011 evidence gap is therefore no longer workload invention. It is **target-specific C1 bounds / requirements**:

- physical duration envelopes;
- vendor ingress/egress latency;
- Job start/completion boundary;
- actual dependency/concurrency assumptions;
- required synchronous evidence;
- deadline-bearing reaction edges;
- target throughput/cycle context.

Because the project does not yet have target hardware/deployment evidence and the end-to-end product path is still under development, RFC-011's next evidence phase is now formally **deferred**.

Reopen triggers are explicit:

- target equipment/deployment selected;
- cycle/takt/throughput requirement available;
- deadline-bearing observation → action requirement available;
- end-to-end ingress → Runtime → ActionIntent → arbitration → Safety → dispatch path complete enough for elapsed measurement;
- real/representative vendor timing becomes available;
- HIL, commissioning, or production traces become available;
- performance otherwise becomes a project decision blocker.

On reopening, resume from RN-004's minimum-evidence bounds. Do not restart broad performance exploration.

A new performance experiment should be deferred unless it can state which RFC-011 decision it may change.

Contingent topics such as queue/provenance optimization, GC/AOT profiles, deterministic parallelism, exact tail-latency targets, dedicated-host crossover measurements, or Job scheduling remain available but inactive by default until representative Job evidence makes them decision-bearing.

Research-governance/convergence commits in this pass:

~~~text
3570a655d17e11e041b4a66abb496dca6ecb0d2c
    add reversible research convergence governance

3af6f948fe6421162b1d51ee9fc7f4e287128d6a
    define RN-001 reopening conditions

ba70104b73f9eabb016af80e90c7a9ce2462e327
    converge RFC-011 research decision

f33f5688f5ca2849a9e02444610165bec2c9a1ac
    define post-M20 research north star

83b2537f0361dd932dcf8d501e2a01254208056b
    align backlog with convergence governance

37e886e8fed00f536f816c4527a11d2a5d33858b
    define Job timing archetypes and control tax

fcec477a94204647ee29eaf93445be34e81d1e7a
    audit TransferCell as canonical Job skeleton

518c0d97ad98bc2398f40dd126932019d7afae62
    audit existing timing evidence for RFC-011

b625d2e9092a364bcb895f658d9a6a878280573b
    bound control-tax optimization value

7cec50b471a96406fb352605d88db4c91a525bda
    conclude Job timing sensitivity model

80497f962ae73f4567109fbc9aa2b843701a3577
    qualify C1 timing evidence sources

c285c08b5c44e9093726b80f43e8b7899ad6cfee
    define minimum-evidence timing decision model

e3244673e41de5c5a820c82627af46f1c91a103b
    defer RFC-011 pending deployment evidence

59710d6ab878321d483ea29a637b5706e0ccff48
    mark performance research prerequisite-deferred
~~~

This conversation remains research-only. Do not move into SDD, Acceptance, or implementation.

C#/.NET remains the single implementation stack. Rust / second-language research remains closed unless a documented reopen trigger changes the existing maintainability decision.


---

## 15. RFC-001 Causal Execution Research Closure — 2026-09-21

RFC-001 has completed its first converged research cycle.

Current state:

~~~text
RFC-001 Causal Execution Model:
    Accepted — base execution-provenance direction

Implementation:
    not authorized

SDD / Acceptance:
    not started in this research conversation
~~~

Evidence chain:

~~~text
RN-005
    execution provenance / causal semantics boundary

RN-006
    query-semantic evidence parity

RN-007
    typed provenance vocabulary / identity scope

RN-008
    WHY(ActionIntent) completeness / evidence frontier

RN-009
    SemanticIngress provenance root

RN-010
    RFC-001 closure assessment
~~~

Accepted semantic boundary:

~~~text
Execution Provenance
≠ Derived Explanation
≠ Actual Causality
≠ Controller Knowledge
~~~

Canonical first query:

~~~text
WHY(ActionIntent)
Scope = S1 SemanticIngress
~~~

Minimum positive provenance:

~~~text
Ingress evidence/value
    admitted-from
Runtime RootSpike
    retained-contributor-of
Generated Spike(s)
    projected-as
ActionIntent
~~~

Key findings:

- existing CauseSequence / SpikeCausalityRecord semantics are deterministic execution provenance, not actual-cause proof;
- chronology and CorrelationSequence are not causal relations;
- exact graph/storage parity is unnecessary; query-semantic parity plus explicit evidence frontier is required;
- deterministic semantic identity is distinct from evidence-record identity and global run identity;
- SemanticInput does not need a new occurrence-ID domain for base S1 semantics; root Spike.Sequence can identify the admitted Runtime occurrence;
- immutable log schema v1 cannot currently guarantee Complete(S1) because full multi-input Runtime provenance and ingress→root-spike linkage are not directly recorded;
- this evidence-format gap is a future versioned design input, not authorization for a schema patch.

Explicitly deferred from RFC-001 base semantics:

~~~text
WHY-NOT / blocker semantics
    → RFC-006

physical-effect truth / evidence authority
    → RFC-005

Evidence Bundle / retention profile / offline realization
    → RFC-007

UI / Causal Twin
    → RFC-009

actual-cause / counterfactual responsibility
    → dormant until explicit decision target
~~~

Next P0 research after RFC-001 is the WHY / WHY-NOT diagnostic layer represented by RFC-006, unless research governance chooses another decision-bearing dependency first.


---

## 16. RFC-006 WHY-NOT Research Start — 2026-09-21

RFC-006 is now **Researching** in Convergence mode.

RN-011:

- `docs/RESEARCH_NOTES/RN-011-WHY-NOT-SUBJECT-AND-BLOCKER-SEMANTICS.md`

First conclusion:

~~~text
WHY-NOT
    ≠ reverse traversal from a nonexistent event

WHY-NOT
    = expected subject/progression
      + closed evaluation boundary
      + typed failed progression/derivation
      or explicit evidence frontier
~~~

Two diagnostic classes are now separated:

~~~text
WN-P
    known occurrence failed to progress

WN-G
    expected occurrence was not generated
~~~

The first canonical negative query is:

~~~text
WHY-NOT-DISPATCHED(ActionIntentId)
~~~

because ActionIntent already has deterministic identity and existing control evidence can distinguish arbitration rejection, Safety denial, dispatch/fault progression, and evidence gaps.

Immutable log v1 can strongly explain arbitration rejection and Safety denial, but intent-specific fault attribution can be partial because the LocalHost FaultRaised projection does not retain LifecycleControlFault.IntentId.

WN-G remains the next active uncertainty. Runtime has failed-evaluation information, but immutable log v1 does not retain NeuronEvaluationRecord non-emission evidence.

Do not start causal diff, counterfactual execution, diagnostic UI, or log/schema implementation from this result.


---

## 17. RFC-006 Generation-Absence Research — 2026-09-21

RN-012:

- `docs/RESEARCH_NOTES/RN-012-GENERATION-ABSENCE-FAILED-DERIVATION-WITNESS.md`

WN-G is now bounded as:

~~~text
candidate derivation
+
closed boundary
+
emission status
+
decision-sufficient failed-derivation witness
+
coverage/evidence-completeness proof
~~~

Runtime-level diagnostic classes now include:

~~~text
Produced
NotYet
EvaluatedNoEmission
SuppressedByRefractory
TemporalAttemptSuperseded
RuntimeFaulted
NoObservedDerivationAttempt (only with coverage)
Partial / Unavailable
Invalid / Contradictory
~~~

Important limitation:

> "Missing prerequisite" is not a safe Runtime-level conclusion merely because one incoming event is absent.

Named prerequisite explanations require explicit higher-level dependency semantics from authoring/equipment/contract research.

Current live Runtime/snapshot retains enough raw information for many WN-G distinctions. Immutable log v1 does not retain non-emitting NeuronEvaluationRecord evidence and therefore cannot generally provide exact frozen-log WN-G.

Full evaluation-history retention is not a semantic requirement. A future evidence representation may instead be replay-complete or preserve a semantically lossless failed-derivation summary plus coverage. No representation is selected here.

Next RFC-006 uncertainty:

~~~text
FirstDivergence / causal diff alignment
~~~

Counterfactual WHAT-IF remains deferred.


---

## 18. RFC-006 FirstDivergence Alignment — 2026-09-21

RN-013:

- `docs/RESEARCH_NOTES/RN-013-DETERMINISTIC-RUN-ALIGNMENT-AND-FIRST-DIVERGENCE.md`

Canonical causal diff is now restricted to replay-comparable runs.

Comparison classes:

~~~text
C0 — replay-equivalent
    same compatible initial state
    same ordered external-operation journal
    → exact deterministic correspondence expected

C1 — shared prefix
    same initial state + same external-operation prefix
    then external histories differ
    → first changed external operation is root divergence

C2 — model-relative
    scenario/artifact histories structurally differ
    → explicit alignment policy required
    → no universal canonical FirstDivergence
~~~

Important identity rule:

~~~text
ExecutionLogRecord.Sequence / record hash / TraceIndex
    = evidence identity/order

Spike.Sequence / ActionIntentId / other deterministic semantic IDs
    = scoped semantic identity

neither class is a universal cross-scenario alignment key
~~~

For C0, scoped semantic IDs should reproduce exactly.

For C1/C2, correspondence must be established before ID inequality is interpreted.

Evidence-only divergence must remain distinguishable from behavioral divergence.

The existing Ganglion.Determinism harness remains an exact repeatability gate; RN-013 does not redefine it as a general causal-diff engine.

Next task:

~~~text
RFC-006 closure assessment
~~~

Do not automatically open broad counterfactual WHAT-IF research unless the closure assessment shows it is required for the first Engineering Diagnostics conclusion.


---

## 19. RFC-006 Engineering Diagnostics Research Closure — 2026-09-21

RFC-006 has completed its first converged research cycle.

Current state:

~~~text
RFC-006 Engineering Diagnostics Model:
    Accepted — first diagnostics semantic direction

Implementation:
    not authorized

SDD / Acceptance:
    not started in this research conversation
~~~

Evidence chain:

~~~text
RN-011
    WHY-NOT subject / blocker semantics

RN-012
    generation-absence failed-derivation witnesses

RN-013
    deterministic run alignment / FirstDivergence

RN-014
    RFC-006 closure assessment
~~~

Accepted first-layer diagnostic semantics:

~~~text
WHY(ActionIntent)
    → RFC-001 positive execution provenance

WHY-NOT-DISPATCHED(ActionIntentId)
    → known-occurrence progression failure

WHY-NOT-EMITTED(target, boundary)
    → candidate derivation
      + closed boundary
      + failed-derivation witness
      + coverage

FirstDivergence
    → canonical for replay-comparable C0/C1 runs
~~~

Evidence incompleteness remains explicit:

~~~text
Complete
Partial(frontier)
Unavailable
Invalid / Contradictory
~~~

Known design inputs:

- immutable log v1 is incomplete for full S1 WHY;
- immutable log v1 is incomplete for general exact WN-G;
- some frozen pre-dispatch faults lack intent-specific linkage;
- arbitrary cross-artifact causal diff requires a future semantic correspondence model.

Counterfactual WHAT-IF remains dormant because it is not required for the first Engineering Diagnostics research conclusion.

Next P0 research after RFC-006 is the Equipment Semantic Model represented by RFC-002, unless a documented dependency/reopen trigger changes priority.


---

## 20. RFC-002 Equipment Semantic Research Start — 2026-09-21

RFC-002 is now **Researching** in Convergence mode.

RN-015:

- `docs/RESEARCH_NOTES/RN-015-EQUIPMENT-ROLE-ASSET-AND-OBSERVED-STATE-BOUNDARY.md`

First conclusion:

~~~text
Equipment Role
    != Physical Asset

Observed / Controller-Known State
    != Physical Truth

Requested Operation
    != Confirmed Effect

Semantic identity
    != vendor / hardware address identity
~~~

The first canonical RFC-002 Equipment object is therefore a stable logical control role.

Examples:

~~~text
TransferAxis
Clamp
ChuckVacuum
WaferSensor
TransferStation
~~~

A compatible physical asset may be replaced without automatically redefining the logical role.

The existing repository already supports this direction:

- HardwareSignalId is explicitly separate from SemanticInputBindingId / NeuronId;
- SemanticInput preserves ObservationQuality rather than collapsing Unknown/Bad into false;
- ActionIntent expresses requested control action;
- Safety authorization remains independent;
- ActionOutcome / future physical-effect evidence remains distinct from command.

The bare term `State` is intentionally not accepted as one universal mutable truth. Definition state, observed state, derived controller state, requested state, outcome/effect evidence, and physical truth must remain distinguishable.

This also supplies the higher-level semantic boundary needed by RFC-006: a domain WHY-NOT such as "ClampClosed was missing" is only valid when RFC-002 explicitly defines ClampClosed as a required semantic dependency; Runtime topology alone is insufficient.

Next RFC-002 question:

~~~text
What is the minimum Equipment Role vocabulary
needed to express TransferCell without exposing
low-level neurons for ordinary logic?
~~~

Test only:

~~~text
Equipment / Module
Device or Resource Role
Observation
Capability / Operation
Condition / Derived State
Parameter
~~~

Do not design full ontology, source syntax, Equipment IR, asset-management schema, UI metadata, vendor bindings, or implementation yet.


---

## 21. RFC-002 Minimum Equipment Vocabulary — 2026-09-21

RN-016:

- `docs/RESEARCH_NOTES/RN-016-MINIMUM-EQUIPMENT-VOCABULARY-FOR-TRANSFERCELL.md`

The original RFC-002 vocabulary has been reduced.

Required first-layer primitives:

~~~text
EquipmentRole
Observation
Condition
Operation
~~~

Required semantic relations:

~~~text
contains
observes
derives-from
requires
targets
composes
~~~

Not independent primitives yet:

~~~text
Module / Station
Device
Signal
State
Capability
Parameter
Binding
ResourceRole
~~~

Key findings:

- one role concept plus containment is sufficient until Module/Station/Device introduces distinct semantics;
- Observation is the equipment-facing admitted-evidence concept; hardware Signal identity stays below the semantic boundary;
- Condition covers deterministic derived facts including temporal/memory/evidence-integration semantics;
- Operation is the equipment-facing requested behavior and remains distinct from ActionIntent authorization and physical effect;
- `StartTransfer` is more precisely an invocation/request of Operation `Transfer`, not a physical observation;
- Capability is currently derivable from a Role's declared Operations;
- behavior-changing parameter values are semantic definition content, but a standalone Parameter entity is not yet required;
- generic Equipment.State is intentionally avoided;
- explicit `requires` dependencies are what allow RFC-006 to later say a named domain prerequisite was missing.

Current TransferCell can be described semantically using Role/Observation/Condition/Operation without exposing neuron topology as the ordinary engineering vocabulary. Detailed operation sequencing/deadline/failure contracts remain primarily RFC-003 territory.

Next RFC-002 question:

~~~text
Must EquipmentRole / Observation / Condition / Operation
survive lowering as canonical compiled semantic identities,
or is source-map-only provenance sufficient?
~~~

Do not design serialization/schema fields before this identity requirement is resolved.


---

## 22. RFC-002 Canonical Equipment Identity — 2026-09-21

RN-017:

- `docs/RESEARCH_NOTES/RN-017-CANONICAL-EQUIPMENT-IDENTITY-VS-SOURCE-MAP.md`

Source-map-only Equipment semantics are rejected.

Current compiler identity facts:

~~~text
ArtifactVersion
    hashes executable network + sensory/action bindings
    does not hash SymbolMap

ArtifactFileDigest
    hashes exact serialized artifact bytes
    therefore includes SymbolMap bytes

SymbolMap
    contains source symbol/path/span
    + generated definition mapping
~~~

This creates an important distinction:

~~~text
ArtifactFileDigest
    = exact byte identity
    = too sensitive to cosmetic source-path/span changes

SymbolMap
    = provenance/display mapping
    = does not preserve Equipment semantic relations

Canonical Equipment identity
    = durable semantic subjects + relations
    = must survive lowering independently of cosmetic source location
~~~

The canonical Equipment projection must preserve at least:

~~~text
EquipmentRole / Observation / Condition / Operation IDs
contains / derives-from / requires / targets / composes
behavior-changing definition values
mapping to generated execution/binding identities where applicable
~~~

This does not require Runtime-native Equipment objects and does not create a second execution engine.

The concrete representation remains open:

~~~text
extend an existing semantic hash domain
or
introduce an explicitly deployment-bound Equipment semantic version
~~~

No representation is selected here.

Next RFC-002 question:

~~~text
parameter-versus-definition identity
~~~

Determine which TransferCell values redefine Equipment semantics and which belong to deployment/configuration identity.


---

## 23. RFC-002 Definition / Configuration Identity — 2026-09-21

RN-018:

- `docs/RESEARCH_NOTES/RN-018-EQUIPMENT-DEFINITION-CONFIGURATION-AND-INVOCATION-IDENTITY.md`

Equipment value identity is now split into four conceptual layers:

~~~text
I1 — Equipment Definition
    stable Role / Observation / Condition / Operation meaning
    semantic relations / signatures / invariant definition content

I2 — Bound Semantic Configuration
    explicitly configurable values that still affect deterministic behavior

I3 — Deployment Binding
    vendor / physical asset / channel / HardwareSignalId mapping

I4 — Invocation / Execution Context
    one operation argument / job / admitted runtime value
~~~

Key rule:

> Every value that can change deterministic control results must be fixed for the interval where it applies and bound to evidence through an appropriate identity, but only I1 changes redefine the Equipment model.

TransferCell examples:

~~~text
debounce 50 ms
watchdog 1000 ms
sequence delay 10 ms
    I1 if invariant
    I2 if explicitly configurable

threshold / leak
    not automatically Equipment parameters
    if compiler-lowering details, remain executable-lowering identity
    if explicitly exposed as semantic tuning, declaration is I1 and binding is I2

MoveTo(location)
    operation signature / allowed location domain = I1
    MoveTo(Process) for one request = I4

priority
    behavior-changing and must be tracked
    normally I1 declaration + I2 binding if configurable

vendor / hardware address / physical asset assignment
    I3 by default
~~~

This preserves current Ganglion versioning discipline while allowing future recipe/job/configuration values without treating every value change as a new Equipment definition.

ISA-88's separation of equipment/control structure from parameterized recipe instances is consistent with this boundary, but Ganglion is not adopting an ISA-88 recipe model.

Next RFC-002 question:

~~~text
minimum deterministic lowering contract
from canonical Equipment semantics
to existing Network / SensoryBinding / ActionBinding identities
~~~

Do not design compiler schema or runtime tuning APIs yet.


---

## 24. RFC-002 Deterministic Lowering Contract — 2026-09-21

RN-019:

- `docs/RESEARCH_NOTES/RN-019-MINIMUM-DETERMINISTIC-EQUIPMENT-LOWERING-CONTRACT.md`

The Equipment lowering contract is now defined as semantic preservation plus explicit projection, not permanent graph-shape equivalence.

Required invariants:

~~~text
L1 deterministic lowering
L2 Equipment-level observable semantic preservation
L3 many-to-many Equipment↔generated projection allowed
L4 bidirectional diagnostic correspondence
L5 no hidden second Equipment interpreter
L6 compiler/lowering version binding
L7 optimization preserves semantic + evidence projection
L8 explicit evidence frontiers
~~~

Primitive projection boundary:

~~~text
EquipmentRole
    canonical identity / ownership
    no dedicated Runtime node required

Observation
    ↔ SemanticInput / sensory admission
    ↔ generated source identity where applicable

Condition
    ↔ designated executable satisfaction/occurrence projection
    may lower to multiple generated definitions

leaf physical Operation
    ↔ ActionBinding
    ↔ ActionIntent

composite Operation
    stable canonical identity + projection hooks
    detailed ordering/completion/deadline/failure semantics remain RFC-003
~~~

Canonical semantic relations such as `contains / requires / targets / composes` do not need one-to-one Runtime edges and must not be reconstructed from generated topology.

Future compiler optimization may change generated graph structure if Equipment observable behavior, canonical identity, Safety/authority boundaries, and accepted diagnostic/evidence projection remain preserved.

Next RFC-002 task:

~~~text
closure assessment
~~~

Determine whether RFC-002 itself can close at semantic level or whether the "complete Transfer Cell" promotion criterion is explicitly dependent on RFC-003 Operation/Contract semantics.


---

## 25. RFC-002 Equipment Semantic Research Closure — 2026-09-21

RFC-002 has completed its first converged research cycle.

Current state:

~~~text
RFC-002 Equipment Semantic Model:
    Accepted — first semantic-foundation direction

Implementation:
    not authorized

SDD / Acceptance:
    not started in this research conversation
~~~

Evidence chain:

~~~text
RN-015
    Equipment Role / Physical Asset / observed-state boundary

RN-016
    minimum vocabulary for TransferCell

RN-017
    canonical Equipment identity versus source-map provenance

RN-018
    Equipment Definition / Semantic Configuration /
    Deployment Binding / Invocation identity

RN-019
    deterministic semantic-preserving lowering contract

RN-020
    RFC-002 closure assessment
~~~

Accepted first-layer model:

~~~text
EquipmentRole
Observation
Condition
Operation

contains
observes
derives-from
requires
targets
composes
~~~

Accepted identity scopes:

~~~text
I1 Equipment Definition
I2 Bound Semantic Configuration
I3 Deployment Binding
I4 Invocation / Execution Context
~~~

Accepted compilation boundary:

~~~text
Canonical Equipment Semantics
    -> deterministic semantic-preserving lowering
    -> existing Network / SensoryBinding / ActionBinding execution

plus explicit Equipment <-> executable <-> source provenance
~~~

The TransferCell criterion is satisfied for Equipment vocabulary, identity, dependency, lowering, and diagnosability without requiring ordinary engineers to author neuron topology.

The remaining end-to-end statements:

~~~text
Close Clamp
-> wait for ClampClosed
-> Enable Vacuum
-> require VacuumEstablished within 1500 ms
-> MoveTo(Process)
~~~

require ordering, wait-until, completion, deadline, and failure-progression semantics.

Those are explicit RFC-003 Control Contract dependencies, not a reason to expand RFC-002.

Next P0 research:

~~~text
RFC-003 Control Contract Model
~~~

First narrow decision target:

~~~text
What is the minimum contract semantics required to express

Close Clamp
-> wait for ClampClosed
-> Enable Vacuum
-> require VacuumEstablished within 1500 ms
-> MoveTo(Process)

over RFC-002 Equipment identities without creating a second
execution engine or weakening Safety authority?
~~~

Do not begin with a broad temporal-logic operator survey.


---

## 26. RFC-003 Procedure / Control Contract Boundary — 2026-09-21

RFC-003 is now **Researching** in Convergence mode.

RN-021:

- `docs/RESEARCH_NOTES/RN-021-PROCEDURE-VS-CONTROL-CONTRACT-SEMANTICS.md`

First conclusion:

~~~text
Procedure Progression
    causal
    requests Operations
    waits on Conditions
    determines later progression
    lowers to existing executable Ganglion semantics

Control Contract
    observational
    states obligations over Equipment/execution evidence
    does not emit Operations
    does not authorize physical actions
    remains independently checkable
~~~

A one-layer object that both drives execution and independently verifies it is rejected.

Reason:

- if it remains M19-style execution-blind, it cannot drive the procedure;
- if ordinary execution consumes the verifier contract, M19 black-box independence is lost.

Both layers consume the same canonical RFC-002 subjects:

~~~text
Operation Clamp.Close
Condition ClampClosed
Operation ChuckVacuum.Enable
Condition VacuumEstablished
Operation TransferAxis.MoveTo(location)
~~~

The same temporal phrase may appear in both layers with different authority.

Example:

~~~text
Procedure:
    await VacuumEstablished within 1500 ms
    -> affects progression

Contract:
    after Vacuum.Enable,
    VacuumEstablished must occur within 1500 ms
    -> observation/conformance only
~~~

Safety remains independent:

~~~text
Operation request
!= authorization
!= dispatch
!= physical completion
~~~

Current minimal Procedure concepts justified by the TransferCell target:

~~~text
invoke
await
ordered progression
bounded await
terminal progression result
instance/correlation scope
~~~

No loops, broad branching, concurrency, compensation, or general scripting are justified yet.

Next RFC-003 question:

~~~text
For Enable Vacuum -> VacuumEstablished within 1500 ms:

1. what exact event starts the deadline?
2. what evidence closes it successfully?
3. how are arbitration rejection, Safety denial,
   dispatch failure/no-dispatch, Unknown/stale observation,
   and ordinary timeout classified?
4. which results belong to Procedure progression
   versus independent Contract findings?
~~~

Do not begin broad temporal-operator research until this boundary is resolved.


---

## 27. RFC-003 Dispatch-Anchored Deadline Semantics — 2026-09-21

RN-022:

- `docs/RESEARCH_NOTES/RN-022-DISPATCH-ANCHORED-RESPONSE-DEADLINE-SEMANTICS.md`

First canonical physical-response obligation:

~~~text
anchor:
    validated ActionDispatched

target:
    declared RFC-002 Condition satisfied

deadline:
    D in Ganglion logical time
~~~

Why dispatch:

~~~text
ActionIntent / Arbitration / Safety
    are pre-dispatch authority stages

ActionDispatched
    proves the authorized command reached
    the external execution boundary

Accepted / Started
    occur later and would exclude
    external acceptance/start latency
~~~

Success is Equipment Condition satisfaction, not ActionOutcome.Completed unless an explicit Equipment semantic mapping says otherwise.

Classification:

~~~text
Arbitration rejected
    Procedure: OperationRejected
    dispatch-response Contract: NotTriggered

Safety denied
    Procedure: OperationDenied
    dispatch-response Contract: NotTriggered

Dispatch fault / ambiguous boundary
    Procedure: DispatchFault / Indeterminate
    Contract: Partial / Unavailable

ActionDispatched
    bounded wait / obligation opens

Outcome Accepted / Started / Completed only
    does not close Condition wait

Outcome Failed / Cancelled
    Procedure may terminate early
    pure dispatch->Condition Contract remains open
    unless lifecycle failure is explicitly a violation predicate

Condition satisfied before deadline
    Procedure progresses
    Contract Satisfied

No Condition satisfaction by deadline
    true DeadlineExpired / ViolatedDeadline
~~~

Explicit Unknown/Bad/stale semantic evidence is distinct from evidence missing from the retained surface.

~~~text
semantic Unknown
    known evidence state; does not satisfy Condition

evidence gap
    Partial / Unavailable
    never guessed as violation from absence alone
~~~

The canonical D is logical time. Physical wall-clock response guarantees require a trusted physical-time mapping/evidence boundary and are not created by RFC-003 wording alone.

Next RFC-003 question:

~~~text
minimum Condition truth / validity semantics:
Satisfied / Unsatisfied / Unknown,
freshness / staleness,
level versus event conditions
~~~


---

## 28. RFC-003 Level Condition Truth / Validity Semantics — 2026-09-21

RN-023:

- `docs/RESEARCH_NOTES/RN-023-LEVEL-CONDITION-TRUTH-PERSISTENCE-AND-VALIDITY.md`

User-selected TransferCell semantics are now explicit:

~~~text
ClampClosed true five seconds ago
+ no new data
    -> remains Satisfied

sensor reports Unknown
    -> Unknown / unresolved

ClampClosed
    -> persistent level Condition
~~~

Canonical first truth domain:

~~~text
Satisfied
Unsatisfied
Unknown
~~~

Rules:

~~~text
Good + true
    -> Satisfied

Good + false
    -> Unsatisfied

Unknown / Bad
    -> Unknown

no new evidence
    -> retain current level
~~~

There is no implicit time decay.

~~~text
elapsed time alone
    != stale
~~~

Freshness/max-age semantics must be explicit. When explicit validity expires:

~~~text
Condition -> Unknown
~~~

because lost freshness removes knowledge; it does not prove the physical opposite.

Connection generation/reconciliation is a validity epoch boundary:

~~~text
within established generation:
    no new data -> retain

new generation:
    previous-generation level is not new-generation evidence
    authoritative reconciliation establishes the new level
~~~

`await C` for a level Condition evaluates current valid truth:

~~~text
Satisfied
    -> immediate progress

Unsatisfied
    -> wait

Unknown
    -> wait unresolved
~~~

Occurrence Conditions are separate:

~~~text
event occurrence
    exists at a logical boundary
    does not remain true forever
    needs after/since/within scope
~~~

This distinction prevents old WaferDetected-like events from behaving like persistent state.

Safety may impose stricter freshness than ordinary Procedure logic; RFC-003 level persistence does not weaken independent Safety authority.

Next RFC-003 question:

~~~text
obligation / correlation instance identity

ProcedureInstance
-> OperationInvocation
-> ActionExecution
-> related Condition evidence
~~~

The goal is to prevent repeated/overlapping operations from satisfying each other's `within`, `before`, or WHY-NOT obligations.

---

## 29. RFC-003 Procedure / Operation / Obligation Instance Identity — 2026-09-21

RN-024:

- `docs/RESEARCH_NOTES/RN-024-PROCEDURE-OPERATION-AND-OBLIGATION-INSTANCE-IDENTITY.md`

`CorrelationSequence` is explicitly rejected as canonical Procedure/Operation instance identity.

Current identity chain:

~~~text
ProcedureDefinition
    -> ProcedureInstance

Operation definition
    -> OperationInvocation scoped by ProcedureInstance

leaf OperationInvocation
    -> explicit projection to ActionIntent

validated dispatch
    -> ActionExecutionId

ObligationInstance
    -> obligation definition + exact trigger occurrence
~~~

Reasons CorrelationSequence is insufficient:

- one root may fan out into multiple semantic occurrences;
- multiple Operations in one Procedure may share one broad correlation context;
- the same Operation may repeat within one Procedure;
- callers may supply/reuse correlation values;
- RFC-001 already separates semantic identity from correlation tokens.

Persistent level Conditions remain shared controller-known state.

~~~text
VacuumEstablished = Satisfied

two plain await/response obligations are open
    -> both may legitimately observe the same Satisfied level
~~~

This is not mis-correlation under RN-023 level semantics.

A stronger requirement such as:

~~~text
VacuumEstablished transition caused by this Enable invocation
~~~

requires explicit occurrence/effect correlation to OperationInvocation or ActionExecution evidence. It must not be inferred from proximity, names, topology, or CorrelationSequence.

Future offline evidence must preserve or reconstruct:

~~~text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecution
-> obligation trigger/result
~~~

Current ExecutionLogSchemaVersion 1 has lower action identities/correlation but no RFC-003 high-level occurrence identity; this is a future evidence/design input.

Next RFC-003 question:

~~~text
derive the minimum temporal operator set
from five real equipment properties
rather than from a broad temporal-logic catalog
~~~

---

## 30. RFC-003 Minimum Temporal Operator Basis — 2026-09-21

RN-025:

- `docs/RESEARCH_NOTES/RN-025-MINIMUM-TEMPORAL-OPERATOR-BASIS.md`

Five concrete equipment properties were used to derive the first Contract basis:

~~~text
P1 ClampClosed required before Vacuum.Enable
P2 VacuumEstablished within 1500 ms after Vacuum dispatch
P3 no MoveTo while DoorOpen
P4 no more than one active TransferAxis execution
P5 after ServoFault, no MoveTo until RecoveryEstablished
~~~

Accepted first operator basis:

~~~text
RequireAt
ResponseWithin
ForbidWhile
MaxOpen
ForbidUntil
~~~

Mapping:

~~~text
P1 -> RequireAt(Vacuum.Enable, ClampClosed)
P2 -> ResponseWithin(Vacuum dispatch, VacuumEstablished, 1500 ms)
P3 -> ForbidWhile(DoorOpen, MoveTo)
P4 -> MaxOpen(Axis dispatch, Axis terminal, ExecutionId, 1)
P5 -> ForbidUntil(ServoFault, RecoveryEstablished, MoveTo)
~~~

M19 compatibility:

~~~text
RequireAt
    not equivalent to Before

ResponseWithin
    not generally equivalent to EventuallyAfter
    for persistent level Conditions

ForbidWhile
    no direct M19 v1 equivalent

MaxOpen
    semantic shape reusable

ForbidUntil
    no direct M19 v1 equivalent
~~~

Reason:

- M19 `Before` checks prior occurrence, not current persistent Condition truth;
- M19 `EventuallyAfter` requires a later target occurrence, while RN-023 allows a level Condition already Satisfied at the trigger boundary;
- Equipment contracts require Condition/instance/interval semantics above raw record matching.

First-layer Procedure primitives remain:

~~~text
invoke
await
ordered progression
bounded await
terminal result
instance scope
~~~

Procedure, offline Contract verification, and bounded exploration share the semantic kernel but not execution authority.

Broad `always / eventually / unless / arbitrary temporal expressions / general LTL/CTL` vocabulary remains unjustified.

Next RFC-003 task:

~~~text
closure assessment against promotion criteria
~~~

---

## 31. RFC-003 Control Contract Research Closure — 2026-09-21

RFC-003 has completed its first converged research cycle.

Current state:

~~~text
RFC-003 Control Contract Model:
    Accepted — first semantic direction

Implementation:
    not authorized

SDD / Acceptance:
    not started in this research conversation
~~~

Evidence chain:

~~~text
RN-021
    Procedure progression vs observational Contract authority

RN-022
    dispatch-anchored bounded response

RN-023
    three-valued persistent level Condition semantics

RN-024
    Procedure / Operation / obligation instance identity

RN-025
    minimum five-operator Contract basis

RN-026
    RFC-003 closure assessment
~~~

Accepted authority model:

~~~text
one shared semantic kernel
    +
Procedure
    causal
    lowers to existing execution semantics
    +
Control Contract
    observational
    independently verifiable
~~~

Accepted Contract basis:

~~~text
RequireAt
ResponseWithin
ForbidWhile
MaxOpen
ForbidUntil
~~~

Accepted Procedure basis:

~~~text
invoke
await
ordered progression
bounded await
terminal result
instance scope
~~~

Accepted truth / timing / identity rules:

~~~text
Condition:
    Satisfied | Unsatisfied | Unknown

level Condition:
    no new data -> retain last valid value
    no implicit time decay

first physical-response deadline:
    validated ActionDispatched
    -> Condition satisfaction
    within Ganglion logical time D

semantic occurrence chain:
    ProcedureInstance
    -> OperationInvocation
    -> ActionIntent
    -> ActionExecution
    -> obligation trigger/result

CorrelationSequence:
    context/grouping only
~~~

Promotion criteria status:

~~~text
operator semantics          satisfied
boundedness                satisfied
missing-data behavior      satisfied
runtime/offline applicability satisfied with authority split
M19 compatibility          satisfied
five equipment properties satisfied
~~~

RFC-003 does not authorize source syntax, Procedure engine, Contract runtime, verifier schema changes, compiler implementation, Runtime/log changes, Safety changes, or UI.

Do not keep expanding Control Contract syntax after closure.

Next research topic should be selected from the remaining decision-bearing dependency chain, not from language-syntax elaboration.

---

## 32. Next Active Dependency — RFC-005 Physical Effect / Recovery — 2026-09-21

RN-027:

- `docs/RESEARCH_NOTES/RN-027-POST-RFC003-NEXT-RESEARCH-DEPENDENCY-SELECTION.md`

After RFC-002 and RFC-003 closure, the remaining immediate candidates were:

~~~text
RFC-004 Deterministic Model Explorer
RFC-005 Physical Effect / Recovery
RFC-007 Evidence / Assurance
~~~

Selected:

~~~text
RFC-005 -> Researching / Convergence
~~~

Dependency reason:

~~~text
RFC-004 explicitly consumes RFC-005 physical-effect/fault models
RFC-007 explicitly consumes RFC-005 evidence/capability semantics
RFC-005 consumes already-accepted semantic foundations
North Star explicitly requires recovery-safe physical-effect handling
~~~

RFC-004 and RFC-007 remain Proposed.

First locked RFC-005 question:

~~~text
After validated dispatch, what minimum distinctions must Ganglion preserve between:

- external command acceptance
- external execution lifecycle evidence
- controller-observed Equipment Condition
- physical-effect truth

so restart/recovery never upgrades uncertain evidence into a stronger claim?
~~~

Audit M12-M15 repository behavior before introducing new lifecycle stages.

Do not activate adapter assurance levels, evidence bundle schema, explorer implementation, retry/cancellation, hybrid control, or physical timing in this first cycle.

---

## 33. RFC-005 Physical Evidence Authority Layers — 2026-09-21

RN-028:

- `docs/RESEARCH_NOTES/RN-028-PHYSICAL-EVIDENCE-AUTHORITY-LAYERS.md`

First RFC-005 conclusion:

~~~text
universal linear physical lifecycle
    rejected

evidence authority layers
    accepted
~~~

Accepted first boundary:

~~~text
E0 Dispatch Boundary Evidence
    ActionDispatchReceipt / DispatchOrRecover Created|Existing
    proves external dispatch identity/boundary only

E1 External Execution Lifecycle Evidence
    Accepted / Started / Completed / Failed / Cancelled
    proves adapter/execution lifecycle facts only

E2 Controller-Observed Equipment Condition
    hardware observation / authoritative snapshot
    proves controller-known Condition within observation epoch

E3 Physical-Effect Truth
    stronger external-world effect claim
    requires explicit effect authority
~~~

Key non-upgrade rules:

~~~text
dispatch
    != accepted/started/completed

Completed
    != Equipment Condition satisfied

observed Condition
    != this ActionExecution caused it

Reconcile Confirmed
    != physical effect confirmed

Missing / Ambiguous
    != nothing happened
~~~

M13 `Confirmed / Missing / Ambiguous` are recovery-knowledge dispositions, not physical-effect stages.

`Confirmed` with no terminal outcome remains pending.

`Missing` and `Ambiguous` remain fail-closed for non-terminal recovery.

M14 authoritative snapshot establishes current controller-known state but does not prove command attribution or complete crash-window history.

Execution reconciliation and equipment-state reconciliation remain distinct channels.

Next RFC-005 question:

~~~text
What minimum evidence relationship can bind
a controller-observed effect/Condition occurrence
to one specific ActionExecution
without claiming unsupported actual causality?
~~~

---

## 34. RFC-005 Execution-Bound Effect Evidence — 2026-09-21

RN-029:

- `docs/RESEARCH_NOTES/RN-029-EXECUTION-BOUND-EFFECT-EVIDENCE.md`

Accepted distinction:

~~~text
A0 Shared Condition State
A1 Temporal Response Evidence
A2 Execution-Bound Effect Evidence
C3 Actual Causality
~~~

Current M14 observation + CorrelationSequence supports state/temporal reasoning but does not prove per-execution effect attribution.

A2 requires an explicit authority-bearing mapping:

~~~text
ActionExecution
<-> device/external execution identity
<-> effect evidence identity
~~~

Research-level relations:

~~~text
satisfies-obligation
effect-evidence-for
~~~

`effect-evidence-for` is evidence association, not `caused-by`.

Manual/external intervention can satisfy a plain Condition/ResponseWithin requirement without satisfying a stronger per-command effect requirement.

One shared persistent level may satisfy multiple A0/A1 obligations; A2 evidence is not reused across executions unless explicitly supported by the evidence authority.

Next RFC-005 question:

~~~text
minimum physical-effect identity across
- discrete idempotent set-state action
- position/motion action
- long-running process action
~~~

with focus on partial/repeated/continuous effects and whether terminal Completed is sufficient.

---

## 35. RFC-005 Minimal Physical-Effect Identity — 2026-09-21

RN-030:

- `docs/RESEARCH_NOTES/RN-030-MINIMAL-PHYSICAL-EFFECT-IDENTITY.md`

Accepted model:

~~~text
ActionExecution
+ semantic effect subject (prefer RFC-002 Observation / Condition)
+ evidence occurrence
+ optional effect-evidence-for relation
~~~

No universal PhysicalEffectId/lifecycle object is required.

Discrete set-state, motion/position, and long-running process actions all fit this model.

`Failed` does not imply zero effect.

`Completed` is lifecycle evidence only unless an explicit authority-bearing contract defines it as effect evidence for named semantic subjects.

Historical execution/effect evidence remains distinct from current Equipment state after later manual/external modification.

Next RFC-005 question:

~~~text
After restart, must recovery readiness combine
execution reconciliation
+ renewed authoritative Equipment observation validity
before new actuation may resume?
~~~

---

## 36. RFC-005 Dual Recovery Readiness — 2026-09-21

RN-031:

- `docs/RESEARCH_NOTES/RN-031-DUAL-RECOVERY-READINESS-BARRIER.md`

Accepted rule:

~~~text
ExecutionReady
    external executions safely reconciled

ObservationReady
    new authoritative M14 level-observation epoch established

RecoveryReady
    = ExecutionReady AND ObservationReady
~~~

Blocking only final dispatch is insufficient because restored Procedure/Runtime state could progress using stale pre-restart level evidence.

`ObservationReady` permits Satisfied / Unsatisfied / Unknown current evidence; it requires current epoch validity, not positive truth.

First scope uses the existing LevelWithReconciliation authoritative snapshot boundary. Deployments with no reconciled level inputs satisfy ObservationReady trivially.

Edge-only missed events remain unreconstructed.

Safety remains an additional independent gate, not a replacement for semantic recovery validity.

Current M15 Ready-after-execution-reconcile is therefore not sufficient as a future Equipment-level RecoveryReady claim when reconciled hardware level state exists.

Next RFC-005 question:

~~~text
minimum independent adapter capability declarations
needed to support restart/effect claims
without assurance scores/levels
~~~

---

## 37. RFC-005 Adapter Capability Vocabulary — 2026-09-21

RN-032:

- `docs/RESEARCH_NOTES/RN-032-MINIMUM-ADAPTER-CAPABILITY-VOCABULARY.md`

Accepted independent capabilities:

~~~text
RestartSafeDispatch
ExecutionReconciliation
AuthoritativeObservationEpoch
LifecycleEvidence(kinds)
ExecutionBoundEffectEvidence
RecoverableExecutionBoundEffectEvidence
~~~

No ordinal assurance levels are accepted.

Lifecycle Accepted/Started/Completed/Failed/Cancelled are supported evidence kinds, not capability ranks.

Device execution identity is a mechanism, not a semantic guarantee by itself.

No generic SupportsPhysicalTruth boolean is accepted.

Missing required capability must not silently degrade into guessing/blind retry/stronger claim.

Next RFC-005 task:

~~~text
closure assessment against promotion criteria
~~~

---

## 38. RFC-005 Physical Effect / Recovery Research Closure — 2026-09-21

RFC-005 is now Accepted at research level.

Evidence chain:

~~~text
RN-028 evidence authority layers
RN-029 execution-bound effect evidence
RN-030 minimal physical-effect identity
RN-031 dual recovery readiness
RN-032 adapter capability vocabulary
RN-033 closure assessment
~~~

Accepted core:

~~~text
E0 / E1 / E2 / E3 evidence authority
A0 / A1 / A2 attribution strength

ActionExecution
+ semantic effect subject
+ evidence occurrence
+ optional effect-evidence-for

RecoveryReady
    = ExecutionReady AND ObservationReady
~~~

`Missing` / `Ambiguous` remain fail-closed.

No implementation authorization follows from acceptance.

---

## 39. Next Active Dependency — RFC-004 Model Explorer — 2026-09-21

RN-034:

- `docs/RESEARCH_NOTES/RN-034-POST-RFC005-NEXT-RESEARCH-SELECTION.md`

RFC-004 is now Researching / Convergence.

First locked question:

~~~text
What exact semantic state participates in explorer deduplication
so two search nodes may be merged only when every future bounded
behavior relevant to accepted RFC-003/RFC-005 properties is equivalent?
~~~

State identity is researched before search optimization, POR, or counterexample minimization.

---

## 40. RFC-004 Explorer Semantic State Identity — 2026-09-21

RN-035:

- `docs/RESEARCH_NOTES/RN-035-EXPLORER-SEMANTIC-STATE-IDENTITY.md`

Accepted first node identity:

~~~text
Runtime future state
+ ActionIntent projection frontier
+ external execution/recovery state
+ physical/Equipment modeled state
+ RFC-003 obligation monitor state
+ bounded external-domain generator state
~~~

under one immutable ExplorationContext.

Pending external executions are state.

Append-only witness/history is separated from future-relevant deduplication state.

First equivalence is exact normalized semantic-state equality; no ID-renaming/bisimulation/POR yet.

Next RFC-004 question:

~~~text
finite deterministic external input / fault / logical-time domain generation
without arbitrary timestamp explosion or missed race boundaries
~~~

---

## 41. RFC-004 Finite External Domain / Time Boundaries — 2026-09-21

RN-036:

- `docs/RESEARCH_NOTES/RN-036-FINITE-EXTERNAL-DOMAIN-AND-TIME-BOUNDARIES.md`

Exploration uses explicit finite bounds and semantic logical-time boundaries.

Arbitrary per-nanosecond enumeration is rejected.

Same-time external ordering remains explicit through the operation journal.

Internal Runtime schedule time is deterministic and not fuzzed independently.

Next:

~~~text
deterministic search order
+ resource-limit result semantics
+ stable counterexample selection
~~~

---

## 42. RFC-004 Deterministic Search Result Semantics — 2026-09-21

RN-037:

- `docs/RESEARCH_NOTES/RN-037-DETERMINISTIC-SEARCH-ORDER-AND-RESOURCE-LIMITS.md`

First traversal:

~~~text
breadth by external decision depth
then canonical successor order
~~~

Results distinguish complete finite-domain exhaustion from incomplete/resource-limit termination.

`IncompleteResourceLimit` is never PASS.

Next:

~~~text
counterexample replay artifact
+ deterministic reduction/replay equivalence
~~~

---

## 43. RFC-004 Replayable Counterexample Artifact — 2026-09-21

RN-038:

- `docs/RESEARCH_NOTES/RN-038-REPLAYABLE-COUNTEREXAMPLE-ARTIFACT.md`

Replay content:

~~~text
exact ExplorationContext
+ exact initial semantic state
+ ordered external-choice journal
+ expected violation identity
~~~

Search internals are excluded.

Production Runtime remains explorer-blind.

No automatic semantic minimizer is required in the first version.

Next:

~~~text
RFC-004 closure assessment
with explicit empirical bug-discovery gate
~~~

---

## 44. RFC-004 Deferred Pending Prototype Evidence — 2026-09-21

RN-039:

- `docs/RESEARCH_NOTES/RN-039-RFC-004-RESEARCH-CLOSURE-ASSESSMENT.md`

Semantic basis is sufficiently bounded, but the explicit promotion criterion requiring one useful ordering/timing bug discovery has not been empirically demonstrated.

RFC-004 is Deferred until an authorized bounded-explorer experiment can test:

~~~text
representative property
bounded domain
counterexample discovery
resource/state counts
witness replay equivalence
~~~

Further semantic feature expansion is not justified before that experiment.

---

## 45. Next Active Dependency — RFC-007 Evidence / Assurance — 2026-09-21

RN-040:

- `docs/RESEARCH_NOTES/RN-040-POST-RFC004-NEXT-RESEARCH-SELECTION.md`

RFC-007 is now Researching / Convergence.

First locked question:

~~~text
minimum mandatory run-level evidence inventory
binding one run to exact semantics / configuration / Safety / adapter capabilities / recovery origin / execution evidence / verification result
~~~

Container and cryptographic mechanisms remain deferred.

---

## 46. RFC-007 Minimum Run-Level Evidence Inventory — 2026-09-21

RN-041:

- `docs/RESEARCH_NOTES/RN-041-MINIMUM-RUN-LEVEL-EVIDENCE-INVENTORY.md`

Accepted split:

~~~text
Run Evidence Core
    immutable run/configuration/evidence identity

Assessments[]
    zero or more later verification/analysis results
~~~

Core groups:

~~~text
A Executed semantic identity
B Runtime/control authority identity
C Fresh/recovered origin
D Immutable execution facts
E Claim-specific external authority evidence
~~~

Verification result is derived Assessment, not core run identity.

Next RFC-007 question:

~~~text
content-addressed embed/reference rules
for Run Evidence Core objects
~~~

---

## 47. RFC-007 Content-Addressed Evidence References — 2026-09-21

RN-042:

- `docs/RESEARCH_NOTES/RN-042-EVIDENCE-CONTENT-ADDRESSING-AND-REFERENCE-RULES.md`

Accepted rule:

~~~text
Run Evidence Core
    canonical semantic index
    -> role-bound exact content identities
    -> embedded or externally referenced objects
~~~

Retrieval location is not identity.

Embedding is portability policy, not semantic authority.

Next:

~~~text
claim-relative Complete / Partial / Unavailable / Invalid
evidence semantics
~~~

---

## 48. RFC-007 Claim-Relative Evidence Completeness — 2026-09-21

RN-043:

- `docs/RESEARCH_NOTES/RN-043-CLAIM-RELATIVE-EVIDENCE-COMPLETENESS.md`

Accepted statuses:

~~~text
Complete
Partial(frontier)
Unavailable(reason)
Invalid / Contradictory
~~~

Completeness is claim-relative and orthogonal to PASS/FAIL.

Semantic Unknown is valid evidence content, not evidence absence.

Unsupported future schema/version is Unavailable; digest/hash-chain contradiction is Invalid.

Next:

~~~text
integrity vs authenticity vs attestation
vs verifier independence vs source evidence authority
~~~

---

## 49. RFC-007 Assurance Trust-Dimension Separation — 2026-09-21

RN-044:

- `docs/RESEARCH_NOTES/RN-044-ASSURANCE-TRUST-DIMENSION-SEPARATION.md`

Accepted dimensions:

~~~text
T0 ExactContentIdentity
T1 SequenceIntegrity / TamperEvidence
T2 SourceAuthenticity
T3 PlatformOrDeviceAttestation
T4 VerifierIndependence
T5 SemanticEvidenceAuthority
T6 Freshness / AntiReplay
~~~

No generic trusted flag/ordinal assurance level is accepted.

Cryptography does not upgrade semantic physical authority.

Next:

~~~text
redaction / disclosure semantics
~~~

---

## 50. RFC-007 Redacted Evidence Views — 2026-09-21

RN-045:

- `docs/RESEARCH_NOTES/RN-045-REDACTED-EVIDENCE-VIEWS.md`

Accepted rule:

~~~text
Original Run Evidence Core
    immutable

Redacted Evidence View
    derived identity
    source Core identity
    disclosure policy identity
    explicit intentional omission/transformation
~~~

Field/record redaction creates new derived bytes and does not preserve original M18 hash-chain claims automatically.

Next:

~~~text
retention / evidence availability semantics
~~~

---

## 51. RFC-007 Evidence Retention / Availability — 2026-09-21

RN-046:

- `docs/RESEARCH_NOTES/RN-046-EVIDENCE-RETENTION-AND-AVAILABILITY.md`

Accepted rule:

~~~text
historical Run Evidence Core identity
    immutable

retention state
    affects future evidence availability/reproducibility

missing retained object
    -> claim-relative Partial / Unavailable
~~~

Prior verification reports do not replace deleted raw evidence for later independent recomputation.

Next:

~~~text
RFC-007 closure assessment
~~~

---

## 52. RFC-007 Evidence / Assurance Research Closure — 2026-09-21

RN-047:

- `docs/RESEARCH_NOTES/RN-047-RFC-007-RESEARCH-CLOSURE-ASSESSMENT.md`

RFC-007 is now Accepted at research level.

Accepted core:

~~~text
Run Evidence Core
+ Assessments[]
+ content-addressed role-bound evidence closure
+ Complete / Partial / Unavailable / Invalid
+ separate assurance dimensions
+ derived Redacted Evidence Views
+ retention-as-availability
~~~

Physical container and cryptographic implementation remain deferred.

No implementation authorization follows from acceptance.

---

## 53. Next Active Dependency — RFC-008 Product Engineering — 2026-09-21

RN-048:

- `docs/RESEARCH_NOTES/RN-048-POST-RFC007-NEXT-RESEARCH-SELECTION.md`

RFC-008 is now Researching / Convergence.

RFC-009 remains Proposed because it explicitly depends on RFC-008.

RFC-010 remains Proposed because no concrete triggering use case is established.

First locked RFC-008 question:

~~~text
which product/job/recipe values may vary without redefining
the control artifact, and what identity/activation boundary
keeps them deterministic/auditable without silent topology
or Safety-authority mutation?
~~~

---

## 54. RFC-008 Product Parameter / Job Binding — 2026-09-21

RN-049:

- `docs/RESEARCH_NOTES/RN-049-PRODUCT-PARAMETER-SET-AND-JOB-BINDING.md`

Accepted split:

~~~text
I1 ParameterDeclaration
I2 MachineSemanticConfiguration
I3 DeploymentBinding
I4 ProductParameterSet / Job invocation values
~~~

ProductParameterSet is immutable, identity-bearing, evidence-visible, and does not mutate Safety authority.

Next:

~~~text
minimum Job activation/recovery lifecycle
without a second workflow Runtime
~~~

---

## 55. RFC-008 Job Activation / Recovery Boundary — 2026-09-21

RN-050:

- `docs/RESEARCH_NOTES/RN-050-JOB-ACTIVATION-AND-RECOVERY-BOUNDARY.md`

First Job model:

~~~text
Prepared
-> Active(immutable context + one top-level Procedure)
-> Closed(result)
~~~

Job is not a second workflow engine.

Recovery preserves the same Job / ProductParameterSet / Procedure context.

Next:

~~~text
manual / commissioning authority path
including hold-to-run Jog boundary
~~~

---

## 56. RFC-008 Manual Commissioning Authority / Jog Frontier — 2026-09-21

RN-051:

- `docs/RESEARCH_NOTES/RN-051-MANUAL-COMMISSIONING-AUTHORITY-AND-JOG-FRONTIER.md`

Discrete manual/commissioning operations use the normal Operation -> ActionIntent -> Safety -> recovery/evidence path.

Teach is split into physical positioning and versioned configuration capture.

True hold-to-run Jog is not representable honestly by the current one-shot ActionIntent/lifecycle semantics.

Product-scope decision required:

~~~text
A. first phase supports discrete bounded manual motion; defer true Jog
B. true hold-to-run Jog is required now; reopen control/recovery semantics
~~~

---

## 57. RFC-008 Jog Product-Scope Decision — 2026-09-21

User selected:

~~~text
Option A
    first phase supports discrete bounded manual motion
    true hold-to-run Jog deferred
~~~

RFC-003 / RFC-005 are not reopened for Jog semantics.

Next active RFC-008 question:

~~~text
Alarm Projection
vs diagnostic / verifier findings
~~~

---

## 58. RFC-008 Alarm Projection / Diagnostic Boundary — 2026-09-21

RN-052:

- `docs/RESEARCH_NOTES/RN-052-ALARM-PROJECTION-AND-DIAGNOSTIC-BOUNDARY.md`

Accepted rule:

~~~text
semantic evidence
-> versioned AlarmPolicy
-> AlarmInstance / AlarmHistory
~~~

Ack/Clear never rewrite underlying Safety/Fault/Condition/recovery evidence.

Verifier findings remain distinct from operational alarms.

Next:

~~~text
product/runtime state separation
+ explicit admission boundary
~~~

---

## 59. RFC-008 Product / Runtime Admission Boundary — 2026-09-21

RN-053:

- `docs/RESEARCH_NOTES/RN-053-PRODUCT-RUNTIME-STATE-AND-ADMISSION-BOUNDARY.md`

Accepted split:

~~~text
P0 Presentation
P1 Product orchestration
    -> explicit semantic admission
P2 immutable admitted control context
    -> Procedure / Runtime / Control / Safety
~~~

Mutable product services are not hidden Runtime state.

Next:

~~~text
one complete ProductA scenario validation
~~~

---

## 60. RFC-008 Complete ProductA Scenario Validation — 2026-09-21

RN-054:

- `docs/RESEARCH_NOTES/RN-054-COMPLETE-PRODUCTA-SCENARIO-VALIDATION.md`

Scenario covers:

~~~text
ProductParameterSet selection
-> Job admission
-> automatic Procedure
-> restart/recovery
-> bounded commissioning/Teach
-> new parameter revision
-> Alarm projection/Ack/Clear
-> later Job using revision
~~~

No new execution primitive or bypass path is required.

Next:

~~~text
RFC-008 closure assessment
~~~

---

## 61. RFC-008 Product Engineering Research Closure — 2026-09-21

RN-055:

- `docs/RESEARCH_NOTES/RN-055-RFC-008-RESEARCH-CLOSURE-ASSESSMENT.md`

RFC-008 is now Accepted at research level under Option A:

~~~text
bounded discrete manual motion included
true hold-to-run Jog deferred
~~~

Accepted product boundary:

~~~text
ProductParameterSet
JobExecution
CommissioningSession
Alarm projection
explicit semantic admission
~~~

No implementation authorization follows from acceptance.

---

## 62. Next Active Dependency — RFC-009 Studio / Causal Twin — 2026-09-21

RN-056:

- `docs/RESEARCH_NOTES/RN-056-POST-RFC008-NEXT-RESEARCH-SELECTION.md`

RFC-009 is now Researching / Convergence.

First locked question:

~~~text
client authority classes
+ runtime-independent data contracts
+ read-only live/historical inspection
~~~

UI framework/transport implementation remain deferred.

---

## 63. RFC-009 Client Authority / Semantic Read Model — 2026-09-21

RN-057:

- `docs/RESEARCH_NOTES/RN-057-STUDIO-CLIENT-AUTHORITY-AND-READ-MODEL.md`

Accepted authority classes:

~~~text
O1 Observer
O2 Diagnostic / Analysis
O3 Engineering Authoring
O4 Product / Commissioning Control
~~~

Causal Twin is read-only by default.

Next:

~~~text
one semantic synchronization boundary
for topology / state / timeline / WHY / Job / Alarm / evidence views
~~~

---

## 64. RFC-009 Semantic Projection Boundary — 2026-09-21

RN-058:

- `docs/RESEARCH_NOTES/RN-058-CAUSAL-TWIN-PROJECTION-BOUNDARY.md`

Accepted rule:

~~~text
one immutable semantic context
+ one target SemanticProjectionBoundary
+ all dynamic views evaluated as-of that boundary
~~~

Live snapshot/delta gaps become stale/resync; historical gaps become explicit evidence frontiers.

Next:

~~~text
semantic evidence
vs high-rate telemetry
~~~

---

## 65. RFC-009 Semantic Evidence / Telemetry Boundary — 2026-09-21

RN-059:

- `docs/RESEARCH_NOTES/RN-059-SEMANTIC-EVIDENCE-VS-TELEMETRY.md`

Accepted split:

~~~text
Semantic Evidence Plane
Telemetry Plane
~~~

Control/claim-relevant data must cross explicit semantic projection/admission.

Final pre-closure gap:

~~~text
stable cross-view semantic/evidence references
~~~

---

## 66. RFC-009 Stable Cross-View References — 2026-09-21

RN-060:

- `docs/RESEARCH_NOTES/RN-060-STABLE-CROSS-VIEW-SEMANTIC-REFERENCES.md`

Accepted references:

~~~text
R1 DefinitionSubjectRef
R2 RunOccurrenceRef
R3 EvidenceRef
R4 SourceProvenanceRef
+ FrontierRef
~~~

One universal EntityId and UI-local IDs are rejected as semantic authority.

Next:

~~~text
RFC-009 closure assessment
~~~

---

## 67. RFC-009 Studio / Causal Twin Research Closure — 2026-09-21

RN-061:

- `docs/RESEARCH_NOTES/RN-061-RFC-009-RESEARCH-CLOSURE-ASSESSMENT.md`

RFC-009 is now Accepted at research level.

Accepted core:

~~~text
O1 Observer
O2 Diagnostic / Analysis
O3 Engineering Authoring
O4 Product / Commissioning Control

read-only Twin by default
one semantic projection boundary
typed cross-view references
semantic evidence / telemetry split
~~~

UI framework/transport remain deferred.

No implementation authorization follows from acceptance.

---

## 68. Post-RFC-009 Research Convergence Gate — 2026-09-21

RN-062:

- `docs/RESEARCH_NOTES/RN-062-POST-RFC009-RESEARCH-CONVERGENCE-GATE.md`

Current state:

~~~text
Accepted:
    RFC-001 / 002 / 003 / 005 / 006 / 007 / 008 / 009

Deferred:
    RFC-004 -> needs bounded explorer prototype evidence
    RFC-011 -> needs target/deployment evidence

Untriggered:
    RFC-010 -> needs concrete use case
~~~

No further conceptual RFC should activate automatically.

Next valid move requires explicit prototype authorization, target evidence, or a concrete RFC-010 trigger.

---

## 69. Research Convergence Decision — Strict No-Implementation — 2026-09-21

RN-063:

- `docs/RESEARCH_NOTES/RN-063-STRICT-NO-IMPLEMENTATION-CONVERGENCE-DECISION.md`

User selected Option A:

~~~text
preserve strict no-implementation boundary
~~~

Therefore:

~~~text
RFC-004 remains Deferred pending prototype evidence
RFC-011 remains Deferred pending target/deployment evidence
RFC-010 remains Proposed/untriggered pending concrete use case
~~~

No further conceptual RFC expansion should occur without an explicit evidence-bearing trigger.

---

## 70. Architecture Convergence / M21 Promotion — 2026-09-22

RN-064:

- `docs/RESEARCH_NOTES/RN-064-ARCHITECTURE-CONVERGENCE-AND-M21-PROMOTION.md`

The user explicitly moved from strict research-only convergence to the first specification/implementation lifecycle slice.

Current architecture decision:

~~~text
EquipmentRole / Observation / Condition / leaf Operation
    -> canonical Equipment identity
    -> deterministic semantic projection/lowering
    -> existing Network / SensoryBinding / ActionBinding
    -> existing Runtime
    -> ActionIntent
    -> existing Control / Safety / ActionExecution
~~~

Owning implementation contracts are now committed:

- `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`
- `docs/M21_ACCEPTANCE.md`
- `docs/ADR/ADR-026-equipment-semantics-above-runtime.md`

Critical M21 identity rule:

~~~text
OperationInvocationId
    = deterministic semantic identity from
      OperationId + admitted root Spike.Sequence

CorrelationSequence remains context/grouping only.
~~~

M21 does not add a second execution engine and does not implement Procedure, Job/Product runtime orchestration, Alarm, Studio, Explorer, RFC-010, RFC-011 performance work, or real hardware/vendor work.

Research state remains:

~~~text
Accepted:
    RFC-001 / 002 / 003 / 005 / 006 / 007 / 008 / 009

Deferred:
    RFC-004
    RFC-011

Untriggered:
    RFC-010
~~~

Next repository phase:

~~~text
M21 implementation
following SDD 28 implementation order
with M21 Acceptance as the hard gate
~~~

Do not reopen broad research unless implementation evidence hits an explicit SDD stop condition.

---

## 71. M21 Implementation Sequence 1 — 2026-09-22

Implementation has started under SDD 28 / M21 Acceptance.

Completed:

~~~text
Ganglion.Equipment
    BCL-only project

typed identities:
    EquipmentDefinitionVersion
    EquipmentRoleId
    ObservationId
    ConditionId
    OperationId
    OperationInvocationId

immutable subjects:
    EquipmentRole
    Observation
    Condition
    Operation

explicit relations:
    contains / observes / derives-from / requires / targets / composes
~~~

Identity encoding selected:

~~~text
OperationInvocationId.FromRootSpike(OperationId, rootSpikeSequence)
    -> <OperationId>@<20-digit root Spike.Sequence>
~~~

`Ganglion.Equipment` currently has no Ganglion project dependency. `Ganglion.Runtime` remains unaware of it.

Validation evidence:

- PR #25 CI run `35674487807`
- restore: PASS
- full `dotnet test`: PASS
- CLI compile/verify/manifest/deployment validate smoke: PASS
- frozen release baseline smoke: PASS

No Runtime / Control / Safety source was modified.

Next M21 implementation sequence:

~~~text
Authoring v2 minimal Equipment syntax / AST
~~~

Do not start artifact schema 3 or compiler projection until the v2 syntax/AST boundary is implemented and tested.

---

## 72. M21 Implementation Sequence 2 — 2026-09-22

Completed:

~~~text
Authoring Language v2 syntax / AST

equipment
role
observation edge|level
condition from
leaf operation
~~~

Rules:

- v1 authoring remains unchanged and compatible;
- v2 parser performs syntax only; semantic binding remains Sequence 3;
- Compiler 1.2.0 rejects v2 deterministically until Equipment compiler support is added;
- no artifact schema, Runtime, Control, or Safety change.

Validation:

- CI run `35676766794`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- release baseline smoke: PASS

Next:

~~~text
Sequence 3
canonical Equipment model
+ deterministic EquipmentDefinitionVersion
~~~


---

## 73. M21 Implementation Sequence 3 — 2026-09-22

Completed:

~~~text
v2 syntax
  -> semantic binding
  -> canonical EquipmentDefinition
  -> EquipmentDefinitionVersion
~~~

Implemented:

- deterministic typed IDs such as `TransferCell::Axis`;
- duplicate subject and unknown Role/Observation validation;
- canonical explicit Contains/Observes/DerivesFrom/Targets relations;
- Operation intent/resource/payload/priority as canonical semantic content;
- SHA-256 `EquipmentDefinitionVersion`;
- source path, comments, whitespace, and declaration order do not affect Equipment identity.

Validation:

- CI run `35677796388`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- release baseline smoke: PASS

No executable lowering, artifact schema, Runtime, Control, or Safety change.

Next:

~~~text
Sequence 4
Equipment -> existing executable lowering
+ explicit EquipmentProjection
~~~


---

## 74. M21 Implementation Sequence 4 — 2026-09-22

Completed:

~~~text
EquipmentDefinition
    -> Network
    -> BooleanSensoryBinding
    -> ActionBinding
    -> EquipmentProjection
~~~

Projection now covers:

- Role -> owned Observation / Condition / Operation subjects;
- Observation -> SemanticInputBinding + true/false/unknown source neurons;
- direct Condition -> positive/negative/unknown Observation evidence;
- Operation -> invocation binding/source -> generated action source -> ActionBinding.

Leaf Operation execution was verified through the existing Runtime and ActionIntentProjector with root-spike causality preserved.

No Runtime / Control / Safety semantic change.

Validation:

- CI run `35679713058`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- release baseline smoke: PASS

Next:

~~~text
Sequence 5
compiled artifact schema 3
+ Equipment semantics/projection
+ schema-2 compatibility
~~~


---

## 75. M21 Implementation Sequence 5 — 2026-09-22

Completed:

~~~text
schema 2
    legacy v1 artifact
    no Equipment metadata

schema 3
    EquipmentDefinition
    EquipmentDefinitionVersion
    EquipmentProjection
    Network / bindings
~~~

Rules:

- v1 artifacts remain schema 2 and preserve frozen canonical bytes;
- Equipment artifacts use authoring language v2 / compiler contract 1.3.0 / schema 3;
- Runtime SemanticVersion remains 0.4;
- schema 3 ArtifactVersion covers Equipment semantics, projection, executable network, and bindings;
- schema 2 deserialization never fabricates Equipment semantics.

Validation:

- CI run `35681438283`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- frozen release baseline smoke: PASS

Next:

~~~text
Sequence 6
validated artifact exposure
+ Deployment/Hosting schema-3 compatibility
+ read-only Equipment metadata
~~~


---

## 76. M21 Implementation Sequence 6 — 2026-09-22

Completed:

~~~text
schema 3 .gngc
    -> Deployment validation
    -> optional manifest validation
    -> RuntimeArtifactLoader
    -> ValidatedRuntimeArtifact
         read-only Equipment metadata
~~~

Rules:

- schema 2 remains authoring v1 compatibility;
- schema 3 is accepted with authoring v2 Equipment artifacts;
- deployment manifests carry the artifact's actual compiled schema version;
- validated schema 3 artifacts expose immutable EquipmentDefinition / EquipmentDefinitionVersion / EquipmentProjection;
- schema 2 exposes no fabricated Equipment metadata;
- Ganglion.Runtime still has no Ganglion.Equipment dependency.

Validation:

- CI run `35683185641`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- frozen release baseline smoke: PASS

Next:

~~~text
Sequence 7
leaf Operation admission
+ SemanticInput ingress
+ deterministic OperationInvocationId
~~~


---

## 77. M21 Implementation Sequence 7 — 2026-09-22

Completed:

~~~text
Operation request
    -> SubmitOperation
    -> SemanticInput(kind=OperationInvocation)
    -> existing RuntimeInputGateway
    -> Runtime root Spike
    -> OperationInvocationId
~~~

Rules:

- known Operation projection is validated before Runtime mutation;
- OperationInvocationId = OperationId + admitted root Spike.Sequence;
- CorrelationSequence remains context only and never defines invocation identity;
- repeated invocations receive distinct root-sequence identities;
- deterministic replay and checkpoint restore reproduce the same next invocation identity;
- no invocation persistence store or RuntimeSnapshot/log schema field was added;
- legacy/schema-2 artifacts and unknown Operations reject admission before Runtime mutation.

Validation:

- CI run `35687528637`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- frozen release baseline smoke: PASS

Next:

~~~text
Sequence 8
live semantic correspondence diagnostics
OperationInvocation
    -> root Spike
    -> generated Spike
    -> ActionIntent
~~~


---

## 78. M21 Implementation Sequence 8 — 2026-09-22

Completed:

~~~text
OperationInvocation
    -> root Spike
    -> retained Spike causality
    -> generated action Spike
    -> ActionIntent
~~~

Live/read-only Hosting diagnostics now provide:

- `GetOperationProjection(OperationId)`;
- `ExplainOperationInvocation(...)`;
- `ExplainActionIntent(...)`;
- deterministic reverse attribution to the owning Operation invocation;
- explicit rejection when a unique Operation root cannot be established.

The diagnostics are reconstructed from validated EquipmentProjection plus existing Runtime Spike/cause evidence. No new Runtime state, invocation history store, checkpoint field, or immutable-log schema field was added.

Shared CorrelationSequence values do not participate in semantic attribution.

Validation:

- CI run `35690415123`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- frozen release baseline smoke: PASS

Next:

~~~text
Sequence 9
TransferCell-equivalent vertical acceptance slice

v2 Equipment source
    -> schema 3 artifact
    -> validated activation
    -> Operation admission
    -> Runtime / ActionIntent
    -> existing Control / Safety allow + deny
    -> deterministic semantic correspondence
~~~


---

## 79. M21 Implementation Sequence 9 — 2026-09-22

Completed the TransferCell-equivalent vertical acceptance slice:

~~~text
Authoring v2 Equipment
    -> schema 3 artifact
    -> validated activation
    -> Control.SubmitOperation
    -> SemanticInput / Runtime
    -> ActionIntent
    -> existing arbitration
    -> existing Safety
        allow -> executor/outcome
        deny  -> no dispatch
~~~

Also verified:

- no hand-authored neuron/synapse topology is required by the Equipment source;
- equivalent runs preserve invocation, root Spike, ActionIntent, SafetyDecision, and outcome identity;
- generated action identities map back to Operation;
- Observation evidence identities map back to Observation + direct Condition;
- Control forwards admission to Hosting/Runtime rather than introducing a second execution path.

Validation:

- CI run `35692930151`: PASS
- full dotnet test: PASS
- CLI/deployment smoke: PASS
- frozen release baseline smoke: PASS

Next:

~~~text
Sequence 10
compatibility / regression / documentation closure
+ final M21-A..AP evidence audit
+ milestone closeout
~~~


---

## 80. M21 Implementation Sequence 10 / Closure — 2026-09-22

M21 final acceptance audit is complete.

Final gate:

~~~text
M21-A .. M21-AP
    PASS
~~~

Additional closure tests explicitly cover:

- distinct OperationInvocationId / ActionIntentId / ActionExecutionId identity layers;
- source path/comment/whitespace/declaration-order independence;
- byte-identical schema-3 artifacts for identical Equipment semantics;
- cross-run deterministic OperationInvocation and ActionIntent identities.

Final validation:

- CI run `35695603063`: PASS
- 387 / 387 tests: PASS
- CLI compile / verify / manifest / deployment validation smoke: PASS
- frozen Ganglion v1.0.0 release baseline: PASS
- Runtime SemanticVersion remains `0.4`
- legacy Authoring v1 / schema 2 remains supported
- Equipment Authoring v2 / schema 3 remains a separate post-v1 contract

M21 is complete.

Repository posture returns to:

~~~text
maintenance-by-default
deployment/hardware paused
no post-M21 feature scope authorized
~~~

Deferred RFC-004 and RFC-011 remain deferred. RFC-010 remains untriggered. Procedure / Job / Alarm / Studio / Explorer / target-specific optimization are not implicitly activated by M21 completion.

Next repository action is review/merge of PR #25; further feature work requires a new explicit SDD + acceptance promotion.


---

## 81. Post-M21 Repository Hygiene Audit — 2026-09-22

M21 is merged to `main` through PR #25.

Post-merge maintenance cleanup completed:

- root README now reflects M0-M21 completion, Authoring v2 / Equipment semantics, schema-3 artifacts, and the 387-test M21 closure baseline;
- `src/README.md` includes `Ganglion.Equipment` and M0-M21 lifecycle status;
- `docs/index.md` links the M21 Equipment SDD/acceptance contract and records maintenance-by-default;
- `docs/DIAGRAMS.md` lifecycle now includes M20 and M21;
- `docs/SDD/10_VERIFICATION_AND_ACCEPTANCE.md` now includes M20/M21 release gates;
- `docs/POST_V1_DIRECTION.md` is explicitly marked as a historical M17-M19 focused direction;
- `docs/MAINTENANCE_VALIDATION.md` baseline is M0-M21 with no implicit M22 and includes M21 compatibility guardrails;
- `docs/ARCHITECTURE.md` now describes current modules rather than planned modules and records M21 Hosting/Control admission boundaries.

Repository queue cleanup:

- stale PR #14 closed as superseded by merged PR #15;
- research PR #26 closed because RN-001 findings/limits/reopening conditions are already recorded on `main`;
- open PR count: 0;
- open issue count: 0.

Branch hygiene:

- 24 non-main branches correspond to merged PR history and are safe candidates for branch deletion;
- `test/add-vendor-conformance-kit` is superseded by the merged conformance-suite work;
- `research/sparse-event-benchmarks` remains useful as RN-001 validation evidence even though PR #26 is closed;
- the available GitHub connector has no branch-delete operation, so no branch refs were deleted automatically.

Current repository posture:

~~~text
M0-M21 complete
maintenance-by-default
deployment/hardware paused
no open PRs/issues
no M22 authorized
~~~

Do not treat surviving historical branch refs as active work or continuity authority. `main` repository documentation remains the source of truth.


---

## 82. M22 Documentation-First Promotion — 2026-09-22

User selected the next lifecycle direction:

~~~text
actual-use validation
with documentation first
so development trajectory and conversation handoff never depend on guessing
~~~

M22 is promoted as:

~~~text
Equipment Usability and Operator Pilot
~~~

Owning contracts:

- `docs/SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md`
- `docs/M22_ACCEPTANCE.md`
- `docs/ADR/ADR-027-seed-and-ui-derived-surfaces.md`
- `docs/M22_MANUAL_PILOT_CHECKLIST.md`
- `docs/M22_PILOT_GAP_REPORT.md`

Primary pilot:

~~~text
3-axis
3-face
8 x 4 slots per face
Virtual Vendor only
~~~

Locked implementation sequence:

~~~text
1. CLI Authoring v2 routing
2. LocalControl v2 leaf Operation admission
3. Equipment Pilot Seed v1
4. deterministic seed -> real Ganglion project generation
5. stocker seed + generated Virtual Vendor/LocalHost configuration
6. deterministic unit/integration/E2E tests
7. Ganglion.Analysis + LogVerifier self-validation
8. LocalControl read-only Equipment description contract
9. metadata-driven local operator UI
10. automated + manual UI validation
11. U/T/I/S/H gap report
12. final M22 regression/documentation closure
~~~

Key authority rule:

~~~text
seed / operator-ui.json
    = derived tooling/presentation only

canonical authority:
Authoring v2
    -> Compiler
    -> schema-3 artifact
    -> EquipmentDefinition / EquipmentProjection
    -> existing Runtime / Control / Safety
~~~

M22 CLI contracts are locked:

~~~text
ganglion compile <input...> --output <file.gngc>
ganglion verify <input...>

ganglion seed --equipment <EquipmentName> --output <file.seed.json>
ganglion generate <file.seed.json> --output-dir <directory>

ganglionctl operation <OperationId> <logical-time> [correlation]
~~~

Exact `ganglionctl` argument presentation may remain CLI presentation detail, but the LocalControl v2 wire arguments are normative in SDD 29.

LocalControl v2:

~~~text
version 1:
    M20 commands unchanged

version 2 adds:
    operation
    describe
~~~

Important architecture evidence discovered during specification:

~~~text
LocalHost owns ProductionHost
therefore Operation admission MUST NOT bypass Production
~~~

Required path:

~~~text
LocalControl
 -> GanglionLocalSession
 -> GanglionProductionHost
 -> GanglionLifecycleControlSession
 -> M21 SubmitOperation
~~~

Successful admission must cross the existing recovery-checkpoint persistence fence before returning success. The admitted Operation SemanticInput is recorded using the existing immutable-log `SemanticInputAccepted` record semantics; no new log schema is authorized.

Seed v1 exact JSON property contract is defined in SDD 29. Its `analysis.rules` directly reuses M19 Analysis Source v1 rule objects; no second analysis DSL is allowed.

Gap classification is mandatory before fixes:

~~~text
U usability
T tooling
I integration
S semantic-model gap -> STOP and specify/research first
H hardware/deployment evidence gap -> defer
~~~

Current branch:

~~~text
spec/m22-equipment-usability-pilot
~~~

Current lifecycle state:

~~~text
M0-M21 complete
M22 specified/documentation-only
implementation NOT started
deployment/hardware still paused
~~~

Next allowed action:

~~~text
review + merge M22 specification PR
then begin Sequence 1 only
~~~

No M22 product code should be written before the specification PR is merged.


---

## 83. Process-Independent Owner / Client Architecture — 2026-09-22

The user clarified an existing architecture pattern used in another project:

~~~text
multiple applications statically reference one shared core facade

startup role:
    Owner  -> host authoritative state + IPC endpoint
    Client -> use same facade through IPC proxy
~~~

Primary motivation:

- UI development can run as Client while a separate CoreHost remains Owner;
- CLI / desktop agent can modify the same live state;
- monitor applications can observe the same authoritative state;
- deployment may instead host the Owner inside the Operator/UI process;
- process placement changes without rewriting application/domain calls.

A reusable technical architecture document was added:

- `docs/PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md`

Core terminology:

~~~text
Process    = carrier
Domain     = state + authority
Owner      = writable authority
Client     = proxy
Facade     = stable application API
IPC        = location bridge
Checkpoint = process-lifetime bridge
Generation/Fence = future ownership-mobility bridge
~~~

The architecture also identifies a future extension:

~~~text
live Owner transfer
    -> prepare
    -> snapshot
    -> restore
    -> fence
    -> commit next owner generation
    -> resume
~~~

Live transfer is NOT authorized in M22 because it requires split-brain prevention, fencing, recovery, reconciliation, and continuity evidence.

Ganglion adoption is recorded by:

- `docs/ADR/ADR-028-execution-domain-carrier-independent-placement.md`

Ganglion shared placement facade selected for M22:

~~~text
Ganglion.LocalCore
~~~

M22 supports explicit startup modes only:

~~~text
Owner
Client
~~~

M22 deliberately does not implement `Auto` ownership.

Development placement:

~~~text
Ganglion.LocalHost.exe   Execution Owner
Ganglion.Operator.exe    Client
ganglionctl              Client
future Monitor           Client
~~~

Compact deployment placement:

~~~text
Ganglion.Operator.exe    Execution Owner
ganglionctl              Client
future Monitor           Client
~~~

The standalone LocalHost is therefore a carrier, not semantic authority.

In Owner mode, Ganglion.LocalCore hosts the existing authoritative path:

~~~text
Production
 -> Control
 -> Safety
 -> Runtime / Recovery / Vendor boundary
~~~

In Client mode, Ganglion.LocalCore uses LocalControl v2 internally.

UI/CLI/Monitor code MUST NOT build LocalControl framing/serialization directly.

Updated M22 sequence:

~~~text
1. CLI Authoring v2 routing
2. LocalControl v2 leaf Operation admission
3. Ganglion.LocalCore Owner/Client startup placement
4. Equipment Pilot Seed v1
5. deterministic project generation
6. Stocker + Virtual Vendor pilot
7. deterministic Owner/Client E2E validation
8. Analysis + LogVerifier
9. LocalCore read model
10. Operator UI
11. automated + manual UI validation
12. classified gap report
13. M22 closure
~~~

M22 acceptance now extends through:

~~~text
M22-BJ
~~~

Critical invariant:

~~~text
process placement may change
semantic authority may not

Owner-in-UI does not permit:
    UI -> direct Runtime/Safety/Vendor mutation
~~~

Any requirement for Auto election, live Owner transfer, carrier failover, OwnerGeneration fencing, or crash takeover between carriers is a new specification trigger, not an M22 implementation detail.


---

## 84. M22 Sequence 1 — CLI Authoring Routing — 2026-09-22

M22 implementation started after documentation PR #27 merged.

Completed:

~~~text
GanglionCompiler.CompileByAuthoringVersion
    language 1 -> existing legacy Compile()
    language 2 -> existing M21 CompileEquipmentArtifact()
~~~

The CLI remains a thin shell:

~~~text
ganglion compile / verify
    -> compiler-owned routing
~~~

No parser/binder/lowering semantics were duplicated in Ganglion.Cli.

Deterministic failure behavior now covers:

- mixed Authoring v1/v2 input;
- unsupported language versions;
- no artifact overwrite/output on failed routed compile.

Successful v2 CLI build/verify reports the selected Equipment compiler version `1.3.0` rather than the legacy compiler version.

Compatibility evidence:

- routed Authoring v1 produces byte-identical canonical artifacts to the existing legacy compiler;
- Authoring v2 produces schema-3 Equipment artifacts;
- Runtime SemanticVersion remains `0.4`;
- no Runtime / Control / Safety / recovery / artifact-schema semantic change.

PR:

~~~text
#28 feat: route CLI by authoring language version
merge SHA: 19a40f09b7dfe00d6cc327de52158ac42b3f5619
~~~

Validation:

~~~text
CI run 35708382065: PASS

Test: PASS
CLI compile smoke: PASS
CLI verify smoke: PASS
CLI manifest smoke: PASS
CLI deployment validate smoke: PASS
Release baseline smoke: PASS
~~~

M22 acceptance evidence established:

~~~text
M22-D PASS
M22-E PASS
M22-F PASS
M22-G PASS
~~~

Current M22 position:

~~~text
Sequence 1 complete
next allowed work = Sequence 2
LocalControl v2 leaf Operation admission
~~~


---

## 85. M22 Sequence 2 — LocalControl v2 Operation Admission — 2026-09-22

Completed the M22 leaf Operation admission path through the existing production/recovery boundary.

Implemented path:

~~~text
ganglionctl / LocalControl v2
    -> LocalControlCommandHandler
    -> GanglionLocalSession.SubmitOperation
    -> GanglionProductionHost.SubmitOperation
    -> GanglionLifecycleControlSession.SubmitOperation
    -> existing M21 GanglionRuntimeSession.SubmitOperation
~~~

Compatibility/versioning:

~~~text
LocalControlContract.Version1 = "1"
LocalControlContract.Version  = "1"   // retained M20 compatibility alias
LocalControlContract.Version2 = "2"
LocalControlContract.CurrentVersion = "2"
~~~

M20 v1 requests remain accepted unchanged.

New v2 command:

~~~text
operation
    operationId
    logicalTimestampNanoseconds
    correlationSequence?
~~~

Successful response includes:

~~~text
operationId
operationInvocationId
rootSpikeSequence
~~~

Durability/evidence rules now enforced:

- ProductionHost accepts Operation only while Ready;
- lifecycle Control accepts only while Active;
- successful admission persists the existing recovery checkpoint before returning success;
- LocalHost records the admitted `SemanticInput(kind=OperationInvocation)` using existing `SemanticInputAccepted` evidence;
- no new checkpoint field or ExecutionLog record type is introduced;
- admission itself does not dispatch an action;
- later `run` traverses existing Runtime -> arbitration -> Safety -> dispatcher.

Unknown Operation fails before checkpoint mutation or dispatch and leaves the ProductionHost Ready.

`ganglionctl operation` now emits the v2 wire contract.

PR:

~~~text
#29 feat: add LocalControl v2 operation admission
merge SHA: 41f51f2695f472a9ae641a9abde8ec3421edc942
~~~

Validation:

~~~text
CI run 35709900021: PASS

Test: PASS
CLI compile smoke: PASS
CLI verify smoke: PASS
CLI manifest smoke: PASS
CLI deployment validate smoke: PASS
Release baseline smoke: PASS
~~~

M22 evidence advanced for the LocalControl/Operation acceptance set, while `describe` remains intentionally reserved for the later read-model sequence.

Current M22 position:

~~~text
Sequence 1 complete
Sequence 2 complete
next allowed work = Sequence 3
Ganglion.LocalCore explicit Owner / Client startup placement facade
~~~


---

## 86. M22 Sequence 3 — LocalCore Owner / Client Placement — 2026-09-22

Completed the M22 process-placement facade.

New assembly:

~~~text
src/Ganglion.LocalCore/Ganglion.LocalCore.csproj
~~~

Reusable local execution/session infrastructure was moved from the LocalHost executable assembly into Ganglion.LocalCore while preserving existing public `Ganglion.LocalHost.*` namespaces for compatibility:

- `GanglionLocalSession`
- `AppendOnlyExecutionLogWriter`
- `IExecutionLogSink` / file sink
- `LocalSessionDefinition`
- `LocalControlCommandHandler`

`Ganglion.LocalHost.exe` is now a thin standalone Owner carrier.

New application-facing facade:

~~~text
GanglionLocalCore
~~~

Explicit startup modes implemented:

~~~text
Owner
Client
~~~

No `Auto` mode and no live ownership transfer are implemented.

Owner mode:

- hosts the existing authoritative LocalHost/Production/Control/Safety/Recovery path in-process;
- exposes LocalControl v2 through the existing local named pipe;
- acquires one exclusive local Owner lease per pipe/domain at startup.

Client mode:

- owns no writable execution state;
- uses the same facade and forwards through LocalControl v2;
- may be disposed/recreated/reconnected without changing authoritative execution state.

Owner exclusivity originally used a named Semaphore, but Linux CI showed named Semaphore is unsupported there. The implementation was corrected to a cross-platform exclusive file-handle lease under the OS temp directory. Lease-file name is derived from SHA-256(pipeName); the file path/lease metadata never enters semantic identity.

`ganglionctl` now references Ganglion.LocalCore instead of directly referencing Ganglion.LocalControl. LocalControl remains internal transport plumbing for Client mode.

Validated equivalent placement:

~~~text
development:
    Ganglion.LocalHost.exe   Owner
    Ganglion.Operator.exe    future Client
    ganglionctl              Client

compact deployment:
    Ganglion.Operator.exe    future Owner
    ganglionctl              Client
~~~

Equivalent direct-Owner and Client/IPC Operation admission preserves:

- OperationId;
- OperationInvocationId;
- root Spike.Sequence;
- recovery-checkpoint bytes.

Client reconnect does not mutate the authoritative checkpoint.

PR:

~~~text
#30 feat: add LocalCore owner client placement
merge SHA: 00186dd75f81dd1b7641e80abcad429221b59549
~~~

Final validation on head `5ab5835afcc15c14df68b533cc95cbd14f4f2ab4`:

~~~text
CI run 35724956306: PASS
Cross-run Determinism run 35724956288: PASS
Performance Characterization run 35724956300: PASS
~~~

Current M22 position:

~~~text
Sequence 1 complete
Sequence 2 complete
Sequence 3 complete
next allowed work = Sequence 4
Equipment Pilot Seed v1 tooling contract
~~~

---

## 87. M22 Sequence 4 — Equipment Pilot Seed v1 — 2026-09-23

Completed:

- added the typed Equipment Pilot Seed v1 tooling contract in `Ganglion.Cli`;
- added `ganglion seed --equipment <name> --output <file.seed.json>`;
- seed output is deterministic UTF-8 JSON with canonical property/order normalization;
- validation rejects unsupported schema/value combinations and requires canonical `<Equipment>::<Subject>` IDs for Equipment subjects;
- Virtual Signal references remain Equipment Observation IDs rather than generated neuron/binding IDs;
- no new project/assembly or Runtime/Safety/Production semantic dependency was introduced;
- added deterministic M22 seed acceptance coverage;
- PR #31 merged as `8e0e04b01a14ffc37de185cb9f10c50a01a06eda`;
- CI run `35801850423`: PASS;
- full test suite: 404/404 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-4 complete
Sequence 5 next
~~~

Next:

~~~text
M22 Sequence 5
deterministic seed -> real Ganglion project generator
~~~

---

## 88. M22 Sequence 5 — Deterministic Equipment Project Generation — 2026-09-23

Completed:

- added `ganglion generate <file.seed.json> --output-dir <directory>`;
- generation emits exactly the required v1 project files: `.ganglion`, `.gngc`, `.gngm`, `local-host.json`, `.gnga`, and `operator-ui.json`;
- Authoring v2 source is compiled through the existing compiler routing into canonical schema-3 Equipment artifacts;
- deployment manifest is created through the existing Deployment API;
- Virtual Vendor signal binding IDs and true/false/unknown source neuron IDs are read from compiled `EquipmentProjection`;
- LocalHost paths/default outcome-feedback binding are deterministic tooling values;
- `operator-ui.json` is derived from compiled canonical Equipment metadata and bound to the exact ArtifactVersion;
- generated artifact + manifest pass Deployment validation and generated LocalHost configuration loads through the existing LocalHost configuration boundary;
- equivalent normalized seeds generate byte-identical required project files;
- PR #33 merged as `8969e412eef6652222aa10d3e5b6f35552e94d1a`;
- CI run `35803275909`: PASS;
- full test suite: 411/411 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-5 complete
Sequence 6 next
~~~

Next:

~~~text
M22 Sequence 6
stocker seed + generated real configuration / Virtual Vendor config
~~~

---

## 89. M22 Sequence 6 — Stocker Pilot — 2026-09-23

Completed:

- committed the M22 Stocker Equipment Pilot Seed v1 under `examples/M22/Stocker.seed.json`;
- seed represents 3 axes, 3 faces, 8×4 slots per face (96 slots), Virtual Vendor signals, and leaf MoveX/MoveY/MoveZ operations;
- generated Stocker project starts through the existing LocalHost/Production path with Virtual Vendor only;
- generated Virtual Vendor bindings remain derived from compiled `EquipmentProjection`;
- representative X-axis Observation and direct Condition evidence are validated against the compiled projection;
- leaf Operation execution crosses existing Runtime/Control/Safety/Production dispatch;
- Safety allow and deny paths are both covered; denied motion creates no external execution;
- restart restores the pending execution through the existing recovery checkpoint and reconciliation path;
- recovery preserves execution/intent/correlation identity and does not increase `ExternalCreateCount`;
- pending physical execution correctly keeps Production in `Recovering` until terminal evidence exists;
- PR #36 merged as `2db785d0c47c1e1ced79bb7b45ddfcfd7ed44a3f`;
- CI run `35807125249`: PASS;
- full test suite: 417/417 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-6 complete
Sequence 7 next
~~~

Next:

~~~text
M22 Sequence 7
unit + integration + deterministic E2E validation across Owner/Client placements
~~~

---

## 90. M22 Sequence 7 — Owner/Client Deterministic E2E — 2026-09-23

Completed:

- added deterministic E2E coverage using the committed generated Stocker pilot;
- direct Owner placement and Owner + Client IPC placement run the same explicit logical inputs;
- generated project files and Artifact/Network identities remain identical;
- Operation invocation/root Spike identities are placement-equivalent;
- dispatched ActionExecution/ActionIntent/correlation identities are placement-equivalent;
- recovery checkpoint bytes are byte-identical across placements;
- immutable execution-log bytes and final log root are byte-identical across placements;
- Client reconnect/status does not mutate authoritative checkpoint or immutable-log evidence;
- all semantic test inputs use explicit logical nanosecond timestamps; no wall-clock sleep is used for assertions;
- existing deterministic generator/CLI/LocalControl/LocalCore unit coverage remains green;
- PR #38 merged as `1a73266ef0a8ffd2d4e3161c45b8f284d6e3a0d5`;
- CI run `35808494857`: PASS;
- full test suite: 419/419 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-7 complete
Sequence 8 next
~~~

Next:

~~~text
M22 Sequence 8
Analysis / LogVerifier pilot validation
~~~

---

## 91. M22 Sequence 8 — Analysis / LogVerifier Pilot — 2026-09-23

Completed:

- Stocker seed now carries existing M19 Analysis Source v1 rules: `no-faults` and `one-dispatch`;
- generated Stocker execution produces an ordinary immutable `Stocker.gnglog` before any analysis pattern artifact exists;
- generated `Stocker.gnga` compiles independently against the exact generated `Stocker.gngc`;
- compiled `.gngp` binds exact ArtifactFileDigest, ArtifactVersion, NetworkVersion, and embedded canonical target bytes;
- LogVerifier consumes only frozen `.gnglog` + compiled `.gngp`;
- normal Stocker pilot verification returns Integrity/Generic/Pattern PASS with no findings;
- a valid frozen trace missing ActionDispatched deterministically returns the `one-dispatch` pattern finding;
- repeated verification serializes to byte-identical deterministic reports;
- LocalHost/Production/LocalCore execution assemblies and generated `local-host.json` remain blind to `.gnga`, `.gngp`, Ganglion.Analysis, and Ganglion.LogVerifier;
- PR #40 merged as `66930ba60ebb5c3448fb3197bfdd93e16179b8bc`;
- CI run `35810080297`: PASS;
- full test suite: 422/422 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-8 complete
Sequence 9 next
~~~

Next:

~~~text
M22 Sequence 9
LocalCore read-only Equipment description
~~~

---

## 92. M22 Sequence 9 — LocalCore Equipment Read Model — 2026-09-23

Completed:

- added canonical read-only Equipment description/status contract under `Ganglion.LocalCore`;
- LocalControl v2 `describe` returns one canonical read-model payload;
- Owner mode derives description from the active validated schema-3 Equipment artifact and accepted host/control evidence;
- Client mode receives the same logical model through LocalControl v2;
- canonical Equipment Role / Observation / Condition / Operation IDs are preserved;
- active ArtifactVersion and EquipmentDefinitionVersion are exposed explicitly;
- Observation evidence distinguishes Current / Historical / Stale / Unavailable and preserves Good / Unknown / Bad quality;
- direct Condition display is derived only from accepted level Observation evidence;
- host status, Safety context/facts, recent Operation admission, and recent outcome evidence are exposed read-only;
- generated neuron IDs and binding IDs are excluded from the application read model;
- Client connection state is explicit: Connected / Stale / Disconnected; stale cache is never presented as current truth;
- pre-activation or non-Equipment state returns available=false rather than fabricated Equipment metadata;
- PR #42 merged as `2b13c926daabe574b4f336b730ab7cef16b122c3`;
- CI run `35813554860`: PASS;
- full test suite: 426/426 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-9 complete
Sequence 10 next
~~~

Next:

~~~text
M22 Sequence 10
metadata-driven local operator UI
~~~

---

## 93. M22 Sequence 10 — Metadata-driven Local Operator UI — 2026-09-23

Completed:

- added `src/Ganglion.Operator` as the M22 local operator surface;
- Operator directly references only `Ganglion.LocalCore`;
- UI consumes generated `operator-ui.json` for presentation metadata and LocalCore `Describe()` for live authoritative read data;
- exact ArtifactVersion, EquipmentDefinitionVersion, Equipment identity, live Operation set, and Owner Ready state gate mutating controls;
- Client Stale/Disconnected and Observation/Condition Unknown/Unavailable/Historical/Stale states render explicitly;
- Safety context/facts and recent Operation/outcome evidence render read-only;
- leaf Operations are selected by numbered UI controls; the user does not type canonical Operation IDs, JSON, or CLI command syntax;
- Operation selection invokes the existing `GanglionLocalCoreCommand.Operation` contract; `Run` remains a separate explicit control;
- UI does not synthesize Safety authorization; a denied pilot remains undispatched while the denying Safety fact stays visible;
- added BCL-only terminal presentation with no third-party GUI framework and no remote management transport;
- added `GanglionLocalCoreOwnerHost` so compact Operator Owner placement can consume generated `local-host.json` without the UI referencing Production/Safety/Hardware internals;
- Client placement and compact Owner placement both start the same Operator controller;
- PR #44 merged as `af1f9d5ce89f138491a631c760ed68fa4299ab08`;
- CI run `35819839966`: PASS;
- full test suite: 431/431 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-10 complete
Sequence 11 next
~~~

Next:

~~~text
M22 Sequence 11
automated + manual UI validation
~~~

---

## 94. M22 Sequence 11 — Automated + Manual UI Validation — 2026-09-23

Completed:

- added automated Operator UI/E2E coverage for M22-AU;
- Operator and `ganglionctl` Operation calls were exercised through separate equivalent Stocker sessions and produced equivalent authoritative Operation admission/checkpoint/log evidence;
- repeated equivalent Operator pilot runs produce identical OperationInvocation, ActionExecution/ActionIntent/correlation identities, checkpoint bytes, immutable-log bytes, and final log root;
- pre-activation/unavailable Equipment state renders explicitly with controls disabled and no guessed truth;
- rendered Observation/Condition/Operation identities come from the generated descriptor + active LocalCore read model;
- semantic assertions use explicit logical time; no wall-clock sleep is used;
- executed and recorded the software-only terminal pilot checklist in `docs/M22_MANUAL_PILOT_CHECKLIST.md`;
- pilot validation recorded four findings in `docs/M22_PILOT_GAP_REPORT.md`:
  - `M22-GAP-001` U — Role metadata is not rendered;
  - `M22-GAP-002` I — no Operator virtual-signal control mapping/surface;
  - `M22-GAP-003` I — Safety denial prevents dispatch but is not surfaced as a recent denial result;
  - `M22-GAP-004` I — successful outcome/reconciliation cannot be completed from Operator controls alone;
- no S-class semantic gap or H-class hardware/deployment implementation was introduced during Sequence 11;
- PR #46 merged as `7ca3c1f7c9b31404cb2c24555a537cc23adb3e34`;
- CI run `35820886746`: PASS;
- full test suite: 434/434 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-11 complete
Sequence 12 next
~~~

Next:

~~~text
M22 Sequence 12
classified pilot gap report
- decide disposition for M22-GAP-001..004
- fix only U/T/I gaps that remain inside existing semantic/safety/recovery boundaries
- preserve S/H stop rules
~~~

---

## 95. M22 Sequence 12 — Classified Pilot Gap Closure — 2026-09-23

Completed:

- formally classified and closed all four findings discovered by the Sequence 11 software pilot;
- `M22-GAP-001` U:
  - canonical Equipment Roles are now rendered by Ganglion.Operator;
- `M22-GAP-002` I:
  - added LocalControl v2 `set-observation`;
  - Operator sends canonical ObservationId only;
  - Owner resolves active EquipmentProjection binding -> existing Virtual Vendor hardware channel;
  - mutation still enters through existing Hardware ingress and accepted SemanticInput;
  - UI never requires HardwareSignalId, SemanticInputBindingId, or generated NeuronId;
- `M22-GAP-003` I:
  - LocalCore `run` returns the existing latest SafetyDecision evidence;
  - Operator renders denied work as `result=safety-denied` with the existing Safety reason code;
  - Safety authority and dispatch gating are unchanged;
- `M22-GAP-004` I:
  - LocalCore `run` returns the existing latest ActionDispatchReceipt evidence;
  - Operator `o` submits the existing outcome command using the authoritative returned ActionExecutionId;
  - Operator `c` invokes the existing reconcile command while Recovering;
  - recovery/owner lifecycle validation remains authoritative;
- added Owner/Client observation-control coverage, explicit Safety-denial coverage, outcome completion, and restart reconciliation coverage;
- no T, S, or H finding remains open;
- Semantic stop condition: No;
- hardware/deployment stop condition: No;
- Runtime SemanticVersion remains `0.4`;
- no artifact/checkpoint/log schema change;
- PR #48 merged as `8fffe5f9176b47865f02edb0c0948b4b72dad2dc`;
- CI run `35824978892`: PASS;
- full test suite: 439/439 PASS;
- CLI compile/verify, manifest, deployment validation, and frozen release-baseline smoke: PASS.

Current M22 position:

~~~text
Sequences 1-12 complete
Sequence 13 next
~~~

Next:

~~~text
M22 Sequence 13
final M22 regression / documentation closure
- run final acceptance/regression review
- verify every M22 acceptance item has evidence
- close lifecycle/docs without authorizing semantic M23 automatically
~~~

---

## 96. M22 Sequence 13 — Final Regression / Documentation Closure — 2026-09-23

Completed:

- performed the final M22-A through M22-BJ acceptance review;
- reconciled the final LocalControl v2 contract after Sequence 12:
  - `operation`;
  - `describe`;
  - `set-observation`;
- added a final compatibility regression proving LocalControl v1 still accepts legacy requests while rejecting all M22-only Equipment usability commands;
- added `docs/M22_FINAL_ACCEPTANCE_EVIDENCE.md` as the final A-through-BJ evidence index;
- final PR-head validation passed: CI `35828582078`, Cross-run Determinism `35828582138`, Performance Characterization `35828582093`; CI included:
  - 439/439 tests;
  - CLI compile smoke;
  - CLI verify smoke;
  - CLI manifest smoke;
  - CLI deployment validate smoke;
  - frozen release-baseline smoke;
- M22 owning acceptance/design documents are closed as Sequences 1-13 complete;
- roadmap, lifecycle, documentation index, architecture, diagrams, maintenance baseline, agent guidance, root/source READMEs, and pilot-gap disposition are synchronized to closure;
- Runtime SemanticVersion remains `0.4`;
- Safety authority and recovery authority are unchanged;
- no artifact/checkpoint/immutable-log schema changed;
- deployment/hardware work remains paused;
- M22 closure does not automatically promote M23.

Repository posture after M22 closure:

~~~text
M0-M22 complete
maintenance-by-default
no post-M22 milestone currently promoted
deployment/hardware remains PAUSED
~~~

PR #50 owns the final closure; its squash-merge commit is the Git-history closure identity.

Next repository work:

~~~text
maintenance-by-default

future feature work begins only after
a separately promoted owning SDD + acceptance contract
~~~

