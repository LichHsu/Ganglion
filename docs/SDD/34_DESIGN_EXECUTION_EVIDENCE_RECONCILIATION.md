# Design–Execution Evidence Reconciliation — M27

**Status:** Complete — M27 acceptance satisfied  
**Date:** 2026-09-27  
**Runtime SemanticVersion:** remains `0.4`  
**ExecutionLogSchemaVersion:** remains `1`  
**Acceptance gate:** `docs/M27_ACCEPTANCE.md`  
**Architecture decision:** `docs/ADR/ADR-033-design-execution-evidence-reconciliation.md`  
**Research basis:** `docs/M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md`, `docs/M27_OVERENGINEERING_REVIEW.md`  
**Related:** M18 Immutable Execution Log, M19 Static Log Verification, M21 Equipment Semantics, M25 Procedure Semantics, M26 Capability Usage Profile

## 1. Purpose

M27 adds deterministic, offline, read-only **Design–Execution Evidence Reconciliation**.

It answers:

> Does this frozen execution log belong to this exact Project design, and which design subjects are directly evidenced by the supplied execution?

M27 combines three existing authorities without replacing them:

```text
M26 Capability Usage Profile
    declared/configured design evidence

M18 immutable .gnglog
    observed execution facts

M19 StaticLogVerifier
    log integrity, generic conformance,
    target-artifact reconciliation,
    Analysis rule verification
```

The first M27 slice is intentionally narrow. It reconciles only subject kinds that have direct canonical identity links in current artifacts/logs:

```text
Observation
Operation
AnalysisRule
```

M27 is not runtime coverage scoring, a second verifier, a second Procedure interpreter, or a history platform.

## 2. Governing distinctions

M27 MUST preserve these distinctions:

1. **Declared is not Observed.**  
   M26 owns whether a capability/entity is present in design. M27 does not redefine M26 usage state.

2. **Observed means only observed in the supplied frozen evidence.**  
   Absence MUST be represented as `NotObservedInEvidence`, never as unused, dead, unreachable, failed, untested, or never executed.

3. **Verified is not inferred by M27.**  
   Integrity/generic/pattern results come only from M19 StaticLogVerifier.

4. **Identity agreement precedes reconciliation.**  
   No authoritative entity evidence is emitted unless Project/M26, generated pattern/artifact, and log activation identify the same artifact/network.

5. **Only direct current evidence is joined.**  
   M27 MUST NOT reconstruct Procedure steps, Condition state, or source capability exercise from indirect spike/runtime behavior.

6. **No aggregate score.**  
   M27 MUST NOT emit coverage percentages, quality/risk scores, grades, ranks, or recommendations.

## 3. Input scope

M27 v1 accepts exactly:

```text
one valid ganglion project 1 document
one frozen canonical .gnglog
```

The Project MUST contain an `analysis 1` section.

The CLI uses the existing M23 Project generator in memory to derive:

```text
canonical Equipment .gngc
canonical Analysis Source .gnga
canonical Analysis Pattern .gngp
```

No generated file needs to be written.

The Project is also analyzed through M26 to produce the current canonical `CapabilityUsageReport`.

The frozen log is verified using the generated `.gngp` through the existing M19 StaticLogVerifier.

This deliberate v1 requirement avoids adding a second log-validation path solely for Projects without Analysis configuration.

Unsupported input, invalid Project, absent Analysis section, invalid log bytes, or artifact identity mismatch produces no authoritative reconciliation report.

## 4. Conceptual pipeline

```text
project.ganglion
      |
      +--> existing M23 Project validation/build
      |       |
      |       +--> exact canonical target .gngc
      |       +--> exact generated .gngp
      |
      +--> existing M26 CapabilityUsageAnalyzer
      |       |
      |       +--> CapabilityUsageReport
      |
execution.gnglog
      |
      +--> existing M19 StaticLogVerifier
              |
              +--> canonical parse/hash-chain validation
              +--> exact target artifact validation
              +--> generic conformance
              +--> pattern evaluation
              |
              v
      DesignExecutionReconciler
              |
              +--> Observation evidence
              +--> Operation lifecycle evidence
              +--> AnalysisRule verification evidence
              |
              v
      DesignExecutionEvidenceReport
```

## 5. Ownership and dependency direction

