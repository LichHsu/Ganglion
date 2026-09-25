# Equipment Project Document v1 — M23

**Status:** Implemented and accepted  
**Date:** 2026-09-25  
**Runtime SemanticVersion:** remains `0.4`  
**Acceptance gate:** `docs/M23_ACCEPTANCE.md`  
**Architecture decision:** `docs/ADR/ADR-029-single-file-equipment-project-document.md`

## 1. Purpose

M23 establishes one `.ganglion` file as the user-facing project document for one Equipment configuration.

The project document is the portable engineering unit that a user can copy, rename, Save As, archive, and move between development, test, and production environments. File names such as `stocker.dev.ganglion`, `stocker.test.ganglion`, and `stocker.prod.ganglion` are ordinary user naming; Ganglion does not assign semantic meaning to those suffixes.

A Project Document contains the user-authored Equipment design plus the current environment's deployment and analysis configuration. Generated artifacts remain rebuildable outputs.

## 2. Scope

M23 adds:

- Ganglion Project Document Format v1, identified by `ganglion project 1;`;
- exactly one required Equipment section using the existing Authoring v2 Equipment grammar;
- one optional deployment section for the currently implemented Virtual Vendor/local-host path;
- one optional analysis section that maps exactly onto the existing M19 Analysis Source v1 rule model;
- deterministic cross-section validation;
- deterministic export/build of the existing `.gngc`, `.gngm`, `local-host.json`, `operator-ui.json`, `.gnga`, and `.gngp` outputs when their source sections are present;
- a CLI project-build entry point;
- compatibility with existing `ganglion 1;`, `ganglion 2;`, and standalone `.gnga` inputs.

M23 changes no Runtime execution semantics, Safety authority, recovery semantics, artifact execution semantics, or hardware/vendor claims.

## 3. Project mental model

The user-facing identity is:

```text
one .ganglion file
    =
one complete Equipment project/configuration snapshot
```

Environment promotion is ordinary file handling:

```text
stocker.dev.ganglion
    -> Save As / copy / rename
stocker.test.ganglion
    -> Save As / copy / rename
stocker.prod.ganglion
```

The files are independent snapshots. Ganglion does not introduce environment inheritance, overlays, profiles, or automatic synchronization.

## 4. Document header and section order

Project Document v1 begins with:

```text
ganglion project 1;
```

The permitted top-level order is:

```text
ganglion project 1;

equipment <name> { ... }

deployment { ... }   // optional

analysis 1 "<profileId>" { ... }   // optional
```

`equipment` is required exactly once. `deployment` and `analysis` are each optional and may appear at most once.

Unknown or duplicate top-level sections fail parsing.

## 5. Equipment section

The Equipment section reuses Authoring Language v2 semantics without defining a second Equipment model.

Example:

```text
equipment Stocker {
    role XAxis;
    observation level XAxisReady on XAxis;
    condition XAxisReadyCondition from XAxisReady;

    operation MoveX on XAxis
        intent "MoveAxis"
        resource "XAxis"
        payload "PilotMove"
        priority 0;
}
```

The Project parser MUST validate this section through the existing Authoring v2 parser/compiler path.

For semantically identical Equipment content, Project containment MUST NOT change `EquipmentDefinition`, `EquipmentDefinitionVersion`, `NetworkVersion`, Operation identities, or runtime behavior.

Source provenance may identify the containing Project Document and therefore is not required to be byte-identical to a separately authored standalone v2 source file.

## 6. Deployment section

M23 deployment is intentionally bounded to the currently implemented local Virtual Vendor composition.

Conceptual grammar:

```text
deployment {
    vendor "virtual";

    observation XAxisReady -> "x-axis-ready" {
        initial true;
        quality Good;
        // optional:
        correlation 12;
    }

    safety "stocker-safety-1" {
        require "EmergencyStopHealthy";
        require "PermitMotion";

        context "stocker-context-1" {
            observed_at 0;
            valid_until 9223372036854775807;
            mode "Simulation";

            fact "EmergencyStopHealthy" true;
            fact "PermitMotion" true;
        }
    }

    local {
        connection_generation 1;
        initial_logical_time 0;
        max_steps 4096;
        pipe "ganglion-local";
    }
}
```

### 6.1 Vendor

M23 accepts `vendor "virtual";`, matching the existing `VendorAdapterDescriptor.AdapterId == "virtual"` contract.

A different adapter ID fails project validation in M23. Supporting a real vendor remains a separate hardware/deployment work item.

### 6.2 Observation deployment binding

Each deployment observation entry binds one declared Equipment Observation to one `HardwareSignalId`.

The compiler-owned `SemanticInputBindingId`, sensory mode, and generated neuron IDs are resolved from the compiled Equipment projection. They are not user-authored Project fields.

When a deployment section exists, every Equipment Observation MUST have exactly one deployment binding and every HardwareSignalId MUST be unique.

For Virtual Vendor execution, each binding also carries its explicit startup value, quality, and optional correlation sequence. These are environment-specific startup configuration, not Equipment semantic identity.

### 6.3 Safety

The project stores the existing Safety policy plus the explicit startup `SafetyContextSnapshot` required by the current local composition.

The Project format does not reinterpret Safety facts. Safety evaluation remains owned by the existing Safety Kernel and remains fail-closed.

