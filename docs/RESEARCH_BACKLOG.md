# Research Backlog

**Purpose:** Low-cost intake for future Ganglion ideas.  
**Important:** An entry in this file is **not** a roadmap commitment, milestone, feature promise, or implementation authorization.

## Rule

> Ideas enter through the backlog. Directions change through RFC/ADR. Implementation enters through SDD + Acceptance.

## Status vocabulary

- **Inbox** — captured but not triaged.
- **Triaged** — catalogued and mapped; available for research but not active by default.
- **Hold** — potentially useful, but current conditions do not justify research; a revisit trigger should be recorded.
- **Promoted** — moved into an RFC.
- **Merged** — absorbed into another idea/RFC.
- **Rejected** — intentionally not pursued under the current evidence boundary; retained as architecture memory and reopenable only through an explicit trigger.

## Entry template

```markdown
## IDEA-NNN — Short title

Status: Inbox
Added: YYYY-MM-DD
Origin: <discussion / issue / observation>

### Idea

Short statement of the idea.

### Why it may matter

What equipment-control problem might this solve?

### Related direction

- R?
- RFC-???

### Unknowns

- ...
- ...

### Disposition

Leave empty while Inbox.

### Revisit trigger

Required when Status = Hold.
```

## Backlog preservation and activation rule

The broad post-M20 collection pass is complete.

Useful ideas remain in the backlog even when they overlap existing RFCs. The backlog preserves optionality and architecture memory; it does **not** make every recorded idea an active research task.

Current default:

~~~text
backlog item
    ↓
inactive / preserved
    ↓
activate only when tied to an explicit decision target
    or an evidence-bearing reopen trigger
~~~

Overlap is evidence of a cross-cutting concept, not a reason for deletion.

Do not create new IDEA entries merely because another interesting research question exists. Add a new idea only when evidence exposes a genuinely distinct concept that is not already represented.

A Triaged idea becomes active research only when the owning RFC or research note can state:

1. the decision it may change;
2. the uncertainty being tested;
3. the minimum evidence needed;
4. the stopping or deferral condition.

Hold or Rejected items may be revisited, but reactivation must document the trigger that changed the prior evidence boundary. Reopening extends the history rather than erasing the previous disposition.

The initial research directions are already represented by RFC-001 through RFC-011 and therefore are not duplicated merely to keep collection active.

## Backlog

## IDEA-001 — Supervisory Control Theory / Controllability

Status: Triaged  
Added: 2026-09-20  
Origin: Cross-domain control-theory research

### Idea

Study Ramadge–Wonham style supervisory control concepts: controllable versus uncontrollable events, observable versus unobservable events, nonblocking behavior, maximally permissive supervisors, and modular/decentralized control.

### Why it may matter

Ganglion currently distinguishes inputs and ActionIntent, but does not yet explicitly ask whether a required safety property is software-controllable at all. A hazard may remain reachable through plant events that software cannot disable.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-003 Control Contract Model
- RFC-004 Deterministic Model Explorer

### Unknowns

- How should controllable/uncontrollable classification bind to Equipment Model?
- Can contracts be rejected as not software-controllable?
- Can synthesis generate a supervisor without replacing the current Safety boundary?
- How does partial observation interact with deterministic logical time?

### Reference hooks

Supervisory Control Theory for discrete-event systems; controllability, observability, nonblocking supervisors, modular decomposition.

### Disposition

Research within existing RFCs first. Do not merge or promote yet.

---

## IDEA-002 — DES Diagnosability and Safe Diagnosability

Status: Triaged  
Added: 2026-09-20  
Origin: Fault-diagnosis research

### Idea

Study diagnosability: whether hidden failure events can be uniquely inferred from finite observable behavior, and whether diagnosis can occur before an unsafe state is reached.

### Why it may matter

Ganglion can represent explicit fault events, but real equipment often has latent failures inferred only from later observations.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-006 Engineering Diagnostics Model

### Unknowns

- What counts as observable evidence?
- How is finite diagnosis delay represented in logical time?
- What makes a fault safely diagnosable?
- Can Model Explorer prove non-diagnosability by constructing indistinguishable traces?

### Reference hooks

Discrete-event-system diagnosability and online diagnoser construction.

### Disposition

Retain as a cross-cutting diagnostic theory candidate.

---

## IDEA-003 — Epistemic State / Knowledge Versus Physical Truth

Status: Triaged  
Added: 2026-09-20  
Origin: Epistemic-logic and partial-observation research

### Idea

Explicitly distinguish physical truth from controller knowledge, including observed, inferred, unknown, stale, ambiguous, and contradictory evidence.

### Why it may matter

A safety decision should not silently treat “the door is closed” as equivalent to “the controller currently has sufficient evidence that the door is closed.”

### Related direction

- RFC-001 Causal Execution Model
- RFC-005 Physical Effect and Recovery Model
- RFC-006 Engineering Diagnostics Model

### Unknowns

- Is knowledge state normative runtime state or derived evidence?
- How is staleness defined without wall-clock semantics leaking into Runtime?
- Which facts may be inferred versus only directly observed?
- How does unknown differ from ambiguous or contradictory?

### Reference hooks

Knowledge-based programs, epistemic reasoning, partial-observation control.

### Disposition

Research before inventing new state enums or DSL syntax.

---

## IDEA-004 — STPA / STAMP Unsafe Control Actions

Status: Triaged  
Added: 2026-09-20  
Origin: System-theoretic safety engineering

### Idea

Use STPA-style Unsafe Control Action analysis around Ganglion control actions: unsafe provision, missing required action, unsafe timing/order, and unsafe duration/termination.

### Why it may matter

ActionIntent is already a natural unit for control-action analysis. Hazard analysis could produce machine-checkable contract candidates instead of remaining disconnected documents.

### Related direction

- RFC-003 Control Contract Model
- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Can UCA analysis produce contract skeletons without pretending to automate hazard engineering?
- How are context/process-model assumptions represented?
- How do safety-analysis artifacts retain identity into execution evidence?

### Reference hooks

STPA/STAMP and Unsafe Control Action taxonomy.

### Disposition

Retain as a safety-analysis bridge.

---

## IDEA-005 — Structural Actual Causality / Counterfactual Intervention

Status: Triaged  
Added: 2026-09-20  
Origin: Structural causal-model research

### Idea

Separate deterministic execution provenance from stronger claims of actual causality. Use controlled counterfactual intervention/replay to ask whether an observed contributor was necessary or causal under a stated model.

### Why it may matter

“Participated in computation” is not the same claim as “caused the outcome.”

### Related direction

- RFC-001 Causal Execution Model
- RFC-006 Engineering Diagnostics Model

### Unknowns

