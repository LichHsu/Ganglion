# Research Index

**Status:** Active research index  
**Authority:** Informational index only; does not authorize implementation.

Ganglion is maintenance-by-default after completion of M21. M21 was the first Equipment-semantic implementation slice promoted from the converged research framework and is now complete. This index tracks formally recognized research topics derived from `GANGLION_EVOLUTION_DIRECTION_BASELINE.md`; the index itself does not authorize further implementation.

## Governance

Ideas enter through `RESEARCH_BACKLOG.md`.

A topic becomes an RFC only when it is worth structured research.

An RFC may end as:

- Accepted for design
- Needs more research
- Deferred
- Rejected
- Superseded / Merged

Implementation may begin only after an accepted direction is converted into an owning SDD plus an explicit acceptance contract under the existing project lifecycle rules.

### Research modes

Research is intentionally cyclic rather than permanently exploratory.

~~~text
Exploration
    ↓
Decision framing
    ↓
Convergence
    ↓
Evidence / conclusion
    ↓
Dormant / monitor
    ↓
explicit reopen trigger
    └──────────────→ Exploration
~~~

- **Exploration** collects potentially useful concepts and prior art before the decision boundary is clear.
- **Convergence** starts from an explicit decision target, identifies only the uncertainties that can change that decision, and gathers the minimum evidence needed to resolve them.
- **Dormant / monitor** means the current evidence is sufficient for the present decision. It does not mean the conclusion is immutable.

After the broad post-M20 collection pass, active research defaults to **Convergence** unless an explicit reopen trigger justifies renewed exploration.

### Reversible convergence / reopening mechanism

A concluded, deferred, rejected, or otherwise dormant research topic may be reopened. Reopening requires an explicit trigger that can plausibly change the prior conclusion.

Valid triggers include:

- new empirical evidence that contradicts or materially weakens the prior conclusion;
- a new equipment, product, deployment, timing, safety, or assurance requirement that invalidates an assumption;
- a material architecture, runtime, toolchain, or hardware change that changes the evidence boundary;
- an operational failure or representative workload that exposes behavior the prior research did not cover;
- a contradiction between research conclusions that blocks a project-level decision;
- evidence that the existing framing cannot answer the decision it was intended to support.

The following are not sufficient reopening triggers by themselves:

- more papers or technologies exist;
- a technique is interesting or fashionable;
- a microbenchmark might be improved;
- an implementation hotspot is visible without Job-level significance;
- a desire to optimize without evidence that the optimization can change the research decision.

When reopening a topic, record:

1. the prior conclusion;
2. the explicit reopen trigger;
3. which prior assumption or evidence boundary changed;
4. the new decision target;
5. the minimum additional evidence required.

Prior evidence and conclusions remain part of the record. Reopening extends the evidence chain; it does not erase history.

A concise closure statement should therefore be interpreted as:

> Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.

## Post-M20 Research North Star

The current research program is intended to answer one overarching question:

> Can Ganglion become a practical equipment-control platform whose differentiating guarantees are operationally affordable?

For current research, that means determining whether Ganglion can simultaneously sustain:

- correct and deterministic control semantics;
- explicit Safety authority;
- recovery-safe physical-effect handling;
- causal/evidence/verification guarantees where required;
- sufficient Job-level latency and throughput;
- maintainable single-stack C#/.NET engineering.

This North Star is a **research decision target**, not a promise that every listed capability must be maximized independently.

An active research question should be able to state:

1. which North-Star uncertainty it addresses;
2. what evidence could change the current conclusion;
3. what result would be sufficient to stop or defer that line of research.

If a question cannot identify a plausible decision-changing result, it should remain backlog context rather than active research.

## Research topics

| ID | Topic | RFC | Status | Implementation commitment |
| --- | --- | --- | --- | --- |
| R1 | Causal Execution Model | RFC-001 | Accepted | No |
| R2 | Equipment Semantic Model | RFC-002 | Accepted | No |
| R3 | Control Contract Model | RFC-003 | Accepted | No |
| R4 | Deterministic Model Explorer | RFC-004 | Deferred — awaiting bounded explorer prototype evidence | No |
| R5 | Physical Effect / Recovery Model | RFC-005 | Accepted | No |
| R6 | Engineering Diagnostics Model | RFC-006 | Accepted | No |
| R7 | Evidence / Assurance Model | RFC-007 | Accepted | No |
| R8 | Product Engineering Model | RFC-008 | Accepted | No |
| R9 | Studio / Causal Twin Model | RFC-009 | Accepted | No |
| R10 | External Formal / AI / Attestation | RFC-010 | Proposed | No |
| R11 | Execution Performance and Physical Timing | RFC-011 | Deferred — awaiting target/deployment evidence | No |

