# Capability Usage Profile — M26

**Status:** Proposed / implementation gate  
**Date:** 2026-09-27  
**Runtime SemanticVersion:** remains `0.4`  
**Acceptance gate:** `docs/M26_ACCEPTANCE.md`  
**Architecture decision:** `docs/ADR/ADR-032-capability-usage-profile.md`  
**Related:** M7 Static Verification, M19 Independent Analysis, M23 Project Document, M24 Web Engineering Surface, M25 Procedure Semantic Slice

## 1. Purpose

M26 adds a deterministic, read-only **Capability Usage Profile** for Ganglion source/project inputs.

The user-facing question is:

> Which Ganglion capabilities does this design explicitly use, how are those capabilities composed, and what static structure can be proven from the current input?

The report is descriptive engineering evidence. It is not a completion score, quality grade, maturity level, optimization target, recommendation engine, or acceptance verdict.

The first M26 implementation analyzes existing `.ganglion` inputs only. It reuses the existing Authoring, Compiler, Project, and M7 verification authorities and does not execute the model.

## 2. Core design rules

M26 MUST preserve these distinctions:

1. **Authored usage is not generated implementation.**  
   Compiler-generated neurons, synapses, bindings, or helper structures MUST NOT make a source-level capability appear used unless the user explicitly authored that capability.

2. **Absence is only reported when it is provable in the active input language.**  
   A capability that cannot be expressed by the current input kind is `NotApplicable`, not `NotUsed`.

3. **Static source cannot prove runtime exercise.**  
   Recovery, Safety denial, dispatch, timeout occurrence, reconciliation, and other execution facts MUST NOT be inferred from a static `.ganglion` report.

4. **Zero references does not automatically mean unused.**  
   An Equipment Operation referenced by no Procedure may still be a valid externally invoked leaf Operation. A Condition referenced by no Procedure may still be valid engineering/read state. M26 reports reference counts, not unsupported “dead feature” conclusions.

5. **The report is advisory only.**  
   Capability usage findings MUST NOT become Authoring diagnostics, compiler warnings/errors, Safety inputs, Runtime inputs, deployment gates, or verifier PASS/FAIL rules.

6. **No aggregate completion score.**  
   M26 MUST NOT emit a percentage, grade, ranking, maturity score, “recommended coverage”, or other number implying that using more capabilities is inherently better.

## 3. Terminology

### Capability

A **Capability** is one explicit, currently implemented, user-facing Ganglion construct or configuration feature that M26 knows how to identify deterministically.

Examples:

```text
authoring.circuit.latch
equipment.operation
procedure.await-within
project.analysis.rule.before
```

The M26 catalog contains implemented capabilities only. Deferred/research features such as Job, Alarm, parallel Procedure, online learning, or real vendor support are not listed as “not implemented” capability rows. Their status remains owned by specifications/roadmap.

### Usage

A capability is **Used** only when the analyzer has complete evidence that at least one explicit authored/configured occurrence exists in the applicable input.

A capability is **NotUsed** only when:

```text
Applicability == Applicable
and
EvidenceAvailability == Complete
and
direct occurrence count == 0
```

### Structural profile

The **Structural Profile** is derived read-only information about entities, relationships, compiled topology, Procedure composition, and M7 verification structure.

Structural facts are not automatically capability-usage facts.

### Evidence domain

Each capability declares the evidence domain that can prove its usage, such as:

```text
AuthoringDeclaration
ProcedureStep
ProjectConfiguration
ProjectAnalysisRule
```

Future evidence domains may include execution logs or historical baselines, but M26 does not implement those domains.

## 4. Input scope

M26 accepts the existing `.ganglion` source families:

```text
ganglion 1;          // standalone low-level Authoring
ganglion 2;          // standalone Equipment Authoring
ganglion project 1;  // Project Document
```

The analyzer MUST reuse existing parser/compiler/project validation paths. It MUST NOT detect features by keyword search, regular expression scanning, browser-side parsing, or source-text heuristics.

Conceptual pipeline:

```text
.ganglion input(s)
    |
    +--> existing deterministic source discovery / Project routing
    |
    +--> Ganglion.Authoring parser
    |
    +--> existing Ganglion.Compiler / M23 Project build validation
    |
    +--> canonical syntax + compiled artifact + M7 verification report
    |
    +--> CapabilityUsageAnalyzer
    |
    +--> CapabilityUsageReport
```

For standalone Authoring input, CLI source discovery follows the existing compile command's deterministic `<input>...` file/directory rules.

