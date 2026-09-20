# RN-002 — Job Timing Archetypes and Control-Tax Model

**Status:** Concluded — minimal timing-archetype basis selected; deployment representativeness not yet established  
**Research parent:** RFC-011 — Execution Performance and Physical Timing  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Decision

RFC-011 has converged on a Job-level viability question:

> Given representative equipment workloads, can Ganglion keep its synchronous control-path cost small and predictable enough that machine-cycle / Job throughput is governed primarily by equipment/process constraints rather than by the control platform itself?

Before measuring that question, Ganglion needs a minimal workload model that prevents Runtime microbenchmarks from standing in for equipment behavior.

RN-002 asks:

> What is the smallest set of Job timing shapes needed to expose materially different relationships between software control work and physical equipment time, and how should control tax be accounted without hiding deadline-critical paths or double-counting overlapped work?

This note selects the initial timing-archetype basis and defines the accounting model.

It does **not** claim that the selected archetypes are already representative of any specific deployment.

---

## 2. Scope Boundary

This note is research framing only.

It does not:

- define a normative `Job` schema;
- change RFC-002 Equipment Semantic Model;
- define a scheduler;
- define an SDD or Acceptance threshold;
- select production performance targets;
- authorize Runtime optimization;
- invent equipment timings;
- claim hard real-time behavior;
- treat a long machine cycle as evidence that every control deadline is easy to meet.

The purpose is to constrain the next measurement question.

---

## 3. Constraints From Existing Ganglion Research

The current RFC set imposes several constraints on any Job-level performance model.

### RFC-002 — Equipment Semantic Model

The future engineering model is expected to reason in concepts such as:

~~~text
Equipment
Module
Device
Signal
State
Capability
Operation
Parameter
~~~

RFC-002 also identifies potential future Job-throughput concepts such as:

~~~text
Job
Operation
Resource
Dependency
Duration profile
Concurrency compatibility
~~~

These remain research concepts, not normative schema.

### RFC-003 — Control Contract Model

Performance measurement must not collapse contract evaluation into Safety policy.

A workload may exercise bounded control contracts and evidence production, but the model must preserve the distinction between:

~~~text
control semantics
contract verification
Safety authority
~~~

### RFC-005 — Physical Effect and Recovery Model

Command completion and physical completion are distinct.

The candidate lifecycle:

~~~text
IntentProduced
Authorized
DispatchRequested
CommandAccepted
PhysicalExecutionStarted
EffectObserved
OutcomeConfirmed
~~~

means that Job timing cannot stop at ActionIntent generation.

A control benchmark that omits dispatch/effect/confirmation boundaries is insufficient for equipment-level interpretation.

### RFC-008 — Product Engineering Model

The engineering view should optimize the machine critical path rather than display isolated Runtime numbers.

Therefore the workload model must distinguish:

~~~text
software control work
physical motion/process time
resource contention
overlap
critical path
~~~

---

## 4. External Prior-Art Triangulation

The timing-archetype split is intentionally based on broad industrial-control shapes rather than one vendor or one industry.

### PackML / machine-state production flow

OPC UA for PackML describes standardized machine/unit states, operational flow, machine speed, material interlocks, and coordination with upstream/downstream machines.

This supports a workload class where repeated discrete state transitions and line-flow coordination are central.

Reference:

- OPC Foundation — OPC UA for PackML, Common Object Model
- https://reference.opcfoundation.org/specs/OPC-30050/1

### PLCopen Motion Control

PLCopen Motion Control standardizes a motion state machine and function blocks for single-axis and multi-axis motion.

This supports a workload class where software decisions trigger motion but completion depends on physical travel, drive behavior, and subsequent in-position/settling evidence.

Reference:

- PLCopen — Motion Control
- https://www.plcopen.org/standards/motion-control/

### ISA-88 batch/process control

ISA-88 explicitly covers batch-control physical and functional models and the relationship among recipe management, scheduling, sequential control, regulatory control, and safety interlocks.

This supports a workload class where process establishment and dwell can dominate elapsed time.

Reference:

- International Society of Automation — ISA88: Batch Control
- https://www.isa.org/standards-and-publications/isa-standards/isa-standards-committees/isa88

### Interpretation

These sources do not define Ganglion's Job model.

They provide independent evidence that three different timing shapes recur in industrial control:

~~~text
discrete transition dominated
motion / settling dominated
process / dwell dominated
~~~

The purpose of these classes is timing coverage, not standards compliance.

---

## 5. Why Timing Archetypes, Not Industry Archetypes

Classifying workloads as:

~~~text
semiconductor
packaging
robotics
pharmaceutical
inspection
~~~

would bind the research too early to product categories while still failing to describe the actual critical path.

Different machines in the same industry can have radically different timing structure.

For RFC-011, the useful classification variable is:

> What kind of elapsed work dominates the Job critical path, and where can Ganglion synchronous work block progress?

Therefore RN-002 uses **timing archetypes**.

A future deployment may combine several archetypes in one Job.

---

## 6. Minimal Timing-Archetype Set

### J1 — Discrete / Short-Cycle Control

Purpose:

> Expose workloads where software control and I/O coordination can be a material fraction of the machine cycle.

