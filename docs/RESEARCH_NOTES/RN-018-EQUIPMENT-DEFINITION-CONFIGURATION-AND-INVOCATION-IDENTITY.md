# RN-018 — Equipment Definition, Semantic Configuration, and Invocation Identity

**Status:** Concluded — behavior-changing values must always be identity-bound, but they do not all redefine the Equipment model  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> Which Equipment changes redefine the semantic model, and which are configuration, deployment binding, or per-run invocation values?

RN-017 requires canonical deployment-bound Equipment identity. RN-018 determines what that identity must distinguish.

---

## 2. Current Ganglion Baseline

Current v1 authoring largely bakes behavior-changing values directly into the compiled artifact.

Existing version rules already guarantee:

~~~text
threshold / weight / delay / topology change
    -> new NetworkVersion
    -> new ArtifactVersion

sensory/action binding content change
    -> new ArtifactVersion
~~~

This proves an important invariant:

> deterministic behavior-changing values may not change invisibly.

But it does not prove that every such value must redefine the high-level Equipment model.

---

## 3. Prior-Art Constraint

ISA-88 deliberately separates equipment control from parameterized recipes. The same equipment/control capability can execute different recipe instances and parameter values without becoming a different equipment definition.

ISA describes recipe models, equipment capabilities, control procedures, and parameterized recipe inputs as distinct concerns.

Reference:

- https://www.isa.org/standards-and-publications/isa-standards/isa-88-standards

This supports a Ganglion distinction between stable Equipment semantics and values bound for one deployment/job/run.

RN-018 does not adopt ISA-88 recipe structures.

---

## 4. Identity Is a Tuple, Not One Bucket

RN-018 defines four conceptual identity layers.

### I1 — Equipment Definition Identity

Defines the stable semantic model.

Includes changes such as:

~~~text
Role identity / containment
Observation identity and meaning
Condition kind / dependency structure
Operation identity / signature
requires / targets / composes relations
allowed symbolic domains such as axis locations
values explicitly declared invariant parts of the definition
~~~

If these change, the Equipment model meaning changed.

### I2 — Bound Semantic Configuration Identity

Values that are intentionally configurable but still change deterministic control behavior.

Examples may include:

~~~text
debounce duration
watchdog timeout
evidence threshold / leak tuning
operation scheduling priority
contract deadline
~~~

when the Equipment definition declares them as configurable semantic parameters.

Changing one does not necessarily create a different Equipment model, but it must create a different bound semantic configuration identity.

### I3 — Deployment Binding Identity

Concrete integration choices that bind stable Equipment semantics to installed infrastructure.

Examples:

~~~text
vendor adapter
HardwareSignalId / tag / address
physical asset assignment
drive/channel mapping
~~~

Changing them does not automatically redefine Equipment semantics, but the deployed system and its evidence must identify the changed binding.

### I4 — Invocation / Execution Context

Values supplied for one requested operation/job/run.

Examples:

~~~text
MoveTo(Process)
MoveTo(Load)
requested recipe/job quantity
one operation argument
one admitted observation value
~~~

These affect the execution and must be retained in execution/evidence identity, but they do not redefine the Equipment model or deployment merely because a different invocation value was used.

---

## 5. The Governing Rule

A value's classification is determined by its declared semantic role, not by its data type.

The same `1000 ms` value could be:

~~~text
definition invariant
bound semantic parameter
operation invocation argument
observed runtime value
~~~

depending on the model.

Therefore Ganglion must not infer identity scope from:

~~~text
number vs string
compile-time syntax shape
where the value happened to be written
~~~

The model must make the scope explicit.

---

## 6. Determinism Invariant

Every value that can change deterministic control results must be fixed before the semantic interval in which it applies and be bound to evidence through an appropriate identity.

Conceptually:

~~~text
Execution meaning
    = EquipmentDefinition
    + BoundSemanticConfiguration
    + DeploymentBinding where relevant
    + Invocation / admitted inputs
    + existing Runtime / Safety / contract versions
~~~

No behavior-changing value may be an unversioned ambient mutable setting.

This preserves the existing Ganglion rule:

> online mutation is not a substitute for versioning.

RN-018 does not define whether future changes require restart, checkpoint boundaries, or hot activation; those are later design questions.

---

## 7. TransferCell Classification

### Debounce 50 ms

Semantic meaning:

~~~text
WaferStable uses stability-duration semantics
~~~

The existence/kind of that condition belongs to I1.

If `50 ms` is fixed by the model, it is also I1 definition content.

If the model explicitly declares a stability duration parameter, `50 ms` is I2 bound semantic configuration.

In both cases a change must alter the deployed deterministic identity.

### Watchdog 1000 ms

Same rule.

~~~text
CommunicationLost is a watchdog/absence condition
    -> I1

timeout value
    -> I1 if invariant
    -> I2 if explicitly configurable
~~~

### Sequence delay 10 ms

The fact that an Operation/contract contains a temporal ordering rule is semantic definition.