A Project Document is self-contained. If a discovered input set contains a Project Document, M26 requires exactly that one Project Document and rejects mixing it with standalone source files.

Invalid input MUST fail explicitly. M26 does not fabricate a partial “usage” result from a semantically invalid source set in its first version.

## 5. Ownership and dependency direction

M26 extends `Ganglion.Analysis` from the M19 pattern compiler into the repository's **offline read-only engineering analysis** owner.

This is an additive responsibility. M19's black-box execution independence remains unchanged.

Conceptual ownership:

```text
Ganglion.Analysis
    owns CapabilityCatalog
    owns CapabilityUsageAnalyzer
    owns CapabilityUsageReport model
    owns canonical report serialization
    owns static structural-profile derivation
```

File and application orchestration remain outside the analyzer:

```text
Ganglion.Cli
    owns file discovery / CLI presentation
    prepares validated analysis input

Ganglion.WebApi
    owns current ProjectSession / HTTP / browser presentation
    prepares validated Project analysis input
```

M26 MUST NOT add a Runtime/Hosting/Control/Safety/Hardware/Production dependency to `Ganglion.Analysis`.

M26 does not require a new assembly.

## 6. Versioned capability catalog

M26 introduces:

```text
CapabilityCatalogVersion = 1
CapabilityUsageReportContractVersion = 1
```

The catalog is explicit code/specification data. It MUST NOT be generated by reflection over assemblies, public types, enum values, route discovery, or file names.

Conceptual catalog entry:

```text
CapabilityDefinition
  Id
  Group
  DisplayName
  ApplicableInputKinds[]
  EvidenceDomain
```

Capability IDs are stable, lowercase dotted identifiers and are serialized ordinally.

Adding, removing, splitting, merging, or changing the machine meaning of a catalog capability MUST increment `CapabilityCatalogVersion`. A structural or machine-semantic report-contract change MUST increment `CapabilityUsageReportContractVersion`. Display-only wording/presentation changes that preserve machine semantics do not require a version increment.

## 7. Assessment model

Capability assessment keeps applicability, evidence availability, and usage separate:

```text
CapabilityAssessment
  CapabilityId
  Applicability
  EvidenceAvailability
  Usage
  OccurrenceCount
  EvidenceSubjects[]
```

Values:

```text
Applicability
  Applicable
  NotApplicable

EvidenceAvailability
  Complete
  Unavailable

Usage
  Used
  NotUsed
  Undetermined
```

Required invariants:

- `Used` requires Applicable + Complete + OccurrenceCount > 0.
- `NotUsed` requires Applicable + Complete + OccurrenceCount == 0.
- `NotApplicable` requires Usage == Undetermined.
- `Unavailable` requires Usage == Undetermined.
- Applicable + Complete evidence MUST resolve to Used or NotUsed; it cannot remain Undetermined in an authoritative report.
- M26 MUST NOT silently convert Undetermined to NotUsed.
- OccurrenceCount counts direct authored/configured occurrences in the capability's evidence domain only.

M26 static valid inputs normally provide Complete evidence for applicable v1 catalog capabilities. The explicit availability dimension exists so later evidence sources can extend the model without redefining `NotUsed`.

## 8. Initial Capability Catalog v1

### 8.1 Standalone Authoring v1

Applicable only to `ganglion 1;` source sets:

```text
authoring.pulse-input
authoring.boolean-input.edge
authoring.boolean-input.level
authoring.neuron.accumulator
authoring.neuron.leaky-accumulator
authoring.connection
authoring.circuit.timeout
authoring.circuit.watchdog
authoring.circuit.debounce
authoring.circuit.latch
authoring.circuit.sequence
authoring.action
```

Parameters such as refractory duration, connection delay, threshold, priority, and sequence length are structural traits/metrics, not separate Capability v1 entries.

### 8.2 Equipment Authoring v2

Applicable to standalone `ganglion 2;` and the Equipment section of `ganglion project 1;`:

```text
equipment.role
equipment.observation.edge
equipment.observation.level
equipment.condition
equipment.operation
equipment.procedure
```

### 8.3 Procedure

Applicable wherever Equipment v2 Procedure syntax is applicable:

```text
procedure.invoke
procedure.await
procedure.await-within
procedure.complete
procedure.fail
```

These capabilities count direct Procedure step occurrences.

### 8.4 Project configuration

Applicable only to `ganglion project 1;`:

```text
project.deployment
project.deployment.virtual-vendor
project.deployment.observation-binding
project.deployment.safety-policy
project.deployment.safety-context
project.deployment.local-host

project.analysis
project.analysis.rule.forbid
project.analysis.rule.require-count
project.analysis.rule.before
project.analysis.rule.eventually-after
project.analysis.rule.max-open
```

A Project capability marked Used means it is configured in the Project Document. It does not prove that the corresponding runtime behavior occurred.

## 9. Authored usage versus generated composition

M26 exposes two separate views.

### 9.1 Declared/configured capability usage

This view answers:

```text
What did the user explicitly author or configure?
```

Only this view produces `CapabilityAssessment.Usage`.

### 9.2 Generated executable structure

This view answers:

```text
What executable structure did the existing compiler produce?
```

It may describe:

- neuron count/kinds;
- synapse count;
- sensory binding count;
- action binding count;
- compiler-generated identities;
- M7 reachability;
- zero-delay cycles;
- resource contention groups;
- module dependencies.

Generated structure MUST NOT back-propagate into declared capability usage.

Example:

```text
Equipment Operation
    -> compiler-generated invocation neuron/action binding
```

does not imply:

```text
authoring.neuron.accumulator = Used
authoring.action = Used
```

unless those low-level constructs were directly authored in an applicable Authoring v1 source set.

## 10. Entity profile

M26 produces deterministic entity-level structural evidence.

Conceptual model:

```text
CapabilityEntityProfile
  Kind
  Id
  Metrics[]
```

Initial entity kinds:

```text
Module
AuthoringSymbol
Equipment
Role
Observation
Condition
Operation
Procedure
DeploymentObservationBinding
AnalysisRule
Network
```

Entity IDs use existing canonical semantic identity wherever one exists.

A report-local relationship may identify a Procedure step by `ProcedureDefinitionId + StepIndex`, but this is a structural address only. It MUST NOT create or replace runtime `ProcedureInstanceId` or `OperationInvocationId`.

Source file path and source span are presentation provenance and MUST NOT become entity identity.

## 11. Relationship profile

M26 records static relationships separately from usage state.

Initial relationship kinds include:

```text
ModuleDependsOnModule
ObservationOnRole
ConditionFromObservation
OperationOnRole
ProcedureInvokesOperation
ProcedureAwaitsCondition
DeploymentBindsObservation
AnalysisRuleMatchesRecordType
```

A relationship record is conceptually:

```text
CapabilityRelationship
  Kind
  SourceId
  TargetId
  Position?   // only where source order is semantically meaningful
```

Procedure Invoke/Await relationships preserve exact StepIndex as Position.

Relationship arrays serialize by stable kind/source/target/position ordering.

## 12. Required structural metrics

M26 v1 exposes descriptive facts, not scoring thresholds.

### 12.1 General executable metrics

```text
network.neuron.count
network.synapse.count
network.sensory-binding.count
network.action-binding.count
network.reachable-neuron.count
network.unreachable-neuron.count
network.zero-delay-cycle.count
network.resource-contention-group.count
network.module-dependency.count
```

The M7-derived metrics MUST reuse the existing `NetworkVerificationReport`; M26 must not implement a competing reachability/SCC/resource algorithm.

### 12.2 Authoring v1 traits

Where applicable:

```text
authoring.neuron.refractory.count
authoring.connection.zero-delay.count
authoring.connection.positive-delay.count
authoring.sequence.step.total
authoring.sequence.step.max
```

### 12.3 Equipment metrics

```text
equipment.role.count
equipment.observation.count
equipment.condition.count
equipment.operation.count
equipment.procedure.count
```

Per Role:

```text
role.observation.count
role.operation.count
```

### 12.4 Procedure metrics

Global and per Procedure where meaningful:

```text
procedure.step.count
procedure.step.max
procedure.invoke.count
procedure.await.count
procedure.await-within.count
procedure.complete.count
procedure.fail.count
procedure.await-within.max-logical-nanoseconds
procedure.referenced-operation.distinct-count
procedure.referenced-condition.distinct-count
```

Per Operation/Condition:

```text
operation.procedure-reference.count
condition.procedure-reference.count
```

A zero Procedure reference count is descriptive only and MUST NOT be renamed or presented as “unused Operation/Condition”.

### 12.5 Project metrics

```text
project.deployment.observation-binding.count
project.deployment.safety-required-fact.count
project.analysis.rule.count
project.analysis.rule.forbid.count
project.analysis.rule.require-count.count
project.analysis.rule.before.count
project.analysis.rule.eventually-after.count
project.analysis.rule.max-open.count
```