- What intervention semantics are valid for Ganglion?
- Which background conditions are held fixed?
- How are overdetermination and multiple sufficient causes explained?
- Can causal answers be deterministic and model-explicit?

### Reference hooks

Halpern–Pearl actual causality and counterfactual reasoning.

### Disposition

Keep separate from ordinary provenance until semantics are understood.

---

## IDEA-006 — Assume–Guarantee Contracts / Compositional Refinement

Status: Triaged  
Added: 2026-09-20  
Origin: Contract-based CPS design

### Idea

Give modules/components explicit assumptions and guarantees, with composition and refinement rules.

### Why it may matter

Large equipment cannot scale indefinitely as one monolithic global model. Module contracts may allow local reasoning while preserving system-level guarantees.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-003 Control Contract Model
- RFC-004 Deterministic Model Explorer

### Unknowns

- What is a Ganglion component boundary?
- Which assumptions are environmental versus upstream software guarantees?
- How is refinement checked across artifact versions?
- Can contract composition avoid state explosion?

### Reference hooks

Assume–guarantee contracts and hierarchical/compositional cyber-physical design.

### Disposition

Retain as a scaling mechanism candidate.

---

## IDEA-007 — Translation Validation / Certifying Compiler / Proof-Carrying Artifact

Status: Triaged  
Added: 2026-09-20  
Origin: Compiler assurance and proof-carrying-code research

### Idea

Study independently checkable evidence that a particular compiled Ganglion artifact is a correct lowering of its source/model, rather than trusting compiler correctness alone.

### Why it may matter

Canonical bytes prove identity, not that compilation preserved intended semantics.

### Related direction

- RFC-007 Evidence and Assurance Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Which lowering invariants are cheap enough to validate independently?
- Is the source required at deployment verification time?
- What should a compilation certificate contain?
- Can the checker remain substantially smaller than the compiler?

### Reference hooks

Translation validation, certifying compilers, proof-carrying code.

### Disposition

Retain as a major pre-execution assurance direction.

---

## IDEA-008 — Assurance Case / Claim–Argument–Evidence

Status: Triaged  
Added: 2026-09-20  
Origin: High-assurance systems engineering

### Idea

Represent system assurance as explicit claims supported by arguments, assumptions, and machine-addressable evidence.

### Why it may matter

Ganglion already creates many evidence artifacts but does not yet express what higher-level claim each piece of evidence supports.

### Related direction

- RFC-007 Evidence and Assurance Model

### Unknowns

- Which claims are generated automatically versus authored?
- How are assumptions and external dependencies represented?
- Can an assurance case be regenerated deterministically?
- How are unsupported/partially supported claims reported?

### Reference hooks

NIST assurance-case definitions; Claim–Argument–Evidence and Goal Structuring approaches.

### Disposition

Retain as a way to structure evidence, not as a certification claim.

---

## IDEA-009 — Multiple Time Semantics / Late Evidence

Status: Triaged  
Added: 2026-09-20  
Origin: Stream processing and temporal-data research

### Idea

Distinguish physical occurrence time, observation/arrival time, and Ganglion logical time where necessary.

### Why it may matter

A physical event may have occurred before the controller learned about it. Accident analysis and safety reasoning need to separate “what was true” from “what was known at decision time.”

### Related direction

- RFC-001 Causal Execution Model
- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Which time axes are normative?
- How are uncertain device timestamps represented?
- Can late evidence alter conclusions without rewriting historical runtime decisions?
- How are clock-domain trust and synchronization recorded?

### Reference hooks

Event time versus processing time; temporal valid/system-time distinctions.

### Disposition

Research before adding timestamps to schemas.

---

## IDEA-010 — Typestate / Protocol-State Enforcement

Status: Triaged  
Added: 2026-09-20  
Origin: Programming-language protocol verification

### Idea

Explore whether action/recovery/client lifecycles can be represented through stateful protocols so illegal transitions become structurally difficult or statically detectable.

### Why it may matter

Ganglion has important lifecycle states that currently rely on runtime validation and tests.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-008 Product Engineering Model

### Unknowns

- Should this affect public C# API types or only analyzers/specification?
- How does serialization/recovery interact with typed lifecycle state?
- Can protocol checking remain ergonomic?

### Reference hooks

Typestate and API protocol compliance.

### Disposition

Retain as an implementation-assurance technique, not yet a semantic commitment.

---

## IDEA-011 — Capability-Based Actuation Authority

Status: Triaged  
Added: 2026-09-20  
Origin: Capability security / authority design

### Idea

Model authorization as possession of an explicit capability/token/reference created only by the trusted authorization boundary and consumed by dispatch.

### Why it may matter

“Runtime has no physical authority” could become an enforceable API/architecture property rather than only a layering rule.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-008 Product Engineering Model

### Unknowns

- Is a capability an in-memory type, durable identity, or both?
- How does it survive asynchronous dispatch without enabling replay abuse?
- How is capability expiry/revocation represented deterministically?

### Reference hooks

Object-capability security and authority-safe API design.

### Disposition

Research as a hardening mechanism for the ActionIntent/Safety boundary.

---

## IDEA-012 — Hybrid Systems / Control Barrier Functions / Hybrid Assurance Contracts

Status: Triaged  
Added: 2026-09-20  
Origin: Hybrid-system and safety-control research

### Idea

Define how Ganglion’s discrete decisions contract with continuous motion/process controllers and continuous safety envelopes.

### Why it may matter

Industrial physics is continuous even when control semantics are event-driven. Motion, pressure, temperature, force, and velocity safety cannot always be reduced to discrete booleans.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- What guarantees should a motion/servo controller expose?
- How does Ganglion verify/record a continuous safety-envelope claim?
- Can Control Barrier Function or hybrid-system results be treated as external assurance evidence?
- Where does physical timing belong?

### Reference hooks

Hybrid systems, differential dynamic logic, Control Barrier Functions.

### Disposition

Retain as the bridge to continuous physical control; Ganglion should not become a continuous solver by default.

---

## IDEA-013 — Process Mining / Conformance Alignment

Status: Triaged  
Added: 2026-09-20  
Origin: Process-mining research

### Idea

Use production execution evidence to discover recurrent behavior, deviations, bottlenecks, and optimal alignments between observed traces and expected models.

### Why it may matter

Verifier rules only find violations we already know to ask about. Mining can surface behavior patterns that engineers did not anticipate.

### Related direction

- RFC-006 Engineering Diagnostics Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Which log abstraction is appropriate for mining?
- How are mined patterns kept separate from normative truth?
- Can alignments improve explanation of incomplete/abnormal traces?
- How is discovery prevented from auto-modifying production control?

### Reference hooks

Process discovery, conformance checking, trace alignment.