### 6.4 Local composition

The local block stores the existing local composition inputs:

- connection generation;
- initial logical time;
- max timestamp steps per run;
- LocalControl pipe name.

Artifact, manifest, checkpoint, execution-log, generated binding, and generated neuron paths/IDs are derived during export and are not user-authored project data.

## 7. Analysis section

The Analysis section is a textual projection of the existing M19 Analysis Source v1 model. It MUST NOT define new verifier semantics.

Conceptual grammar:

```text
analysis 1 "Stocker.acceptance" {
    rule "no-faults" Forbid {
        match FaultRaised { }
    }

    rule "one-dispatch" RequireCount {
        match ActionDispatched { }
        minimum 1;
        maximum_count 1;
    }
}
```

Supported rule kinds are exactly the existing M19 kinds:

```text
Forbid
RequireCount
Before
EventuallyAfter
MaxOpen
```

Supported match clauses map directly to `AnalysisRule`:

```text
match
prerequisite
target
trigger
begin
end
```

A match may contain zero or more attributes:

```text
match ActionDispatched {
    attribute "resource" "XAxis";
}
```

Optional scalar/list clauses map directly to the existing model:

```text
correlate_by "key1", "key2";
minimum 1;
maximum_count 1;
max_logical_nanoseconds 1000;
maximum_open 1;
```

Project build serializes the section to canonical Analysis Source v1 JSON and invokes the existing `Ganglion.Analysis` compiler against the exact generated `.gngc`.

## 8. Project parser ownership

`Ganglion.Authoring` owns textual Project parsing because it already owns source text, spans, lexical rules, syntax trees, and deterministic diagnostics.

The parser model is conceptually:

```text
GanglionProjectSyntax
  ProjectFormatVersion
  Equipment
  Deployment?
  Analysis?
  Diagnostics
```

The Equipment body MUST be validated through the existing Authoring v2 parser rather than implementing a divergent Equipment grammar.

## 9. Build/export contract

M23 adds a project build operation:

```text
ganglion project-build <file.ganglion> --output-dir <directory>
```

The output directory MUST already exist.

For Equipment `Stocker`, the build emits:

```text
Stocker.gngc
Stocker.gngm
operator-ui.json
```

When deployment is present:

```text
local-host.json
```

When analysis is present:

```text
Stocker.gnga
Stocker.gngp
```

Generated names derive from the Equipment name, not from source filename suffixes.

Project validation and all required compilation MUST succeed before any output file is written.

Deleting all generated outputs and rebuilding the same Project Document with the same toolchain MUST reproduce byte-identical generated outputs.

## 10. Seed boundary

M22 Equipment Pilot Seed remains test/demo fixture input. It is not the Project Document source of truth.

M23 Project parsing/building MUST NOT require Seed input.

Existing seed/generate commands remain compatibility tooling for M22 tests and examples.

## 11. Identity and compatibility

M23 does not change:

- Runtime SemanticVersion `0.4`;
- Equipment Authoring Language v2 semantic meaning;
- compiled Equipment artifact schema 3;
- Deployment Manifest schema 1;
- Analysis Source v1 semantics;
- Analysis Pattern Artifact schema 1;
- snapshot/checkpoint/log schema;
- Safety or recovery authority.

Deployment/startup configuration changes do not redefine `EquipmentDefinitionVersion`. They may change generated deployment/local configuration bytes.

Legacy `ganglion 1;` and `ganglion 2;` source routing remains unchanged.

## 12. Determinism and failure

Project parsing, validation, generated source serialization, and output ordering MUST be ordinal and culture/time independent.

Invalid project input MUST fail before writing any output.

Validation includes:

- unsupported ProjectFormatVersion;
- missing/duplicate/unknown top-level sections;
- invalid Equipment v2 content;
- unsupported vendor adapter;
- missing/duplicate/unknown observation deployment bindings;
- duplicate HardwareSignalId;
- invalid Virtual Vendor startup quality/correlation;
- invalid Safety policy/context;
- invalid local composition values;
- invalid Analysis Source v1 projection;
- cross-section references to unknown Equipment subjects.

## 13. Safety/recovery impact

M23 introduces no new actuation path. Generated local configuration still composes the existing:

```text
Equipment -> Runtime -> ActionIntent -> Arbitration -> Safety -> Dispatch
```

Safety policy/context data loaded from a Project Document receives no authority beyond the existing `SafetyPolicy` / `SafetyContextSnapshot` contracts.

Recovery checkpoint and execution log remain runtime outputs and are never embedded into the Project Document.

## 14. Implementation order

1. commit this SDD, acceptance gate, and ADR;
2. add Project syntax/parser and deterministic diagnostics;
3. add deployment/analysis projection validation;
4. refactor project generation so Seed becomes only an input adapter, not project authority;
5. add `project-build` CLI;
6. add Stocker Project fixture equivalent to the current M22 pilot;
7. prove deterministic rebuild and M22 behavioral compatibility;
8. run full regression, determinism, performance characterization, and documentation closure.

## 15. Exit

M23 is implementation-complete. Every item in `docs/M23_ACCEPTANCE.md` passes; final evidence is recorded in `docs/M23_FINAL_ACCEPTANCE_EVIDENCE.md`. Runtime SemanticVersion remains `0.4`, and Safety/recovery authority is unchanged.
