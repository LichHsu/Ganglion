# Equipment Semantic Slice — M21

**Status:** Implemented and accepted — sequences 1-10 complete
**Ganglion v1.0.0 baseline:** frozen historical baseline; M21 is post-v1 evolution
**Runtime SemanticVersion:** 0.4 unchanged
**Acceptance gate:** `docs/M21_ACCEPTANCE.md`
**Research basis:** RFC-001 / RFC-002 / RFC-003 / RFC-005 / RFC-006 / RFC-007 / RFC-008 / RFC-009, architecture convergence recorded by RN-064

## 1. Purpose

M21 introduces the smallest product-facing Equipment semantic layer that can lower deterministically onto Ganglion's existing execution/control stack.

The architecture target is:

```text
Equipment semantics
    -> deterministic compiler lowering
    -> existing Network / SensoryBinding / ActionBinding
    -> existing Runtime
    -> ActionIntent
    -> existing Control / Safety
    -> ActionExecution / Outcome / Observation evidence
```

M21 MUST NOT introduce a second execution engine, a Procedure engine, an Equipment interpreter inside Runtime, or a new actuation authority.

## 2. Scope

M21 adds only:

- canonical immutable `EquipmentDefinition` semantics;
- `EquipmentRole`, `Observation`, `Condition`, and leaf `Operation` subjects with stable typed identities;
- explicit canonical semantic relations and deterministic Equipment definition identity;
- a semantic-to-executable projection carried by the compiled artifact;
- deterministic lowering onto existing Network / SensoryBinding / ActionBinding contracts;
- one leaf-Operation admission path that enters Runtime through the existing `SemanticInput` boundary;
- deterministic `OperationInvocationId` derived from the admitted Runtime root `Spike.Sequence`, not from `CorrelationSequence`;
- enough source-level authoring to express one representative Equipment slice without hand-authoring neuron topology for the ordinary Equipment concepts in that slice;
- compatibility/versioning rules required by the new artifact/source semantics.

## 3. Explicit non-scope

M21 does not add:

- Procedure execution, ordered workflow, await/bounded-await, or Procedure recovery;
- Job/ProductParameterSet runtime orchestration;
- Alarm projection or Alarm history;
- Studio / Causal Twin / UI framework;
- Deterministic Model Explorer;
- RFC-010 formal/AI/attestation features;
- RFC-011 target-specific performance optimization;
- generic Equipment mutable `State`;
- physical-truth inference beyond existing evidence authority;
- control-contract execution inside Runtime;
- new Safety authority or bypass;
- runtime parallelism, AOT/GC tuning, scheduler optimization, or second-language implementation;
- real hardware/vendor work.

## 4. Module boundary

M21 introduces one new project:

```text
Ganglion.Equipment
```

`Ganglion.Equipment` owns immutable high-level Equipment semantic contracts and typed identities. It MUST NOT own Runtime execution, Safety evaluation, hardware I/O, persistence, IPC, UI, or mutable production state.

Preferred dependency direction:

```text
Ganglion.Equipment      (semantic contracts)
        ^
        |
Ganglion.Authoring / Ganglion.Compiler
        |
        v
existing Core / Circuits / Adapters executable contracts

Ganglion.Hosting / Production MAY consume compiled Equipment projection metadata.
Ganglion.Runtime MUST NOT reference Ganglion.Equipment.
```

`Ganglion.Core` remains the low-level deterministic execution contract layer and MUST NOT become a miscellaneous container for Equipment/Product/Studio concepts.

## 5. Canonical Equipment model

The first canonical subjects are:

```text
EquipmentDefinition
EquipmentRole
Observation
Condition
Operation
```

Required typed identities:

```text
EquipmentDefinitionVersion
EquipmentRoleId
ObservationId
ConditionId
OperationId
OperationInvocationId
```

Required canonical relations are limited to the accepted RFC-002 basis:

```text
contains
observes
derives-from
requires
targets
composes
```