### Disposition

Retain as an offline analysis direction only.

---

## IDEA-014 — Shield Synthesis / Runtime Enforcement / Supervisor Synthesis

Status: Triaged  
Added: 2026-09-20  
Origin: Reactive synthesis and runtime enforcement

### Idea

Investigate generating a minimally invasive runtime shield/supervisor from explicit safety properties.

### Why it may matter

Some safety rules may be mechanically synthesizable rather than hand-coded, while still keeping application control logic separate.

### Related direction

- RFC-003 Control Contract Model
- RFC-004 Deterministic Model Explorer
- RFC-005 Physical Effect and Recovery Model

### Unknowns

- Which Ganglion contracts are synthesizable?
- How does a generated shield relate to the existing Safety Kernel?
- How is minimum deviation defined for equipment actions?
- What happens when no safe controllable action exists?

### Reference hooks

Shield synthesis and supervisory-control synthesis.

### Disposition

Retain as a synthesis branch; do not assume generated Safety policy is feasible yet.

---

## IDEA-015 — Model-Based Diagnosis / Abductive Root-Cause Reasoning

Status: Triaged  
Added: 2026-09-20  
Origin: AI model-based diagnosis

### Idea

Use equipment structure/behavior models plus observations to derive competing minimal explanations for faults and suggest discriminating observations/tests.

### Why it may matter

WHY explains historical causality; diagnosis asks which hidden fault hypotheses best explain observed symptoms when the true cause is not directly known.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-006 Engineering Diagnostics Model

### Unknowns

- How are healthy/faulty component models represented?
- Can diagnosis remain deterministic without probabilistic ranking?
- How are multiple simultaneous faults represented?
- Can the system distinguish fact, hypothesis, and excluded hypothesis?

### Reference hooks

General Diagnostic Engine, consistency-based and abductive diagnosis.

### Disposition

Retain as a diagnostic reasoning direction distinct from actual causality.

---

## IDEA-016 — Petri-Net Liveness, Boundedness, Deadlock, and Resource Invariants

Status: Triaged  
Added: 2026-09-20  
Origin: Discrete-event/concurrency modeling

### Idea

Study Petri-net structural properties and analysis techniques for concurrency, shared resources, boundedness, liveness, and deadlock.

### Why it may matter

Ganglion event networks may develop resource/concurrency problems that are easier to analyze using established structural invariants than brute-force event exploration.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-004 Deterministic Model Explorer

### Unknowns

- Is there a useful Ganglion subset that maps to Petri nets?
- Can resource ownership/actions map to places/transitions without semantic loss?
- Can structural checks complement current zero-delay SCC/resource analysis?
- Which properties remain decidable/tractable?

### Reference hooks

Petri-net liveness, boundedness, deadlock prevention, manufacturing-system analysis.

### Disposition

Retain as an analysis representation candidate, not a replacement execution model.

---

## IDEA-017 — DES Opacity / Observer-Specific Information Release

Status: Triaged  
Added: 2026-09-20  
Origin: Discrete-event-system information-flow security

### Idea

Study whether external observers can infer protected machine state from allowed telemetry/evidence, and whether information release policies should be analyzable.

### Why it may matter

Ganglion intends rich causal evidence and read-only observers. More observability can conflict with confidentiality, process IP, or privacy.

### Related direction

- RFC-006 Engineering Diagnostics Model
- RFC-007 Evidence and Assurance Model
- RFC-009 Studio and Causal Twin Model

### Unknowns

- What constitutes a secret state/property?
- Which observer models exist?
- Can redacted evidence remain independently verifiable?
- How do diagnostics and confidentiality trade off?

### Reference hooks

Opacity in partially observed discrete-event systems.

### Disposition

Retain as a security/evidence research direction.

---

## IDEA-018 — Signal Temporal Logic / Quantitative Robustness

Status: Triaged  
Added: 2026-09-20  
Origin: CPS temporal specification research

### Idea

Study signal-oriented temporal properties and quantitative robustness margins for continuous or sampled physical signals.

### Why it may matter

A boolean result such as “temperature stayed below 80°C” loses information about whether the system remained 20°C below the limit or missed it by 0.01°C.

### Related direction

- RFC-003 Control Contract Model
- RFC-005 Physical Effect and Recovery Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Should Ganglion contracts remain event/state-only or support signal traces?
- How are sampling and interpolation assumptions represented?
- Is robustness evidence deterministic under exact numeric semantics?
- Can this stay verifier-side rather than complicating Runtime?

### Reference hooks

Signal Temporal Logic and robust monitoring of CPS.

### Disposition

Retain as a bridge from discrete contracts to continuous evidence.

---

## IDEA-019 — Fault Tree Analysis / Minimal Hazard Causes

Status: Triaged  
Added: 2026-09-20  
Origin: Traditional safety analysis

### Idea

Relate hazards/top events to combinations of faults/conditions and study whether minimal cut-set style reasoning can connect to contracts, causal graphs, and evidence.

### Why it may matter

FTA provides a familiar safety-engineering bridge and may complement STPA’s control-structure perspective.

### Related direction

- RFC-003 Control Contract Model
- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Which parts of FTA can be generated or checked from Equipment/Contract models?
- How are common-cause failures represented?
- How are static hazard models connected to dynamic causal evidence?

### Reference hooks

Fault Tree Analysis and software/system safety analysis.

### Disposition

Retain alongside STPA; do not force one safety-analysis method.

---

## IDEA-020 — Runtime Assurance / Simplex Architecture

Status: Triaged  
Added: 2026-09-20  
Origin: Safety-critical autonomous-system architecture

### Idea

Study advanced/untrusted controller + trusted monitor/reversionary-controller patterns and their relationship to Ganglion Safety.

### Why it may matter

This may provide a disciplined path for AI/adaptive/complex controllers without granting them direct physical authority.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Is Ganglion the monitor, reversionary controller, or authority boundary?
- What timing assumptions are required for intervention to remain safe?
- How are control handover and recovery evidenced?
- Can external AI proposals replay deterministically from recorded proposals?

### Reference hooks

Simplex and Runtime Assurance architectures.

### Disposition

Retain as a long-term integration pattern.

---

## IDEA-021 — MBSE / Digital Thread / Requirements-to-Evidence Traceability

Status: Triaged  
Added: 2026-09-20  
Origin: Systems engineering and lifecycle traceability

### Idea

Maintain explicit trace links from requirements and hazards through equipment/control models, contracts, compiled artifacts, deployment, execution evidence, and verifier results.

### Why it may matter

Ganglion’s evidence story becomes substantially stronger if one can navigate from a production event back to the requirement/design claim that justified it, and vice versa.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-003 Control Contract Model
- RFC-007 Evidence and Assurance Model
- RFC-009 Studio and Causal Twin Model

