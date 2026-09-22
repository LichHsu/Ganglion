# Equipment Usability and Operator Pilot — M22

**Status:** Approved design candidate — documentation-first; implementation NOT started  
**Baseline:** M0-M21 complete  
**Runtime SemanticVersion:** remains `0.4`  
**Acceptance gate:** `docs/M22_ACCEPTANCE.md`  
**Primary pilot:** 3-axis / 3-face stocker, 8×4 slots per face, Virtual Vendor only

## 1. Purpose

M22 validates whether the completed Ganglion architecture can be used as an actual equipment-control product surface without requiring users to understand compiler internals, generated neuron IDs, or named-pipe protocol details.

The milestone is usability/integration work over existing semantics, not a new execution model.

The required progression is:

~~~text
CLI usability
    ->
Equipment seed
    ->
generated real Ganglion project
    ->
unit/integration validation
    ->
Ganglion Analysis + LogVerifier validation
    ->
metadata-driven operator UI
    ->
manual + automated UI/E2E validation
    ->
gap report
~~~

M22 exists to discover real usage gaps. It MUST NOT pre-invent semantic features to avoid discovering those gaps.

## 2. Documentation-first rule

No M22 product code may be implemented until this SDD and `docs/M22_ACCEPTANCE.md` are committed.

Repository documents are the continuity source of truth. Conversation state, generated plans, branch names, and implementation guesses are non-authoritative.

If implementation encounters a semantic, safety, recovery, identity, artifact, or evidence choice not defined by existing normative documents or this SDD, coding MUST stop and the owning specification MUST be updated before proceeding.

Each implementation sequence MUST update the handoff evidence after its acceptance tests pass.

## 3. Scope

M22 adds only the minimum usability surfaces needed for one realistic pure-software equipment pilot.

In scope:

1. existing `ganglion compile` / `verify` automatically route Authoring v1 to the legacy compiler and Authoring v2 to the M21 Equipment compiler;
2. local control exposes leaf Equipment Operation admission without bypassing existing Control/Safety;
3. a deterministic Equipment Pilot Seed v1 tooling format;
4. deterministic generation of a usable Ganglion project from one seed;
5. Virtual Vendor configuration derived from compiled EquipmentProjection rather than hand-entered generated neuron IDs;
6. deterministic stocker pilot configuration and scenarios;
7. ordinary unit/integration/E2E tests;
8. independent `Ganglion.Analysis` + `Ganglion.LogVerifier` validation over frozen pilot evidence;
9. a local operator UI that is generated/rendered from canonical read-only Equipment metadata and sends commands only through `Ganglion.LocalControl`;
10. manual and automated UI/E2E tests;
11. a final evidence-based gap report.

## 4. Explicit non-scope

M22 MUST NOT add or redefine:

- Runtime neuron/spike/scheduler semantics;
- Runtime SemanticVersion;
- Safety authority or Safety bypasses;
- Procedure execution;
- Job/ProductParameterSet runtime state;
- Alarm engine;
- Studio engineering IDE;
- Model Explorer / counterexample search;
- real vendor adapters or hardware/HIL validation;
- service/remote deployment or network management;
- RFC-011 target-specific performance optimization;
- online learning, stochastic firing, adaptive parameters, or live topology mutation;
- a second Equipment interpreter or second execution engine;
- a second semantic source of truth beside canonical Ganglion source/artifacts.

A discovered need for any of these is an M22 stop condition, not permission to implement it.

## 5. Authority and generated-data rule

The Equipment Pilot Seed is tooling input, not runtime semantic authority.

Authority chain:

~~~text
seed
    -> generated Authoring v2 .ganglion
    -> Compiler
    -> canonical schema-3 .gngc
    -> validated EquipmentDefinition / EquipmentProjection
    -> Runtime / Control / Safety
~~~

The seed MUST NOT be loaded by Runtime, Hosting, Control, Safety, Hardware, Production, or LogVerifier as an alternate semantic model.

Generated LocalHost/Virtual Vendor configuration MUST bind to identities obtained from the compiled artifact/projection. It MUST NOT reconstruct generated neuron IDs by string convention.

If seed and compiled artifact disagree, the compiled canonical artifact is authoritative for execution and generation MUST fail rather than approximate.

## 6. CLI completion

### 6.1 Build CLI

Existing commands remain:

~~~text
ganglion compile <input...> --output <file.gngc>
ganglion verify <input...>
~~~

They MUST detect the parsed Authoring language version deterministically before selecting a compiler path.

Routing:

~~~text
language 1
    -> existing legacy Compile()
    -> schema 2