Abstract shape:

~~~text
External observation
→ semantic condition
→ control decision
→ ActionIntent
→ arbitration
→ Safety authorization
→ dispatch
→ short physical transition
→ confirmation
→ next decision
~~~

Representative operation kinds may include:

- detect;
- clamp/unclamp;
- index;
- gate;
- divert;
- pick/place handshake;
- short pneumatic action;
- line-to-line coordination.

Required Ganglion semantics exercised:

- SemanticInput;
- temporal/event logic;
- ActionIntent;
- arbitration;
- Safety authority;
- dispatch;
- physical confirmation;
- causal/evidence path.

Primary RFC-011 stress:

- end-to-end reaction latency;
- repeated control-boundary cost;
- burstiness;
- software becoming a non-trivial part of a short cycle.

This archetype is the strongest guard against the false conclusion:

> Physical equipment is slow, therefore Runtime cost never matters.

---

### J2 — Motion / Settling Control

Purpose:

> Expose workloads where control decisions are important but physical travel, in-position confirmation, and settling may dominate elapsed time.

Abstract shape:

~~~text
Part / station ready
→ interlock decision
→ motion intent
→ Safety authorization
→ dispatch
→ physical motion
→ in-position observation
→ settle / stabilize
→ completion decision
~~~

Representative operation kinds may include:

- axis transfer;
- robot move;
- stage positioning;
- alignment;
- coordinated motion;
- move-then-measure.

Required semantics exercised:

- resource ownership/exclusivity;
- command versus physical-effect distinction;
- asynchronous completion;
- timeout/fault path;
- physical confirmation;
- recovery-relevant execution identity.

Primary RFC-011 stress:

- whether Ganglion overhead is hidden by motion or appears serially on the critical path;
- whether frequent decision points fragment the motion sequence;
- whether evidence/recovery work is synchronous or can overlap physical travel.

This archetype prevents optimization from assuming that every control computation directly extends cycle time.

---

### J3 — Process / Dwell Control

Purpose:

> Expose workloads where establishment and process dwell dominate wall-clock time while control correctness and confirmation remain important.

Abstract shape:

~~~text
Load / prepare
→ authorize process action
→ dispatch
→ establish physical condition
→ confirm condition
→ process dwell
→ completion observation
→ release / unload decision
~~~

Representative operation kinds may include:

- vacuum / pressure establishment;
- heating / cooling;
- mixing;
- curing;
- exposure/process dwell;
- environmental stabilization.

Required semantics exercised:

- long-running action lifecycle;
- timeout and abnormal completion;
- effect observation;
- recovery/reconciliation;
- evidence retained across long physical intervals.

Primary RFC-011 stress:

- whether expensive control/evidence work is actually throughput-relevant;
- whether non-critical work can overlap unavoidable physical dwell;
- whether the system incorrectly equates low control-tax ratio with acceptable deadline behavior.

This archetype is the strongest guard against over-optimizing software that cannot materially shorten the Job.

---

## 7. Cross-Cutting Modifier — Concurrency / Resource Contention

Concurrency is **not** a fourth timing archetype.

It is an overlay applied to J1/J2/J3 when needed.

Examples:

~~~text
two stations execute independently
one robot serves several chambers
one axis/resource is shared across Jobs
Job B prepares while Job A is in process dwell
~~~

The modifier exists because wall-clock elapsed time cannot be interpreted by summing every operation duration.

For concurrent workloads, RFC-011 must reason over a dependency/resource graph and identify the actual critical path.

Do not count CPU-idle time as proof that equipment operations may overlap.

Safe overlap depends on:

- operation dependencies;
- resource compatibility;
- Safety contracts;
- physical state;
- recovery semantics.

Scheduling optimization remains outside RN-002.

---

## 8. Timing Partitions

RN-002 separates elapsed work into five partitions.

~~~text
[V_in]
vendor / hardware ingress
        ↓
[G_sync]
Ganglion synchronous control path
        ↓
[V_out]
vendor / hardware egress
        ↓
[P]
physical action / establishment / dwell / settling
        ↓
[O]
observation / completion evidence
~~~

Where useful, background/non-blocking work is tracked separately:

~~~text
[G_async]
diagnostics
buffered evidence
offline analysis
non-blocking persistence
other work not required before critical-path progress
~~~

These labels are analytical categories, not proposed Runtime components.

### G_sync

Includes only Ganglion-owned work that must complete before the next critical-path physical action may proceed, for example:

~~~text
SemanticInput normalization
Runtime scheduling / propagation
ActionIntent production
arbitration
Safety authorization
recovery-safe dispatch preparation
required synchronous evidence
~~~

### G_async

A task is not removed from the performance model merely because it is asynchronous.

It is excluded from **blocking control tax**, but its:

- CPU;
- memory;
- allocation;
- I/O;
- backpressure;
- interference with G_sync

must still be measured when RFC-011 reaches sustained-load/tail analysis.

---

## 9. Control-Tax Accounting

A single ratio is insufficient.

RN-002 defines three distinct research quantities.

### 9.1 Reaction-path latency

For a causal control edge:

~~~text
T_reaction
    = trusted ingress observation
      → required outbound dispatch boundary
