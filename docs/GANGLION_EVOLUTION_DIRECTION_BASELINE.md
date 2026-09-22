# Ganglion Evolution Direction Baseline

**Document type:** Evolution / Research Direction Baseline  
**Version:** 0.1  
**Date:** 2026-09-20  
**Status:** Direction baseline for future discussion; **not** an implementation roadmap or milestone authorization  
**Applies to:** Ganglion post-M20 research and future specification cycles

---

## 1. Purpose

This document freezes the current understanding of Ganglion's long-term evolution direction so that future discussions, design sessions, and cold starts begin from the same architectural baseline.

It consolidates:

- Ganglion's current deterministic runtime, safety, recovery, deployment, and verification architecture;
- competitive and research comparisons around deterministic/event-driven industrial control;
- the differentiation directions identified through research;
- product and engineering lessons that can be borrowed from JohnnyArchive without turning Ganglion into JohnnyArchive 2.0;
- research priorities, guardrails, non-goals, and decision criteria for any future feature proposal.

This document does **not** reopen implementation by itself.

Ganglion's existing lifecycle rules remain authoritative: work beyond the explicitly completed M20 scope requires a new specification cycle with an owning SDD, acceptance contract, compatibility impact, safety impact, determinism/replay impact, and migration rules where applicable.

---

# 2. Current Baseline

Ganglion already has a substantial control-system foundation.

Current architectural chain:

```text
Authoring
   ↓
Compiler
   ↓
Canonical .gngc
   ↓
Deployment Validation
   ↓
Runtime / Hosting
   ↓
ActionIntent
   ↓
Control / Arbitration
   ↓
Safety Authorization
   ↓
Hardware / Vendor
   ↓
Physical World
```

Supporting capabilities already exist around that chain:

```text
Logical Time
Deterministic Scheduler
Microsteps
Same-time Batching
Temporal Circuits
Snapshot / Restore
Replay
Causal Provenance
Static Topology Verification
Canonical Artifact Identity
Deployment Manifest Validation
Asynchronous Action Lifecycle
Restart Recovery
Dispatch Reconciliation
Vendor-neutral Hardware Boundary
Virtual Vendor
Production Host
Immutable Execution Log
Offline Analysis Pattern
Independent LogVerifier
LocalHost / LocalControl / ganglionctl
```

Ganglion v1.0.0 does **not** claim:

- hard real-time behavior on a general-purpose OS;
- functional-safety certification;
- bundled production drivers for PLC/servo/robot vendors;
- online learning or adaptive weights;
- distributed runtime or remote synapses;
- graphical Studio/HMI as part of the completed baseline.

These remain deliberate boundaries unless a future specification cycle changes them.

---

# 3. Directional Thesis

The primary long-term product direction should be treated as:

> **Verifiable Causal Control Platform**

A more engineering-oriented description is:

> **Evidence-Native Deterministic Equipment Control**

The central thesis is not merely that Ganglion is deterministic.

Ganglion is first and foremost an **equipment-control system**. Therefore the platform is viable only when it can satisfy the control workload's required performance envelope. Safety, causality, replay, recovery, and verification are differentiators built on top of that operational prerequisite; they must not consume so much latency, throughput, memory, or CPU budget that the equipment misses its production target.

The stronger thesis is:

> Ganglion must control equipment within an explicit performance envelope, and for every physical action it should be able to deterministically explain why it was requested, why it was permitted, what physical effect is known to have occurred, how that conclusion survived crashes/restarts, and whether an independent verifier accepts the resulting evidence.

### First-principles viability constraint

A control platform is not useful merely because it is correct or safe.

It must be:

~~~text
Correct enough to trust
+
Safe enough to operate
+
Fast enough to control
+
Efficient enough to meet machine throughput
~~~

Performance is therefore a **core engineering property**, not a late optimization pass.

For the target equipment domain, performance should be evaluated primarily at the **Job / machine-cycle level**. Physical actions frequently include motion, settling, pressure/vacuum establishment, heating/cooling, process dwell, and other unavoidable physical waiting periods. Microsecond-level software improvements have little product value when they do not materially improve Job throughput.

The goal is therefore not "maximum software benchmark speed." The goal is:

> **Keep Ganglion's control overhead predictably below the point where software becomes a meaningful machine-cycle bottleneck.**

When optimization is needed, prefer **semantic and structural reduction before instruction-level tuning**:

~~~text
Do less work
Do only affected work
Precompute invariant work
Remove unreachable/redundant work
Move work out of the critical path
Overlap independent work with physical dwell
~~~

This follows the same principle as replacing repeated arithmetic with a mathematically equivalent closed-form solution: the largest gain often comes from changing the amount or placement of work, not from making each instruction marginally faster.

Ganglion should distinguish two optimization domains:

~~~text
Execution Efficiency
    same semantic result
    less computation

Equipment Throughput Optimization
    explicit Job/resource scheduling
    shorter machine critical path
~~~

The first must preserve reference semantics exactly. The second may intentionally change Job ordering or overlap and therefore requires an explicit scheduling/operation contract rather than being hidden inside Runtime optimization.

Maintainability is also a first-class system cost. A second implementation language, runtime, FFI boundary, or duplicated semantic implementation must justify its ongoing maintenance burden with a concrete equipment-level benefit.

Ganglion should explicitly distinguish:

~~~text
Semantic determinism
    same semantic execution

Timing performance
    how long execution actually takes

Throughput
    how much work can be processed per unit time

Jitter / tail latency
    how variable worst-observed execution becomes

Physical real-time assurance
    whether a deployment can prove required deadlines
~~~

Ganglion v1.0.0 still makes no hard-real-time claim on a general-purpose OS. The research direction is to make performance measurable, budgeted, regression-tested, and tied to explicit deployment profiles rather than to imply unsupported timing guarantees.

Conceptually:

```text
Physical Observation
        ↓
Semantic Input
        ↓
Deterministic Causal Computation
        ↓
Control Decision
        ↓
ActionIntent
        ↓
Safety Authorization
        ↓
Physical Dispatch
        ↓
Physical Effect Evidence
        ↓
Recovery / Reconciliation
        ↓
Immutable Evidence
        ↓
Independent Verification
```

The long-term differentiation should come from the **whole lifecycle**, not from one isolated feature.

---

# 4. What Is NOT Sufficient Differentiation

Competitive and research review shows that several ideas already have mature precedents.

Therefore Ganglion must **not** treat the following individual capabilities as its primary unique selling point.

## 4.1 Deterministic execution

Industrial PLC/SoftPLC, synchronous languages, real-time runtimes, and reactive runtimes already provide deterministic behavior in different forms.

Ganglion should not position itself as unique merely because:

```text
same input → same output
```

Its stronger opportunity is deterministic **causal history plus physical-effect accountability**.

---

## 4.2 Event-driven industrial automation

IEC 61499 and Eclipse 4diac already provide event-oriented Function Block networks and distributed automation tooling.

4diac's 2026 tooling direction also includes replay-oriented debugging and execution-trace navigation.

Therefore:

```text
event driven
```

alone is not a moat.

---

## 4.3 Logical time and microsteps

Ptolemy II and Lingua Franca have mature logical-time and superdense-time concepts.

Lingua Franca specifically targets deterministic reactive concurrency with explicit timing.

Ganglion's:

```text
NcsTime
Timestamp
Microstep
Phase ordering
```

are valuable correctness foundations, but should be treated as **semantic infrastructure**, not as the top-level product identity.

---

## 4.4 Formal or runtime verification

SCADE/Lustre, Kind 2, UPPAAL, TeSSLa, Copilot, and related systems already address different forms of:

```text
formal verification
timed model checking
runtime verification
temporal properties
counterexamples
```

Ganglion should not attempt to differentiate merely by saying:

> control logic can be verified.

Its opportunity is to connect verification directly to:

```text
control decision
→ authorization
→ physical dispatch
→ physical effect
→ recovery
→ immutable execution evidence
```

---

## 4.5 Controller / safety separation

Runtime Assurance / Simplex-style architectures already separate complex control from a trusted safety authority.

Ganglion's `ActionIntent → SafetyDecision → Executor` boundary remains important, but the distinct direction is the complete accountable lifecycle around that boundary.

---

## 4.6 Neuromorphic terminology

Spiking neural networks and neuromorphic control already exist in robotics and research.

Ganglion should therefore not rely on:

```text
Neuron
Spike
Synapse
```

as its primary market differentiation.

These are better understood as lower-level deterministic temporal computation primitives.

Preferred product-facing abstraction:

```text
Equipment
State
Event
Condition
Capability
Operation
Temporal Rule
Action
Safety Contract
```

Lowering may still use:

```text
Spike
Neuron
Synapse
Circuit
LogicalTime
```

---

# 5. Core Differentiation Stack

The following capabilities should be treated as a connected stack.

No single item has to be globally unique. The value lies in their integration.

Before differentiation matters, Ganglion must satisfy an operational viability floor:

~~~text
Equipment Workload
      ↓
Performance Envelope
  latency / jitter
  throughput / cycle overhead
  CPU / memory / allocation
  overload behavior
      ↓
Operationally Viable Control
~~~

On top of that viability floor:

~~~text
Deterministic Temporal Semantics
            +
Explicit Causal Provenance
            +
Exact Artifact Identity
            +
ActionIntent Authority Boundary
            +
Physical Effect Ledger
            +
Crash / Restart Reconciliation
            +
Immutable Execution Evidence
            +
Independent Verification
            =
Verifiable Causal Control
~~~

The design rule is:

> **Assurance features must have an explicit and measured control-performance cost.**

A feature that improves explainability or verification but causes an otherwise valid machine workload to miss its required throughput/latency envelope is not automatically an improvement.

---

# 6. Research Pillar A — Causal Execution Graph

## 6.1 Direction

Existing Ganglion concepts such as:

```text
CauseSequence
CorrelationSequence
SpikeCausalityRecord
ActionIntentId
SafetyDecision
ExecutionId
ActionOutcome
FeedbackInput
```

should eventually form one explicit **Causal Execution Graph**.

Example:

```text
WaferDetected #17
      │
      ├─ contributed-to
      ▼
WaferStable #21
      │
      ├─ satisfied
      ▼
TransferReady #25
      │
      ├─ caused
      ▼
Move #31
      │
      ├─ produced
      ▼
ActionIntent #32
      │
      ├─ selected-by
      ▼
ArbitrationDecision #33
      │
      ├─ authorized-by
      ▼
SafetyDecision #34
      │
      ├─ dispatched-as
      ▼
Execution E17
      │
      ├─ effect-evidence
      ▼
AxisAtProcess #42
```

## 6.2 Required properties

The graph should be:

- deterministic;
- queryable;
- bounded by explicit retention rules;
- snapshot/replay compatible;
- source-mapped to high-level equipment/control definitions;
- stable enough to appear in execution evidence;
- independent of UI;
- suitable for offline reconstruction where possible.

## 6.3 Primary user value

The graph enables first-class questions:

```text
WHY did this action happen?
WHY NOT did this action happen?
WHAT blocked this capability?
WHAT caused this fault?
WHAT changed between two executions?
WHERE did two causal histories first diverge?
```

---

# 7. Research Pillar B — WHY / WHY-NOT / Counterfactual Debugging

Ganglion should not copy a traditional debugger as its primary diagnostic experience.

Traditional equipment debugger:

```text
Current Step
Variable Watch
Log
Breakpoint
```

Ganglion-native debugger:

```text
WHY MoveAxis?
WHY NOT TransferReady?
WHAT CAUSED VacuumTimeout?
WHAT IF DoorOpen occurred one microstep earlier?
```

Example:

```text
WHY MoveAxis?

MoveAxis Intent #481
└─ caused by Move #477
   ├─ StartTransfer #451
   └─ TransferReady #470
      ├─ WaferStable #463
      ├─ ClampClosed #466
      ├─ VacuumEstablished #468
      └─ AxisReady #469
```