M27 does not create a new project.

### Ganglion.LogVerifier

`Ganglion.LogVerifier` owns the log-side reconciliation engine because it already owns:

- canonical execution-log parsing;
- hash-chain integrity;
- target-artifact validation;
- generic execution conformance;
- M19 pattern evaluation;
- access to the exact embedded canonical artifact.

M27 may refactor internal verifier code so verification and reconciliation share one canonical parsed-record pipeline.

It MUST NOT duplicate the log parser, hash-chain verifier, target-artifact verifier, or pattern engine.

Conceptual additions:

```text
DesignExecutionReconciler
DesignExecutionEvidenceReport
canonical evidence-report serializer
```

### Ganglion.Cli

`Ganglion.Cli` owns:

- Project file input;
- frozen log file input;
- M23 Project generation/orchestration;
- M26 Project profile preparation;
- calling the M27 reconciliation API;
- text/JSON presentation.

M27 may add a direct project reference from `Ganglion.Cli` to `Ganglion.LogVerifier`. This is an offline tooling dependency only.

### Forbidden dependency changes

M27 MUST NOT add Runtime, Hosting, Control, Safety, Hardware, Production, LocalCore, Vendor, or LocalHost execution dependencies to reconciliation.

Execution-side projects MUST NOT depend on M27 evidence analysis.

## 6. Version domain

M27 introduces:

```text
DesignExecutionEvidenceReportContractVersion = 1
```

This is a new offline informational contract.

M27 does not change:

- CapabilityCatalogVersion `1`;
- CapabilityUsageReportContractVersion `1`;
- ExecutionLogSchemaVersion `1`;
- AnalysisPatternSourceVersion `1`;
- AnalysisPatternArtifactSchemaVersion `1`;
- LogVerifierContractVersion `1`;
- Runtime SemanticVersion `0.4`;
- Authoring v1/v2 semantics;
- Project Document Format v1;
- compiled artifact schemas 2/3/4;
- Safety/recovery/checkpoint contracts;
- LocalCore contracts.

A structural or machine-semantic change to the M27 report requires an explicit M27 contract-version increment.

## 7. Identity reconciliation

An authoritative M27 report requires all identity checks to agree.

The current Project-generated target supplies:

```text
ArtifactFileDigest
ArtifactVersion
NetworkVersion
```

The generated M19 pattern binds:

```text
TargetArtifactFileDigest
TargetArtifactVersion
TargetNetworkVersion
```

The execution log contains exactly one `ArtifactActivated` record with:

```text
artifactFileDigest
artifactVersion
networkVersion
```

M19 already validates pattern target versus log activation.

M27 additionally verifies the M26 report identity:

```text
CapabilityUsageReport.ArtifactVersion
CapabilityUsageReport.NetworkVersion
```

against the exact generated target.

If any identity differs:

- M19 verification findings remain authoritative for verifier failures;
- M27 MUST NOT emit authoritative entity-observation evidence;
- no heuristic fallback by name, payload, resource, source path, or record timing is allowed.

M27 distinguishes verifier status from reconciliation availability:

- IntegrityStatus Fail means the log cannot be treated as canonical immutable evidence and no report is authoritative;
- exact target-artifact mismatch means the log belongs to another design and no entity join is authoritative;
- GenericStatus Fail with intact integrity/identity may still produce direct record evidence, while Analysis rules remain NotEvaluated according to M19;
- PatternStatus Pass or Fail is carried through as evidence and does not control report availability.

## 8. Observation evidence

Observation evidence uses existing Equipment projection identity.

Canonical mapping:

```text
EquipmentObservationProjection
    ObservationId
    InputBindingId
        |
        v
ExecutionLogRecordType.SemanticInputAccepted
    attributes["bindingId"]
```

M27 records, for each Project Observation:

```text
EntityKind = Observation
EntityId
EvidenceAvailability
ObservationState
RecordSequences[]
```

For v1 Observation subjects with a valid projection:

```text
EvidenceAvailability = Complete
ObservationState =
    Observed
    NotObservedInEvidence
```

Only `SemanticInputAccepted` records count as Observation execution evidence. Feedback inputs or unrelated binding IDs MUST NOT be reclassified as Observation evidence.

RecordSequences are distinct and ascending.

## 9. Operation evidence

