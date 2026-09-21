# RN-020 — RFC-002 Research Closure Assessment

**Status:** Concluded — Equipment semantic foundation is research-complete; procedural completeness is an explicit RFC-003 dependency  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Purpose

RN-020 determines whether RFC-002 can close its first research cycle or whether the remaining TransferCell gaps require more Equipment-model expansion.

The decision target is:

> Are the RFC-002 promotion criteria satisfied at the Equipment-semantic layer, with any remaining procedural/temporal behavior explicitly owned by RFC-003?

---

## 2. Evidence Chain

~~~text
RN-015
    Equipment Role / Physical Asset / observed-state boundary

RN-016
    minimum vocabulary and semantic relations

RN-017
    canonical compiled Equipment identity

RN-018
    definition / semantic configuration / deployment / invocation identity

RN-019
    deterministic semantic-preserving lowering contract
~~~

Together these notes answer the decision-bearing RFC-002 uncertainties without defining source syntax or implementation.

---

## 3. Promotion Criteria Assessment

RFC-002 requires the following before SDD.

### 3.1 Minimum domain vocabulary — SATISFIED

RN-016 reduces the base model to:

~~~text
EquipmentRole
Observation
Condition
Operation
~~~

with typed relations:

~~~text
contains
observes
derives-from
requires
targets
composes
~~~

Broader nouns such as Module, Device, Signal, State, Capability, Parameter, Binding, and ResourceRole are not promoted to independent primitives without evidence of distinct semantics.

### 3.2 Artifact boundary — SATISFIED AT SEMANTIC LEVEL

RN-017 establishes:

~~~text
Canonical Equipment Semantics
    != SourceMap
    != exact ArtifactFileDigest
~~~

Equipment subjects and semantic relations must survive deterministic lowering as deployment-bound canonical identity.

Concrete schema/hash layout remains future design, but the semantic boundary is decided.

### 3.3 Deterministic lowering — SATISFIED

RN-019 defines lowering as:

~~~text
canonical Equipment semantics
→ deterministic semantic-preserving lowering
→ existing Network / SensoryBinding / ActionBinding execution

+ explicit Equipment <-> executable projection
~~~

Graph shape is not the high-level contract. No second execution engine is introduced.

### 3.4 Parameter-versus-definition identity — SATISFIED

RN-018 establishes:

~~~text
I1 Equipment Definition
I2 Bound Semantic Configuration
I3 Deployment Binding
I4 Invocation / Execution Context
~~~

All behavior-changing values are identity/evidence-bound, but only I1 changes redefine the Equipment model.

### 3.5 Source provenance path — SATISFIED AT SEMANTIC LEVEL

RN-017/RN-019 establish the required path:

~~~text
execution evidence
→ exact deployed executable identity
→ canonical Equipment semantic identity
→ source provenance / display mapping
~~~

SourceMap remains useful provenance metadata but is not the semantic authority.

Concrete representation is design work, not an unresolved semantic question.

---

## 4. TransferCell Expressibility Assessment

The current low-level TransferCell contains:

~~~text
StartTransfer
Heartbeat
WaferDetected / WaferRemoved
Door closed/open/unknown
WaferStable
CommunicationLost
HasWafer
MoveEvidence
Transfer progression
MoveAxis -> TransferAxis Target=Process
~~~

RFC-002 now has a neuron-free semantic rendering for all of these categories.

Conceptually:

~~~text
Role TransferCell
  contains TransferAxis
  contains Clamp
  contains ChuckVacuum
  contains WaferSensor
  contains Door

Observation WaferDetected
Observation WaferRemoved
Observation DoorClosed / DoorOpen / DoorUnknown
Observation Heartbeat

Condition WaferStable
Condition CommunicationLost
Condition HasWafer
Condition MoveEvidence

Operation Transfer
Operation Clamp.Close
Operation ChuckVacuum.Enable
Operation TransferAxis.MoveTo(location)
~~~

Low-level neuron/synapse vocabulary is therefore not required as the ordinary Equipment-facing vocabulary.

---

## 5. What RFC-002 Cannot and Should Not Own

The motivating end-to-end example contains statements such as:

~~~text
Clamp wafer
Wait for ClampClosed
Enable vacuum
Require VacuumEstablished within 1500 ms
Move axis to Process
~~~

RFC-002 can define the semantic subjects:

~~~text
Clamp.Close
ClampClosed
ChuckVacuum.Enable
VacuumEstablished
TransferAxis.MoveTo(Process)
~~~

and relations such as:

~~~text
Operation targets Role
Condition requires Condition
composite Operation contains/subsumes lower operations
~~~

But these statements also require procedural/temporal contract semantics:

~~~text
ordering
wait-until
completion criterion
eventually-within deadline
failure/timeout policy
progression after success/failure
~~~

Those are precisely the questions RFC-003 defines as Control Contract semantics.

Therefore they are not evidence that RFC-002 lacks more nouns.

They are a cross-RFC dependency.

---