~~~

This answers:

> How long does Ganglion and its surrounding control path take to react to an observation?

The exact start timestamp depends on what the deployment can measure reliably.

A hardware-origin timestamp must not be treated as trustworthy merely because it exists.

### 9.2 Blocking Ganglion control time

~~~text
T_G_blocking
    = sum of G_sync intervals
      that lie on the actual Job critical path
      and cannot overlap required physical work
~~~

Do not include Ganglion work that runs entirely under physical dwell without delaying the next critical-path transition.

### 9.3 Job critical-path time

~~~text
T_Job_CP
    = elapsed duration of the Job dependency/resource critical path
~~~

For concurrent operations this is **not** the sum of all operation durations.

### 9.4 Blocking control tax

~~~text
BlockingControlTax
    = T_G_blocking / T_Job_CP
~~~

This is the primary bridge between software cost and machine-cycle significance.

It is descriptive, not yet an acceptance threshold.

---

## 10. Deadline-Bearing Paths Must Remain Independent

A low Job-level control tax does **not** prove acceptable control latency.

Example shape:

~~~text
Job critical path = long process dwell
critical reaction deadline = short interlock/control response
~~~

The long dwell can make:

~~~text
BlockingControlTax
~~~

appear tiny while a particular control response is still too slow.

Therefore every future workload instance must separately identify any:

~~~text
deadline-bearing observation → action edge
~~~

and record:

~~~text
T_reaction
required deadline, if one exists
timing-assurance class of that deadline
~~~

RN-002 deliberately defines no universal deadline.

Logical-time correctness, measured elapsed time, and proven physical deadline assurance remain separate.

---

## 11. Measurement Boundary Rules

Future RFC-011 experiments using this model should obey these rules.

### Rule 1 — Do not mix setup and execution

Network/model construction, workload preparation, fixture creation, and warmup must not be included selectively for one execution model.

This preserves the E12 methodology correction.

### Rule 2 — Keep logical time separate from elapsed time

Ganglion `Timestamp` / `Microstep` values are semantic ordering information.

They are not elapsed-time measurements.

### Rule 3 — Separate Ganglion cost from vendor cost

Measure, where feasible:

~~~text
V_in
G_sync
V_out
P / O
~~~

independently.

A slow vendor SDK must not be reported as Runtime cost.

A fast Runtime must not hide a slow end-to-end control path.

### Rule 4 — Count synchronous assurance work

If causal/evidence/recovery work is required before dispatch may legally proceed, it belongs in G_sync.

Do not remove required semantics merely to produce a favorable benchmark.

### Rule 5 — Track asynchronous assurance interference

Buffered/background work belongs outside T_G_blocking only when it truly does not gate progress.

Its resource interference must still be visible in sustained/tail experiments.

### Rule 6 — Use critical-path accounting under concurrency

Never sum parallel branches and call the result Job cycle time.

### Rule 7 — No universal control-tax threshold yet

The first measurement objective is to determine scale and dominance.

A threshold requires a target equipment/deployment requirement and is outside this note.

---

## 12. Initial Coverage Matrix

| Dimension | J1 Discrete | J2 Motion | J3 Process |
| --- | --- | --- | --- |
| Frequent decision boundaries | High | Medium | Low–Medium |
| Physical motion contribution | Low–Medium | High | Variable |
| Settling/stabilization | Low | High | Medium–High |
| Long process dwell | Low | Low | High |
| Async physical completion | Medium | High | High |
| Recovery relevance | Medium | High | High |
| Risk software dominates cycle | Highest | Medium | Lowest |
| Risk control tax hides deadline issue | Medium | Medium | Highest |
| Useful physical-work overlap | Low | Medium–High | High |

These are qualitative research expectations, not measured results.

---

## 13. What Is Still Missing Before Calling a Workload Representative

The three archetypes are sufficient as an **initial timing coverage basis**.

They are not sufficient to claim production representativeness.

At least one concrete workload instance per active archetype still needs evidence-backed parameters such as:

- operation/dependency graph;
- resource usage;
- event arrival/burst shape;
- number and location of control decisions;
- physical duration distribution or envelope;
- completion/confirmation behavior;
- failure/timeout path;
- required synchronous evidence;
- any deadline-bearing edges;
- concurrency assumptions;
- deployment boundary.

Acceptable evidence sources, strongest first:

~~~text
target-equipment production traces / requirements
target-equipment commissioning data
vendor/device timing specifications
representative engineering measurements
published domain evidence
synthetic values used only for sensitivity exploration
~~~

Synthetic timing values must be labeled synthetic and must not be used as product viability evidence.

---

## 14. Timing-Archetype Selection Result

RN-002 concludes that the minimum initial timing-archetype basis for RFC-011 should be:

~~~text
J1 — Discrete / Short-Cycle Control
J2 — Motion / Settling Control
J3 — Process / Dwell Control
+
Concurrency / Resource Contention as an overlay
~~~

This set is small enough to prevent research sprawl while exposing the three materially different ways software control cost can relate to equipment elapsed time.

The key correction is:

> These are timing-coverage archetypes, not yet representative deployment workloads.