Example:

```text
WHY NOT MoveAxis?

TransferReady = false
└─ VacuumEstablished = false
   ├─ VacuumOn dispatched at T=1.200s
   └─ no VacuumOK observed before T=2.700s

Result:
VacuumEstablishTimeout
```

Counterfactual direction:

```text
Snapshot
   ↓
Fork
   ↓
Modify one semantic input
   ↓
Replay deterministically
   ↓
Compare causal histories
   ↓
Report first divergence
```

This is one of the strongest candidates for a distinctive Ganglion engineering experience.

---

# 8. Research Pillar C — Equipment Semantic Model

Ganglion's runtime primitives should remain low-level implementation semantics.

Equipment engineers should work primarily with equipment concepts.

Target hierarchy:

```text
Equipment
├─ Module / Station
├─ Device
│  ├─ Axis
│  ├─ Cylinder
│  ├─ Vacuum
│  ├─ IO
│  ├─ Robot
│  └─ other typed devices
├─ Signal
├─ State
├─ Capability
├─ Operation
├─ Condition
└─ Interlock / Safety Contract
```

Example:

```text
equipment TransferCell {

    module TransferStation {

        axis TransferAxis {
            locations {
                Home;
                Load;
                Process;
            }
        }

        cylinder Clamp;
        vacuum Chuck;
        sensor WaferSensor;
    }
}
```

Semantic binding:

```text
WaferSensor.ON
    → WaferDetected

Clamp.Closed
    → ClampClosed

TransferAxis.At(Process)
    → AxisAtProcess
```

Compilation model:

```text
Equipment Model
      ↓
Semantic Control Model
      ↓
Ganglion Intermediate Representation
      ↓
Canonical .gngc
```

## Key rule

A device is **not** automatically a neuron.

```text
Sensor ≠ Neuron
Axis ≠ Neuron
Cylinder ≠ Neuron
```

A neuron remains a deterministic stateful temporal computation primitive.

---

# 9. Research Pillar D — Control Contract Language

Current `.gnga` v1 already supports property-oriented verification through concepts such as:

```text
Forbid
RequireCount
Before
EventuallyAfter
MaxOpen
```

The next research direction should investigate a constrained **Control Contract Language**.

Possible vocabulary:

```text
always
never
before
after
until
eventually within
for at least
for every
while
unless
maximum concurrent
```

Example:

```text
rule move_requires_authorization {
    every ActionDispatched(intent = "MoveAxis")

    requires before
        SafetyDecision(
            intent = same,
            allowed = true
        )
}
```

Example:

```text
rule vacuum_response {
    every ActionDispatched(intent = "VacuumOn")

    requires eventually
        VacuumEstablished

    within 1500ms
}
```

Example:

```text
rule no_motion_after_fault {
    after ServoFault

    forbid ActionDispatched(
        resource = "TransferAxis"
    )

    until ServoRecovered
}
```

## Guardrails

The language should remain:

- deterministic;
- bounded;
- canonicalizable;
- versioned;
- analyzable;
- implementation-language independent;
- free of arbitrary script execution.

Avoid embedding unrestricted C#, JavaScript, expression engines, reflection, or plugins into verifier semantics.

---

# 10. Research Pillar E — One Contract, Multiple Uses

A strong long-term direction is to make one control contract usable at several lifecycle stages.

```text
                 Control Contract
                       │
         ┌─────────────┼─────────────┐
         ▼             ▼             ▼
Static Analysis   Model Explorer   LogVerifier
         │             │             │
 before deploy     development      after run
```

## Before deployment

Examples:

```text
Can an action become reachable without an applicable safety contract?
Does an operation have no completion evidence path?
Can a timeout be unreachable?
Can an action remain permanently open?
```

## During development

Generate bounded counterexamples.

## After production

Verify frozen evidence without executing the NCS.

This moves `.gnga` from:

> verifier configuration

toward:

> versioned control specification artifact.

---

# 11. Research Pillar F — Deterministic Model Explorer

Ganglion already possesses useful prerequisites:

```text
Snapshot / Restore
Logical Time
Deterministic Scheduler
Simulation
Virtual Vendor
Fault Injection
```

These can support a bounded state-space explorer.

Example property:

```text
DoorOpen
→ MoveAxis must never be dispatched
```

Explorer input domain might include:

```text
StartTransfer
WaferDetected
DoorClosed
DoorOpen
ClampClosed
VacuumEstablished
AxisReady
CommunicationLost
```

The explorer searches allowed permutations, timings, and bounded faults.

On failure:

```text
PROPERTY FAILED

minimal counterexample:

T=0      DoorClosed
T=10     StartTransfer
T=20     WaferDetected
T=120    VacuumEstablished
T=121    DoorOpen
T=121    MoveAxis dispatched
```

It should be able to emit a replayable counterexample artifact.

Concept:

```text
Specification
      ↓
Bounded Search
      ↓
Counterexample
      ↓
Replay
      ↓
Causal Explanation
```

## Initial implementation philosophy

Start with:

```text
bounded exhaustive simulation
+
snapshot state hashing
+
deterministic search
```

Do **not** begin by implementing a custom SMT/model-checking engine.

Formal-tool interoperability may be studied later.

---

# 12. Research Pillar G — Physical Effect Ledger

This is one of the highest-value differentiators.

Software command completion and physical-world completion are different concepts.

The following must not be collapsed:

```text
CommandAccepted
≠
PhysicalExecutionStarted
≠
EffectObserved
≠
OutcomeConfirmed
```

Target lifecycle:

```text
IntentProduced
       ↓
Authorized
       ↓
DispatchRequested
       ↓
CommandAccepted
       ↓
PhysicalExecutionStarted
       ↓
EffectObserved
       ↓
OutcomeConfirmed
```

Additional outcomes may include:

```text
Rejected
Unknown
Ambiguous
Lost
Aborted
Superseded
```

Example:

```text
MoveAxis(Target=Process)

ExecutionId = AX-123

CommandAccepted
  VendorSequence = 981

MotionStarted
  State = Moving

EffectObserved
  Position = 382.500
  InPosition = true

OutcomeConfirmed
```

This evidence becomes part of the control provenance chain.

---

# 13. Research Pillar H — Recovery / Reconciliation Assurance

M13 already defines an important invariant:

> After restart, Ganglion must never redispatch an ActionIntent that the external execution boundary may already have accepted.

This should be treated as a core Ganglion identity.

Future research should deepen:

```text
ActionIntent identity
External execution identity
Idempotent dispatch
Checkpoint fences
Reconciliation
Ambiguous physical evidence
Effect confirmation
```

Physical actions cannot generally be treated like retry-safe software operations.

Examples:

```text
DispenseGlue
ReleaseWafer
OpenValve
FireLaser
MoveAxis
```

A duplicate command may be dangerous or destructive.

Ganglion should explicitly model the assurance level provided by each vendor/integration boundary.

---

# 14. Research Pillar I — Adapter Assurance Profile

Different protocols and hardware integrations provide different guarantees.

A future adapter contract may expose capabilities such as:

```text
SupportsIdempotencyKey
SupportsExecutionLookup
SupportsCommandAcceptanceEvidence
SupportsExecutionStartEvidence
SupportsCompletionEvidence
SupportsAuthoritativeSnapshot
SupportsMonotonicFrameSequence
SupportsDeviceExecutionIdentity
```

This enables deployment policy such as:

```text
Machine requires:
Recovery Assurance Profile R3

Vendor adapter provides:
R2

→ activation rejected
```

The exact level model remains research work.

The key idea is that:

> "supports IVendorAdapter"

should not imply all adapters provide the same recovery/evidence guarantees.

---

# 15. Research Pillar J — Evidence Bundle

Ganglion already has multiple identity-bearing artifacts:

```text
.gngc
.gngm
.gngp
.gnglog
recovery checkpoint
```

A future research direction is a complete **Ganglion Evidence Bundle**.

Concept:

```text
run.gnge
│
├─ canonical control artifact
├─ deployment manifest
├─ equipment-model identity
├─ active parameter-set identity
├─ safety-policy identity
├─ vendor-adapter identity / assurance profile
├─ initial checkpoint identity
├─ immutable execution log
├─ log root hash
├─ verification pattern
└─ verifier report
```

This should answer:

> Exactly what control definition, equipment definition, parameters, safety policy, integration boundary, and execution evidence produced this run?

Cryptographic signing, TPM, secure boot, remote attestation, and certificate chains are possible later layers.

They should not precede a stable semantic evidence model.

---

# 16. Research Pillar K — Causal Twin

JohnnyArchive's DigitalTwin demonstrates an important architecture pattern:

```text
independent process
+
self-describing topology
+
read-only remote client
```

Ganglion can evolve this into a **Causal Twin** rather than merely a 3D telemetry viewer.

Traditional twin:

```text
Axis X = 382.5
Vacuum = ON
Door = Closed
```

Ganglion Causal Twin:

```text
TransferAxis
Position: 382.5
State: AtProcess

WHY HERE?
─────────

MoveToProcess #481
  ↓
Safety Allowed #482
  ↓
Vendor Execution #A17
  ↓
MotionStarted #490
  ↓
AxisAtProcess #501
```

Replay timeline:

```text
[ ◀ ] [ Play ] [ ▶ ]

Logical Time = 18.500s
```

The observer should remain read-only by default.

Control authority belongs to explicit control/commissioning clients, not the visualization process.

---

# 17. Research Pillar L — Auditable Commissioning

A real equipment-control product eventually needs engineering surfaces such as:

```text
Mechanism Control
Jog
Teach
Location Table
Speed/Profile Management
IO Monitor
Axis Monitor
Manual Command
```

Ganglion should not route those commands directly to vendor APIs.

Target:

```text
Commissioning UI
      ↓
Manual ActionIntent
      ↓
Operator / Mode Context
      ↓
Safety Authorization
      ↓
Action Lifecycle
      ↓
Physical Effect Ledger
      ↓
Immutable Evidence
```

This creates:

> **Auditable Commissioning**

Even a manual jog can answer:

```text
who requested it
under which operating mode
which safety policy allowed it
what device execution occurred
what physical effect was observed
```

---

# 18. JohnnyArchive Inspiration Map

JohnnyArchive should be used as an **equipment-product experience source**, not as a runtime to copy.

| JohnnyArchive capability | Ganglion-native evolution |
|---|---|
| Equipment Design / Station Studio | Equipment Semantic Model |
| CheckRule | Versioned Control / Safety Contract |
| FlowGraphLinter | Causal Control Linter |
| FlowExecuteTrace | Causal Execution Graph |
| Cycle Time | Causal Timeline / Bottleneck Analysis |
| Step debugger UX | WHY / WHY-NOT diagnostic UX |
| TestPlan | Scenario / Model Explorer |
| DigitalTwin | Read-only Causal Twin |
| Virtual HAL | Vendor Conformance / Fault Lab |
| Recipe | Versioned typed Parameter Set |
| Alarm Define / History | Semantic Fault / Evidence Projection |
| Mechanism Control | Auditable Commissioning |
| Location / Speed Management | Typed machine parameters |
| Owner / Remote / AutoOwner facade | Runtime/Engineering client facade |
| Dashboard package model | Optional UI extensibility |
| Real vendor drivers | Integration requirements and conformance lessons |

---

# 19. JohnnyArchive Concepts That Should NOT Be Copied Directly

## 19.1 Do not copy Sewer execution semantics

Sewer naturally models:

```text
Flow
 ↓
FlowItem
 ↓
ExecuteAsync
 ↓
Success / Failure
 ↓
Next
```

Ganglion models:

```text
Semantic Input
 ↓
Temporal Event Network
 ↓
Causal State Transition
 ↓
ActionIntent
```

Introducing a Sewer-like second authoritative sequence runtime into Ganglion would create competing semantics.

