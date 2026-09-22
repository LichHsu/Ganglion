# RN-015 — Equipment Role, Physical Asset, and Observed-State Boundary

**Status:** Concluded — Equipment semantics should model stable control roles and controller-known state, not physical-asset identity or unqualified physical truth  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What kind of thing is an Equipment object in Ganglion: a physical asset, a control-system role, or a statement about the physical world's true state?

This boundary must be fixed before vocabulary, artifact identity, lowering, diagnostics, or recovery are designed.

---

## 2. Prior-Art Boundary

ISA-95 explicitly separates role-based Equipment from Physical Assets. The OPC UA ISA-95 companion model describes Equipment as logical equipment roles and Physical Assets as the concrete installed devices that may be replaced while the logical role remains stable.

References:

- https://reference.opcfoundation.org/specs/OPC-10030/8.2
- https://reference.opcfoundation.org/specs/OPC-10030/8.3
- https://www.isa.org/standards-and-publications/isa-standards/isa-95-standard

ISA-88 likewise distinguishes physical/equipment structure from functional/procedural control concerns:

- https://www.isa.org/standards-and-publications/isa-standards/isa-standards-committees/isa88

OPC UA for Machinery and PackML also separate machine/component identity, state/mode, command, and status concepts:

- https://reference.opcfoundation.org/specs/OPC-40001-1/1
- https://reference.opcfoundation.org/specs/OPC-30050/1

RN-015 does not adopt these standards as Ganglion's schema; they are prior-art checks on the boundary.

---

## 3. Repository Evidence

### Hardware identity is already separate

M14 defines HardwareSignalId as adapter-local physical identity and deliberately separates it from SemanticInputBindingId and NeuronId.

Therefore Ganglion already rejects:

~~~text
physical tag/address == semantic control identity
~~~

### Observations are admitted evidence, not physical truth

Hardware observations are normalized through:

~~~text
Hardware frame
→ sensory adapter
→ SemanticInput
~~~

SemanticInput preserves logical time, kind, ObservationQuality, connection generation, and correlation. ObservationQuality distinguishes Good, Unknown, and Bad, and M14 forbids mapping Unknown/Bad to false/zero.

Therefore:

> controller-admitted observation is not identical to physical truth.

### Commands are already separate from effects

ActionIntent states what the semantic control system requests. Safety independently authorizes it. ActionOutcome later records external lifecycle evidence.

Therefore Ganglion already rejects:

~~~text
commanded state == confirmed physical state
~~~

---

## 4. Accepted Four-Layer Boundary

### E1 — Equipment Role

A stable logical role in the control model.

Examples:

~~~text
TransferAxis
Clamp
ChuckVacuum
WaferSensor
TransferStation
~~~

It answers:

> What functional thing does the control program reason about?

This is the primary subject of RFC-002.

### E2 — Physical Asset / Deployment Binding

The concrete installed asset currently fulfilling a role.

Examples include vendor/model/serial, fieldbus address, PLC/drive tag, hardware mapping, vendor adapter, and firmware/configuration.

It answers:

> Which concrete installed asset realizes this logical role?

It is not automatically control semantic identity.

### E3 — Controller-Known / Observed State

What Ganglion can justify from admitted observations and deterministic semantic processing.

Examples:

~~~text
DoorClosed observed Good at T
VacuumOK observation admitted
AxisAtProcess evidence admitted
Door state Unknown
~~~

It answers:

> What does the controller know or have evidence for?

It must not silently become a claim about certain physical truth.

### E4 — Requested Operation / Effect Evidence

Operations and effects remain separate:

~~~text
Equipment operation request
→ ActionIntent
→ Arbitration / Safety
→ Dispatch
→ ActionOutcome / physical-effect evidence
~~~

RFC-002 must not collapse this lifecycle into one mutable Equipment.State field.

---

## 5. Equipment Is Role-Based, Not Asset-Based

The first canonical meaning of RFC-002 Equipment is:

> a stable logical control role with typed capabilities, observations, and operations.

It is not primarily:

- a vendor-device record;
- a serial-number asset;
- a fieldbus address;
- a Runtime neuron;
- a mirror claiming exact physical truth.

A compatible physical asset may be replaced without automatically redefining the logical Equipment Role.

---

