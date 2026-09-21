# RN-016 — Minimum Equipment Vocabulary for TransferCell

**Status:** Concluded — minimum first-layer vocabulary is Role + Observation + Condition + Operation with typed semantic relations; Module/Capability/State/Parameter are not independent primitives yet  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum Equipment Role vocabulary needed to express the existing TransferCell at an equipment-engineering level without exposing low-level neurons for ordinary logic?

RN-016 tests only whether a concept changes control meaning or diagnosability. It does not design syntax, an Equipment IR, or implementation.

---

## 2. Prior-Art Check

ISA-95 supports nested logical Equipment and properties while keeping physical assets separate:

- https://reference.opcfoundation.org/specs/OPC-10030/8.2
- https://reference.opcfoundation.org/specs/OPC-10030/8.2.4

PackML separates commands from status/state reporting:

- https://reference.opcfoundation.org/specs/OPC-30050/4.2.7

OPC UA Machinery shows that explicit state machines are useful when a domain actually has a defined machine-state model, but this does not imply every equipment concept needs one generic State property:

- https://reference.opcfoundation.org/specs/OPC-40001-1/12.1

The standards support composition and typed command/status semantics, but do not require Ganglion to start with a large universal ontology.

---

## 3. TransferCell Semantic Inventory

The current example contains these author-facing meanings:

~~~text
external request:
    StartTransfer

physical / external observations:
    Heartbeat
    WaferDetected
    WaferRemoved
    Door = true / false / unknown

derived temporal/controller facts:
    MoveEvidence
    CommunicationLost
    WaferStable
    HasWafer

composed control progression:
    Transfer
    Clamp
    Vacuum
    Move

physical-action request:
    MoveAxis
    target resource TransferAxis
    payload Target=Process
~~~

The goal is to express these meanings without making neuron/synapse topology the default user model.

---

## 4. Required Primitive 1 — EquipmentRole

One role concept is sufficient as the first identity primitive.

Examples:

~~~text
TransferCell
TransferAxis
Clamp
ChuckVacuum
WaferSensor
Door
~~~

A role may contain other roles.

This makes separate universal primitives such as:

~~~text
Equipment
Module
Station
Device
~~~

unnecessary at the base semantic layer.

Those words may later be role kinds/profiles or engineering classifications when they change composition, contracts, or tooling.

### Why Role is necessary

It supplies stable equipment-facing identity for:

- observations;
- operations;
- source provenance;
- diagnostics;
- resource ownership;
- physical-asset binding.

### Why Module is not independently necessary yet

Containment/namespacing can be expressed as Role composition.

A Module/Station type should become normative only if it introduces distinct semantics such as lifecycle, resource boundary, contract boundary, or scheduling behavior.

---

## 5. Required Primitive 2 — Observation

Observation is first-class because it represents admitted evidence about an EquipmentRole.

Examples:

~~~text
WaferSensor.detected
WaferSensor.removed
Door.closed
Heartbeat.received
TransferAxis.at(Process)
Clamp.closed
ChuckVacuum.established
~~~

Observation must preserve the RN-015 boundary:

~~~text
observed / controller-known
!=
physical truth
~~~

Observation is the equipment-facing source concept that can deterministically lower to existing SemanticInput / sensory-binding semantics.

### Signal is not a base equipment primitive

`HardwareSignalId` already belongs to deployment/integration.

A user-facing Equipment model should reason about `Door.closed`, not a vendor tag/address.

Therefore Signal remains a lower binding concept unless a future requirement proves an equipment-semantic signal identity is needed.

---

## 6. Required Primitive 3 — Condition

Condition is a named deterministic controller fact derived from observations and/or other conditions.

Examples from the current TransferCell:

~~~text
WaferStable
CommunicationLost
HasWafer
MoveEvidence
~~~

Condition is intentionally broader than a plain Boolean expression.

Its definition must carry explicit semantics where required.

Examples:

~~~text
WaferStable
    temporal stability/debounce semantics

CommunicationLost
    absence/watchdog semantics

HasWafer
    remembered / set-reset fluent semantics

MoveEvidence
    deterministic evidence integration / threshold / leak semantics