Ganglion may borrow:

```text
Flow editor UX
Linting UX
Trace visualization
Step-debugger ergonomics
```

but should not adopt `ExecuteAsync` procedural flow as another core execution model.

---

## 19.2 Do not copy unrestricted runtime plugin discovery

JohnnyArchive's ALC/plugin architecture is suitable for its extensibility goals.

Ganglion should preserve explicit dependency injection and deterministic deployment identity on the execution path.

Possible plugin-friendly areas later:

```text
Studio visualization
Report exporter
Importer
UI extension
Offline analysis tooling
```

Avoid dynamic execution-path plugins unless a future specification explicitly solves:

```text
identity
compatibility
determinism
verification
deployment provenance
```

---

## 19.3 Do not copy configuration mutability blindly

Ganglion should preserve separation among:

```text
Control Definition
Equipment Definition
Parameter Set / Recipe
Safety Policy
Vendor Binding
```

Changes that affect semantic topology, timing rules, neuron profiles, weights, thresholds, or safety meaning must create new versioned identities where required.

---

# 20. Product Architecture Direction

A future standalone Ganglion equipment-control product may conceptually contain:

```text
┌─────────────────────────────────────────────┐
│ Operations                                  │
│                                             │
│ HMI / Alarm / Recipe / Trend / Diagnostics │
├─────────────────────────────────────────────┤
│ Engineering                                 │
│                                             │
│ Equipment Model                             │
│ Control Contract                            │
│ Causal Graph / Timeline                     │
│ Simulator / Model Explorer                  │
│ Commissioning                               │
│ Deployment                                  │
├─────────────────────────────────────────────┤
│ Verifiable Control Platform                 │
│                                             │
│ Compiler                                    │
│ Deterministic Runtime                       │
│ Causal Provenance                           │
│ Control / Arbitration                       │
│ Safety                                      │
│ Recovery / Reconciliation                   │
│ Evidence / Verification                     │
├─────────────────────────────────────────────┤
│ Equipment / Hardware Abstraction            │
│                                             │
│ Axis / IO / Cylinder / Robot / Vision       │
│ Vendor Adapter + Assurance Profile          │
├─────────────────────────────────────────────┤
│ Physical Hardware                           │
└─────────────────────────────────────────────┘
```

This can be a complete standalone equipment-control platform.

It does not have to exist only as an embedded engine under JohnnyArchive.

---

# 21. Programming Model Direction

The final user-facing model should prefer:

```text
Equipment
Operation
State
Event
Condition
Capability
Temporal Rule
Action
Safety Contract
```

over direct exposure of:

```text
Neuron
Potential
Weight
Threshold
Synapse
```

The lower-level neural/event vocabulary remains inspectable and useful.

Analogy:

```text
Equipment DSL
   ≈ source language

Ganglion network primitives
   ≈ intermediate representation

Deterministic Runtime
   ≈ execution VM
```

Engineers should not have to hand-author low-level neuron networks for ordinary equipment logic.

---

# 22. Source Provenance Requirement

High-level authoring must never destroy traceability.

Required conceptual chain:

```text
Equipment Definition
        ↕
Control Contract
        ↕
Compiled Semantic Identity
        ↕
Runtime Causal Event
        ↕
Physical Effect Evidence
```

A debugger should not stop at:

```text
Neuron E238 fired.
```

It should be able to report:

```text
Operation:
MoveTo(Process)

Source:
TransferCell.ganglion:127

Lowered node:
E238

Triggered by:
VacuumEstablished
ClampClosed
StartTransfer
```

Source mapping must survive compilation into production evidence.

---

# 23. Recipe / Parameter Direction

Borrow JohnnyArchive's concept of lightweight product-parameter overlay, but make it deterministic and identity-aware.

Concept:

```text
Control Artifact
      +
Typed Parameter Set
      ↓
Validated Activation
```

Example:

```text
ProductA {
    Transfer.ProcessPosition = 382.5mm
    VacuumTimeout = 1500ms
    MotionProfile = Normal
}
```

Important separation:

```text
Control Definition
≠
Recipe / Parameter Set
≠
Safety Policy
```

Potential requirements:

```text
Parameter schema
Canonical serialization
ParameterSetVersion
Content hash
Compatibility rules
Activation evidence
```

Execution evidence should identify the exact active parameter set.

---

# 24. Alarm Direction

Alarm should be a product projection of semantic control evidence, not merely a logging side effect.

Sources may include:

```text
SemanticFault
SafetyDenied
PhysicalEffectMismatch
VerificationFailure
CommunicationLost
RecoveryAmbiguous
ResourceLimitExceeded
```

Projection:

```text
Control Evidence
      ↓
Alarm Policy
      ↓
Alarm Instance
      ↓
Acknowledge / Clear / History
```

The alarm system belongs to operations/product tooling.

It should not redefine runtime semantics.

---

# 25. Runtime / Engineering Process Topology

JohnnyArchive's Owner/Remote facade experience suggests a useful product pattern.

Ganglion clients should eventually operate through stable client/session facades rather than knowing transport details.

Possible consumers:

```text
ganglionctl
Engineering Studio
Causal Twin
Diagnostics
Commissioning Console
Automation Test Runner
```

They should not need to know:

```text
PipeName
Frame encoding
Reconnect implementation
Request envelope internals
```

M20 LocalControl is a useful existing foundation.

Future remote management is still intentionally deferred until separately specified.

---

# 25A. Research Pillar — Execution Performance and Physical Timing

Performance is a foundational product property because Ganglion exists to control real equipment.

The research objective is not simply to maximize benchmark throughput. It is to define **workload-specific performance contracts** and ensure that determinism, safety, causality, recovery, and evidence remain affordable within them.

## Performance dimensions

At minimum, research should distinguish:

~~~text
Input-to-semantic reaction latency
Input-to-ActionIntent latency
ActionIntent-to-SafetyDecision latency
Authorization-to-dispatch latency
End-to-end control-path latency

