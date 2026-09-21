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

### Resolved in RN-016

- The minimum first-layer vocabulary is `EquipmentRole + Observation + Condition + Operation`.
- Typed semantic relations are required: containment, observation ownership, derivation, requirement/dependency, operation target, and operation composition.
- A separate universal `Module / Station / Device` hierarchy is not required; role containment plus future profiles/classifications are sufficient until distinct semantics appear.
- `Signal` remains a deployment/binding concern rather than an equipment-facing primitive.
- Generic `State` is not required; observed facts, derived conditions, operation requests, and physical truth remain separate.
- `Capability` is currently derivable from a Role's declared Operations rather than a first-class entity.
- `Parameter` is currently semantic definition content when it changes behavior, not a required standalone entity.
- `StartTransfer` is better understood as requesting/invoking the `Transfer` Operation than as a physical Observation.
- Domain-level WHY-NOT requires explicit semantic dependency such as `requires`; Runtime topology alone cannot name a missing prerequisite.
- Detailed procedural ordering/deadline/failure semantics remain primarily an RFC-003 concern.

### Resolved in RN-017

- Source-map-only provenance is insufficient for Equipment semantics.
- EquipmentRole / Observation / Condition / Operation and their typed semantic relations must survive deterministic lowering as canonical deployment-bound semantic identity.
- Current SymbolMap remains source provenance/display metadata; it does not encode `contains / requires / targets / composes` semantics.
- ArtifactFileDigest is exact-byte identity and is too sensitive to source path/span changes to serve as Equipment semantic identity.
- Canonical Equipment semantics must be independent of cosmetic source locations.
- Canonical Equipment concepts do not need to become Runtime-native objects; existing Network / sensory / action lowering remains authoritative for execution.
- Exact representation is still open: the semantic identity may extend the existing artifact hash domain or use an explicitly bound Equipment semantic version.

### Resolved in RN-018

- Identity must be split into Equipment Definition, Bound Semantic Configuration, Deployment Binding, and Invocation / Execution Context.
- Every behavior-changing value must be identity/evidence-bound, but only Equipment Definition changes redefine the Equipment model.
- Parameter classification is determined by declared semantic role, not by data type or source-code location.
- A behavior-changing value may be invariant definition content or an explicitly configurable semantic parameter; configurable does not imply mutable/unversioned.
- Specific operation arguments such as `MoveTo(Process)` are invocation context when the operation signature permits them.
- Vendor/hardware addressing and physical-asset assignment belong to deployment binding by default.
- Low-level threshold/leak values are not automatically Equipment parameters when they are merely compiler lowering details.
- Offline diagnostics must be able to identify the active semantic configuration values.

### Active next

- What minimum deterministic lowering contract connects canonical EquipmentRole / Observation / Condition / Operation semantics to existing Network / SensoryBinding / ActionBinding identities?
- What must be preserved so execution equivalence, source-level diagnostics, and canonical semantic identity remain trustworthy?
- Which relations remain high-level metadata versus which must have direct executable projections?

### Deferred

- concrete serialization/hash/schema layout;
- runtime tuning/configuration API;
- activation/hot-reload behavior;
- reusable role/profile composition mechanics;
- vendor/physical-asset metadata schemas;
- UI hierarchy.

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

Active evidence notes:

- `docs/RESEARCH_NOTES/RN-015-EQUIPMENT-ROLE-ASSET-AND-OBSERVED-STATE-BOUNDARY.md`
- `docs/RESEARCH_NOTES/RN-016-MINIMUM-EQUIPMENT-VOCABULARY-FOR-TRANSFERCELL.md`
- `docs/RESEARCH_NOTES/RN-017-CANONICAL-EQUIPMENT-IDENTITY-VS-SOURCE-MAP.md`

RN-016 reduces the first-layer vocabulary to:

~~~text
EquipmentRole
Observation
Condition
Operation
+ typed semantic relations
~~~

RN-017 rejects source-map-only semantics. Equipment concepts/relations needed for production interpretation must survive lowering as canonical deployment-bound semantic identity, while SymbolMap remains source provenance/display metadata.

RN-018 separates identity into:

~~~text
I1 Equipment Definition
I2 Bound Semantic Configuration
I3 Deployment Binding
I4 Invocation / Execution Context
~~~

All deterministic behavior-changing values must be identity/evidence-bound, but only I1 changes redefine the Equipment model.

The next active uncertainty is the minimum deterministic lowering contract from canonical Equipment semantics to existing executable identities.

No source syntax, Equipment IR, artifact schema, Runtime object, deployment manifest, parameter service, hot-reload behavior, or implementation change is authorized.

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
