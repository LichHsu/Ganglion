# RFC-002 — Equipment Semantic Model

**Status:** Proposed  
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

- Which concepts are semantic and which are engineering metadata?
- Is the Equipment Model a separate canonical artifact or a source layer compiled into the existing artifact?
- How are device capabilities projected to ActionIntent?
- How are command and confirmation separated?
- How do typed parameters differ from topology-changing definitions?
- How are IDs stable across source reordering?
- How do source maps connect production evidence to Equipment/Operation concepts?
- How are vendor bindings kept outside semantic control identity?
- How are reusable modules composed without dynamic topology?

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

Research as a first-class product abstraction above the current runtime.

## 13. Decision

Not decided.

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