M21 implementations MUST NOT infer these relations from generated neuron/synapse topology or source file location.

## 6. Semantic boundaries

The following distinctions are normative:

```text
EquipmentRole != physical asset/vendor address
Observation != raw hardware signal
Condition != universal mutable equipment state
Operation request != ActionIntent authorization
ActionIntent != Safety authorization
ActionOutcome != generic physical-effect truth
semantic identity != source location != generated topology identity
```

`requires` is a canonical Equipment relation. M21 does not promote it into a new Safety mechanism or full Procedure ordering engine.

## 7. M21 authoring surface

M21 introduces Authoring Language v2 as an Equipment-first surface while preserving the existing v1 low-level language as a supported legacy/substrate form.

The required v2 semantic constructs are intentionally small:

```text
equipment <name> {
    role <name>;
    observation <edge|level> <name> on <role>;
    condition <name> from <observation>;
    operation <name> on <role>
        intent "..."
        resource "..."
        payload "..."
        [priority <integer>];
}
```

Exact lexer tokenization follows the existing deterministic parser rules. The semantic requirements are:

- `role` defines canonical `EquipmentRole` identity;
- `observation` defines canonical Observation identity and lowers to an explicit `SemanticInputBinding` projection;
- M21 `condition` is the minimal direct derived-condition form over one declared Observation; richer temporal/composite Conditions remain later work;
- `operation` defines a leaf Operation and one deterministic physical-action projection through an ActionBinding;
- ordinary M21 Equipment source MUST NOT require explicit neuron/synapse declarations for those Equipment concepts.

Low-level Authoring v1 remains available for existing artifacts and implementation primitives. M21 does not attempt to merge every v1 neural construct into the v2 Equipment grammar.

## 8. Deterministic lowering contract

For identical canonical Equipment semantics, bound semantic configuration, compiler/lowering version, and compile options, lowering MUST produce deterministic executable semantics and deterministic projection relationships.

Lowering MUST either:

```text
produce
  canonical Equipment semantics
  + executable Network/SensoryBinding/ActionBinding
  + complete supported semantic projection

or fail compilation explicitly
```

It MUST NOT silently approximate unsupported Equipment semantics.

Generated topology shape is not the Equipment semantic identity. One Equipment subject MAY map to multiple generated identities and generated helper nodes MAY remain hidden.

## 9. Compiled artifact

M21 advances the compiled artifact schema because canonical Equipment semantics and projection mappings become deployment-relevant identity.

The conceptual artifact becomes:

```text
CompiledGanglionArtifact
  Authoring/Compiler/Runtime compatibility metadata
  EquipmentDefinition
  EquipmentDefinitionVersion
  EquipmentProjection
  Network
  SensoryBindings
  ActionBindings
  SymbolMap
```

`EquipmentProjection` MUST preserve at least:

```text
ObservationId
  <-> SemanticInputBindingId
  <-> generated source NeuronId(s) where applicable

ConditionId
  <-> designated generated/evidence projection sufficient for the supported M21 direct condition semantics

OperationId
  <-> invocation ingress binding/source
  <-> ActionBindingId(s)

EquipmentRoleId
  <-> owned semantic subjects
```

`SymbolMap` remains source provenance/diagnostic metadata and MUST NOT become the authority for Equipment semantics.

## 10. Identity and hashing

M21 uses three distinct identity layers:

```text
EquipmentDefinitionVersion
    content identity of canonical Equipment semantics

NetworkVersion
    existing executable neural/runtime identity

ArtifactVersion
    deployment-relevant identity including Equipment semantics, projection, executable content, bindings, and compiler/lowering contract
```

Source path, source span, whitespace, comments, locale, wall clock, process identity, and unrelated declaration ordering MUST NOT affect EquipmentDefinitionVersion.

A later compiler may produce a different NetworkVersion for the same EquipmentDefinitionVersion under a different declared lowering contract. No cross-version equivalence is implied merely by matching EquipmentDefinitionVersion.

