# Versioning and Compatibility

**Status:** Normative compatibility policy

Ganglion has multiple independent version domains. They MUST NOT be conflated.

## Version domains

### SemanticVersion
Defines execution meaning: scheduler order, neuron behavior, snapshot semantics, etc. Owned by `EXECUTION_SEMANTICS.md`.

### NetworkVersion
Identifies one immutable executable network definition/configuration.

### SnapshotFormatVersion
Identifies serialization schema. A format change need not change semantic behavior if migration is lossless and tested.

### TraceFormatVersion
Identifies diagnostic storage schema independently from runtime semantics.

### AdapterContractVersion
Identifies external boundary envelope/interface compatibility.

### SafetyPolicyVersion
Identifies deterministic safety policy/rule set.

### AuthoringLanguageVersion / CompilerVersion
Identifies source language and compiler behavior/artifact generation.

### StandardLibraryVersion
Identifies source-level circuit lowering definitions used by the compiler.

### ArtifactVersion
Content address of the complete deployment-relevant compiled authoring artifact. M5 represents this as lowercase `sha256:<hex>`.

Compiler-generated NetworkVersion is also content-addressed but hashes only executable neural network content, not external bindings/source metadata.

## Compatibility rules

- A runtime MUST reject a snapshot whose semantic version cannot be executed correctly.
- A runtime MUST reject/explicitly migrate an unsupported snapshot format; never guess.
- A snapshot MUST reference the exact NetworkVersion it resumes.
- A SafetyDecision MUST record SafetyPolicyVersion and context version.
- Replaying an integration scenario requires the versions of semantic runtime, network, relevant adapter contracts, safety policy, and recorded external evidence.
- Changing a network weight/threshold/delay/topology creates a new NetworkVersion.
- A compiler change that changes canonical executable neural content creates a different NetworkVersion for the same source.
- A sensory/action binding-only change changes ArtifactVersion but does not change NetworkVersion.
- Comments, whitespace, file path, source spans, diagnostics, and source-map display locations do not affect compiler-generated NetworkVersion or ArtifactVersion.
- Online mutation is not a substitute for versioning.

## Migration

Migration tools, if introduced, are explicit offline transformations:
```text
old artifact -> validated migration -> new artifact/version
```

Migration must not silently happen inside semantic execution.


## M6 version transition

M6 advances runtime SemanticVersion from `0.3` to `0.4` because it adds a new stateful neuron semantic profile.

It also introduces/enforces:

- snapshot format version `2`, which contains leaky-neuron anchor state;
- compiled artifact schema version `2`;
- compiler version `1.1.0`.

AuthoringLanguageVersion remains `1` and StandardLibraryVersion remains `1`.

A semantic-version 0.3 snapshot is not silently migrated by the 0.4 runtime.


## M9 deployment identity domains

M9 introduces two deployment-layer identities without changing existing compiler/runtime versions:

### ArtifactFileDigest
SHA-256 of exact canonical `.gngc` bytes.

### DeploymentManifestSchema
Serialization schema for deterministic `.gngm` manifests. Initial version is `1`.

ArtifactFileDigest is distinct from ArtifactVersion. The former identifies transported bytes; the latter identifies compiler-defined deployment-relevant semantic content.

M9 compatibility requires supported RuntimeSemanticVersion, AuthoringLanguageVersion, StandardLibraryVersion, and compiled artifact schema. CompilerVersion is retained as provenance rather than an exact deployment compatibility gate.


## M10 runtime-session contract

M10 introduces `RuntimeSessionContractVersion = "1"`.

This version identifies hosting lifecycle/checkpoint behavior such as the processed generated-spike cursor. It does not change neural execution semantics or Runtime SemanticVersion.

A RuntimeSession checkpoint must additionally bind exact ArtifactFileDigest, ArtifactVersion, and NetworkVersion before delegating semantic restoration to the Runtime snapshot contract.


## M11 control-session contract

M11 introduces `ControlSessionContractVersion = "1"`.

This version identifies deterministic orchestration behavior above RuntimeSession: intent-batch arbitration, safety gating, executor outcome validation, feedback ordering, lifecycle, and control-fault semantics.

It does not change Runtime SemanticVersion or RuntimeSessionContractVersion.

A future persistent control/restart contract must be versioned separately because external executor state is not represented by RuntimeSessionCheckpoint.


## M12 action-lifecycle contract

M12 introduces `ActionLifecycleContractVersion = "1"`.

This version identifies the asynchronous dispatch/receipt/outcome-ingress contract and lifecycle-ledger state machine.

It is independent of Runtime SemanticVersion, RuntimeSessionContractVersion, and the M11 synchronous ControlSessionContractVersion.


## M13 recovery contract

M13 introduces:

```text
RecoveryContractVersion = "1"
RecoveryCheckpointFormatVersion = 1
```

RecoveryContractVersion identifies restart/reconciliation behavior.

RecoveryCheckpointFormatVersion identifies deterministic persisted checkpoint JSON structure.

Neither changes neural Runtime SemanticVersion nor the existing RuntimeSession, ControlSession, or ActionLifecycle contract versions.


## M14 hardware integration contract

M14 introduces:

```text
HardwareIntegrationContractVersion = "1"
```

This version identifies the vendor-neutral connection-generation, snapshot, global-frame-sequence, sensory-ingress, and reference recoverable-dispatch behavior.

It does not change Runtime SemanticVersion or recovery/control lifecycle versions.


## M15 production host contract

M15 introduces:

```text
ProductionHostContractVersion = "1"
```

This version identifies production activation, recovery orchestration, checkpoint-fence, health, and graceful-stop behavior.

It does not change Runtime SemanticVersion or existing hosting/control/recovery/hardware contract versions.


## Ganglion v1.0.0 product release

M16 introduces a product release identity:

```text
GanglionReleaseVersion = "1.0.0"
```

This is a compatibility matrix over the existing independent version domains. It does not replace or renumber Runtime SemanticVersion.

The v1 matrix is owned by `docs/SDD/23_PRODUCTION_HARDENING_AND_V1_RELEASE.md` and exposed by Ganglion.Release.


## M17 vendor adapter contract

M17 introduces post-v1:

```text
VendorAdapterContractVersion = "1"
```

This contract version identifies the replaceable vendor connection/ingress/recoverable-dispatch surface.

It is not retroactively added to the frozen Ganglion v1.0.0 compatibility matrix.


## M18 local-host and execution-log contracts

M18 introduces post-v1:

```text
ExecutionLogSchemaVersion = 1
LocalHostContractVersion = 1
```

ExecutionLogSchemaVersion identifies the canonical immutable fact-record/hash-chain format.

LocalHostContractVersion identifies the local caller-driven orchestration and logging behavior.

Neither version is retroactively added to the frozen Ganglion v1.0.0 compatibility matrix.


## M19 analysis-pattern and verifier contracts

M19 introduces post-v1:

```text
AnalysisPatternSourceVersion = 1
AnalysisPatternArtifactSchemaVersion = 1
LogVerifierContractVersion = 1
PatternArtifactVersion = sha256:<content hash>
```

A v1 `.gngp` embeds the exact canonical target `.gngc` and target deployment identity.

These verifier-side versions do not alter Runtime, LocalHost, ExecutionLogSchema, Vendor Adapter, or the frozen Ganglion v1.0.0 compatibility matrix.

## M26 capability-usage report contracts

M26 introduces post-v1 informational analysis contracts:

```text
CapabilityCatalogVersion = 1
CapabilityUsageReportContractVersion = 1
```

CapabilityCatalogVersion identifies the exact machine-meaning set of capability IDs plus their applicability and direct-usage rules.

Adding, removing, splitting, merging, or changing the machine meaning of a catalog capability requires an explicit catalog-version increment.

CapabilityUsageReportContractVersion identifies the canonical report model/serialization contract, including capability assessments, entity profiles, relationships, and metrics. A structural or machine-semantic change to that report contract requires an explicit contract-version increment.

Display-only wording or presentation changes that preserve machine semantics do not require a version increment.

These versions are offline/advisory analysis domains. They do not alter Runtime SemanticVersion, Authoring language semantics, compiled artifact schemas, Project Document Format, Safety/recovery/checkpoint contracts, ExecutionLog schema, Analysis Pattern contracts, LocalCore contracts, or the frozen Ganglion v1.0.0 compatibility matrix.

## M27 design-execution evidence report contract

M27 introduces the post-v1 offline informational contract:

```text
DesignExecutionEvidenceReportContractVersion = 1
```

This version identifies the canonical report structure and machine meaning of M27 Observation evidence, Operation lifecycle evidence, AnalysisRule verification association, verification summary, exact target identity, and immutable log record references.

A structural or machine-semantic change to the M27 report requires an explicit contract-version increment.

M27 does not change:

```text
CapabilityCatalogVersion = 1
CapabilityUsageReportContractVersion = 1
ExecutionLogSchemaVersion = 1
AnalysisPatternSourceVersion = 1
AnalysisPatternArtifactSchemaVersion = 1
LogVerifierContractVersion = 1
Runtime SemanticVersion = 0.4
```

The M27 report is derived offline from existing Project/artifact/pattern/log evidence. It does not become part of runtime activation, Safety authorization, recovery/checkpoint, deployment compatibility, immutable log production, or the frozen Ganglion v1.0.0 compatibility matrix.
