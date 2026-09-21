# RN-049 — Product Parameter Set, Recipe, and Job-Binding Identity

**Status:** Concluded — product/recipe values are pre-bound invocation context by default; machine semantic configuration remains a separate I2 identity  
**Research parent:** RFC-008 — Product Engineering Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> Which engineering/product values may vary by product/job/recipe without redefining the control artifact, and what identity/activation boundary keeps those values deterministic, auditable, and unable to silently mutate topology or Safety authority?

---

## 2. Critical Correction — Recipe Is Not Automatically I2

RFC-002 RN-018 defines:

~~~text
I1 Equipment Definition
I2 Bound Semantic Configuration
I3 Deployment Binding
I4 Invocation / Execution Context
~~~

RFC-008 must not collapse:

~~~text
machine/control tuning
and
product/job recipe values
~~~

into one generic Parameter Set.

Default distinction:

~~~text
I2 Bound Semantic Configuration
    machine/control semantic configuration
    e.g. debounce/watchdog/priority policy values

Product / Recipe Parameter Set
    pre-bound I4 invocation/job context
    e.g. product target/location/setpoint/quantity/
    operation arguments declared by the control definition
~~~

A recipe may be selected before a Job and remain immutable for that Job, while still being invocation context rather than a redefinition of machine semantics.

---

## 3. Parameter Declaration Belongs to I1

The stable control/Equipment definition declares parameter semantics:

~~~text
name
type
unit
semantic owner
allowed domain/range
whether value is I2 configuration or I4 invocation context
meaning / validation rules
operation/Condition/Procedure usage
~~~

Changing the declaration's meaning/domain/ownership is an I1 definition change.

Therefore:

~~~text
new value inside existing declared domain
!=
new control definition

new parameter meaning/schema/domain
=
new I1 definition identity
~~~

---

## 4. Values That May Vary Per Job Without Redefining I1

A value may vary per Job/product without redefining the Equipment/control definition when:

~~~text
1. I1 explicitly declares it as invocation/job input;
2. the value satisfies the declared type/unit/domain;
3. all behavior for consuming that value is already defined;
4. the selected value is fixed/evidence-bound before its semantic use;
5. changing the value does not silently change Safety policy authority;
6. no hidden topology/schema mutation is implied.
~~~

Examples:

~~~text
MoveTo(targetLocation)
Process(quantity)
HeatTo(targetTemperature)
Hold(duration)
SelectProductVariant(variant)
~~~

provided those are explicit declared operation/job parameters.

---

## 5. Values That Are Not Ordinary Recipe Inputs

Machine/control-semantic values remain I2 when explicitly configurable:

~~~text
sensor debounce duration
communication watchdog timeout
control evidence threshold
arbitration priority configuration
machine-level contract defaults
~~~

Changing them changes the bound semantic configuration even if no Equipment Definition changes.

Do not hide these values inside a product recipe simply because a UI can edit both.

---

## 6. Recipe / Product Parameter Set

First research-level concept:

~~~text
ProductParameterSet
    immutable typed bindings
    to I1-declared I4/job parameter slots
~~~

Properties:

~~~text
content-addressed / stable identity
schema/definition identity binding
canonical typed values
no ambient mutable defaults
evidence-visible selection
~~~

A ProductParameterSet is a convenience for pre-binding a coherent group of Job/invocation values.

It does not become a new Runtime interpreter.

---

## 7. Job Binding

Conceptually:

~~~text
Job J
    selects ProductParameterSet P
    under Equipment Definition D
    Bound Semantic Configuration C
    Deployment Binding B
~~~

Execution meaning therefore binds:

~~~text
D + C + B + J/P + admitted observations + operation invocations
~~~

The exact `JobId` / Job schema is not selected yet.

The important rule is:

> parameter-set selection is explicit execution context and must be preserved in evidence.

---

## 8. Immutability During the Activation Interval

Reject:

~~~text
same Job
same ProductParameterSet identity
but values silently change in place
~~~

Once a Job/semantic interval begins consuming the selected ProductParameterSet, those bound values are immutable for that interval.

A value change requires:

~~~text
new ProductParameterSet identity
and
an explicit new activation/binding boundary
~~~

rather than an unlogged property write.