## 6. Closure Interpretation of the TransferCell Criterion

The RFC-002 promotion statement:

> A complete Transfer Cell should be expressible without exposing low-level neurons for ordinary logic.

must be interpreted within RFC-002 ownership.

Research conclusion:

### SATISFIED for Equipment semantics

RFC-002 can represent all stable Equipment subjects, observations, derived conditions, requested operations, dependencies, identity scopes, and lowering/provenance relationships needed by a TransferCell.

### EXPLICITLY DEPENDENT on RFC-003 for procedural completeness

RFC-002 alone does not define the temporal/procedural contract that turns those semantic subjects into the full sequence:

~~~text
Close clamp
→ wait for confirmation
→ enable vacuum
→ require confirmation within deadline
→ move axis
~~~

This is intentional separation, not an RFC-002 research gap.

---

## 7. Why RFC-002 Must Stop Here

Continuing RFC-002 until it independently expresses `within`, `until`, `eventually`, failure progression, and operation completion would collapse:

~~~text
Equipment Semantic Model
+ Control Contract Model
~~~

into one oversized language.

That would undermine the current separation:

~~~text
RFC-002
    names stable equipment subjects and semantic relationships

RFC-003
    states bounded temporal/procedural obligations over those subjects
~~~

and would risk creating a second procedural execution model inside RFC-002.

---

## 8. Accepted RFC-002 Boundary

RFC-002 first-cycle research accepts:

~~~text
Role-based logical Equipment identity

Observation
    admitted evidence semantics

Condition
    deterministic controller-known/derived fact
    with explicit temporal/memory semantics where intrinsic to the condition

Operation
    typed requested behavior
    distinct from authorization and physical effect

semantic relations
    contains
    observes
    derives-from
    requires
    targets
    composes

identity scopes
    I1 Equipment Definition
    I2 Bound Semantic Configuration
    I3 Deployment Binding
    I4 Invocation / Execution Context

canonical deployment-bound Equipment identity

semantic-preserving deterministic lowering

explicit Equipment <-> executable <-> source provenance path
~~~

---

## 9. Accepted Limitations / Deferred Design Inputs

RFC-002 closure does not decide:

- concrete source grammar;
- Equipment IR classes/schema;
- exact ArtifactVersion versus separate EquipmentSemanticVersion representation;
- serialization/hash layout;
- parameter service or live tuning;
- activation/hot-reload behavior;
- physical-asset metadata schema;
- role profiles such as Axis/Cylinder/Vacuum;
- UI hierarchy;
- procedural ordering/deadline/failure semantics;
- physical-effect truth/assurance.

The first eight are design or later product concerns.

Procedural/temporal obligations are RFC-003.

Physical-effect truth/assurance is RFC-005.

---

## 10. Cross-RFC Contract

### RFC-003 consumes from RFC-002

~~~text
EquipmentRole identity
Observation identity
Condition identity
Operation identity/signature
requires / targets / composes relationships
I1 / I2 semantic identity
~~~

RFC-003 should not redefine these subjects.

It should add contract semantics over them.

### RFC-006 consumes from RFC-002

Domain WHY-NOT may name an Equipment prerequisite only when an explicit RFC-002 semantic dependency establishes it.

### RFC-007 consumes from RFC-002

Evidence packaging must bind the relevant canonical Equipment semantic identity/configuration.

---

## 11. Conclusion

**RFC-002 first research direction: ACCEPTED.**

The Equipment Semantic Model is research-complete at the semantic-foundation level.

The complete TransferCell criterion is satisfied for Equipment vocabulary, identity, dependency, lowering, and diagnosability.

End-to-end procedural completeness is explicitly dependent on RFC-003 Control Contract semantics and is not a reason to expand RFC-002 further.

Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.

No source grammar, SDD, Acceptance contract, Equipment IR/schema, compiler implementation, Runtime change, parameter service, or UI is authorized.

---

## 12. Next Research Topic

The next P0 research dependency is RFC-003 — Control Contract Model.

Its first narrow question should not be a broad operator survey.

Start with the TransferCell decision target:

> What is the minimum contract semantics required to express `Close Clamp -> wait for ClampClosed -> Enable Vacuum -> require VacuumEstablished within 1500 ms -> MoveTo(Process)` over RFC-002 Equipment identities without creating a second execution engine or weakening Safety authority?

---

## 13. Reopening Conditions

Reopen RFC-002 base semantics if:

- RFC-003 cannot express contracts without changing the Role/Observation/Condition/Operation boundary;
- RFC-005 physical-effect research requires a materially different Equipment state/effect identity model;
- a representative equipment system needs a first-class semantic concept not expressible as Role/Observation/Condition/Operation plus typed relations;
- deployment/recovery requirements invalidate the I1/I2/I3/I4 identity split;
- deterministic lowering cannot preserve both execution and required diagnostic projections;
- implementation/design evidence exposes ambiguity in the accepted semantic boundary.

Do not reopen merely because a richer industrial ontology or object model contains more categories.