The next RFC-011 uncertainty is therefore **parameterization**, not Runtime optimization.

Before adding another performance benchmark, obtain or construct an evidence-labeled concrete workload instance for the archetype(s) relevant to Ganglion's target equipment and identify:

~~~text
Job critical path
physical dwell / motion
G_sync boundaries
deadline-bearing edges
required synchronous evidence
resource/concurrency assumptions
~~~

Only then should RFC-011 decide what measurement is needed.

---

## 16. Canonical Skeleton Audit — Existing TransferCell Example

The existing evolution baseline already contains enough semantic structure to avoid inventing the first Job skeleton from scratch.

### 16.1 Existing equipment concepts

The baseline defines an illustrative `TransferCell / TransferStation` containing:

~~~text
TransferAxis
    locations: Home / Load / Process

Clamp
Chuck / Vacuum
WaferSensor
~~~

It also maps physical observations to semantic state, including:

~~~text
WaferSensor.ON
    → WaferDetected

Clamp.Closed
    → ClampClosed

TransferAxis.At(Process)
    → AxisAtProcess
~~~

### 16.2 Existing causal-control chain

The baseline already uses the following causal example:

~~~text
WaferDetected
→ WaferStable
→ TransferReady
→ Move
→ ActionIntent
→ ArbitrationDecision
→ SafetyDecision
→ Execution
→ AxisAtProcess
~~~

`TransferReady` is illustrated as depending on conditions including:

~~~text
WaferStable
ClampClosed
VacuumEstablished
AxisReady
~~~

This makes the existing TransferCell a useful canonical skeleton because it crosses the boundaries RFC-011 needs to study:

~~~text
external observation
→ semantic integration
→ control decision
→ ActionIntent
→ arbitration
→ Safety
→ dispatch/execution
→ physical-effect evidence
~~~

### 16.3 Timing values in the baseline are not performance evidence

The baseline also contains illustrative examples such as:

~~~text
VacuumOn dispatched at T=1.200s
no VacuumOK observed before T=2.700s
VacuumEstablishTimeout
~~~

and a candidate contract form with a `within 1500ms` vacuum response.

These values are useful for demonstrating temporal semantics.

They must **not** be promoted into RFC-011 performance requirements or representative physical timing data.

The baseline does not establish that:

- 1500 ms is a real target-equipment vacuum requirement;
- the timestamp origin is a trustworthy physical elapsed-time boundary;
- clamp, vacuum, and axis preparation execute sequentially or concurrently;
- motion duration or settling time is known;
- the shown causal conditions are the complete Job dependency graph.

Therefore RN-002 accepts the **structure** of the example while rejecting its illustrative numbers as deployment timing evidence.

---

## 17. C1 — TransferCell Canonical Job Skeleton

RN-002 designates the existing TransferCell as:

> **C1 — TransferCell canonical semantic skeleton**

C1 is not yet a representative workload.

It is primarily a J2 Motion/Settling archetype with a J3-style physical-establishment segment for vacuum.

### Known structure

~~~text
Start / wafer observation
        ↓
WaferDetected / WaferStable
        │
        ├──── ClampClosed
        ├──── VacuumEstablished
        └──── AxisReady
                 ↓
           TransferReady
                 ↓
               Move
                 ↓
           ActionIntent
                 ↓
            Arbitration
                 ↓
              Safety
                 ↓
             Dispatch
                 ↓
          Physical motion
                 ↓
          AxisAtProcess
~~~

The fan-in above is semantic prerequisite structure only.

It does not assert that Clamp, Vacuum, WaferStable, and AxisReady are physically initiated at the same time or can safely overlap.

### What C1 can already test conceptually

C1 is sufficient to identify the measurement boundaries that must exist:

1. trustworthy observation / ingress boundary;
2. semantic input acceptance;
3. Runtime/decision interval;
4. ActionIntent production;
5. arbitration;
6. Safety authorization;
7. dispatch boundary;
8. vendor acknowledgement if present;
9. physical-effect observation;
10. outcome confirmation if distinct.

It is also sufficient to expose two important timing classes in one skeleton:

~~~text
vacuum establishment
    physical-condition latency

axis transfer
    motion / settling latency
~~~

### What C1 cannot yet answer

The current documentation does not provide evidence-backed values for:

- real physical vacuum-establishment distribution/envelope;
- clamp actuation time;
- axis movement profile or duration;
- settling requirement;
- vendor ingress latency;
- vendor dispatch latency;
- sensor observation latency;
- synchronous evidence/logging requirement before dispatch;
- actual Job start/end definition;
- resource contention;
- concurrency compatibility;
- target throughput / takt / UPH;
- deadline-bearing reaction edges;
- tail-latency requirement.

Therefore no `BlockingControlTax` value can yet be computed honestly.

---

## 18. Parameter Evidence Matrix

The first concrete RFC-011 workload should fill this matrix before performance measurement begins.