RN-049 does not yet decide the exact Job lifecycle boundary or hot-activation API.

---

## 9. Stateful Semantic Configuration Requires Stronger Activation

I2 changes are more dangerous than ordinary I4 recipe selection because stateful Conditions/Procedures may already depend on the old semantics.

Example:

~~~text
WaferStable debounce = 50 ms
-> change to 80 ms
~~~

cannot be treated as merely selecting a different product recipe mid-state.

Absent an explicit versioned state-migration/activation contract:

~~~text
I2 change
    requires a fresh semantic activation boundary
~~~

rather than in-place mutation of an active controller.

Exact restart/quiescence mechanism remains implementation/design work.

---

## 10. Current `.gngc` Compatibility

Current Ganglion largely bakes behavior-changing semantic values into `.gngc`.

Therefore RN-049 does **not** claim that today's Runtime can change I2 without generating a new deployment artifact.

Research distinction:

~~~text
same I1 Equipment/control definition
may permit multiple I2 bindings
~~~

but the deployed executable identity must still distinguish those bindings.

Future representation could be:

~~~text
re-lowered/new ArtifactVersion
or
separately bound semantic-configuration artifact
~~~

as long as deterministic deployed identity/evidence is preserved.

Representation is not selected here.

---

## 11. Product Parameter Set and `.gngc`

A true I4 ProductParameterSet should not require recompiling I1 merely because a Job selects different allowed invocation values.

However the existing Runtime/authoring surface may not yet expose all high-level job parameters directly.

That is an implementation gap, not a reason to reclassify product values as I2.

Future lowering/API design must preserve:

~~~text
declared parameter semantics
typed/domain validation
deterministic invocation
evidence binding
~~~

without arbitrary runtime mutation.

---

## 12. Safety Boundary

Product parameters cannot mutate Safety policy authority.

Examples:

~~~text
recipe target position
recipe temperature setpoint
recipe speed selection
~~~

may become inputs relevant to Safety evaluation.

But:

~~~text
SafetyPolicy identity
required facts/rules
authorization decision
~~~

remain independently versioned/recorded.

A recipe cannot mean:

~~~text
disable interlock
bypass Safety
reuse old Allow
~~~

unless a separately authorized Safety policy/context semantics explicitly permits the resulting action.

---

## 13. Operational / Presentation Values

Values that do not affect deterministic control meaning remain outside I1/I2/I4 control semantics unless a claim depends on them.

Examples:

~~~text
recipe display name
operator note
UI color/grouping
recent-file ordering
screen preference
~~~

These may have product identity but must not accidentally enter control-artifact identity.

---

## 14. Minimum Identity Model

Accepted first split:

~~~text
ParameterDeclaration
    I1 semantic definition

MachineSemanticConfiguration
    I2 bound machine/control semantics

ProductParameterSet
    pre-bound I4 Job/invocation values

DeploymentBinding
    I3 physical/vendor realization

Job/Invocation
    selects ProductParameterSet and produces execution evidence
~~~

Do not merge them into one editable `Parameters` dictionary.

---

## 15. Conclusion

**Hypothesis result: PRODUCT/JOB PARAMETER BINDING SUPPORTED WITH I2/I4 SEPARATION.**

Values may vary between Jobs without redefining I1 when the control definition already declares them as typed invocation/job parameters.

A ProductParameterSet is an immutable, identity-bearing pre-binding of those I4 values.

Machine semantic tuning remains I2 and cannot be disguised as recipe data.

Every behavior-changing value remains explicitly identity/evidence-bound.

No recipe file format, Job schema, parameter service, hot-reload mechanism, database, UI, or Runtime implementation is authorized.

---

## 16. Next RFC-008 Research Question

> What is the minimum Job/activation lifecycle needed to bind one ProductParameterSet, operator/mode context, Procedure/Operation invocation, and resulting evidence without turning product orchestration into a second Runtime?

This question should determine the authority/activation boundary before manual commissioning semantics.

---

## 17. Reopening Conditions

Reopen RN-049 if a representative product recipe requires changing machine semantic configuration during an active Job, if per-product values cannot be represented as declared invocation/job parameters, if safety policy genuinely must vary as part of recipe semantics, or if Job evidence cannot reconstruct the exact selected value set.