Median latency
Tail latency (for example P95/P99/P99.9)
Jitter

Events / spikes / semantic inputs per second
ActionIntent throughput
Concurrent active operations
Queue depth / backlog growth

CPU utilization
Working-set / memory footprint
Allocation rate
GC pause contribution

Startup / activation time
Checkpoint / restore time
Recovery / reconciliation time

Execution-log / causal-evidence overhead
Observer / diagnostic overhead

Machine-cycle overhead
Control tax as a fraction of total equipment cycle time
~~~

Average throughput alone is insufficient for control workloads.

## Performance budget

A machine operation should be understood as a composed budget:

~~~text
Physical sensing
    +
Vendor / fieldbus ingress
    +
Ganglion semantic computation
    +
Control / arbitration
    +
Safety authorization
    +
Dispatch / vendor egress
    +
Evidence / observability cost
    =
End-to-end control overhead
~~~

Ganglion must know which part of that budget it owns.

## Benchmark philosophy

Performance claims must be tied to explicit workloads and environment identities.

A future benchmark corpus should include small sparse networks, medium production-like networks, large high-fanout networks, same-time bursts, zero-delay microstep chains, timer-heavy workloads, Safety-heavy ActionIntent bursts, hardware-frame ingress bursts, checkpoint/recovery workloads, evidence-heavy workloads, long steady-state execution, and overload/queue-pressure workloads.

Every benchmark result should record enough environment identity to be reproducible: Ganglion version, artifact/workload identity, runtime version, deployment mode, OS, CPU, memory, GC/runtime configuration, AOT/JIT mode where applicable, and observer/evidence configuration.

## Performance gates

Future implementation work should consider regression gates such as:

~~~text
semantic result unchanged
+
performance envelope not regressed beyond an explicit budget
~~~

The exact thresholds must be workload/profile-specific rather than universal.

## Optimization rule

Performance work may change implementation strategy but must not silently change semantic results.

Potential techniques include allocation reduction, data-layout improvements, bounded/preallocated buffers, specialized collections, batching, cache-friendly traversal, AOT, runtime/GC tuning, and safe concurrency outside the semantic ordering boundary.

The default implementation strategy remains C#/.NET. Introducing a second implementation language solely for theoretical or microbenchmark performance gains is not a current direction because maintenance cost, ecosystem/tooling depth, and semantic duplication are part of the total system cost.

Any parallel or optimized runtime must demonstrate observational equivalence with the deterministic reference semantics.

## Relationship to hard real-time

~~~text
Fast
≠
Low latency
≠
Low jitter
≠
Hard real-time
~~~

A general-purpose .NET host may meet many industrial equipment workloads without constituting a hard-real-time system.

If a deployment requires provable deadlines, WCET/schedulability and platform-level real-time assurance become separate requirements.

---

# 26. Research Priority

## P0 — Identity-forming and viability research

These areas should be studied first because they define whether Ganglion is both usable as equipment control and differentiated as a platform.

```text
0. Execution Performance / Timing Model
1. Causal Execution Graph
2. WHY / WHY-NOT / causal slicing
3. Equipment Semantic Model
4. Control Contract Language
5. Deterministic Model Explorer
6. Source provenance from equipment DSL to evidence
```

## P1 — Physical-control differentiation

```text
7. Physical Effect Ledger
8. Recovery / Reconciliation assurance model
9. Adapter Assurance Profile
10. Evidence Bundle
11. Causal Twin
12. Versioned typed parameter sets
13. Semantic alarm projection
```

## P2 — Product surfaces after semantics stabilize

```text
14. Engineering Studio
15. Causal Timeline visualization
16. Auditable Commissioning Console
17. Equipment dashboard/HMI
18. Report/export tooling
19. Optional UI extension model
```

## Long-term research

```text
20. Formal-tool interoperability
21. Advanced bounded exploration / partial-order reduction
22. Assured adaptive or AI controller integration
23. Cryptographic attestation of evidence
```

---

# 27. Areas to Deprioritize

These may be useful later, but currently provide poor differentiation relative to cost.

## Distributed runtime / remote synapses

Lingua Franca and IEC 61499 already have deep work in distributed deterministic/reactive execution.

Do not pursue this simply because it is technically interesting.

---

## Custom hard real-time kernel

This creates direct competition with:

```text
PLC runtimes
RTOS products
TwinCAT-style systems
CODESYS RTE-style systems
```

Ganglion currently differentiates more strongly above this layer.

A future hard-real-time target may exist, but should be driven by a concrete hardware/use case.

---

## Custom formal model checker

Do not begin by recreating UPPAAL, Kind 2, SMT solvers, or mature formal-method infrastructure.

Prefer:

```text
bounded deterministic exploration
→ stable transition representation
→ later export / interoperability research
```

---

## Large numbers of new neuron profiles

More neuron types do not automatically produce more product value.

Add a new semantic primitive only if it:

```text
solves a concrete control problem
cannot be cleanly composed from existing circuits
has deterministic semantics
has replay/snapshot rules
has verification implications understood
```

---

## Ladder / ST compatibility as an early goal

Adding IEC 61131 languages too early risks making Ganglion:

> another SoftPLC.

If interoperability is studied later, it should be based on a clear integration reason rather than product identity.

---

# 28. Neuromorphic Direction

Neuromorphic terminology remains useful as architectural inspiration.

Ganglion's specific interpretation should remain:

```text
neural-inspired temporal primitives
        ↓
fixed deterministic semantics
        ↓
explicit causal provenance
        ↓
no implicit randomness
        ↓
no online learning by default
        ↓
industrial control
        ↓
independent verification
```

This differs from a typical SNN direction:

```text
learning
adaptive weights
probabilistic behavior
perception
neuromorphic hardware
```

Recommended positioning:

```text
Primary:
Deterministic Temporal / Causal Control

Secondary:
Neural-inspired event computation model
```

---

# 29. Assured Intelligent Controller — Long-Term Direction

AI/adaptive control may be integrated later without granting it direct physical authority.