language 2
    -> existing M21 Equipment compilation
    -> schema 3
~~~

Mixed language-version compilation is unsupported in M22 and MUST fail deterministically.

The CLI MUST remain a thin shell over compiler contracts; it MUST NOT duplicate parser/binder/lowering semantics.

M22 adds exactly these seed/generation commands:

~~~text
ganglion seed --equipment <EquipmentName> --output <file.seed.json>
ganglion generate <file.seed.json> --output-dir <directory>
~~~

`seed` writes one deterministic UTF-8 Equipment Pilot Seed v1 template with the supplied Equipment name and empty role/observation/condition/operation collections.

`generate` validates one seed and produces the outputs defined in section 8. It MUST invoke existing Authoring/Compiler/Deployment APIs rather than duplicate their semantics.

### 6.2 Local control Operation command

M22 advances the local-control wire contract to version `2`. Version 1 requests remain accepted with their M20 command set unchanged.

Version 2 adds:

~~~text
operation
describe
~~~

`operation` arguments are exactly:

~~~text
operationId
logicalTimestampNanoseconds
correlationSequence?   // optional context only
~~~

A successful response includes:

~~~text
operationId
operationInvocationId
rootSpikeSequence
~~~

plus the existing health fields.

`describe` accepts no arguments and is read-only. Its exact response DTO/encoding MUST be specified before Sequence 8 implementation if the existing string-map envelope is insufficient; implementation MUST NOT invent a representation ad hoc.

Mapping:

~~~text
LocalControl request
    -> LocalHost
    -> GanglionLocalSession.SubmitOperation
    -> GanglionProductionHost.SubmitOperation
    -> GanglionLifecycleControlSession.SubmitOperation
    -> existing M21 RuntimeSession SubmitOperation
~~~

The command MUST NOT construct ActionIntent directly.

The lifecycle/production path is additive post-v1 composition:

- lifecycle admission is allowed only while Control is Active, never while Reconciling/Faulted/Stopped;
- Production admission is allowed only while ProductionHost is Ready;
- Production MUST persist the ordinary recovery checkpoint after successful admission and before returning success;
- checkpoint persistence failure is fail-stop under the existing Production fault boundary;
- LocalHost records the admitted `SemanticInput(kind=OperationInvocation)` using existing immutable-log record semantics; M22 adds no new ExecutionLog record type;
- OperationInvocationId remains reconstructible from OperationId + admitted root Spike.Sequence and does not add a new recovery store.

These rules are also recorded as M22 addenda in the owning Control/Production/LocalHost SDDs.

## 7. Equipment Pilot Seed v1

The seed is deterministic UTF-8 JSON tooling input intended to describe one reproducible software pilot.

The v1 top-level property set is fixed:

~~~json
{
  "schemaVersion": 1,
  "equipment": {
    "name": "Stocker",
    "roles": [],
    "observations": [],
    "conditions": [],
    "operations": []
  },
  "virtualSignals": [],
  "safety": {
    "policyVersion": "stocker-safety-1",
    "requiredTrueFacts": [],
    "contextVersion": "stocker-context-1",
    "observedAtNanoseconds": 0,
    "validUntilNanoseconds": 9223372036854775807,
    "operatingMode": "Simulation",
    "facts": {}
  },
  "localHost": {
    "connectionGeneration": 1,
    "initialLogicalTimeNanoseconds": 0,
    "maxTimestampStepsPerRun": 4096,
    "controlPipeName": "ganglion-local"
  },
  "analysis": {
    "sourceVersion": 1,
    "profileId": "Stocker.acceptance",
    "rules": []
  }
}
~~~

Element contracts:

~~~text
equipment.roles[]:
    id

equipment.observations[]:
    id
    roleId
    mode                    // "level" | "edge"

equipment.conditions[]:
    id
    sourceObservationId

equipment.operations[]:
    id
    roleId
    intentType
    resource
    payload
    priority

virtualSignals[]:
    observationId
    signalId
    initialValue
    initialQuality          // "Good" | "Unknown" | "Bad"
    initialCorrelationSequence?  // UInt64 or null
~~~

`analysis.rules` uses the existing M19 Analysis Source v1 rule object contract verbatim (`Forbid`, `RequireCount`, `Before`, `EventuallyAfter`, `MaxOpen`). M22 MUST NOT invent a second analysis-rule language. Generated `.gnga` is the canonical source-version/profile/rules projection of this seed section.

Required rules:

- `schemaVersion = 1`;
- IDs are explicit and stable;
- unknown properties are rejected in v1 rather than silently ignored;
- declaration order MUST NOT affect generated semantic/artifact identity;
- no wall-clock values or random identifiers;
- virtual signal entries refer to canonical Observation IDs, not generated neurons;
- every Observation used by the Virtual Vendor has exactly one `virtualSignals` entry in the first pilot;
- safety entries describe only existing Safety facts/policy inputs;
- `localHost.connectionGeneration` is non-zero;
- all logical-time values are explicit signed Int64 nanoseconds;
- unsupported M21 semantics fail generation.

The seed intentionally contains no Procedure, Job, inventory-state machine, retry policy, generated neuron ID, compiled binding ID, artifact hash, or Runtime state.

The first accepted seed represents the real stocker pilot:

~~~text
3 axes
3 faces
8 x 4 storage slots per face
Virtual Vendor
leaf operations only
~~~

The stocker physical inventory/layout may appear as tooling/presentation data, but M22 MUST NOT silently promote slot inventory, Job orchestration, recipe, or motion Procedure into Runtime semantic state.

## 8. Deterministic project generation

Generation from the same normalized seed MUST produce byte-identical generated text/configuration outputs.

The generated pilot directory contains exactly these required files in v1 (additional human documentation is allowed but is not generated identity):

~~~text
<equipment>.ganglion
<equipment>.gngc
<equipment>.gngm
local-host.json
<equipment>.gnga
operator-ui.json
~~~

`operator-ui.json` is a derived presentation descriptor generated from the compiled EquipmentDefinition/EquipmentProjection and bound to the exact ArtifactVersion. It is not semantic authority.

Generation sequence:

~~~text
seed
 -> Authoring v2 source
 -> compile schema 3 artifact
 -> create manifest
 -> read EquipmentProjection
 -> derive Virtual Vendor / LocalHost bindings
 -> emit Analysis Source v1 from seed.analysis
 -> emit artifact-bound operator-ui.json from canonical Equipment metadata
~~~

LocalHost signal configuration MUST be derived from Observation projection fields:

- `SemanticInputBindingId`;
- true source neuron;
- false source neuron;
- unknown-quality source neuron.

A user MUST NOT need to type those generated identities manually.

Generated filenames/paths are deterministic:

~~~text
artifactPath      = <equipment>.gngc
manifestPath      = <equipment>.gngm
checkpointPath    = <equipment>.checkpoint.json
executionLogPath  = <equipment>.gnglog
outcomeFeedback.bindingId = <EquipmentName>::$outcome-feedback
~~~

These path/default values are tooling configuration only and do not enter EquipmentDefinitionVersion, NetworkVersion, ArtifactVersion, Runtime identity, or OperationInvocationId.

## 9. Pilot validation layers

### Layer 1 — generator/unit validation

Validate seed parsing, normalization, deterministic output, compiler routing, projection-based config generation, and invalid-input failures.

### Layer 2 — integration validation

Run generated artifact + manifest + LocalHost configuration + Virtual Vendor through existing Production/Control/Safety paths.

### Layer 3 — pilot scenario validation

Exercise representative stocker observations and leaf operations with explicit logical time, including Safety allow/deny and restart/recovery scenarios already supported by existing contracts.

### Layer 4 — independent evidence validation

Execution produces ordinary immutable `.gnglog` evidence.

Then, independently:

~~~text
generated .gnga + exact .gngc
    -> Ganglion.Analysis
    -> .gngp

frozen .gnglog + .gngp
    -> Ganglion.LogVerifier
    -> deterministic result
~~~

The NCS/LocalHost MUST remain unaware of `.gnga`, `.gngp`, or expected verifier result.

## 10. Operator UI boundary

M22 adds one local operator UI surface. It is not Studio.

The UI MUST depend on `Ganglion.LocalControl` rather than Runtime, Hosting, Control, Safety, Hardware, Production, Compiler, or LocalHost internals.

Conceptual topology:

~~~text
canonical Equipment metadata
       |
       v
LocalHost read-only description
       |
       v
Operator UI
       |
       | LocalControl commands
       v
LocalHost
       -> Production / Control / Safety
~~~

The UI is metadata-driven. It MUST render available Roles / Observations / Conditions / leaf Operations from the generated `operator-ui.json`, which itself is derived from canonical compiled Equipment metadata and bound to the exact ArtifactVersion.

Before enabling mutating controls, the UI MUST compare the descriptor ArtifactVersion with the active LocalHost ArtifactVersion returned through LocalControl status/description. A mismatch disables operation/signal controls and is shown explicitly.