### Unknowns

- What objects receive durable traceability IDs?
- How are trace links versioned across refinements?
- Which links are normative versus documentation metadata?
- Can stale links be detected automatically?

### Reference hooks

Model-Based Systems Engineering and digital-thread traceability.

### Disposition

Retain as lifecycle architecture, not merely UI metadata.

---

## IDEA-022 — Graceful Degradation / Resilience

Status: Triaged  
Added: 2026-09-20  
Origin: Resilience engineering

### Idea

Represent explicit degraded operating modes, retained capabilities, lost guarantees, and recovery conditions rather than treating every anomaly as full stop or generic fault.

### Why it may matter

Real equipment often must remain partially operational while certain devices/sensors are unavailable.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-008 Product Engineering Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Who decides degraded mode?
- Which guarantees are weakened and how is that made explicit?
- Can a contract state what remains safe/available?
- How are transitions into/out of degraded mode evidenced?

### Reference hooks

Graceful degradation and resilience engineering.

### Disposition

Retain; no automatic recovery/degradation policy is implied.

---

## IDEA-023 — Fault Containment / Common-Cause Independence

Status: Triaged  
Added: 2026-09-20  
Origin: Fault-tolerant systems engineering

### Idea

Study fault-containment regions, independence assumptions, common-cause failures, and how failures propagate across runtime, safety, hardware, evidence, and observer boundaries.

### Why it may matter

Independent verification or redundant sensing only helps if supposedly independent paths do not share hidden common failure modes.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model
- RFC-008 Product Engineering Model

### Unknowns

- What are Ganglion’s fault-containment boundaries?
- Which shared dependencies invalidate independence claims?
- How are common-mode assumptions represented in assurance cases?
- How should fault injection test containment?

### Reference hooks

Fault containment, common-cause failure, diverse redundancy.

### Disposition

Retain as an assurance-architecture direction.

---

## IDEA-024 — Event Calculus / Reasoning About Actions and Change

Status: Triaged  
Added: 2026-09-20  
Origin: Knowledge representation / temporal reasoning

### Idea

Study Event Calculus concepts—events, fluents, initiation, termination, persistence/inertia—as a possible reference model for high-level semantic state transitions.

### Why it may matter

Equipment semantics naturally contain statements such as “ClampClosed holds after CloseConfirmed until OpenConfirmed” and “CommunicationHealthy ceases to hold after watchdog expiry.”

### Related direction

- RFC-001 Causal Execution Model
- RFC-002 Equipment Semantic Model
- RFC-003 Control Contract Model
- RFC-006 Engineering Diagnostics Model

### Unknowns

- Does Event Calculus clarify semantics or merely add another formalism?
- How does its persistence model interact with explicit Ganglion Latch/state circuits?
- Can it help source-level explanation or contract compilation?
- Which subset remains deterministic and bounded?

### Reference hooks

Event Calculus and action/change reasoning.

### Disposition

Retain as a semantic reference model; do not adopt syntax yet.

---

## IDEA-025 — Provenance Algebra / Semiring Provenance

Status: Triaged  
Added: 2026-09-20  
Origin: Database provenance theory

### Idea

Study algebraic provenance models where derivations carry composable annotations representing how results depend on inputs.

### Why it may matter

A Causal Execution Graph can become ad hoc if every composition rule is hand-defined. Provenance algebra may provide rigorous semantics for alternative/multiple contributors.

### Related direction

- RFC-001 Causal Execution Model
- RFC-006 Engineering Diagnostics Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Does semiring-style provenance fit temporal/stateful control transitions?
- Can it represent conjunction, alternatives, inhibition, and absence?
- How does provenance algebra relate to actual causality?
- Can it reduce evidence size or enable symbolic explanations?

### Reference hooks

Why-provenance and provenance semirings.

### Disposition

Retain as a theoretical tool for provenance semantics, not yet an implementation plan.

---

## IDEA-026 — WCET / Schedulability / Physical Timing Assurance

Status: Triaged  
Added: 2026-09-20  
Origin: Hard real-time systems research

### Idea

Keep Ganglion logical-time correctness separate from physical timing guarantees, but research explicit contracts for WCET, scheduling, latency, jitter, and deadline feasibility where deployment environments provide such guarantees.

### Why it may matter

A semantically correct action at logical T+5 ms is not equivalent to a physical controller proving it can compute, authorize, communicate, and actuate within 5 ms.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Which timing guarantees belong to Runtime versus deployment/platform profile?
- How are WCET/schedulability results bound to exact hardware/software identity?
- Can timing assurance be external evidence in an Evidence Bundle?
- What happens when a deployment target cannot satisfy a semantic deadline?

### Reference hooks

Worst-case execution-time analysis, schedulability analysis, real-time calculus.

### Disposition

Retain as the bridge between logical determinism and future physical real-time assurance.

---

## IDEA-027 — Ownership / Affine Resource Semantics

Status: Triaged  
Added: 2026-09-20  
Origin: Systems-language ownership and affine-type research

### Idea

Study ownership, borrowing, and affine “move rather than copy” semantics as inspiration for Ganglion resources whose authority or mutation rights should have one clear owner.

### Why it may matter

Ganglion already has concepts that should be difficult to duplicate or alias incorrectly: ActionIntent authority, execution ownership, mutable Runtime state, recovery reconciliation state, and one-shot dispatch permissions.

A Rust-inspired model could ask whether some control resources should be consumed exactly once or borrowed read-only rather than represented as freely copyable references.

### Related direction

- RFC-001 Causal Execution Model
- RFC-005 Physical Effect and Recovery Model
- RFC-008 Product Engineering Model

### Unknowns

- Which Ganglion concepts genuinely need affine/linear semantics?
- Can C# APIs/analyzers approximate move-only authority without making the system awkward?
- Should an authorization token be consumable exactly once?
- Can snapshot/recovery safely serialize ownership state?
- What is semantic ownership versus merely implementation ownership?

### Reference hooks

Ownership, borrowing, linear/affine resource types, one-shot capability design.

### Disposition

Retain as a structural-safety design source; no language migration implied.

---

## IDEA-028 — Explicit Trusted Boundary / Unsafe Budget

Status: Triaged  
Added: 2026-09-20  
Origin: Trusted-computing-boundary and safe-wrapper design

### Idea

Treat hardware access, FFI, vendor SDKs, raw memory, nondeterministic OS integration, and direct physical actuation as explicit trusted/unsafe boundaries with documented preconditions and narrow wrappers.

### Why it may matter