Concept:

```text
Adaptive / AI Controller
        │
        ▼
ActionProposal
        │
        ▼
Ganglion Semantic Boundary
        │
        ▼
ActionIntent
        │
        ▼
Deterministic Safety / Runtime Assurance
        │
        ▼
Physical Actuation
        │
        ▼
Effect Evidence
        │
        ▼
Verifier
```

The adaptive component should remain outside the trusted deterministic control kernel unless a future semantics specification explicitly proves otherwise.

---

# 30. Proposed Research Sequence

Do not assign implementation milestone numbers yet.

Use research phases.

## R0 — Direction Baseline

This document.

Deliverable:

```text
shared terminology
directional thesis
research priorities
guardrails
```

---

## R1 — Causal Execution Model

Define:

```text
causal node kinds
edge kinds
identity
retention
query semantics
serialization/evidence implications
WHY / WHY-NOT foundations
```

No UI required.

---

## R2 — Equipment Semantic Model

Define:

```text
Equipment
Module
Device
Signal
State
Capability
Operation
Binding
Parameter
```

and how they lower into existing Ganglion semantics.

---

## R3 — Control Contract Model

Research:

```text
temporal properties
safety/control contracts
canonical representation
static validation
runtime/log verification mapping
```

---

## R4 — Deterministic Model Explorer

Prototype:

```text
bounded scenarios
state hashing
event permutation
fault injection
minimal counterexample
replay artifact
```

---

## R5 — Physical Effect Model

Define:

```text
command acceptance
execution start
effect observation
outcome confirmation
ambiguity
recovery evidence
adapter assurance
```

---

## R6 — Engineering Diagnostics

Prototype:

```text
WHY
WHY NOT
causal slice
timeline
first divergence
counterfactual replay
```

---

## R7 — Evidence Model

Study:

```text
Evidence Bundle
policy identity
equipment identity
parameter identity
adapter identity
verification report
```

---

## R8 — Product Engineering Model

Study:

```text
Recipe
Alarm
Commissioning
Location/Teach
Speed/Profile
HMI state
operator identity
manual-action evidence
```

---

## R9 — Studio / Causal Twin

Only after core semantic contracts stabilize.

---

## R10 — External Formal / AI / Attestation Research

Long-term interoperability and assurance extensions.

---

# 31. Promotion Gate from Research to Implementation

A research direction should become an implementation proposal only when it answers all of the following.

## Product value

```text
What real equipment-engineering problem does it solve?
Why is Ganglion better positioned to solve it?
```

## Architectural fit

```text
Does it strengthen causal/deterministic/verifiable control?
Does it preserve execution/safety/verifier separation?
```

## Semantic impact

```text
Does Runtime SemanticVersion change?
Does snapshot/replay behavior change?
Does logical-time behavior change?
```

## Identity impact

```text
Does it introduce or modify a canonical artifact?
How is it versioned?
What participates in content identity?
```

## Safety impact

```text
Can this feature create physical authority?
Can it bypass Safety?
What happens when required context is missing?
```

## Recovery impact

```text
Can it produce physical side effects?
How does restart reconciliation work?
Can duplicate dispatch occur?
```

## Verification impact

```text
What evidence proves correct behavior?
Can independent verification observe it?
```

## Migration impact

```text
What happens to old artifacts/checkpoints/logs?
```

No implementation milestone should begin until these are explicitly resolved in its SDD and acceptance contract.

---

# 32. Invariants That Future Evolution Must Preserve

Unless deliberately superseded through a new semantics/versioning decision:

1. Same semantic inputs + same initial state + same executable definition produce the same semantic result.
2. Wall-clock scheduling does not define semantic correctness.
3. Physical systems do not mutate neuron/runtime state directly.
4. Runtime produces `ActionIntent`; it does not own unconditional physical authority.
5. Safety authorization remains explicit and fail-closed where required.
6. Recovery never guesses unknown physical outcomes.
7. Restart-safe dispatch requires an explicit idempotency/reconciliation contract.
8. Execution definitions remain immutable for an execution.
9. Identity-bearing artifacts use explicit versioning and deterministic/canonical representation.
10. Observability must not change runtime decisions.
11. Verification must remain independent from the normal execution path.
12. UI failure must not redefine control semantics.
13. A high-level equipment abstraction must remain traceable to compiled runtime evidence.
14. Product convenience must not silently weaken determinism, safety, recovery, or evidence guarantees.
15. Performance must be measured against explicit equipment workloads; average benchmark throughput alone is insufficient.
16. Assurance/observability features must expose and budget their runtime overhead.
17. Performance decisions must be evaluated against Job-level machine cycle impact, not isolated microbenchmarks.
18. Maintainability and ecosystem/tooling cost are part of architecture cost; avoid second-language implementations without a concrete equipment-level need.
19. Optimized implementations must preserve deterministic observable semantics.
20. Logical-time correctness must never be presented as a physical deadline guarantee without deployment-specific timing evidence.

---

# 33. Proposed Product Vocabulary

Prefer this vocabulary in future product discussion:

```text
Ganglion
Verifiable Causal Control Platform

Equipment Semantic Model
Control Contract
Causal Execution Graph
Causal Timeline
Physical Effect Ledger
Adapter Assurance Profile
Evidence Bundle
Causal Twin
Model Explorer
Auditable Commissioning
```

Continue using internal runtime terminology where appropriate:

```text
Spike
Neuron
Synapse
Circuit
LogicalTime
Microstep
ActionIntent
```

Avoid using "AI", "learning", or "neuromorphic" as shorthand for functionality Ganglion does not actually provide.

---

# 34. Working Product Identity

## External / product-facing

> **Ganglion is a deterministic equipment-control platform designed to meet explicit machine-workload performance envelopes while keeping control decisions, safety authorization, physical effects, crash recovery, and execution evidence in one traceable causal lifecycle.**

## Technical

> **Ganglion is a deterministic temporal event runtime with explicit causal provenance, safety-gated action intent, restart-safe physical-effect reconciliation, canonical deployment identity, immutable execution evidence, and independent post-execution verification.**