## Architecture promotion state

RN-064 records the first post-convergence lifecycle promotion.

```text
Accepted research
    -> architecture convergence
    -> M21 Equipment Semantic Slice
    -> SDD 28 + M21 Acceptance + ADR-026
```

M21 consumes only the minimum subset needed for the first vertical slice:

- RFC-002 canonical Equipment semantics and projection;
- RFC-003 OperationInvocation identity boundary, without Procedure execution;
- RFC-001 root-Spike/provenance identity needed for correspondence;
- existing RFC-005/006/007 boundaries without implementing their deferred evidence surfaces.

RFC-004 remains Deferred, RFC-011 remains Deferred, and RFC-010 remains Proposed/untriggered. RN-064 does not reopen them.

RFC rows below continue to show `Implementation commitment = No` because RFC acceptance itself did not authorize implementation; M21 authorization comes from the separate SDD/Acceptance lifecycle promotion.
## Research collection policy

The broad post-M20 collection pass is complete. The backlog remains the preservation layer for useful concepts, but active work is now **convergence-by-decision** rather than collection-by-default.

Accordingly:

- existing Triaged ideas remain available for future research;
- overlap with an existing RFC is not a reason to delete an idea;
- cross-domain concepts may still influence more than one RFC;
- a Triaged idea is not yet Merged, Rejected, Accepted, or Promoted;
- absence from the initial RFC split does not imply rejection;
- new IDEA expansion should occur only when evidence exposes a genuinely distinct concept or an explicit reopen trigger requires renewed exploration.

The purpose of the backlog is to preserve optionality without forcing every recorded idea into active research.

Active RFC work should start from:

~~~text
Decision target
→ decision-changing uncertainty
→ minimum evidence
→ conclusion
~~~

rather than from the existence of additional interesting questions.

## Cross-domain research inventory

| Idea | Domain | Primary question for Ganglion | Related RFCs |
| --- | --- | --- | --- |
| IDEA-001 | Supervisory Control Theory | What can software actually control or prevent? | RFC-002, RFC-003, RFC-004 |
| IDEA-002 | DES Diagnosability | Can a hidden fault be inferred in finite time, before danger? | RFC-005, RFC-006 |
| IDEA-003 | Epistemic / Knowledge Semantics | What is physically true versus what the controller knows? | RFC-001, RFC-005, RFC-006 |
| IDEA-004 | STPA / STAMP | In what ways can a control action become unsafe? | RFC-003, RFC-005, RFC-007 |
| IDEA-005 | Structural Actual Causality | Which provenance contributors are actual causes under intervention? | RFC-001, RFC-006 |
| IDEA-006 | Assume–Guarantee Contracts | Can equipment modules be verified compositionally? | RFC-002, RFC-003, RFC-004 |
| IDEA-007 | Translation Validation / Proof-Carrying Artifacts | Can compiled artifacts carry independently checkable compilation evidence? | RFC-007, RFC-010 |
| IDEA-008 | Assurance Cases | Can claims, arguments, assumptions, and evidence be generated as one assurance structure? | RFC-007 |
| IDEA-009 | Multiple Time Semantics | When did something happen, when was it observed, and when did it enter logical semantics? | RFC-001, RFC-005, RFC-007 |
| IDEA-010 | Typestate / Protocol Types | Can illegal lifecycle transitions become structurally unrepresentable? | RFC-005, RFC-008 |
| IDEA-011 | Capability-Based Authority | Can physical actuation authority be represented as an explicit unforgeable capability? | RFC-005, RFC-008 |
| IDEA-012 | Hybrid Systems / Control Barrier Functions | How should discrete Ganglion decisions contract with continuous physical controllers? | RFC-005, RFC-010 |
| IDEA-013 | Process Mining / Conformance Alignment | Can production logs reveal unknown recurrent or deviant behavior? | RFC-006, RFC-007 |
| IDEA-014 | Shield / Supervisor Synthesis | Can safety properties synthesize minimally invasive runtime enforcement? | RFC-003, RFC-004, RFC-005 |
| IDEA-015 | Model-Based Diagnosis / Abduction | Can observations generate explicit competing fault explanations and discriminating measurements? | RFC-005, RFC-006 |
| IDEA-016 | Petri-Net Liveness / Boundedness / Deadlock | Can structural concurrency/resource properties complement event-network analysis? | RFC-002, RFC-004 |
| IDEA-017 | DES Opacity / Information Release | What may observers infer from exposed telemetry/evidence? | RFC-006, RFC-007, RFC-009 |
| IDEA-018 | Signal Temporal Logic / Robustness | Can continuous-valued temporal requirements expose safety margin, not only pass/fail? | RFC-003, RFC-005, RFC-010 |
| IDEA-019 | Fault Tree Analysis | Can hazards be related to minimal causal combinations and executable contracts? | RFC-003, RFC-005, RFC-007 |
| IDEA-020 | Runtime Assurance / Simplex | How can untrusted/advanced controllers coexist with a trusted safety controller? | RFC-005, RFC-010 |
| IDEA-021 | MBSE / Digital Thread Traceability | Can requirement → model → artifact → execution → evidence stay linked end to end? | RFC-002, RFC-003, RFC-007, RFC-009 |
| IDEA-022 | Graceful Degradation / Resilience | Can degraded service modes remain explicit, bounded, and verifiable? | RFC-005, RFC-008, RFC-010 |
| IDEA-023 | Fault Containment / Common-Cause Independence | Can failures be prevented from invalidating supposedly independent control/evidence paths? | RFC-005, RFC-007, RFC-008 |
| IDEA-024 | Event Calculus / Action-and-Change Reasoning | Can event → fluent/state semantics clarify high-level equipment reasoning? | RFC-001, RFC-002, RFC-003, RFC-006 |
| IDEA-025 | Provenance Algebra / Semiring Provenance | Can causal/provenance composition have algebraic semantics instead of ad-hoc graph rules? | RFC-001, RFC-006, RFC-007 |
| IDEA-026 | WCET / Schedulability / Physical Timing Assurance | How should logical-time correctness be related to physical deadline guarantees? | RFC-005, RFC-010 |