Low-level systems design often isolates unverifiable operations behind explicit trusted boundaries and safe wrappers. Ganglion can apply the same principle to operations that escape deterministic semantic guarantees.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model
- RFC-008 Product Engineering Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- What counts as “unsafe” in Ganglion: memory unsafety, semantic nondeterminism, physical authority, or all as separate categories?
- Should the project track an unsafe/trusted-code inventory?
- Can CI enforce dependency boundaries around trusted code?
- How are unsafe assumptions surfaced in assurance cases?
- Should vendor adapters expose safe wrappers over explicitly unsafe integration code?

### Reference hooks

Trusted computing base minimization, safe wrappers around unsafe/foreign/hardware operations.

### Disposition

Retain as a trust-boundary and code-governance model.

---

## IDEA-029 — Marker Capabilities for Transfer / Sharing

Status: Triaged  
Added: 2026-09-20  
Origin: Type-level concurrency and capability research

### Idea

Study marker-capability concepts where composition automatically preserves or rejects important transfer/sharing/replay properties.

Possible Ganglion-oriented markers could describe properties such as safe cross-thread transfer, safe shared observation, replay-safe state, snapshot-safe state, canonical-serializable evidence, or process-boundary transportability.

### Why it may matter

Today many such rules live in documentation and tests. Marker capabilities could make architectural properties explicit and compositional.

### Related direction

- RFC-001 Causal Execution Model
- RFC-005 Physical Effect and Recovery Model
- RFC-007 Evidence and Assurance Model
- RFC-008 Product Engineering Model

### Unknowns

- Which properties are strong enough to deserve marker semantics?
- Can C# interfaces/generic constraints/analyzers provide useful enforcement?
- How are false/manual marker claims prevented?
- Which markers are compile-time implementation concerns versus normative Ganglion semantics?

### Reference hooks

Marker traits/capabilities, effect systems, compositional concurrency safety.

### Disposition

Retain as a type-level architecture enforcement technique.

---

## IDEA-030 — Exhaustive Sum Types / Result-First Failure Modeling

Status: Triaged  
Added: 2026-09-20  
Origin: Algebraic data types, Result/Option models, and exhaustive-match design

### Idea

Prefer closed, explicit state/outcome models over bool/null/exception combinations for safety-relevant lifecycle and evidence results.

Examples may include:

~~~text
ReconcileResult =
    Confirmed
  | Missing
  | Ambiguous

PhysicalEffect =
    Observed
  | NotObserved
  | Contradictory
  | Unknown
~~~

### Why it may matter

Exhaustive state modeling makes newly added cases visible to callers instead of silently falling through default branches or exception paths.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-006 Engineering Diagnostics Model
- RFC-007 Evidence and Assurance Model

### Unknowns

- Which current result models are accidentally open-ended?
- Can C# discriminated-union patterns/source generators/analyzers provide exhaustive handling?
- When should exceptions remain infrastructure failures rather than semantic outcomes?
- How are unknown, missing, ambiguous, and contradictory kept distinct?

### Reference hooks

Algebraic data types, discriminated unions, Result/Option models, exhaustive pattern matching.

### Disposition

Retain as a semantic/API safety discipline.

---

## IDEA-031 — Minimal Runtime / Allocation Discipline

Status: Triaged  
Added: 2026-09-20  
Origin: Embedded/minimal-runtime systems design

### Idea

Study the benefit of a deliberately small trusted execution profile with explicit dependencies, allocation policy, and no hidden platform services.

### Why it may matter

Ganglion already avoids semantic dependence on wall clock, background scheduling, random identity, and vendor SDKs in Core/Runtime. Embedded/minimal-runtime design demonstrates the value of making platform dependencies explicit rather than ambient.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Should Ganglion define a “minimal semantic kernel profile” independent of implementation language?
- Which allocations are acceptable in production deterministic paths?
- Could bounded/preallocated structures improve future latency assurance?
- Would a smaller deployment target materially reduce the trusted computing base?

### Reference hooks

Minimal runtime profiles, explicit platform/allocator dependencies, bounded-memory embedded design.

### Disposition

Retain as trusted-kernel and deployment-profile research.

---

## IDEA-032 — Explicit Fatal-Failure Policy

Status: Triaged  
Added: 2026-09-20  
Origin: Embedded/industrial fatal-failure strategy research

### Idea

Treat unexpected software failure behavior as an explicit deployment/system policy rather than allowing arbitrary exception propagation or process behavior.

Possible outcomes may include controlled stop, fail-closed host fault, process abort, watchdog handoff, or externally supervised restart.

### Why it may matter

Embedded and safety-oriented systems require an explicit strategy for invariant violations that escape normal semantic fault handling. Ganglion should similarly define production failure behavior.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-008 Product Engineering Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Which failures are semantic faults versus software invariant violations?
- What physical safe state can be claimed after host abort?
- How are crash/restart evidence and reconciliation linked to fatal failure?
- Should different deployment profiles permit different failure strategies?

### Reference hooks

Fail-stop/fail-safe behavior, process abort/restart strategy, watchdog-supervised recovery.

### Disposition

Retain as production-failure-policy research.

---

## IDEA-033 — Trusted-Boundary Audit Tooling / Dynamic Soundness Checking

Status: Triaged  
Added: 2026-09-20  
Origin: Static/dynamic architecture verification and trusted-boundary auditing

### Idea

Create dedicated verification/tooling for Ganglion’s trusted escape hatches rather than relying only on ordinary unit tests.

Potential examples include analyzers for forbidden dependencies, direct hardware bypass, nondeterministic API usage, unversioned evidence types, or illegal authority construction.

### Why it may matter

Ganglion has architecture contracts that deserve specialized machine checks beyond ordinary unit tests and code review.

### Related direction

- RFC-007 Evidence and Assurance Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Which architectural invariants can Roslyn analyzers enforce?
- Which require runtime instrumentation or IL inspection?
- Can CI produce a trusted-boundary audit report?
- Should direct calls to wall-clock/randomness/thread APIs be automatically rejected in semantic assemblies?

### Reference hooks

Static analyzers, architecture tests, dynamic invariant checking, trusted-boundary audit tooling.

### Disposition

Retain as development-assurance tooling.

---

## IDEA-034 — Safety-Critical Toolchain / Assured Subset Governance

Status: Triaged  
Added: 2026-09-20  
Origin: Safety-qualified toolchain and certified-subset governance research

### Idea

Study how safety-critical language/toolchain ecosystems define certified or assured subsets, safety manuals, requirements, tests, coding guidelines, and qualification boundaries.

### Why it may matter

Ganglion currently distinguishes architectural scope and frozen compatibility, but future high-assurance deployments may need explicit supported subsets rather than treating every library/API/configuration as equally assured.

### Related direction

