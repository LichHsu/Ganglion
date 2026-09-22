# RN-017 — Canonical Equipment Identity Versus Source-Map Provenance

**Status:** Concluded — Equipment semantics must survive lowering as canonical deployment-bound semantic identity; source-map-only provenance is insufficient  
**Research parent:** RFC-002 — Equipment Semantic Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> After deterministic lowering, must EquipmentRole / Observation / Condition / Operation survive as canonical compiled semantic identities, or is the existing SymbolMap sufficient?

RN-016 established that these concepts and relations carry control/diagnostic meaning. RN-017 tests where that meaning must survive.

---

## 2. Current Compiler Boundary

The current compiled artifact contains:

~~~text
NetworkDefinition
SensoryBindings
ActionBindings
SymbolMap
version metadata
~~~

The SymbolMap records:

~~~text
SourceSymbol
SourceKind
SourcePath
SourceSpan
GeneratedKind
GeneratedId
Role
~~~

It maps source intent to generated definitions.

However, current ArtifactVersion hashes executable network content plus sensory/action bindings and compiler/language/library versions. It does not hash SymbolMap content.

The serialized artifact does contain SymbolMap, so ArtifactFileDigest changes when SymbolMap bytes change.

Therefore current identity domains intentionally mean different things:

~~~text
ArtifactVersion
    deployment-relevant executable/binding semantics

ArtifactFileDigest
    exact serialized bytes

SymbolMap
    diagnostic/source metadata
~~~

---

## 3. Why Source-Map-Only Is Insufficient

### 3.1 It cannot represent the RN-016 relation semantics

RN-016 requires Equipment-level relations such as:

~~~text
contains
derives-from
requires
targets
composes
~~~

The current SymbolMap is a source-to-generated-definition mapping. It does not encode these relations as semantic assertions.

For example:

~~~text
TransferReady requires ClampClosed
~~~

cannot be justified from:

~~~text
SourceSymbol -> GeneratedId
~~~

alone.

Inferring `requires` from Runtime topology was already rejected by RN-012/RN-016 because topology may represent contribution, inhibition, alternative sufficient paths, temporal machinery, or compiler lowering details rather than a domain prerequisite.

### 3.2 Exact file identity is too sensitive

SymbolMap includes SourcePath and SourceSpan.

Those are intentionally diagnostic/display metadata.

A cosmetic edit can change source locations and therefore serialized artifact bytes / ArtifactFileDigest without changing control semantics.

Therefore:

~~~text
ArtifactFileDigest
!=
Equipment semantic identity
~~~

Using the exact file digest as the only Equipment identity would make cosmetic source changes appear to be semantic model changes.

### 3.3 ArtifactVersion currently ignores the high-level semantic projection

If future Equipment semantics existed only in SymbolMap metadata, two compilations could preserve equivalent executable lowering while differing in high-level diagnostic meaning that is not represented in the current ArtifactVersion hash domain.

That is unacceptable once production diagnostics, evidence interpretation, contracts, or future Causal Twin views rely on those high-level meanings.

### 3.4 Some high-level concepts have no single executable node

Examples include:

~~~text
EquipmentRole TransferCell
composite Operation Transfer
Role containment
Operation composition
explicit domain prerequisite
~~~

They may lower to several generated neurons/synapses/bindings or no unique executable definition.

A source map can point at generated fragments but does not by itself preserve one canonical identity and relation set for the high-level concept.

---

## 4. Prior-Art Check

ISA-95 treats role-based Equipment identity and interrelationships as information that must be uniquely describable for exchange, tracking, troubleshooting, and other manufacturing uses. It does not reduce logical Equipment identity to the identifiers of underlying physical assets.

Reference:

- https://reference.opcfoundation.org/specs/OPC-10030/4.2
- https://reference.opcfoundation.org/specs/OPC-10030/8.2

W3C PROV similarly distinguishes identified entities and relations from mere presentation metadata; provenance relations depend on explicit identified subjects rather than display-position reconstruction.

Reference:

- https://www.w3.org/groups/wg/prov/publications/

RN-017 does not adopt ISA-95 or PROV serialization. The prior-art lesson is only that semantic identity/relations needed for durable interpretation should be explicit, not reconstructed from incidental presentation metadata.

---

## 5. Accepted Boundary

Equipment semantics must survive lowering in two distinct projections.

### S1 — Canonical Equipment Semantic Projection

Deployment-bound semantic content containing stable identity for at least:

~~~text
EquipmentRole
Observation
Condition
Operation
typed semantic relations
behavior-changing definition values
~~~

This projection must be deterministic and independent of cosmetic source location.

It is semantic content, not UI/source-map metadata.

### S2 — Source Provenance Projection

Diagnostic mapping from canonical Equipment semantics and/or generated executable definitions back to source locations.