| IDEA-027 | Ownership / Affine Resource Semantics | Can one-shot authority and exclusive mutable state become structural invariants? | RFC-001, RFC-005, RFC-008 |
| IDEA-028 | Explicit Trusted Boundary / Unsafe Budget | Can hardware/FFI/actuation escape hatches be isolated and auditable like Rust unsafe? | RFC-005, RFC-007, RFC-008, RFC-010 |
| IDEA-029 | Marker Capabilities for Transfer / Sharing | Can cross-thread/process/replay safety properties propagate compositionally through types? | RFC-001, RFC-005, RFC-007, RFC-008 |
| IDEA-030 | Exhaustive Sum Types / Result-First Failure Modeling | Can evidence/fault/lifecycle states be made exhaustive instead of bool/null/exception-driven? | RFC-005, RFC-006, RFC-007 |
| IDEA-031 | Minimal Runtime / Allocation Discipline | Can a smaller trusted execution core reduce timing and assurance complexity? | RFC-005, RFC-010 |
| IDEA-032 | Explicit Panic / Fatal-Failure Policy | Can unrecoverable software failure behavior be an explicit deployment contract? | RFC-005, RFC-008, RFC-010 |
| IDEA-033 | Trusted-Boundary Audit Tooling / Dynamic Soundness Checking | Can trusted-boundary violations receive dedicated analyzers and runtime verification tooling? | RFC-007, RFC-010 |
| IDEA-034 | Safety-Critical Toolchain / Assured Subset Governance | What can Ganglion learn from qualified compiler/library subsets such as Ferrocene? | RFC-007, RFC-010 |
| IDEA-035 | Second-Language / Rust Implementation Path | Should Ganglion add a Rust/native implementation path? Current disposition: Rejected. | RFC-010 |