| Parameter | Needed to answer | Preferred evidence | Synthetic allowed? |
| --- | --- | --- | --- |
| Job start / completion boundary | define T_Job_CP | target equipment requirement / operation definition | Only for sensitivity |
| Operation dependency graph | identify critical path | target sequence / control design / trace | Only for sensitivity |
| Resource ownership / conflicts | concurrency critical path | equipment/resource model | Only for sensitivity |
| Physical duration envelope | separate P from G_sync | production trace / commissioning data / vendor spec | Yes, but not viability evidence |
| Ingress/egress latency | isolate vendor boundary | measured adapter/device path | Yes, but not viability evidence |
| Control-decision locations | count reaction paths | Ganglion semantic model / canonical trace | Yes for exploratory modeling |
| Required synchronous evidence | define G_sync | architecture/evidence guarantee | No silent assumption |
| Deadline-bearing edges | test response viability | equipment/safety/control requirement | No invented deadline |
| Event/burst profile | sustained load / queue relevance | trace / workload requirement | Yes for sensitivity |
| Failure/timeout path | recovery timing relevance | control/recovery requirement | Yes for exploratory coverage |

### Evidence interpretation rule

A synthetic parameter set may answer:

> How sensitive would control tax be if the equipment had this timing shape?

It may not answer:

> Is Ganglion viable for the target equipment?

The latter requires target-relevant evidence.

---

## 19. C1 Selection Result

RN-002 now resolves two questions.

### Resolved — minimal timing coverage

Use:

~~~text
J1 Discrete / Short-Cycle
J2 Motion / Settling
J3 Process / Dwell
+
Concurrency / Resource Contention overlay
~~~

### Resolved — first canonical semantic skeleton

Use the already documented TransferCell as:

~~~text
C1 TransferCell
    = J2 primary
    + J3 physical-establishment segment
~~~

Do not invent a new equipment example merely to begin RFC-011 measurement research.

### Unresolved — deployment-relevant parameterization

Current Ganglion documentation provides semantic examples, not enough physical timing evidence to claim representativeness.

Therefore the next evidence-bearing question is:

> What target-relevant evidence can populate C1's physical-duration, vendor-boundary, deadline, concurrency, and synchronous-evidence parameters?

Until that evidence exists, deeper Runtime benchmark expansion remains deferred.


---

## 20. Repository Timing-Evidence Audit

After selecting C1, the repository was checked for existing timing evidence that might already populate its parameters.

### 20.1 TransferCell source contains logical-time values

The current `examples/TransferCell.ganglion` contains:

~~~text
watchdog CommunicationLost
    timeout 1000ms

debounce WaferStable
    quiet 50ms

sequence Transfer
    from StartTransfer
    delay 10ms
    steps Clamp, Vacuum, Move
~~~

These values are part of Ganglion's deterministic temporal semantics.

The authoring/compiler design lowers source durations into the runtime temporal model, including deterministic sequence circuit structure.

They do **not** establish measured physical durations for:

- clamp actuation;
- vacuum establishment;
- axis movement;
- vendor I/O;
- real equipment reaction.

Therefore:

> `10ms / 50ms / 1000ms` in the example must not be reused as C1 physical timing parameters.

### 20.2 Virtual Vendor intentionally provides no physical-time model

The M17 Virtual Vendor:

- performs no actual hardware I/O;
- creates no autonomous task/thread/timer;
- never calls `Thread.Sleep` or `Task.Delay`;
- does not use wall-clock time for semantic timestamps;
- accepts logical `NcsTime` explicitly.

This makes it a deterministic contract reference.

It also means Virtual Vendor cannot provide target-representative:

~~~text
V_in latency
V_out latency
physical actuation duration
network jitter
device scan/update latency
~~~

Using its elapsed benchmark cost as a physical vendor model would be a category error.

### 20.3 Existing performance harness measures components, not C1 end-to-end timing

The current performance harness separately measures areas including:

~~~text
reference-runtime-events
virtual-vendor-hardware-ingress
execution-log-canonical-append
recovery-checkpoint-serialize
static-log-verifier-records
~~~

These are useful cost-characterization measurements.

They do not currently constitute:

~~~text
trusted equipment observation
→ vendor ingress
→ SemanticInput
→ Runtime
→ ActionIntent
→ Arbitration
→ Safety
→ recovery-safe dispatch
→ vendor egress
→ physical effect / confirmation
~~~

for C1.

Therefore the existing harness can help attribute software cost later, but it cannot by itself establish Job-level BlockingControlTax.

### 20.4 Existing vendor conformance policy already requires HIL for timing claims

`docs/VENDOR_ADAPTER_CONFORMANCE.md` explicitly separates:

~~~text
contract / simulator evidence
from
hardware-in-the-loop / field evidence
~~~

and identifies real scan/update ordering plus observed latency/jitter as HIL evidence required before a real adapter is described as field-validated.

This aligns directly with RN-002's parameter-evidence hierarchy.

---

## 21. Evidence-Gap Conclusion

The repository audit changes the next-step question from:

> Do we already have enough timing data hidden in existing examples/tests?

to:

> No. We have semantic structure and component-cost evidence, but not target-representative physical timing evidence.

Current evidence classes are now explicit:

| Evidence | Exists? | Appropriate use |
| --- | --- | --- |
| C1 semantic skeleton | Yes | define control/effect boundaries |
| Logical-time temporal values | Yes | semantic correctness / temporal behavior |
| Runtime/component elapsed benchmarks | Yes | software cost characterization |
| Virtual Vendor contract behavior | Yes | deterministic integration/reference behavior |
| Real vendor ingress/egress latency | No | required for deployment timing |
| Real physical operation durations | No | required for T_Job_CP |
| Real jitter/tail behavior | No | required for stable timing claims |
| Target deadline requirements | Not established | required for deadline viability |
| Target throughput/takt/UPH requirement | Not established | required for operational significance |

### Consequence

RFC-011 should **not** add another synthetic Runtime experiment merely to fill this gap.

The minimum next evidence must come from one of two paths:

~~~text
A. Target-relevant evidence
   equipment requirement / trace / commissioning data / vendor spec / HIL

or

B. Explicit sensitivity research
   synthetic parameter ranges
   used only to discover which measurements/thresholds would matter
   not to claim target viability
~~~

Path A can support a future viability conclusion.

Path B can only reduce uncertainty about what evidence is worth collecting.

This distinction should remain explicit in every subsequent RFC-011 experiment.


---

## 22. Target-Requirement Audit

A repository-wide search was performed for accepted numeric equipment requirements such as:

~~~text
UPH
takt
cycle-time requirement
physical latency requirement
jitter requirement
physical deadline
equipment throughput requirement
~~~

No accepted target-equipment numeric requirement was found.

The repository contains temporal examples and logical-time contracts, but these are not equivalent to physical performance requirements.

Consequences:

- RFC-011 cannot yet declare an acceptable BlockingControlTax threshold;
- RFC-011 cannot yet declare a universal P95/P99 target;
- the existing example `within 1500ms` must remain an illustrative temporal contract;
- no current repository number can support a claim that Ganglion is fast enough or too slow for a target machine.

This is an evidence gap, not a Runtime defect.

---

## 23. Control-Tax Value Bound

Even without choosing an acceptable threshold, BlockingControlTax gives a useful first-principles upper bound on optimization value.

Let:

~~~text
G = current non-overlapped Ganglion blocking time on the Job critical path
B = all other critical-path time after overlap accounting
T = B + G

C = BlockingControlTax = G / T
~~~

If every bit of `G` could hypothetically be reduced to zero while all other behavior stayed unchanged:

~~~text
current throughput    ∝ 1 / T
best-case throughput  ∝ 1 / (T - G)
                      = 1 / (T × (1 - C))
~~~

Therefore the **absolute best-case relative throughput improvement** from eliminating all blocking Ganglion time is:

~~~text
MaxThroughputGain
    = C / (1 - C)
~~~

This is an upper bound, not a prediction.

| Current BlockingControlTax | Maximum throughput gain if all blocking Ganglion cost vanished |
| ---: | ---: |
| 0.1% | ~0.10% |
| 1% | ~1.01% |
| 2% | ~2.04% |
| 5% | ~5.26% |
| 10% | ~11.11% |
| 20% | 25% |

The table does **not** define acceptable tax levels.

Its purpose is to prevent optimization work from being justified by a large microbenchmark ratio when the corresponding Job-level value is mathematically bounded to be small.

### Important qualification

This bound applies to **throughput / cycle-time improvement** only.

It says nothing about a deadline-bearing reaction edge.

A Job with 1% BlockingControlTax can still be operationally invalid if one required observation→dispatch response misses its physical deadline.

Therefore RFC-011 must retain two independent decision axes:

~~~text
Axis A — Job throughput significance
    BlockingControlTax
    maximum cycle / throughput value at stake

Axis B — Reaction-path viability
    T_reaction for each deadline-bearing edge
    compared with an explicit target requirement
~~~

Neither axis may substitute for the other.

---

## 24. Current Research Boundary

At this point RFC-011 has enough evidence to avoid two unproductive directions:

### Do not do this

~~~text
existing logical-time demo value
→ pretend it is physical timing
→ calculate control tax
~~~

and:

~~~text
large Runtime microbenchmark ratio
→ assume large machine-throughput value
→ optimize hotspot
~~~

### Evidence-bearing next step

The unresolved decision now has a precise input requirement:

> Obtain target-relevant values for C1, or explicitly choose sensitivity-only parameter ranges while preserving the fact that they cannot establish deployment viability.

Minimum target-relevant inputs are:

~~~text
T_Job_CP or enough operation durations/dependencies to derive it
V_in / V_out measured or specified behavior
deadline-bearing observation→action requirements
actual resource/concurrency assumptions
which evidence/recovery operations are synchronous before dispatch
~~~

Once these exist, existing component benchmarks and RN-001 cost findings can be mapped onto equipment significance.


---

## 25. Optimization-Significance Sensitivity Model

The current evidence gap does not prevent RFC-011 from bounding the value of a proposed optimization.

The correct question is not:

> How large is the microbenchmark speedup?

It is:

> What fraction of the equipment-critical path can that speedup actually change?

### 25.1 Job-throughput sensitivity

Let:

~~~text
T = current Job critical-path time

G = Ganglion blocking time on that critical path

C = G / T
    = BlockingControlTax

f = fraction of G attributable to the candidate cost center
    0 <= f <= 1

s = speedup of that cost center
    s >= 1
~~~

After the optimization:

~~~text
G_new
    = G × ((1 - f) + f / s)

T_new
    = T - f × G × (1 - 1/s)

    = T × [1 - C × f × (1 - 1/s)]
~~~

Therefore the relative throughput improvement is bounded by:

~~~text
ThroughputGain(C, f, s)
    = 1 / [1 - C × f × (1 - 1/s)] - 1
~~~

This is the Job-level equivalent of the general performance principle that accelerating only one fraction of a workload limits total-system improvement.

### 25.2 Infinite-speed upper bound for one cost center

Even if the selected cost center became free:

~~~text
s → ∞
~~~

the maximum relative throughput gain is:

~~~text
MaxGain(C, f)
    = C × f / (1 - C × f)
~~~

This is useful before implementation because it can disqualify low-value optimization directions without knowing how to optimize them.

Example interpretation:

~~~text
BlockingControlTax = 5%
candidate cost center = 20% of Ganglion blocking time

C × f = 1% of total Job critical path

Even deleting that cost center completely
cannot improve throughput by more than ~1.01%.
~~~

No acceptability judgment is implied by 1.01%; the point is only to quantify the maximum value at stake.

### 25.3 Interpreting RN-001 / E12 correctly

Corrected E12 showed that current Ganglion execution was roughly 75x–88x more expensive than the bare dependency-aware incremental lower bound in that hosted-runner experiment.

That ratio is important for software cost attribution.

It is **not** a machine-throughput multiplier.

For sensitivity only, suppose:

~~~text
C = 1%
f = 100% of Ganglion blocking time
s = 80x
~~~

Then:

~~~text
ThroughputGain
    ≈ 0.997%
~~~

Even an 80x reduction of the entire blocking Ganglion portion would produce only about 1% throughput improvement if Ganglion occupied 1% of the actual Job critical path.

Conversely, if Ganglion occupied a large fraction of a short-cycle Job, the same software improvement could be operationally important.

Therefore:

> E12 establishes that software optimization headroom exists; C1 timing evidence determines whether that headroom has equipment value.

The `C = 1%` example is synthetic sensitivity analysis only.

---

## 26. Reaction-Path Sensitivity Model

Job throughput and reaction deadlines require different equations.

For one deadline-bearing observation → dispatch edge, let:

~~~text
R = current measured reaction-path latency

D = required physical reaction deadline

G_edge = Ganglion-owned synchronous time on that reaction path

f = candidate fraction of G_edge

s = speedup of that candidate
~~~

The optimized reaction latency is:

~~~text
R_new
    = R - f × G_edge × (1 - 1/s)
~~~

### 26.1 Maximum removable latency

If the candidate cost center became free:

~~~text
MaxLatencyReduction
    = f × G_edge
~~~

If:

~~~text
R - D > f × G_edge
~~~

then that cost center **cannot possibly repair the deadline miss**, even with infinite speedup.

That is a strong research stopping rule.

Do not optimize a component that mathematically cannot close the observed deadline deficit.

### 26.2 Minimum candidate speedup required to meet a deadline

Let:

~~~text
Deficit = R - D
~~~

For a missed deadline where `Deficit > 0`, a candidate can only solve the problem if:

~~~text
Deficit < f × G_edge
~~~

When that condition holds, the minimum theoretical speedup is:

~~~text
s_required
    >= 1 / [1 - Deficit / (f × G_edge)]
~~~

This is again a feasibility bound, not an implementation target.

Real optimization normally has secondary costs and therefore needs more margin than the idealized bound.

### 26.3 No deadline, no deadline verdict

If `D` is unknown, RFC-011 may measure `R` but cannot label it acceptable or unacceptable.

The correct conclusion is:

> reaction latency measured; deployment requirement missing.

Do not invent `D` from a logical-time timeout, vendor example, or typical industry value.

---

## 27. Evidence Acquisition Ladder

RN-002 now defines a strict evidence order.

### L0 — Semantic skeleton

Already available:

~~~text
C1 TransferCell
~~~

Purpose:

- identify semantic boundaries;
- identify candidate observation/action edges;
- identify physical-effect stages.

This level cannot support physical-timing conclusions.

### L1 — Deployment / equipment requirement

Need:

- Job/cycle objective where applicable;
- throughput/takt/UPH objective where applicable;
- deadline-bearing observation → action requirements;
- environment/deployment identity.

Purpose:

> define what "fast enough" means.

Without L1, elapsed-time measurements are descriptive only.

### L2 — Physical critical-path evidence

Need:

- operation dependencies;
- resource constraints;
- physical duration envelopes;
- allowed overlap/concurrency;
- Job start/completion boundary.

Purpose:

> derive `T_Job_CP` and identify whether software can affect it.

### L3 — End-to-end control-path evidence

Need measured/traceable:

~~~text
V_in
→ SemanticInput
→ Runtime
→ ActionIntent
→ Arbitration
→ Safety
→ recovery-safe dispatch
→ V_out
~~~

Purpose:

- derive `T_reaction`;
- derive `T_G_blocking`;
- calculate BlockingControlTax;
- separate Ganglion cost from vendor/physical cost.

### L4 — Cost attribution