The concrete delay is:

~~~text
I1 if invariant
I2 if declared configurable
~~~

Detailed operation-contract ownership remains RFC-003.

### Threshold / leak values

These require special care.

If they are merely compiler-generated lowering details for a higher-level Condition, they are not independent Equipment parameters; their identity is protected by compiler/lowering + executable artifact identity.

If an Equipment author intentionally exposes evidence threshold/leak tuning as domain semantics, their declared parameter slots belong to I1 and their bound values belong to I2.

Therefore:

> low-level Runtime tuning must not automatically leak into the Equipment parameter model.

### MoveTo(Process)

`MoveTo(location)` operation identity/signature belongs to I1.

The allowed location domain such as:

~~~text
Home
Load
Process
~~~

belongs to I1 when it defines valid semantic targets.

A specific request:

~~~text
MoveTo(Process)
~~~

is I4 invocation context.

Changing one request from Process to Load does not redefine TransferAxis.

If a deployment permanently binds an operation to only one fixed target, that is a different declaration/configuration choice and must be represented explicitly rather than inferred from one invocation.

### Priority

Priority changes arbitration behavior and therefore cannot be untracked.

But it need not define the Equipment Role itself.

Default rule:

~~~text
priority policy/parameter declaration
    -> I1

bound priority value
    -> I2
~~~

If a particular operation's priority is declared immutable normative behavior, the value may instead be I1.

### Vendor / hardware binding

Examples:

~~~text
HardwareSignalId
fieldbus address
vendor model/adapter
physical asset assignment
~~~

belong to I3 by default.

Changing them must change deployment binding identity/evidence, but not Equipment Definition identity when semantic meaning is preserved.

---

## 8. Definition Parameter Versus Parameter Value

A useful distinction is:

~~~text
Parameter declaration
    name / type / unit
    semantic owner
    allowed range/domain
    whether configurable
    meaning of the value

Parameter binding
    concrete selected value
~~~

The declaration is part of I1 when it affects the semantic contract.

The binding is I2 when the declaration explicitly permits configuration.

This means RN-016 remains valid:

> Parameter does not need to become a universal top-level Equipment object.

It may be a typed part of Condition/Operation definitions.

---

## 9. Configuration Is Not Permission to Mutate

`configurable` does not mean:

~~~text
arbitrary live write
unlogged tuning
silent value replacement
same identity after change
~~~

It only means:

> the stable Equipment definition declares a value slot whose bound value is carried by a separate semantic configuration identity.

Activation/update semantics remain out of scope.

---

## 10. Equipment Definition Versus Deployment Artifact

RN-018 implies a future deployed identity must be able to bind the relevant tuple.

Conceptually:

~~~text
Deployed Control Identity
    binds
        Equipment Definition Identity
        Semantic Configuration Identity
        executable lowering identity
        deployment binding identity as required
~~~

The current ArtifactVersion may eventually cover some or all of these, or future design may use separate explicitly linked versions.

RN-018 does not select the representation.

---

## 11. Evidence Consequence

Offline diagnostics must know which values were active.

For example:

~~~text
WaferStable did not occur
~~~

cannot be interpreted correctly unless evidence can identify whether the active stability duration was:

~~~text
50 ms
80 ms
or another bound value
~~~

Likewise arbitration diagnostics need the active priority configuration when priority is configurable.

Therefore I2 values are not mere deployment notes; they are evidence-bearing semantic configuration.

---

## 12. Conclusion

**Hypothesis result: SUPPORTED WITH IDENTITY SPLIT.**

The key distinction is not:

~~~text
parameter
vs
definition
~~~

as two universal object types.

The correct distinction is:

~~~text
I1 Equipment Definition
I2 Bound Semantic Configuration
I3 Deployment Binding
I4 Invocation / Execution Context
~~~

All behavior-changing values must be identity/evidence-bound, but only I1 changes redefine the Equipment model.

This allows Ganglion to preserve determinism and traceability without treating every recipe/job/configuration value as a new Equipment definition.

No parameter service, runtime tuning API, artifact schema, deployment schema, hot-reload behavior, or implementation change is authorized.

---

## 13. Next RFC-002 Research Question

With vocabulary, canonical identity, and value scopes bounded, the next promotion criterion is deterministic lowering:

> What minimum lowering contract must connect canonical EquipmentRole / Observation / Condition / Operation semantics to existing Network / SensoryBinding / ActionBinding identities so execution and diagnostics remain equivalent without creating a second execution engine?

Focus on semantic preservation and provenance, not source syntax or compiler implementation.

---

## 14. Reopening Conditions

Reopen RN-018 if a target domain requires live parameter mutation as part of normative control semantics, if recipe/job configuration cannot be separated from Equipment definition, if deployment bindings themselves change control meaning in a way I3 cannot represent, or if offline evidence cannot uniquely reconstruct active I1/I2/I3/I4 context.

Do not reopen merely because a configuration UI wants all values in one editable property grid.