## 6. State Must Be Qualified

The bare word State is too ambiguous.

At least these meanings must remain distinct:

~~~text
definition state
observed state
derived controller state
commanded/requested state
reported outcome/effect
physical truth
~~~

RN-015 does not choose final names.

Rule:

> RFC-002 must not use one unqualified mutable State concept for all of them.

---

## 7. TransferAxis Example

A future model may conceptually expose:

~~~text
role TransferAxis
    locations: Home, Load, Process
    capability: MoveTo(location)
    observation: AtLocation(location)
~~~

But these remain distinct:

~~~text
MoveTo(Process)
    requested operation

ActionIntent MoveAxis(Target=Process)
    authority-boundary request

vendor/drive command
    deployment-specific dispatch

AxisAtProcess observed
    admitted evidence

TransferAxis observed state = Process
    controller-known state

actual mechanics at Process
    physical truth outside direct software proof
~~~

---

## 8. Capability Scope

Equipment Capability should initially mean:

> an operation the logical Equipment Role exposes to the control model.

Examples:

~~~text
TransferAxis.MoveTo(location)
Clamp.Close
ChuckVacuum.Enable
~~~

This is distinct from vendor feature lists, physical asset health, dynamic discovery, Safety authorization, and current resource availability.

---

## 9. Artifact / Identity Direction

Research direction:

### Semantic identity includes control meaning

Examples:

~~~text
Equipment Role identity
typed operations/capabilities
semantic observations/conditions
control-relevant parameters
deterministic lowering relationships
~~~

### Deployment identity remains separable

Examples:

~~~text
serial number
vendor SDK
fieldbus address
replaceable asset
adapter-local signal address
~~~

Exact artifact placement/versioning remains a later RFC-002 question.

---

## 10. Cross-RFC Consequences

### RFC-001

Equipment concepts should project to typed execution provenance without treating sensor evidence as unqualified physical truth.

### RFC-006

A domain explanation such as 'TransferReady did not occur because ClampClosed was missing' is justified only if RFC-002 explicitly defines ClampClosed as a required semantic dependency. RN-012 correctly refused to infer this from Runtime topology alone.

### RFC-005

Physical-effect truth/evidence remains owned by the Physical Effect research layer. RFC-002 defines equipment roles, observations, and operations; it does not invent physical-effect assurance.

---

## 11. Rejected First-Layer Models

### Equipment == Runtime neuron

Rejected: physical/device concepts are higher-level semantics.

### Equipment == physical asset

Rejected: this couples stable control meaning to replaceable deployment identity.

### Equipment.State == physical truth

Rejected: this erases quality, trust, unknown/stale evidence, and epistemic boundaries.

### Command mutates state immediately

Rejected: this collapses ActionIntent, Safety, dispatch, outcome, and confirmation.

---

## 12. Conclusion

**Hypothesis result: SUPPORTED.**

RFC-002 should begin as a role-based logical control model.

Accepted boundary:

~~~text
Equipment Role != Physical Asset
Observed / Controller-Known State != Physical Truth
Requested Operation != Confirmed Effect
Semantic identity != Vendor / hardware address identity
~~~

This is compatible with existing Ganglion Hardware, SemanticInput, ActionIntent, Safety, provenance, and recovery boundaries and with established industrial equipment/asset separation.

No source syntax, Equipment IR, artifact schema, Runtime object, deployment manifest, or implementation change is authorized.

---

## 13. Next RFC-002 Research Question

> What is the minimum Equipment Role vocabulary needed to express the TransferCell without exposing low-level neurons for ordinary logic?

Test only the minimum candidates:

~~~text
Equipment / Module
Device or Resource Role
Observation
Capability / Operation
Condition / Derived State
Parameter
~~~

Reject concepts that do not change control meaning or source-level diagnosability.

Do not design a full ontology, UI metadata model, asset-management schema, or vendor bindings yet.

---

## 14. Reopening Conditions

Reopen RN-015 if RFC-005 changes the physical-effect boundary, target equipment intrinsically ties control semantics to serialized physical assets, role identity cannot survive compatible asset replacement, or a concrete scenario cannot distinguish controller-known state from physical truth under this model.

Do not reopen merely because an asset-management or digital-twin platform presents all layers in one object.