- RFC-007 Evidence and Assurance Model
- RFC-010 External Formal Methods, AI, and Attestation

### Unknowns

- Could Ganglion define an “assured profile” without claiming formal certification?
- Which APIs/features would be inside or outside such a profile?
- What toolchain/environment identity must be recorded?
- How should unsupported features fail activation?
- What documentation would be required to make assurance claims precise?

### Reference hooks

Qualified/certified compiler subsets, safety manuals, IEC 61508/ISO 26262 tool qualification and scope control.

### Disposition

Retain as governance/assurance research, not a current certification claim.

---

## IDEA-035 — Second-Language / Rust Implementation Path

Status: Rejected  
Added: 2026-09-20  
Origin: Systems-language implementation research

### Idea

Evaluate whether Ganglion should add a Rust/native implementation path for adapters, embedded gateways, or an alternative Runtime.

### Why it was considered

A second systems language could theoretically offer memory-safety, no-GC deployment, and low-level hardware integration.

### Decision

Rejected as a current and planned direction.

Ganglion's target equipment is operated at Job/machine-cycle granularity, where physical motion, settling, heating/cooling, pressure/vacuum establishment, and process dwell commonly dominate elapsed time. Marginal software-language benchmark gains are therefore unlikely to produce equipment-level throughput improvements large enough to justify a second language/runtime.

C#/.NET also has a substantially stronger maintenance fit for the project: existing codebase, engineering knowledge, tooling, libraries, diagnostics, and long-term staffing all favor a single primary implementation stack.

### Architecture rule

Do not introduce Rust or another second implementation language merely for theoretical performance.

Performance gaps should first be addressed through:

- measurement on representative Job workloads;
- hot-path optimization;
- allocation/GC tuning;
- data-layout improvements;
- Native AOT where evidence supports it;
- deployment/platform tuning.

### Reconsideration

Only reopen this decision if a concrete required deployment target cannot meet an explicit equipment-level performance or platform requirement with the C#/.NET implementation, and the expected machine-level benefit clearly outweighs long-term maintenance and semantic-conformance cost.

### Related direction

- RFC-010 External Formal Methods, AI, and Attestation
- RFC-011 Execution Performance and Physical Timing

### Disposition

Rejected; retained as architecture memory.
---

## IDEA-036 — Performance Budget / Control SLO

Status: Triaged  
Added: 2026-09-20  
Origin: First-principles equipment-control viability review

### Idea

Define workload-specific performance envelopes for Ganglion instead of treating performance as a generic optimization target.

### Why it may matter

A safe and verifiable controller that causes the machine to miss production throughput is not operationally viable.

### Related direction

- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which metrics are normative product requirements versus benchmark diagnostics?
- Should profiles use percentiles, maxima, sustained rates, or all of them?
- How are hardware and runtime configuration bound to a performance claim?
- How much margin is required for production variability?

### Disposition

Retain as a foundational product requirement.

---

## IDEA-037 — End-to-End Control Latency Decomposition

Status: Triaged  
Added: 2026-09-20  
Origin: Equipment control-path performance analysis

### Idea

Measure and budget the complete path from external observation through semantic computation, ActionIntent, Safety, dispatch, and vendor egress.

### Why it may matter

Runtime microbenchmarks can look excellent while the real control path is dominated by serialization, IPC, Safety, logging, or vendor boundaries.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which timestamps are trustworthy at each boundary?
- How are logical time and physical elapsed time kept separate?
- Which stages are under Ganglion control?

### Disposition

Retain as the primary latency-accounting model.

---

## IDEA-038 — Tail Latency / Jitter

Status: Triaged  
Added: 2026-09-20  
Origin: Low-latency systems engineering

### Idea

Treat P95/P99/P99.9 latency, jitter, and long-run pause behavior as first-class measurements rather than relying on averages.

### Why it may matter

Industrial control often tolerates a slower stable path better than rare large pauses. GC, allocation bursts, OS scheduling, logging, and contention can hide behind good average latency.

### Related direction

- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which percentile/window is meaningful per workload?
- How long must soak tests run?
- How are GC pauses and OS preemption attributed?
- When does tail behavior invalidate a deployment profile?

### Disposition

Retain as a required benchmark dimension.

---

## IDEA-039 — Throughput / Machine Cycle Overhead

Status: Triaged  
Added: 2026-09-20  
Origin: Equipment throughput analysis

### Idea

Measure both raw semantic event capacity and the percentage of real machine cycle time consumed by Ganglion control overhead.

### Why it may matter

Equipment value is often measured in UPH, takt time, or cycle time. Runtime metrics must connect to those operational outcomes.

### Related direction

- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- How should control overhead be separated from mechanical process time?
- Which workloads are bursty versus sustained?
- How are multi-module concurrent operations represented?
- Can performance budgets be allocated per capability?

### Disposition

Retain as the bridge from runtime metrics to factory value.

---

## IDEA-040 — Overload / Backpressure / Admission Control

Status: Triaged  
Added: 2026-09-20  
Origin: Queueing and resilient systems engineering

### Idea

Define behavior when external inputs, telemetry, or control work exceed sustainable processing capacity.

### Why it may matter

Unbounded queue growth can turn temporary overload into stale decisions, memory exhaustion, or dangerously delayed actions.

### Related direction

- RFC-005 Physical Effect and Recovery Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which inputs may be coalesced, rejected, or faulted?
- Which semantic inputs must never be dropped?
- When should overload become an explicit fail-closed fault?
- Can admission limits be tied to a deployment profile?

### Disposition

Retain as a correctness-under-load problem, not merely optimization.

---

## IDEA-041 — Allocation / GC / Memory Discipline

Status: Triaged  
Added: 2026-09-20  
Origin: Managed-runtime performance research

### Idea

Profile and constrain allocation behavior on critical control paths, including GC pause contribution and long-run memory behavior.

### Why it may matter

Managed memory is productive and safe, but collection behavior can affect tail latency. The question is whether .NET meets the target envelope, not whether GC is categorically good or bad.

### Related direction

- RFC-010 External Formal Methods, AI, and Attestation
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which paths need zero or near-zero steady-state allocation?
- Are pools/preallocation worth their complexity?
- Which GC mode fits each deployment profile?
- When is NoGCRegion appropriate?
- What memory headroom is required?

### Disposition

Retain as evidence-driven runtime tuning research.

---

## IDEA-042 — Representative Benchmark Corpus

Status: Triaged  
Added: 2026-09-20  
Origin: Performance engineering methodology

### Idea

Create canonical Ganglion workloads representing real semantic stress patterns rather than isolated microbenchmarks.

### Why it may matter

Optimization against unrealistic benchmarks can increase complexity without improving actual equipment workloads.