Examples:

~~~text
source path
source span
display location
generated definition mapping
~~~

This projection may change under cosmetic source edits without changing Equipment semantic identity.

---

## 6. Canonical Does Not Mean Runtime-Native

RN-017 does not require Runtime to execute EquipmentRole/Observation/Condition/Operation objects.

The execution path remains:

~~~text
Equipment semantics
→ deterministic lowering
→ existing Network / Bindings
→ existing Runtime
~~~

The canonical Equipment projection exists so that deployment, evidence, diagnostics, verification, and future source-level tools can refer to the same high-level semantic subjects after compilation.

This does not create a second execution engine.

---

## 7. Identity Requirement

A production explanation such as:

~~~text
TransferReady was blocked because ClampClosed was not satisfied
~~~

must be able to bind these names to the exact deployed semantic definitions that gave the statement meaning.

Therefore production evidence needs a trustworthy path equivalent to:

~~~text
execution evidence
→ exact deployed artifact
→ canonical Equipment semantic identity
→ source provenance/display
~~~

not:

~~~text
execution evidence
→ generated neuron
→ guess domain meaning from topology/name
~~~

---

## 8. Versioning Consequence

RN-017 does not choose the concrete version field or hash layout.

But it establishes this rule:

> A change to canonical Equipment semantics that can change control interpretation, diagnostic meaning, required dependency, operation identity, or deterministic lowering contract must change a deployment-bound semantic identity.

Conversely:

> A change only to source path/span/display metadata must not change that semantic identity.

Possible future realizations include:

~~~text
extend ArtifactVersion's semantic hash domain
or
introduce a separate EquipmentSemanticVersion
    explicitly bound to the deployment artifact
~~~

RN-017 selects neither representation yet.

---

## 9. What Must Be Canonical

At research level, canonical Equipment content includes:

~~~text
stable semantic IDs
primitive kind: Role / Observation / Condition / Operation
semantic ownership/containment
derives-from
requires
targets
composes
behavior-changing definition values
mapping to generated execution/binding identities where applicable
~~~

It excludes by default:

~~~text
SourcePath
SourceSpan
comments
whitespace
display ordering
UI grouping
vendor serial number
fieldbus address
adapter-local hardware identity
~~~

unless a later requirement proves one of those changes control semantics.

---

## 10. Existing SymbolMap Remains Valuable

RN-017 does not reject SymbolMap.

It remains the correct mechanism for:

~~~text
generated definition -> source intent/display
compiler diagnostics
editor navigation
source-level presentation
~~~

The correction is only:

> SymbolMap is provenance/display projection, not the sole canonical store of Equipment semantics.

---

## 11. Cross-RFC Consequences

### RFC-006

Domain WHY/WHY-NOT can use canonical Equipment identity and explicit `requires` relations rather than reverse-engineering Runtime topology.

### RFC-007

Evidence Bundle design must bind the evidence to the exact Equipment semantic identity required for offline explanation.

### RFC-009

Causal Twin/UI may project canonical semantic identities into visual structure without becoming the authority that defines them.

### RFC-003

Operation/contract semantics may extend the canonical Equipment projection with procedure/deadline/failure relations, but should not invent a disconnected identity domain.

---

## 12. Conclusion

**Hypothesis result: SOURCE-MAP-ONLY REJECTED.**

EquipmentRole / Observation / Condition / Operation and their semantic relations must survive deterministic lowering as canonical, deployment-bound semantic identity.

The required separation is:

~~~text
Canonical Equipment Semantics
    = durable semantic identity and relations

Executable Lowering
    = Network / sensory bindings / action bindings

Source Map
    = source provenance and display mapping
~~~

All three may coexist in one compiled artifact or in explicitly bound artifacts; RN-017 does not choose the serialization layout.

No compiler schema, hash algorithm, Runtime object model, deployment format, or implementation change is authorized.

---

## 13. Next RFC-002 Research Question

With the artifact identity requirement established, the next narrow question is:

> Which Equipment definition changes must change semantic identity, and which changes are deployment/configuration values that may vary without redefining the Equipment model?

This is the RFC-002 `parameter-versus-definition identity` promotion criterion.

Test concrete TransferCell values first:

~~~text
debounce 50 ms
watchdog 1000 ms
sequence delay 10 ms
threshold/leak values
MoveTo(Process) target
priority
physical/vendor binding values
~~~

Do not design a parameter service, runtime tuning API, or schema before the identity rule is resolved.

---

## 14. Reopening Conditions

Reopen RN-017 if a future evidence architecture proves source-map-only data can preserve all canonical Equipment identities/relations without source-location sensitivity, or if production requirements establish that high-level Equipment semantics are never needed after compilation.

Do not reopen merely because all fields could technically be stored in one JSON object.