Operation evidence begins from the canonical Equipment action-binding projection:

```text
EquipmentOperationProjection
    OperationId
    ActionBindingIds[]
        |
        v
ActionIntentProduced.bindingId
```

For each matched ActionIntent, M27 may join existing lifecycle records using only current explicit identities:

```text
intentId
executionId
```

Initial lifecycle evidence kinds:

```text
IntentProduced
ArbitrationDecision
SafetyDecision
ActionDispatched
ActionOutcomeAccepted
```

Conceptual model:

```text
OperationEvidence
  OperationId
  ObservationState
  IntentEvidence[]
    IntentId
    ProducedRecordSequence
    ArbitrationRecordSequences[]
    SafetyRecordSequences[]
    DispatchRecordSequences[]
    OutcomeRecordSequences[]
```

M27 does not reinterpret the meaning of arbitration/safety/outcome statuses. It reports the immutable facts and record locations already present.

An Operation with no matching `ActionIntentProduced` is `NotObservedInEvidence`; it is not labeled unused or untested.

## 10. Analysis rule evidence

M27 associates Project Analysis rules with the existing M19 verification result.

Rule identity is the canonical M19 `AnalysisRule.Id`.

Per-rule status is:

```text
Pass
Fail
NotEvaluated
```

Derivation:

- if M19 `PatternStatus == NotEvaluated`, every Project Analysis rule is `NotEvaluated`;
- otherwise, a rule with one or more M19 Pattern findings for its exact RuleId is `Fail`;
- otherwise the rule is `Pass`.

This is not a new rule evaluation. M19 evaluates all rules in deterministic RuleId order when generic verification passes.

M27 carries through the existing finding record sequences associated with each rule.

## 11. Evidence availability

M27 keeps evidence availability separate from observation state.

Initial values:

```text
EvidenceAvailability
  Complete
  Unavailable

ObservationState
  Observed
  NotObservedInEvidence
  Undetermined
```

Required invariants:

- `Observed` requires Complete evidence and at least one direct record sequence.
- `NotObservedInEvidence` requires Complete evidence and zero direct record sequences.
- `Unavailable` requires `Undetermined`.
- `Undetermined` MUST NOT be silently converted to `NotObservedInEvidence`.

M27 v1 emits entity evidence only for the supported subject kinds defined by this SDD.

## 12. Report contract

Conceptual canonical report:

```text
DesignExecutionEvidenceReport
  ReportContractVersion
  ArtifactFileDigest
  ArtifactVersion
  NetworkVersion
  LogRootHash
  Verification
    IntegrityStatus
    GenericStatus
    PatternStatus
  EntityEvidence[]
  OperationEvidence[]
  AnalysisRuleEvidence[]
```

`EntityEvidence[]` in v1 contains Observation subjects.

`OperationEvidence[]` contains Operation subjects plus their existing lifecycle record references.

`AnalysisRuleEvidence[]` contains Project Analysis rules plus M19 status/findings.

The report MUST NOT duplicate M26 capability assessments or embed the complete M26 report. Static profile and execution evidence remain separate contracts.

## 13. Canonical serialization

M27 JSON MUST be deterministic:

- UTF-8 without BOM;
- compact fixed property order;
- stable ordinal ordering;
- invariant integer/string formatting;
- no current time;
- no process/machine/user identity;
- no absolute input paths;
- no random IDs;
- no ProjectSession revision;
- record sequences serialized numerically;
- arrays sorted canonically by entity/rule/intent identity and then record sequence.

Equivalent inputs and byte-identical log evidence MUST produce byte-identical canonical JSON.

Human-readable text output must preserve the same semantics and clearly distinguish:

```text
Observed
NotObservedInEvidence
Undetermined
Pass
Fail
NotEvaluated
```

`NotObservedInEvidence` has no warning/error severity.

## 14. CLI surface

M27 adds an additive read-only command:

```text
ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]
```

Rules:

- exactly one Project Document input;
- Project must contain Analysis v1;
- `--log` is required;
- format defaults to text;
- no output/report file option in v1;
- no source/generated/log mutation;
- no activation or LocalCore call;
- successful reconciliation means canonical integrity + exact target identity allowed a report to be produced;
- successful reconciliation returns success regardless of Observed/NotObserved counts, GenericStatus, or Analysis rule Pass/Fail/NotEvaluated content;
- malformed/noncanonical inputs, integrity failure, or target identity failure return non-success according to existing CLI usage/input conventions.

