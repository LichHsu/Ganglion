# RFC-002 — Equipment Semantic Model

**Status:** Researching  
**Research ID:** R2  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Ganglion's current authoring/runtime vocabulary is strong at deterministic event-network semantics but too low-level to be the default mental model for equipment engineers.

A production equipment platform needs explicit concepts such as Equipment, Module, Device, Signal, State, Capability, Operation, and Parameter.

## 2. Motivation

Ordinary equipment engineering should express requirements such as:

~~~text
Clamp wafer
Wait for ClampClosed
Enable vacuum
Require VacuumEstablished within 1500 ms
Move axis to Process
~~~

without hand-designing neuron topology for routine logic.

## 3. Existing Ganglion Baseline

Relevant foundations include Authoring Language v1, standard Circuits, sensory/action bindings, canonical compiled artifacts, stable symbolic IDs/source maps, immutable execution definitions, and ActionIntent.

JohnnyArchive provides product inspiration through Equipment Design, Axis/IO abstractions, Location/Speed tooling, and Digital Twin topology.

## 4. Candidate Vocabulary

~~~text
Equipment
├─ Module / Station
├─ Device
│  ├─ Axis
│  ├─ Cylinder
│  ├─ Vacuum
│  ├─ Digital/Analog IO
│  └─ typed extensions
├─ Signal
├─ State
├─ Capability
├─ Operation
├─ Condition
├─ Parameter
└─ Binding
~~~

## 5. Key Research Questions

### Resolved in RN-015

- Equipment is a stable logical control role, not a physical-asset record.
- Physical/vendor/hardware identity remains a separate deployment/integration concern.
- Observed/controller-known state is not unqualified physical truth.
- Requested operation is not confirmed physical effect.
- One unqualified mutable `State` concept must not collapse definition, observation, command, outcome, and physical truth.
- Vendor/hardware addresses must remain outside semantic control identity.

### Active next

- What is the **minimum Equipment Role vocabulary** needed to express the TransferCell without exposing low-level neurons for ordinary logic?
- Which of these concepts change control meaning versus being engineering metadata?
- How do observations, conditions, capabilities/operations, and parameters map to existing SemanticInput / ActionIntent / deterministic lowering semantics?
- Which higher-level dependency relations are explicit enough to support domain-level WHY-NOT such as "ClampClosed was missing"?

### Deferred until the minimum vocabulary is known

- exact Equipment IR/artifact placement;
- parameter-versus-definition versioning rules;
- reusable module composition rules;
- source-map/evidence projection details;
- vendor/physical-asset metadata schemas.

## 6. Design Constraint

A physical device is not automatically a neuron.

~~~text
Axis ≠ Neuron
Sensor ≠ Neuron
Cylinder ≠ Neuron
~~~

Ganglion primitives remain the lower execution representation.

## 7. Candidate Lowering

~~~text
Equipment Source
      ↓
Semantic Equipment IR
      ↓
Control / Temporal Lowering
      ↓
Existing Ganglion semantics
      ↓
Canonical executable artifact
~~~

No second execution engine should be introduced.

## 8. Must Preserve

Immutable execution definitions, stable artifact/source identity, deterministic lowering, source provenance, independent Safety, and vendor independence in Core/Runtime.

## 9. Non-goals

CAD/3D formats, complete HMI schemas, JohnnyArchive database cloning, dynamic runtime device discovery, and vendor-specific motion APIs.

## 10. Cross-RFC Dependencies

Feeds RFC-003, RFC-006, RFC-008, and RFC-009.

## 11. Promotion Criteria

Before SDD, the minimum domain vocabulary, artifact boundary, deterministic lowering, parameter-versus-definition identity, and source provenance path must be clear. A complete Transfer Cell should be expressible without exposing low-level neurons for ordinary logic.

## 12. Current Recommendation

Continue RFC-002 in **Convergence** mode as a first-class abstraction above the current Runtime.

Use RN-015 as the semantic boundary:

~~~text
Equipment Role != Physical Asset
Observed / Controller-Known State != Physical Truth
Requested Operation != Confirmed Effect
Semantic identity != vendor / hardware address identity
~~~

Do not introduce a second execution engine.

The next research step is to test the **minimum Equipment Role vocabulary** against the existing TransferCell example. Reject concepts that do not change control meaning or diagnosability.

## 13. Decision

Not decided.

Current accepted research boundary:

> RFC-002 models stable logical equipment roles, their semantic observations/conditions, and requested operations. Physical assets, vendor identities, and unqualified physical truth remain outside that base semantic identity.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-015-EQUIPMENT-ROLE-ASSET-AND-OBSERVED-STATE-BOUNDARY.md`

No source syntax, Equipment IR, artifact schema, Runtime object, deployment manifest, or implementation change is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-001 — Supervisory Control Theory / controllability
- IDEA-006 — Assume–Guarantee contracts
- IDEA-016 — Petri-net structural/resource analysis
- IDEA-021 — MBSE / digital-thread traceability
- IDEA-024 — Event Calculus / fluents and event effects

These are candidate theoretical foundations for equipment composition and plant/control boundaries, not proposed execution-model replacements.

## Job-throughput research hooks

Explicitly research:

- IDEA-053 — compile-time partial evaluation from immutable equipment/deployment facts
- IDEA-054 — control-graph simplification
- IDEA-055 — intra-Job critical-path optimization
- IDEA-056 — inter-Job pipelining / physical-dwell hiding
- IDEA-057 — resource-aware Job scheduling
- IDEA-058 — design-time cycle estimation

The Equipment Semantic Model may need Job, Operation, Resource, dependency, duration-profile, and concurrency-compatibility concepts, but these must not automatically create a second procedural execution engine.