### Related direction

- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which network sizes, fanout, and timer densities represent actual machines?
- Which pathological cases belong in the suite?
- How are benchmark artifacts versioned?
- Should benchmark results become release evidence?

### Disposition

Retain as the basis for future performance claims.

---

## IDEA-043 — Deployment Performance Profiles

Status: Triaged  
Added: 2026-09-20  
Origin: Performance qualification and reproducibility

### Idea

Bind performance claims to exact deployment characteristics such as CPU, OS, runtime version, GC mode, AOT/JIT mode, process topology, and evidence settings.

### Why it may matter

“Ganglion processes X events/sec” is meaningless without workload and environment identity.

### Related direction

- RFC-007 Evidence and Assurance Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- What environment identity is required?
- Can one profile cover multiple hardware variants?
- How are OS/runtime updates handled?
- Should activation verify a minimum approved platform profile?

### Disposition

Retain as performance-assurance metadata.

---

## IDEA-044 — Observability / Evidence Performance Tax

Status: Triaged  
Added: 2026-09-20  
Origin: Evidence-native control performance review

### Idea

Measure runtime overhead from causal provenance, immutable logging, hash chaining, snapshots, diagnostics, and observer fanout.

### Why it may matter

Ganglion's differentiating assurance features must not invisibly consume the machine's control budget.

### Related direction

- RFC-001 Causal Execution Model
- RFC-006 Engineering Diagnostics Model
- RFC-007 Evidence and Assurance Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which evidence must be synchronous before dispatch?
- Which evidence can be buffered without weakening guarantees?
- How is backpressure handled?
- Can evidence detail levels exist without invalidating assurance claims?

### Disposition

Retain as a mandatory cost model for assurance features.

---

## IDEA-045 — Performance Regression Gates

Status: Triaged  
Added: 2026-09-20  
Origin: CI/release performance engineering

### Idea

Add repeatable benchmark gates so behavior-preserving changes cannot silently make supported workloads operationally nonviable.

### Why it may matter

Semantic regression tests catch wrong outputs; they do not catch a 2x latency regression.

### Related direction

- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which metrics are stable enough for CI?
- How are noisy shared runners avoided?
- Which thresholds are absolute versus relative?
- Should only dedicated hardware produce release performance evidence?

### Disposition

Retain as release-governance research.

---

## IDEA-046 — .NET JIT / AOT / GC Runtime Profiles

Status: Triaged  
Added: 2026-09-20  
Origin: Current .NET runtime performance capabilities

### Idea

Evaluate .NET deployment/runtime choices as explicit profiles rather than assuming one configuration is optimal: JIT versus Native AOT, workstation versus server GC, latency modes, and controlled no-GC windows where justified.

### Why it may matter

The current .NET platform already exposes meaningful throughput/latency tradeoffs. Measure these before considering a language rewrite.

### Related direction

- RFC-010 External Formal Methods, AI, and Attestation
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which mode gives the best sustained control-path behavior?
- Does Native AOT improve relevant steady-state metrics or mainly startup/memory?
- Which GC settings minimize tail latency under realistic allocation rates?
- How do profile choices affect diagnostics and footprint?

### Disposition

Retain as a benchmark question, not a predetermined configuration.

---

## IDEA-047 — Cache / Data Layout / Hot-Path Architecture

Status: Triaged  
Added: 2026-09-20  
Origin: Systems-performance engineering

### Idea

Study scheduler queues, graph/state layouts, identity lookups, batching, and cache locality on the actual hot path.

### Why it may matter

Event-native execution can be efficient, but pointer-heavy/object-heavy layouts can erase that advantage at scale.

### Related direction

- RFC-001 Causal Execution Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which structures dominate CPU/cache misses?
- Can contiguous/value-oriented layouts preserve snapshot semantics?
- Where does batching help without changing same-time semantics?
- Which optimizations preserve canonical identities?

### Disposition

Retain as post-measurement optimization research.

---

## IDEA-048 — Parallelism with Deterministic Equivalence

Status: Triaged  
Added: 2026-09-20  
Origin: Parallel discrete-event execution research

### Idea

Explore whether independent semantic work can run concurrently while preserving the exact observable behavior of the single-threaded deterministic reference engine.

### Why it may matter

A single logical thread gives clear semantics but may eventually limit throughput on large workloads.

### Related direction

- RFC-001 Causal Execution Model
- RFC-004 Deterministic Model Explorer
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- How is independence proven?
- Which phases can run concurrently?
- Can merge/commit order stay identical?
- Is complexity justified by measured workloads?
- Does parallelism improve throughput while worsening jitter?

### Disposition

Retain as a conditional scalability path.

---

## IDEA-049 — Performance-Aware Contract / Capacity Validation

Status: Triaged  
Added: 2026-09-20  
Origin: Deployment capacity planning

### Idea

Research whether an artifact plus workload assumptions can declare resource/performance demand that is checked against an approved deployment profile.

### Why it may matter

A semantically valid control program may still be unsuitable for a particular controller machine.

### Related direction

- RFC-003 Control Contract Model
- RFC-007 Evidence and Assurance Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Can demand be estimated statically or only benchmarked?
- How conservative must capacity checks be?
- How are burst rates and fanout represented?
- Is rejection based on proven limits, empirical qualification, or both?

### Disposition

Retain as a future deployment-validation direction.

---

## IDEA-050 — Job-Level Throughput / Physical Dwell Model

Status: Triaged  
Added: 2026-09-20  
Origin: First-principles industrial-equipment review

### Idea

Model performance at the Job / operation / machine-cycle level, explicitly separating software control overhead from physical motion, settling, cooling, heating, vacuum/pressure establishment, process dwell, and other physical waits.

### Why it may matter

A 2x faster software path may have negligible production value if the Job is dominated by seconds of unavoidable physical dwell. Performance optimization should target bottlenecks that materially affect UPH/takt/cycle time.

### Related direction

- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- What constitutes a Job in the future Equipment Semantic Model?
- Which physical waits overlap computation?
- How should control tax be measured when stations run concurrently?
- What threshold makes Ganglion overhead operationally meaningful?
- Can simulation estimate Job-level throughput before deployment?

### Disposition

Retain as the primary performance/value model.

---

## IDEA-051 — Maintainability / Single-Language Cost Model

Status: Triaged  
Added: 2026-09-20  
Origin: Architecture maintenance review

### Idea

Treat implementation-stack maintainability as a first-class architecture cost: ecosystem depth, staffing, tooling, debugging, deployment, FFI, duplicated semantics, cross-language conformance, and long-term ownership.

### Why it may matter

A theoretically faster component can reduce total product quality if it introduces a second toolchain and a smaller maintenance talent/library ecosystem without meaningful machine-level benefit.