## Short form

> **Verifiable Causal Control**

---

# 35. Relationship to JohnnyArchive

Ganglion and JohnnyArchive should remain separate product directions.

```text
JohnnyArchive
────────────────────────
Flow / procedure oriented
Async equipment execution
Rich equipment operations
WPF/HMI centric
Mature device/HAL experience
Traditional automation mental model


Ganglion
────────────────────────
Causal event oriented
Logical-time deterministic semantics
Explicit action authority
Replay / provenance
Recovery reconciliation
Independent verification
Evidence-native control
```

JohnnyArchive is useful as:

> a source of real equipment-product requirements and engineering UX lessons.

It should not become:

> Ganglion's runtime architecture.

Likewise Ganglion does not need to remain embedded under JohnnyArchive.

A future Ganglion product may independently own:

```text
Engineering
Runtime
Safety integration
Hardware integration
Operations tooling
Simulation
Diagnostics
Verification
```

---

# 36. External Research Baseline

Future discussions should assume the following are established neighboring fields/products and should be checked before claiming uniqueness:

- IEC 61499 / Eclipse 4diac — event-oriented distributed industrial automation and engineering tooling.
- Lingua Franca / Reactor model — deterministic reactive concurrency and logical time.
- Ptolemy II — deterministic models of computation and superdense time/microsteps.
- SCADE / Lustre — deterministic synchronous control languages and high-assurance development.
- Kind 2 — formal verification for synchronous reactive systems.
- UPPAAL — timed automata/model checking.
- TeSSLa — runtime verification over timed event streams.
- Copilot — embedded stream/runtime verification.
- Runtime Assurance / Simplex — separation between complex controller and trusted safety authority.
- Durable workflow systems such as Temporal — deterministic replay and idempotent external side-effect patterns.

The purpose of these comparisons is not to imitate them.

It is to prevent Ganglion from claiming existing concepts as unique and to focus research on the integrated physical-control lifecycle.

---

# 37. Cold-Start Context

When a future discussion starts without prior conversational context, use the following summary.

```text
Ganglion is currently a completed deterministic control architecture through M20,
with M1-M16 frozen as v1.0.0 and M17-M20 adding vendor abstraction,
LocalHost, immutable execution evidence, independent verification,
and local named-pipe control.

Do not automatically start M21.

Any feature beyond M20 requires a new specification cycle.

The long-term working direction is:

    Verifiable Causal Control Platform

First-principles product constraint:
    Ganglion must meet explicit equipment-control performance envelopes.
    Throughput, latency, jitter, CPU/memory, and assurance overhead are core research concerns.
    Evaluation is primarily Job/machine-cycle based; physical dwell often dominates software execution.
    Safety/verifiability do not excuse missed machine throughput, but microbenchmark speed is not a goal by itself.
    C#/.NET remains the implementation baseline; maintainability is part of system performance economics.

The main differentiator is NOT simply:
    deterministic
    event-driven
    logical time
    neuromorphic
    replay
    safety boundary
    verification

Those concepts have strong existing precedents.

The intended differentiation is the integrated lifecycle:

    semantic input
    → deterministic causal computation
    → ActionIntent
    → safety authorization
    → physical dispatch
    → physical-effect evidence
    → crash/restart reconciliation
    → immutable evidence
    → independent verification

Primary research directions:

    Causal Execution Graph
    WHY / WHY-NOT debugging
    Equipment Semantic Model
    Control Contract Language
    Deterministic Model Explorer
    Physical Effect Ledger
    Adapter Assurance Profile
    Evidence Bundle
    Causal Twin
    Auditable Commissioning

JohnnyArchive should be mined for equipment-product experience:
    Equipment Design
    CheckRule
    FlowGraphLinter
    FlowExecuteTrace
    TestPlan
    DigitalTwin
    Virtual HAL
    Recipe
    Alarm
    Commissioning
    Owner/Remote facade

But do NOT copy Sewer ExecuteAsync/StepFlow as Ganglion's second core runtime,
and do NOT casually copy dynamic runtime-plugin behavior.

Near-term research should focus on semantics and assurance before GUI,
distributed runtime, hard real-time kernel work, IEC language compatibility,
or large numbers of new neuron types.

Every proposal must preserve or explicitly version:
    determinism
    logical-time semantics
    safety separation
    replay
    restart recovery
    canonical identity
    independent verification
```

---

# 38. Authority of This Document

This document is a **direction baseline**, not a normative runtime specification.

In case of conflict:

```text
EXECUTION_SEMANTICS.md
        ↓
milestone SDD / acceptance contracts
        ↓
ARCHITECTURE.md / SAFETY_BOUNDARY.md
        ↓
PROJECT_LIFECYCLE.md / ROADMAP.md
        ↓
this evolution-direction document
```

A future accepted SDD may intentionally change this direction, but the change should be explicit.

---

# 39. Next Discussion Rule

Future Ganglion evolution discussions should begin by identifying which of these categories the proposal belongs to:

```text
A. Causal semantics
B. Equipment semantics
C. Control contracts / verification
D. Physical-effect / recovery assurance
E. Evidence / provenance
F. Engineering diagnostics
G. Product operations
H. Hardware/vendor integration
I. External interoperability
J. Long-term intelligent/adaptive control
```

Then evaluate it using the promotion gate in this document.

This prevents discussions from degenerating into an unprioritized feature list and keeps future evolution aligned with Ganglion's intended identity.

---

# 40. Baseline Decision

For future discussion, treat the following as the current default hypothesis:

> **Ganglion should evolve from a deterministic neuromorphic/event control runtime into a standalone Verifiable Causal Control Platform for equipment automation.**

Its defining property should be:

> **Every important physical control action can be traced from semantic cause, through deterministic decision and safety authorization, to physical-effect evidence, crash-safe reconciliation, replay, and independent verification.**

This hypothesis is now the starting point for subsequent Ganglion evolution research.

It is not yet an implementation commitment.