Metric values use deterministic integer or exact logical-nanosecond representation. M26 does not require floating-point averages or heuristic complexity indices.

## 13. Report contract

Conceptual report:

```text
CapabilityUsageReport
  ReportContractVersion
  CapabilityCatalogVersion
  InputKind
  ArtifactVersion
  NetworkVersion
  EquipmentDefinitionVersion?
  Capabilities[]
  Entities[]
  Relationships[]
  Metrics[]
```

The report does not contain:

- current date/time;
- machine/user/process identity;
- random IDs;
- absolute source paths;
- ProjectSession revision;
- Runtime mutable state;
- live execution state;
- recommendation text;
- severity/warning levels for NotUsed capabilities.

A successful authoritative report MUST contain exactly one CapabilityAssessment for every CapabilityDefinition in the declared CapabilityCatalogVersion. Missing, duplicate, or unknown capability assessments make the report invalid.

Application envelopes may carry presentation context such as current ProjectSession revision, but that context is not part of the canonical report contract.

## 14. Determinism and canonical serialization

Same semantic input and same supported toolchain MUST produce byte-identical canonical JSON report bytes independent of:

- source file path;
- comments/whitespace;
- current time/timezone;
- culture/locale;
- input array ordering where existing compilation semantics treat order as irrelevant;
- dictionary/hash iteration order;
- process/thread scheduling.

Canonical serialization requirements:

- fixed property order;
- arrays in specified ordinal/semantic order;
- invariant integer/decimal formatting;
- no incidental source spans/paths in canonical identity data;
- UTF-8 without BOM;
- no pretty-print dependency.

Human-readable text output is presentation and need not be byte-identical to JSON, but its ordering MUST remain deterministic.

## 15. M7 static verification integration

M26 is not a replacement for M7.

The relationship is:

```text
M7
  asks: is this compiled topology structurally valid/reachable?

M26
  asks: what capabilities and structure does this design use?
```

M26 MAY project M7 structural facts into metrics/entity state, but:

- it MUST use the existing M7 report;
- it MUST NOT duplicate GNG5xxx diagnostics;
- it MUST NOT alter M7 Advisory/Strict behavior;
- it MUST NOT reinterpret a M7 Warning as a capability “score”;
- it MUST NOT make `NotUsed` a warning.

## 16. CLI surface

M26 adds a read-only main CLI command:

```text
ganglion capabilities <input>... [--format text|json]
```

Rules:

- source discovery reuses existing Ganglion CLI deterministic `.ganglion` discovery;
- no files are modified or generated;
- valid analysis returns success regardless of how many capabilities are NotUsed;
- invalid source/project input returns the existing validation findings and no fabricated usage report;
- usage/I/O/internal failures follow existing Ganglion CLI exit-code conventions;
- JSON output uses the canonical report serializer.

The command is informational only and is not a build/deploy prerequisite.

## 17. Web engineering surface

M26 adds a read-only Project Profile surface to the existing loopback-only `Ganglion.WebApi`.

Server endpoint:

```text
GET /api/project/capabilities
```

The endpoint analyzes the current in-memory ProjectSession Project, not the running LocalCore Equipment.

The response envelope includes the current ProjectSession revision plus the canonical/typed capability report.

Rules:

- the endpoint causes no Save, Build, activation, LocalCore command, or file write;
- the browser never parses `.ganglion`;
- a valid unsaved Project revision may be analyzed;
- an invalid working Project returns explicit Project diagnostics and no authoritative usage report;
- a later Project mutation makes a previously displayed report revision-stale until refreshed.

### 17.1 Profile page

M26 adds a read-only `Profile` workspace/page.

The page follows `DESIGN.md`:

- capability inventory uses collection/matrix presentation;
- structural relationships use relationship views;
- quantitative facts use compact counts/tables only when appropriate;
- details are progressively disclosed;
- `NotUsed` is neutral informational state, not warning/error;
- `NotApplicable` and `Undetermined` are explicit;
- no completion gauge, percentage, score, ranking, or celebratory “coverage” visualization;
- Project Profile is visually separate from Live state and MUST NOT imply that a capability has executed.

The existing M24 Analysis page remains the M19 analysis-rule authoring surface. M26 Profile does not replace or redefine it.

## 18. Failure semantics

M26 fails explicitly for:

- unsupported input header/version;
- mixed Project + standalone source set;
- invalid Authoring/Equipment/Project input;
- compile/project validation failure;
- unsupported report/catalog version;
- duplicate catalog capability ID;
- catalog entry with inconsistent applicability/evidence metadata;
- analyzer output violating usage-state invariants;
- noncanonical report serialization state.

Failure does not modify source, ProjectSession, BuildSnapshot, runtime state, deployment files, or logs.

## 19. Version and compatibility impact

M26 introduces only:

```text
CapabilityCatalogVersion = 1
CapabilityUsageReportContractVersion = 1
```

M26 does not change:

- Runtime SemanticVersion `0.4`;
- Runtime snapshot format;
- Authoring language v1/v2 semantics;
- Project Document Format v1;
- compiled artifact schemas 2/3/4;
- Deployment Manifest schema;
- Safety authority;
- recovery/checkpoint contracts;
- ExecutionLog schema 1;
- Analysis Source/Pattern semantics;
- LocalCore contracts;
- M19 verifier independence.

The new CLI command and WebApi endpoint/page are additive presentation/tooling surfaces.

## 20. Future extension seams

M26 deliberately defines only static source/project analysis, but its evidence boundaries permit later independent extensions.

### 20.1 Execution exercise evidence

A later milestone may combine a compatible artifact/profile with immutable `.gnglog` evidence and answer:

```text
Declared
Reachable
Observed in this execution evidence
```

Absence from one log MUST mean only “not observed in the supplied evidence”, never “never executed”.

M26 does not implement this join. M27 promotes the first bounded continuation of this seam under `34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md` and `../M27_ACCEPTANCE.md`, based on `../M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md` and the scope reduction in `../M27_OVERENGINEERING_REVIEW.md`.

### 20.2 Historical comparison

A later milestone may compare compatible reports and show:

- capability state changes;
- entity additions/removals;
- metric deltas;
- relationship deltas.

Such comparison remains descriptive and does not create a quality score.

M26 does not add history storage, database, Git integration, or baseline management.

### 20.3 External dashboards/agents

Canonical JSON is intentionally suitable for read-only external presentation or agent summarization.

M26 does not define an agent protocol, autonomous recommendation loop, automatic source modification, or remote management API.

## 21. Explicit non-scope

M26 does not add:

- completion/quality/maturity percentage;
- “use more features” recommendations;
- automatic refactoring;
- compiler warnings for NotUsed capabilities;
- dead-code claims beyond existing authoritative M7 reachability;
- runtime execution coverage;
- execution-log mining;
- historical storage/diff;
- AI-generated design decisions;
- Job/ProductParameterSet/Alarm/Jog semantics;
- new Procedure semantics;
- real vendor/hardware support;
- remote management;
- owner election/transfer;
- Runtime/Safety/recovery behavior changes.

## 22. Implementation order

1. commit this SDD, ADR, acceptance gate, roadmap promotion, and path ownership;
2. define Capability Catalog v1 and report contracts in `Ganglion.Analysis`;
3. implement explicit catalog validation and applicability/evidence invariants;
4. implement Authoring v1 usage extraction;
5. implement Equipment/Procedure usage extraction;
6. implement Project deployment/analysis usage extraction;
7. derive entity/relationship/metric profile from existing syntax/artifact/M7 evidence;
8. add canonical JSON + deterministic text serialization;
9. add `ganglion capabilities` orchestration;
10. add WebApi typed endpoint and read-only Profile page;
11. add deterministic/catalog/relationship/UI tests;
12. run full M1-M25 regression, cross-run determinism, performance characterization, and closure evidence.

## 23. Stop conditions

Stop implementation and revise this SDD before continuing if M26 requires:

- Runtime/Control/Safety/Hardware/Production to depend on capability analysis;
- browser-side `.ganglion` parsing;
- keyword/regex feature detection instead of canonical models;
- redefining M7 reachability or diagnostics;
- treating generated lowering structures as authored capability usage;
- interpreting zero Procedure references as proof an Operation/Condition is unused;
- deriving runtime exercise claims from static source;
- adding a completion/risk/quality score;
- mutating source/project/runtime state from analysis;
- changing a frozen runtime/recovery/log format merely to support the report.

## 24. Exit

M26 exits only when every item in `docs/M26_ACCEPTANCE.md` passes with full M1-M25 regression green, Cross-run Determinism and Performance Characterization remain green, and final evidence records all report/catalog/API/version impacts explicitly.