~~~

This preserves the existing rule against hidden temporal semantics.

### DerivedState is not a separate base primitive

`HasWafer` demonstrates persistent derived controller state, but the minimum model does not need a second generic DerivedState hierarchy.

A Condition may have explicit memory/temporal semantics.

If a future equipment domain needs a mutually-exclusive finite state machine with normative transitions, that should be introduced deliberately rather than by giving every role a generic mutable State property.

---

## 7. Required Primitive 4 — Operation

Operation is a typed equipment-facing requested behavior.

Examples:

~~~text
Transfer
Clamp.Close
ChuckVacuum.Enable
TransferAxis.MoveTo(Process)
~~~

An Operation can lower to existing control semantics such as ActionIntent or to deterministic composed control/temporal semantics.

The important boundary remains:

~~~text
Operation request
!=
ActionIntent authorization
!=
physical effect confirmation
~~~

### StartTransfer should not be modelled as a physical Observation

`StartTransfer` in the low-level example is an external pulse that initiates a transfer.

At the Equipment layer the more precise meaning is:

~~~text
request/invoke Operation Transfer
~~~

rather than pretending that a command/request is an observation of the physical world.

This removes one unnecessary category of semantic input from the equipment-facing vocabulary.

---

## 8. Capability Is Derived, Not a Primitive

RN-015 used Capability as a candidate concept.

For the first TransferCell vocabulary, a separate Capability entity adds no control meaning beyond the Operations exposed by a Role.

Conceptually:

~~~text
Capabilities(TransferAxis)
    = declared operations such as MoveTo
~~~

Therefore:

> the set of Operations exposed by a Role is sufficient to express first-layer capability.

A first-class Capability/Profile concept may later be justified for:

- substitutability;
- reusable role interfaces;
- deployment compatibility tests;
- capability negotiation;
- generic scheduling.

None is required to express the current TransferCell.

---

## 9. Parameter Is a Value Category, Not Yet an Entity

TransferCell already contains control-relevant values:

~~~text
50 ms debounce
1000 ms watchdog timeout
10 ms sequence delay
threshold 1.0
leak 0.1 every 100 ms
Target=Process
priority 0
~~~

These values clearly affect control meaning.

But a separate named Parameter object is not required for expressiveness; the values can be definition content of Condition or Operation.

First-layer rule:

> a value that changes deterministic control behavior is semantic definition content and therefore participates in semantic/artifact identity.

This is different from:

~~~text
vendor serial number
hardware address
display label
commissioning note
~~~

which do not automatically belong to semantic identity.

Named/versioned/tunable parameter sets remain a later RFC-002/RFC-008 question.

---

## 10. State Is Not a Base Primitive

The current TransferCell does not require one generic Equipment.State abstraction.

Its meaningful facts can be expressed as:

~~~text
Observation
+ Condition
+ Operation lifecycle/effect evidence
~~~

For example:

~~~text
HasWafer
    = persistent Condition

Door.closed
    = Observation

TransferAxis.at(Process)
    = Observation / derived controller-known fact

MoveTo(Process)
    = Operation request
~~~

This is more precise than one mutable State field.

Finite state machine semantics remain available as a future explicit condition/role profile when a concrete domain, such as PackML-style machine modes/states, requires them.

---

## 11. Essential Semantic Relations

The four primitives are not enough without typed relations.

The minimum relation set is:

~~~text
contains
    Role contains Role

observes
    Observation belongs to / describes Role

derives-from
    Condition depends on Observation/Condition

requires
    Operation or Condition requires Condition

targets
    Operation targets Role/resource identity

composes
    Operation is composed from subordinate operations/steps
~~~

These are research semantics, not syntax/API names.

### `requires` is especially important

RFC-006 deliberately refused to infer:

~~~text
missing input X
→ X was the missing prerequisite
~~~

With an explicit semantic relation:

~~~text
TransferReady requires ClampClosed
~~~

a domain-level WHY-NOT explanation may safely name `ClampClosed` as a missing requirement when evidence supports the condition result.

Runtime topology alone remains insufficient.

---

## 12. Resource Identity Is an Operation Property, Not a Separate Equipment Primitive