## 11. Operation admission and invocation identity

A leaf Operation is invoked by explicit semantic admission, not by directly constructing ActionIntent.

Conceptual path:

```text
Operation request
    -> operation invocation SemanticInput
    -> existing GanglionRuntimeSession.Submit
    -> allocated Runtime root Spike
    -> existing deterministic propagation
    -> generated Spike
    -> existing ActionBinding
    -> ActionIntent
```

M21 adds an `OperationInvocation` semantic input kind/contract only as needed to distinguish the admitted request from Observation and ActionOutcome ingress. It MUST still cross the existing `SemanticInput -> RuntimeInputGateway -> ReferenceRuntime` boundary.

`OperationInvocationId` MUST be deterministic and scoped to the semantic occurrence. The first encoding is defined from:

```text
OperationId + admitted root Spike.Sequence
```

The exact string serialization is a public contract owned by M21 implementation, but it MUST reproduce under deterministic replay of the same execution history.

`CorrelationSequence` remains grouping/context only and MUST NOT be used as `OperationInvocationId`.

## 12. Operation-to-ActionIntent correspondence

M21 leaf Operations are intentionally constrained so the compiler can establish an unambiguous semantic projection from an admitted Operation invocation to its physical-action ActionIntent(s).

The correspondence is derived from:

```text
OperationInvocationId
  -> admitted root Spike.Sequence
  -> retained Spike causality
  -> generated ActionBinding source spike
  -> ActionIntentId
```

M21 MUST NOT add an Equipment field to `Spike` merely to carry Operation identity.

If a proposed leaf Operation lowering cannot provide unambiguous correspondence using the supported projection/causal model, compilation MUST reject that construct rather than inventing attribution.

## 13. Runtime / Control / Safety impact

`Ganglion.Runtime` execution semantics remain unchanged.

M21 MUST NOT change:

- scheduler ordering;
- neuron/spike behavior;
- zero-delay microstep semantics;
- snapshot/replay meaning;
- Runtime SemanticVersion 0.4;
- ActionIntent authorization meaning;
- arbitration order;
- Safety Kernel authority;
- existing dispatch/recovery idempotency semantics.

Equipment admission is upstream of ActionIntent. Every physical action still follows:

```text
Operation
  -> Runtime
  -> ActionIntent
  -> Arbitration
  -> fresh Safety evaluation
  -> Dispatch / Recovery
```

## 14. Observation / Condition / effect boundary

M21 MUST NOT introduce one generic mutable `Equipment.State`.

Observation evidence enters through the existing adapter/SemanticInput path. The minimal direct Condition form is a deterministic semantic projection over declared Observation evidence; it does not claim E3 physical truth.

Existing RFC-005 authority separation remains:

```text
E0 dispatch boundary evidence
E1 external execution lifecycle evidence
E2 controller-observed equipment condition
E3 physical-effect truth
```

M21 metadata MUST NOT upgrade weaker evidence into stronger physical truth.

## 15. Recovery and replay

M21 MUST avoid a new recovery state store when the semantic occurrence can be reconstructed from existing deterministic state/evidence.

OperationInvocation identity is recoverable from the operation ingress projection plus the retained Runtime root Spike identity in the existing snapshot/causal state. M21 therefore does not require adding Operation identity fields to RuntimeSnapshot solely for the first leaf-Operation slice.

If implementation evidence shows that exact M21 correspondence cannot survive an existing supported checkpoint/recovery path without new persisted semantic state, coding MUST stop and the SDD/acceptance contract MUST be revised before adding that state.

## 16. Evidence and diagnostics

M21 requires live/in-memory semantic correspondence sufficient to answer:

```text
which Operation invocation produced this ActionIntent?
which executable identities implement this Equipment subject?
which Equipment subject owns this generated execution evidence?
```

M21 does not require changing immutable ExecutionLog schema v1 to guarantee complete offline RFC-001 S1 WHY or RFC-006 WN-G.