M19 verification statuses are report data. M27 CLI exit code MUST NOT invent a second acceptance policy over generic/pattern conformance.

## 15. Explicitly unsupported evidence

### 15.1 Procedure execution

Current immutable log schema does not directly record:

```text
ProcedureDefinitionId
ProcedureInstanceId
OperationInvocationId
StepIndex
Procedure state transition
```

M27 v1 MUST NOT reconstruct Procedure execution from indirect ActionIntent, spike, time, or correlation evidence.

### 15.2 Condition evaluation

Current immutable log does not contain canonical Condition evaluation records.

M27 MUST NOT re-run or reverse-engineer Condition semantics to claim Satisfied/Unsatisfied/Unknown historical state.

### 15.3 Capability runtime coverage

M27 MUST NOT assign runtime-observed state to the entire M26 capability catalog.

A compiler-generated runtime event does not prove that an authored low-level capability was exercised.

## 16. Web/UI scope

No new WebApi endpoint or browser page is required for M27 v1.

The CLI/canonical report must prove the evidence semantics first.

A later extension may project the same canonical report into the M26 Profile or another read-only evidence view, but that requires a separately reviewed UI slice and MUST remain separate from Live state.

## 17. Determinism and safety boundary

M27 is offline evidence analysis.

It MUST NOT:

- instantiate Runtime/Production/LocalCore;
- invoke vendor/hardware APIs;
- mutate Safety policy/context;
- alter dispatch/recovery;
- replay execution to derive missing evidence;
- write execution facts;
- feed verification/evidence results back into runtime control.

No M27 result is an input to Safety or Runtime.

## 18. Performance posture

M27 performs one bounded in-memory join over:

```text
one Project profile
one embedded target artifact
one frozen execution log
```

The implementation should index records by bindingId / intentId / executionId / ruleId using ordinary deterministic collections.

M27 does not require a database, graph engine, query language, incremental index, background worker, or streaming parser for the first slice.

Performance Characterization is observational and does not define semantic thresholds.

## 19. Non-scope

M27 v1 does not add:

- new ExecutionLog record types;
- ExecutionLog schema 2;
- Procedure-step evidence;
- Condition evaluation history;
- capability coverage percentages;
- test adequacy scoring;
- recommendations/automatic source edits;
- historical storage;
- Git/baseline integration;
- cross-run aggregation;
- database or evidence service;
- general graph/query engine;
- live/background log watching;
- agent protocol;
- Web UI;
- Runtime/Control/Safety/recovery behavior;
- real hardware/deployment work.

## 20. Implementation order

1. commit SDD, ADR, Acceptance, roadmap promotion, path/version ownership;
2. refactor LogVerifier internals so verification/reconciliation share canonical parsed records without behavior change;
3. define M27 report contracts + invariant validation;
4. implement exact Project/M26/pattern/log identity reconciliation;
5. implement Observation evidence;
6. implement Operation + lifecycle evidence;
7. implement AnalysisRule verification association;
8. add canonical JSON + deterministic text serialization;
9. add `ganglion evidence` orchestration;
10. add deterministic/identity/negative/non-inference tests;
11. run full M1-M26 regression, Cross-run Determinism, Performance Characterization, and closure evidence.

## 21. Stop conditions

Stop implementation and revise this SDD if M27 requires any of the following for its first useful slice:

- changing ExecutionLog schema;
- adding Runtime/Control/Safety/LocalHost callbacks into analysis;
- creating a second log parser/verifier;
- replaying execution to infer evidence;
- inferring Procedure or Condition state;
- adding a database/history system;
- adding a generic graph/query framework;
- creating a new assembly without demonstrated responsibility pressure;
- converting NotObservedInEvidence into warning/failure/unused semantics;
- adding aggregate coverage/quality scoring;
- changing M26 capability semantics or report contract.

## 22. Exit

M27 exits only when every item in `docs/M27_ACCEPTANCE.md` passes, full M1-M26 regression remains green, Cross-run Determinism and Performance Characterization remain green, and final evidence explicitly records all new/unchanged contract versions and the continued ExecutionLog/Runtime/Safety boundaries.