| IDEA-036 | Performance Budget / Control SLO | What explicit latency/throughput/resource envelope must each deployment satisfy? | RFC-011 |
| IDEA-037 | End-to-End Control Latency Decomposition | Where is time spent from physical input to authorized dispatch? | RFC-005, RFC-011 |
| IDEA-038 | Tail Latency / Jitter | How stable is control-path timing under realistic load and long runs? | RFC-011 |
| IDEA-039 | Throughput / Machine Cycle Overhead | How much control work can Ganglion process without reducing equipment throughput? | RFC-008, RFC-011 |
| IDEA-040 | Overload / Backpressure / Admission Control | What happens when inputs arrive faster than safe processing capacity? | RFC-005, RFC-011 |
| IDEA-041 | Allocation / GC / Memory Discipline | How do managed allocations and GC affect tail latency and sustained throughput? | RFC-010, RFC-011 |
| IDEA-042 | Representative Benchmark Corpus | Which canonical workloads prevent meaningless microbenchmark optimization? | RFC-011 |
| IDEA-043 | Deployment Performance Profiles | How are performance claims bound to runtime/OS/hardware/configuration identity? | RFC-007, RFC-011 |
| IDEA-044 | Observability / Evidence Performance Tax | What runtime cost do causal logs, evidence, and diagnostics impose? | RFC-001, RFC-006, RFC-007, RFC-011 |
| IDEA-045 | Performance Regression Gates | How should CI reject changes that preserve semantics but materially reduce viable throughput/latency? | RFC-011 |
| IDEA-046 | .NET JIT / AOT / GC Runtime Profiles | Which .NET execution modes best fit specific control workloads? | RFC-010, RFC-011 |
| IDEA-047 | Cache / Data Layout / Hot-Path Architecture | Can event queues, state tables, and graph traversal be optimized without semantic drift? | RFC-001, RFC-011 |
| IDEA-048 | Parallelism with Deterministic Equivalence | Can independent work execute concurrently while preserving the reference observable order? | RFC-001, RFC-004, RFC-011 |
| IDEA-049 | Performance-Aware Contract / Capacity Validation | Can deployment reject artifacts whose estimated demand exceeds an approved platform profile? | RFC-003, RFC-007, RFC-011 |
| IDEA-050 | Job-Level Throughput / Physical Dwell Model | How should control overhead be evaluated against real Job cycle time and unavoidable physical waits? | RFC-008, RFC-011 |
| IDEA-051 | Maintainability / Single-Language Cost Model | How should ecosystem, staffing, tooling, FFI, and duplicated-runtime cost influence optimization decisions? | RFC-008, RFC-010, RFC-011 |
| IDEA-052 | Incremental Evaluation / Dependency Slicing | Can one input change recompute only the semantic slice that can actually be affected? | RFC-001, RFC-011 |
| IDEA-053 | Compile-Time Partial Evaluation / Constant Folding | Which immutable deployment facts can be resolved before Runtime? | RFC-002, RFC-011 |
| IDEA-054 | Control-Graph Simplification / Dead-Path Elimination | Can redundant or unreachable control structure be removed with provable semantic equivalence? | RFC-002, RFC-004, RFC-011 |
| IDEA-055 | Intra-Job Critical-Path Optimization | Can operations inside one Job be reordered/overlapped safely to shorten its critical path? | RFC-002, RFC-008, RFC-011 |
| IDEA-056 | Inter-Job Pipelining / Physical-Dwell Hiding | Can independent Jobs use otherwise idle resources while another Job waits on physics? | RFC-002, RFC-008, RFC-011 |
| IDEA-057 | Resource-Aware Job Scheduling / Station Utilization | Can semantic resource/constraint models improve station utilization without violating safety or causality? | RFC-002, RFC-003, RFC-008, RFC-011 |
| IDEA-058 | Design-Time Cycle Estimation / Optimization Guidance | Can Ganglion estimate Job critical paths and show what is actually worth optimizing? | RFC-004, RFC-008, RFC-011 |
| IDEA-059 | Optimization Equivalence / Reference Semantics | How do optimized execution plans prove observational equivalence to the reference semantics? | RFC-001, RFC-004, RFC-007, RFC-011 |

These are collection targets, not a ranking.

## Status vocabulary

- **Proposed** — identified as a structured research topic but not yet investigated enough for a recommendation.
- **Researching** — active research or design comparison is underway.
- **Accepted** — direction is accepted for conversion into one or more SDD proposals.
- **Needs Research** — important unresolved questions block a recommendation.
- **Deferred** — valid topic, but there is no current trigger to continue.
- **Rejected** — researched and intentionally not pursued.
- **Superseded** — replaced by another RFC or direction.
- **Merged** — absorbed into another RFC.

## Promotion rule

A topic may move from RFC to SDD only when the RFC explicitly addresses:

1. product value;
2. architecture fit;
3. determinism impact;
4. safety impact;
5. replay/snapshot impact;
6. recovery/physical-effect impact;
7. artifact/versioning impact;
8. independent verification impact;
9. compatibility/migration impact;
10. remaining open questions and accepted limitations.

No RFC number implies a milestone number.