Any frozen-log gap MUST remain an explicit evidence frontier. M21 MUST NOT silently reinterpret log schema v1.

## 17. Versioning and migration

Implementation target:

```text
AuthoringLanguageVersion: add v2
CompiledArtifactSchema: advance from 2 to 3 for Equipment-bearing artifacts
CompilerVersion: advance as required by the source/artifact contract
Runtime SemanticVersion: remain 0.4
SnapshotFormatVersion: unchanged
RecoveryCheckpointFormatVersion: unchanged unless implementation evidence proves this SDD assumption false
ExecutionLogSchemaVersion: unchanged
DeploymentManifestSchemaVersion: unchanged unless its own serialized shape changes
```

Existing language-v1 / schema-2 artifacts are legacy-compatible inputs. M21 deployment/activation work MUST define deterministic handling for both legacy schema-2 artifacts and Equipment-bearing schema-3 artifacts; a schema-2 artifact simply has no canonical Equipment projection.

M21 MUST NOT rewrite historical schema-2 bytes into schema 3 and call them identical artifacts.

## 18. Failure behavior

Compilation MUST fail deterministically for at least:

- duplicate Equipment/Role/Observation/Condition/Operation identities;
- unknown target Role/Observation references;
- unsupported Condition form;
- Operation without a valid target Role;
- Operation whose executable projection is ambiguous or incomplete;
- projection mappings that reference missing generated bindings/neurons;
- non-canonical or identity-inconsistent Equipment artifact content.

Runtime admission MUST fail before Runtime mutation for an unknown OperationId or an artifact without a matching Operation ingress projection.

No M21 failure path may bypass Safety or cause implicit retry/dispatch.

## 19. Dependency rules

Normative dependency constraints:

- `Ganglion.Runtime` MUST NOT reference `Ganglion.Equipment`;
- `Ganglion.Safety` MUST NOT reference mutable Equipment/authoring state;
- `Ganglion.Equipment` MUST NOT reference Hosting/Control/Safety/Hardware/Production/UI;
- compiler lowering MAY depend on Equipment + existing Core/Circuits/Adapters contracts;
- Hosting/Production MAY consume immutable compiled Equipment projection metadata;
- LocalControl transport identity MUST NOT enter Equipment/Operation semantic identity.

## 20. Implementation order

After this SDD and `docs/M21_ACCEPTANCE.md` are committed, implementation order is:

```text
1. Ganglion.Equipment immutable contracts/IDs
2. Authoring v2 minimal Equipment syntax/AST
3. compiler canonical Equipment model + deterministic identity
4. Equipment -> existing executable lowering/projection
5. artifact schema 3 + compatibility handling
6. validated artifact exposure of immutable Equipment projection
7. leaf Operation admission + deterministic OperationInvocationId
8. live semantic correspondence diagnostics
9. TransferCell-equivalent Equipment acceptance scenario
10. compatibility/regression/doc synchronization
```

Do not begin Procedure, Job, Alarm, Studio, Explorer, evidence-bundle, or performance work as part of M21.

## 21. Stop conditions

Implementation MUST stop and return to design if any of the following becomes necessary:

- Runtime needs Equipment-native interpretation to execute accepted semantics;
- Operation identity requires overloading CorrelationSequence;
- a second workflow/procedure engine appears necessary;
- Safety authority must be weakened or duplicated;
- checkpoint/log schema changes become necessary but are not covered by this SDD;
- the minimal v2 Equipment syntax cannot express the representative acceptance slice without exposing low-level neurons for ordinary Equipment logic.

## 22. Acceptance

M21 is implementation-complete: every item in `docs/M21_ACCEPTANCE.md` passes under final CI run `35695603063`.

The implementation remained inside the bounded M21 slice and triggered none of the stop conditions above. All explicitly deferred research/product areas remain deferred; completion of M21 does not authorize further feature expansion.