Existing ActionIntent requires a TargetResourceId for arbitration.

An EquipmentRole may correspond to an arbitration resource, but those concepts are not identical in every case.

First-layer direction:

~~~text
Operation
    has target Role
    has/derives arbitration ResourceId when required
~~~

Do not create a universal `ResourceRole` entity until scheduling/arbitration cases require semantics beyond the role itself.

---

## 13. TransferCell Mapping

A high-level semantic rendering can be described without neurons:

~~~text
Role TransferCell
  contains Role TransferAxis
  contains Role Clamp
  contains Role ChuckVacuum
  contains Role WaferSensor
  contains Role Door

Observation WaferDetected
Observation WaferRemoved
Observation DoorClosed with quality
Observation Heartbeat

Condition WaferStable
  derives-from WaferDetected
  stability = 50 ms

Condition CommunicationLost
  derives-from Heartbeat absence
  timeout = 1000 ms

Condition HasWafer
  set-by WaferDetected
  reset-by WaferRemoved

Condition MoveEvidence
  deterministic evidence integration semantics
  threshold/leak values preserved

Operation Transfer
  externally requested
  composes Clamp / Vacuum / Move progression

Operation TransferAxis.MoveTo(Process)
  targets TransferAxis
  projects to MoveAxis ActionIntent
~~~

This is a semantic sketch only. It does not define source grammar or claim that the current low-level TransferCell sequence already performs physical Clamp/Vacuum dispatch.

That last distinction matters: the existing example's sequence steps are generated semantic events; only `MoveAxis` is currently bound to an ActionIntent.

---

## 14. What Is Not Yet Owned by RFC-002

### Procedural/contract orchestration

`Operation composes ...` identifies the semantic relationship, but detailed procedure/contract rules such as ordering, completion requirements, deadline semantics, and failure policy belong primarily to RFC-003.

RFC-002 supplies stable Role/Observation/Condition/Operation identities for those contracts.

### Physical effect authority

Owned by RFC-005.

### Asset/vendor binding

Deployment/integration concern, not base equipment semantics.

### UI hierarchy and metadata

Not semantic unless later evidence shows control behavior depends on them.

---

## 15. Minimal Vocabulary Result

### Required first-layer primitives

~~~text
EquipmentRole
Observation
Condition
Operation
~~~

### Required semantic relations

~~~text
contains
observes
derives-from
requires
targets
composes
~~~

### Not independent primitives yet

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

These may be profiles, properties, derived views, lower-layer bindings, or future concepts if a later decision requires them.

---

## 16. Conclusion

**Hypothesis result: SUPPORTED.**

The minimum Equipment Semantic Model can remain substantially smaller than the original candidate vocabulary.

First-layer model:

~~~text
Role
+ Observation
+ Condition
+ Operation
+ typed semantic relations
~~~

This is sufficient to describe the control meaning of the current TransferCell without making neuron topology the ordinary engineering vocabulary, while preserving explicit temporal/evidence semantics and existing ActionIntent/Safety boundaries.

`Capability`, generic `State`, `Module`, and top-level `Parameter` are not justified as independent semantic primitives by the current evidence.

No source syntax, lowering implementation, Equipment IR, artifact schema, Runtime change, or UI is authorized.

---

## 17. Next RFC-002 Research Question

With the minimum vocabulary bounded, the next decision-bearing question is:

> What is the artifact boundary for Equipment semantics: must Role/Observation/Condition/Operation survive as canonical semantic identities in the compiled artifact, or is source-map-only provenance sufficient after deterministic lowering?

This question determines whether diagnostics/evidence can reliably speak in equipment concepts after source compilation.

Do not design serialization or schema fields before that semantic identity requirement is resolved.

---

## 18. Reopening Conditions

Reopen RN-016 if a representative equipment scenario cannot be expressed with Role/Observation/Condition/Operation, a concrete scheduling/substitutability requirement needs first-class Capability/Resource semantics, PackML-like normative state-machine behavior becomes a target requirement, or named/tunable Parameter identity becomes necessary for runtime/evidence semantics.

Do not reopen merely because a modelling standard contains more object categories.