### Related direction

- RFC-008 Product Engineering Model
- RFC-010 External Formal Methods, AI, and Attestation
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- How should maintenance cost enter architecture decisions without becoming subjective?
- Which complexity metrics are useful?
- When is a second implementation stack justified?
- How should toolchain lifecycle/security support be evaluated?

### Disposition

Retain as an architecture decision criterion.

---

## IDEA-052 — Incremental Evaluation / Dependency Slicing

Status: Triaged  
Added: 2026-09-20  
Origin: Semantic/structural performance optimization

### Idea

When a semantic input changes, recompute only the states, conditions, circuits, and action eligibility that are transitively affected by that input rather than re-evaluating unrelated control structure.

### Why it may matter

The strongest speedup can come from avoiding work. Event-native control should naturally exploit dependency locality.

### Related direction

- RFC-001 Causal Execution Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Is the current Runtime already effectively incremental, and at what granularity?
- How is the affected slice precomputed?
- How do inhibitory/temporal edges affect dependency closure?
- Can causal provenance reuse the same dependency structure?
- How are dynamic pending temporal events handled?

### Disposition

Retain as a primary execution-efficiency direction.

---

## IDEA-053 — Compile-Time Partial Evaluation / Constant Folding

Status: Triaged  
Added: 2026-09-20  
Origin: Compiler optimization and first-principles performance reasoning

### Idea

Resolve control expressions, bindings, parameters, or branches at compile/activation time when their inputs are immutable for the execution.

### Why it may matter

Repeatedly evaluating facts that cannot change wastes runtime budget. Precomputation can reduce control-path work without changing semantics.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which values are compile-time, deployment-time, activation-time, or runtime constants?
- How does Parameter Set identity affect specialization?
- When does specialization require a new artifact identity?
- How is source-level explanation preserved after folding?

### Disposition

Retain as compiler/runtime-boundary research.

---

## IDEA-054 — Control-Graph Simplification / Dead-Path Elimination

Status: Triaged  
Added: 2026-09-20  
Origin: Compiler graph optimization

### Idea

Remove provably redundant, identity-only, unreachable, or deployment-impossible control paths before execution.

### Why it may matter

A smaller executable graph can reduce scheduling, memory, and evidence cost more effectively than micro-optimizing each node.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-004 Deterministic Model Explorer
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which graph rewrites are semantics-preserving?
- Can the optimizer emit a transformation certificate or proof/equivalence evidence?
- How are source maps retained?
- Does canonical artifact identity represent optimized or source-normalized structure?

### Disposition

Retain as a semantics-preserving optimization research path.

---

## IDEA-055 — Intra-Job Critical-Path Optimization

Status: Triaged  
Added: 2026-09-20  
Origin: Equipment Job-cycle optimization

### Idea

Use operation dependencies, resource ownership, preconditions, and physical dwell to identify safe opportunities to prepare or overlap work inside one Job.

### Why it may matter

Shortening a physical Job critical path can have orders-of-magnitude more throughput impact than reducing Runtime instruction cost.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- What is the canonical Job/Operation model?
- Which operations may overlap?
- What preconditions may be prepared early?
- How are safety and recovery semantics preserved under overlap?
- How is cycle improvement measured against the original plan?

### Disposition

Retain as an equipment-throughput optimization direction.

---

## IDEA-056 — Inter-Job Pipelining / Physical-Dwell Hiding

Status: Triaged  
Added: 2026-09-20  
Origin: Equipment pipeline scheduling

### Idea

While one Job is waiting for cooling, settling, vacuum, process dwell, or another physical delay, schedule independent work from another Job when resources and safety constraints allow it.

### Why it may matter

Physical wait time often dominates equipment cycle time. Hiding that wait with useful work can materially improve UPH.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Which resource reservations prevent overlap?
- How are priority, starvation, and fairness handled?
- How are failures in one Job isolated from another?
- How does recovery reconstruct multiple overlapped Jobs?
- When does overlap increase risk or variance rather than throughput?

### Disposition

Retain as a high-value Job-level throughput research direction.

---

## IDEA-057 — Resource-Aware Job Scheduling / Station Utilization

Status: Triaged  
Added: 2026-09-20  
Origin: Manufacturing scheduling and resource-constrained planning

### Idea

Represent shared resources and temporal constraints explicitly enough to choose safe Job ordering that improves utilization.

### Why it may matter

Equipment throughput may be limited by robot, chamber, axis, buffer, or station contention rather than Runtime speed.

### Related direction

- RFC-002 Equipment Semantic Model
- RFC-003 Control Contract Model
- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- Is scheduling part of Ganglion or an external planner proposing a schedule?
- Which scheduling decisions are deterministic?
- How are safety constraints incorporated?
- Is optimality necessary, or is deterministic good-enough scheduling preferable?
- How are recipe/product priorities represented?

### Disposition

Retain without turning Ganglion into a general APS/job-shop scheduler.

---

## IDEA-058 — Design-Time Cycle Estimation / Optimization Guidance

Status: Triaged  
Added: 2026-09-20  
Origin: Critical-path and equipment-performance analysis

### Idea

Combine Operation/Job dependencies with expected physical duration profiles to estimate a Job critical path and identify which contributors are worth optimizing.

### Why it may matter

Engineers should be able to see that, for example, Cooling=3.2s while Ganglion control overhead=12ms before spending effort on Runtime tuning.

### Related direction

- RFC-004 Deterministic Model Explorer
- RFC-008 Product Engineering Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- How are typical versus worst-case physical durations represented?
- How are overlapping operations modeled?
- Can production evidence continuously refine estimates without silently changing normative semantics?
- How should uncertainty be displayed?

### Disposition

Retain as engineering decision-support research.

---

## IDEA-059 — Optimization Equivalence / Reference Semantics

Status: Triaged  
Added: 2026-09-20  
Origin: Compiler/runtime optimization correctness

### Idea

Define how an optimized executable plan demonstrates that its observable semantic behavior is equivalent to the unoptimized deterministic reference semantics.

### Why it may matter

Semantic/structural optimization is only safe if it cannot silently change spikes, state, ActionIntent, faults, snapshots, or causal evidence where those are normative.

### Related direction

- RFC-001 Causal Execution Model
- RFC-004 Deterministic Model Explorer
- RFC-007 Evidence and Assurance Model
- RFC-011 Execution Performance and Physical Timing

### Unknowns

- What exact observations define equivalence?
- Can differential replay prove equivalence over bounded scenarios?
- Which compiler rewrites need independent translation validation?
- Does Job scheduling optimization use a different equivalence criterion from execution optimization?

### Disposition

Retain as the safety gate for semantic optimization.