Minimum UI capabilities:

- connection/host status;
- read-only Equipment identity/version;
- Observation display;
- direct Condition display where available;
- leaf Operation controls;
- Safety status/evidence already exposed by local control;
- recent operation/outcome feedback sufficient for pilot operation.

The UI MUST NOT:

- mutate Runtime directly;
- bypass LocalControl;
- synthesize authorization;
- infer missing semantic truth;
- embed generated neuron IDs as user-facing configuration;
- become a second Equipment definition store.

Exact UI framework is an implementation choice unless it creates a new architectural dependency that requires an ADR.

## 11. LocalControl read model

To support generated UI without direct artifact/runtime references, LocalHost MAY expose an additive read-only Equipment description/status response through LocalControl.

Any such response MUST:

- be derived from the active validated artifact and existing host/control evidence;
- preserve canonical Equipment IDs;
- not become runtime authority;
- not expose mutable Runtime internals;
- remain local-machine only under the M20 transport boundary.

M22 uses LocalControl contract version 2 for the new Equipment usability commands while preserving version 1 request behavior unchanged. No implementation may silently add the new commands to version 1.

## 12. UI validation

Two complementary evidence layers are required.

### Automated

Automated E2E tests MUST verify:

- UI-generated Operation commands map to the same LocalControl request as `ganglionctl`;
- rendered controls come from active Equipment metadata;
- Safety-denied operations cannot be dispatched;
- malformed/unavailable state is represented explicitly rather than guessed;
- repeated equivalent pilot runs remain deterministic at semantic/evidence boundaries.

Tests MUST NOT use wall-clock sleeps for semantic assertions.

### Manual

A manual pilot checklist MUST record whether an equipment user can:

- start the generated pilot;
- understand current equipment state;
- invoke a leaf Operation without typing IDs/JSON/CLI syntax;
- observe Safety denial and successful outcome;
- recover/restart the local pilot;
- understand verifier output at the level intended by M22.

Manual findings are usability evidence, not permission to redefine semantics.

## 13. Gap classification

Every discovered pilot gap MUST be classified before a fix is designed:

~~~text
U — usability/presentation
T — tooling/generation
I — integration/binding
S — semantic-model gap
H — hardware/deployment evidence gap
~~~

Handling:

- U/T/I: may remain in M22 if existing semantic/safety contracts are unchanged;
- S: stop implementation and open the appropriate research/specification decision before semantic code;
- H: record evidence need and keep hardware/deployment work deferred.

This classification is the primary mechanism preventing actual-use feedback from silently expanding Ganglion semantics.

## 14. Compatibility and versioning

M22 MUST preserve:

- Runtime SemanticVersion `0.4`;
- frozen M1-M16 v1.0.0 compatibility matrix;
- Authoring v1 / compiled artifact schema 2;
- Authoring v2 / Equipment compiled artifact schema 3;
- snapshot/checkpoint semantics;
- immutable ExecutionLog schema v1;
- existing Safety and recovery authority.

Expected version impacts are limited to additive tooling/local-control/UI contracts. Any artifact, Runtime, Safety, recovery, or log schema change is a stop condition requiring specification revision.

## 15. Implementation order

No sequence may begin until this SDD and M22 Acceptance are committed.

~~~text
1. CLI Authoring v2 routing
2. LocalControl leaf Operation admission
3. Equipment Pilot Seed v1 tooling contract
4. deterministic seed -> Ganglion project generator
5. stocker seed + generated real configuration / Virtual Vendor config
6. unit + integration + deterministic E2E validation
7. Analysis / LogVerifier pilot validation
8. LocalControl read-only Equipment description
9. metadata-driven local operator UI
10. automated + manual UI validation
11. classified pilot gap report
12. final M22 regression / documentation closure
~~~

Each sequence MUST preserve all completed M1-M21 acceptance contracts.

## 16. Stop conditions

Stop M22 implementation and update design first if any task requires:

- new Runtime semantic behavior;
- new Safety authority/bypass;
- Procedure/Job/Alarm runtime state;
- seed interpretation by Runtime or Production;
- reconstruction of semantic ownership from generated names instead of explicit projection;
- mutable UI state becoming semantic authority;
- real hardware/vendor behavior;
- unplanned artifact/checkpoint/log schema change;
- non-deterministic identity or wall-clock semantic decisions.

## 17. Exit

M22 is complete only when every item in `docs/M22_ACCEPTANCE.md` passes and the final gap report distinguishes usability/tooling/integration gaps from semantic/hardware gaps.

M22 completion does not automatically authorize a semantic M23.