Only if L1–L3 show a decision-relevant problem, decompose Ganglion cost into categories such as:

- scheduler / queue / event identity;
- evidence / trace;
- provenance;
- allocation / GC;
- checkpoint/recovery;
- vendor-boundary processing;
- other synchronous work.

RN-001 / E11 / E12 become especially useful at this level.

### L5 — Stability / capacity evidence

Only when needed for the decision:

- P95/P99/P99.9;
- jitter;
- soak;
- sustained allocation/GC;
- overload/backpressure;
- dedicated-host replication;
- deployment-profile comparison.

This ordering is deliberate:

~~~text
requirement
→ physical critical path
→ end-to-end control cost
→ only then hotspot attribution
~~~

not:

~~~text
hotspot
→ optimize
→ hope it matters to equipment
~~~

---

## 28. Measurement Priority Rules

The evidence ladder produces several research stopping rules.

### Rule A — No requirement, no acceptability claim

If L1 is missing:

- measure only to characterize;
- do not declare viable/non-viable;
- do not invent a threshold.

### Rule B — No critical-path membership, no throughput justification

If a software cost does not delay the actual Job critical path:

- it may still matter for CPU/memory/tail interference;
- it does not directly justify cycle-time optimization.

### Rule C — Insufficient maximum gain, stop that optimization branch

If:

~~~text
MaxGain(C, f)
~~~

is too small to change the project decision under the actual requirement, defer that cost center.

The phrase "too small" must be judged against the equipment requirement, not a universal percentage.

### Rule D — Deadline deficit larger than removable candidate time, stop that candidate

If:

~~~text
R - D > f × G_edge
~~~

the candidate cannot solve the deadline problem.

Investigate another stage or architecture boundary instead.

### Rule E — Only measure tails when tails can change the decision

Do not run dedicated-host P99 campaigns merely because tail metrics are generally interesting.

Activate them when:

- a deadline has limited slack;
- GC/interference is suspected;
- sustained load changes the mean-path conclusion;
- overload behavior is decision-bearing.

---

## 29. External Timing-Semantics Check

Industrial timing terminology reinforces the separation adopted here.

OPC UA Safety defines **safety function response time** as a worst-case elapsed path from safety-sensor actuation until the corresponding safe actuator state is achieved, including the presence of faults.

Reference:

- OPC Foundation — OPC UA Part 15: Safety, safety function response time
- https://reference.opcfoundation.org/specs/OPC-10000-15/3.1.1.10

This is not a Ganglion requirement and RN-002 makes no safety-certification claim.

It is useful because it independently demonstrates that an important physical response requirement can be defined over an end-to-end sensor→actuator path rather than by average Job cycle time.

Likewise, general system-performance analysis has long established that speeding one portion of a workload cannot produce arbitrary whole-system speedup.

Reference:

- NIST, Computer Performance Evaluation material discussing Amdahl's Law
- https://nvlpubs.nist.gov/nistpubs/Legacy/SP/nbsspecialpublication500-95.pdf

RN-002 applies that principle specifically to equipment Job critical paths.

---

## 30. Final RN-002 Conclusion

**Status: CONCLUDED — workload/timing research frame established; deployment viability remains unresolved.**

RN-002 resolves the RFC-011 framing problem without inventing target-equipment data.

### Established

~~~text
Timing coverage:
    J1 Discrete / Short-Cycle
    J2 Motion / Settling
    J3 Process / Dwell
    + concurrency/resource overlay

First canonical skeleton:
    C1 TransferCell

Primary throughput metric:
    BlockingControlTax
        = T_G_blocking / T_Job_CP

Independent deadline metric:
    T_reaction
        observation → required dispatch boundary

Optimization significance:
    bounded by critical-path share,
    not by microbenchmark speedup alone
~~~

### Confirmed evidence gap

The current repository does not contain accepted target-equipment numeric:

- Job/cycle requirement;
- takt/UPH requirement;
- physical reaction deadline;
- vendor latency/jitter profile;
- physical operation duration envelope.

Existing logical-time examples and Virtual Vendor behavior must not be substituted for those values.

### Next RFC-011 decision input

The highest-value new evidence is now:

> L1 target requirement plus L2 C1 physical critical-path parameterization.

Once L1/L2 exist, measure only the minimum L3 end-to-end control path required to calculate Job-level significance and reaction-path viability.

Only a decision-relevant L3 result should activate L4/L5 hotspot, tail, GC, AOT, provenance, parallelism, or dedicated-host research.

No Runtime optimization is authorized by RN-002.

---

## 31. Reopening Conditions

Reopen RN-002 only if new evidence changes the workload/timing frame itself, for example:

- a target workload has a fundamentally different timing structure not covered by J1/J2/J3;
- continuous closed-loop/regulatory control becomes a direct Ganglion responsibility;
- distributed control timing becomes part of the target architecture;
- concurrency/resource effects cannot be represented as an overlay;
- physical-effect/recovery research changes the meaning of Job completion or synchronous control work;
- a real deployment demonstrates that the current control-tax/reaction-path decomposition omits a decision-critical timing category.

Do not reopen RN-002 merely because a new Runtime hotspot, optimization technique, framework, or benchmark becomes available.
