# Project Structure and Path Ownership

**Status:** Normative path map

## Repository structure

```text
/
├─ AGENTS.md
├─ README.md
├─ Ganglion.slnx
├─ Directory.Build.props
├─ docs/
│  ├─ EXECUTION_SEMANTICS.md
│  ├─ SAFETY_BOUNDARY.md
│  ├─ DOMAIN_MODEL.md
│  ├─ TESTING.md
│  ├─ ROADMAP.md
│  ├─ VISION.md
│  ├─ ARCHITECTURE.md
│  ├─ SDD/
│  └─ ADR/
├─ src/
│  ├─ Ganglion.Core/
│  ├─ Ganglion.Equipment/
│  ├─ Ganglion.Runtime/
│  ├─ Ganglion.Circuits/
│  ├─ Ganglion.Simulation/
│  ├─ Ganglion.Adapters/
│  ├─ Ganglion.Safety/
│  ├─ Ganglion.Authoring/
│  ├─ Ganglion.Compiler/
│  ├─ Ganglion.Deployment/
│  ├─ Ganglion.Hosting/
│  ├─ Ganglion.Control/
│  ├─ Ganglion.Recovery/
│  ├─ Ganglion.Hardware/
│  ├─ Ganglion.Production/
│  ├─ Ganglion.Release/
│  ├─ Ganglion.Vendors.Virtual/
│  ├─ Ganglion.LogSchema/
│  ├─ Ganglion.LocalHost/
│  ├─ Ganglion.LocalControl/
│  ├─ Ganglion.LocalCore/
│  ├─ Ganglion.Operator/
│  ├─ Ganglion.ControlCli/
│  ├─ Ganglion.Analysis/
│  ├─ Ganglion.LogVerifier/
│  ├─ Ganglion.Cli/
│  └─ Ganglion.WebApi/
├─ tests/
│  └─ Ganglion.Runtime.Tests/
└─ examples/
```

## Path ownership

| Path | Owns | Must not own |
| --- | --- | --- |
| src/Ganglion.Core | low-level deterministic execution contracts/value types | scheduler, hardware, UI, DB, product/equipment orchestration |
| src/Ganglion.Equipment | canonical immutable Equipment Definition/Role/Observation/Condition/Operation contracts and typed semantic identities | runtime execution, safety, hardware I/O, persistence, IPC, UI |
| src/Ganglion.Runtime | deterministic execution/state plus passive trace/causal projections (`Ganglion.Observability` compatibility namespace) | concrete IO, safety rules |
| src/Ganglion.Circuits | reusable network compositions | privileged scheduler logic |
| src/Ganglion.Simulation | virtual time/replay/closed-loop test composition | production vendor drivers |
| src/Ganglion.Adapters | external boundary contracts/encoding/execution interfaces | neuron internals |
| src/Ganglion.Safety | deterministic authorization | neural learning/runtime mutation |
| src/Ganglion.Authoring | source text, tokens, standalone Authoring v1/v2 syntax, Project Document v1 syntax/sections, spans, deterministic parser diagnostics | runtime execution, hardware, safety decisions |
| src/Ganglion.Compiler | symbol binding, validation, deterministic lowering, artifacts, source maps, canonical hashing | mutable runtime state, safety authorization, UI/hardware |
| src/Ganglion.Cli | command parsing, deterministic source discovery, UTF-8 file I/O, report presentation, Project Document build orchestration/cross-section validation, generated artifact/config writes, M27 offline Project/profile/log reconciliation orchestration | Equipment/Runtime semantic definition, runtime hosting, safety authorization, hardware/network deployment |
| src/Ganglion.WebApi | loopback-only local engineering application host, one ProjectSession, typed HTTP DTOs, explicit save/build orchestration, static multi-page UI, LocalCore Client adapter | Equipment/Runtime/Safety/recovery semantics, direct LocalControl framing, remote management/deployment, browser-side Project parsing |
| src/Ganglion.Deployment | compiled-artifact integrity, compatibility, exact-byte digest, deployment manifest serialization/verification | runtime execution, remote transport, signatures/keys, hardware activation |
| src/Ganglion.Hosting | validated local activation, SemanticInput admission, caller-driven runtime session, intent projection, session checkpoint/restore | safety authorization, executor/hardware, remote transport, background scheduling |
| src/Ganglion.Control | deterministic RuntimeSession -> arbitration -> safety -> synchronous executor or asynchronous dispatcher/outcome lifecycle -> feedback composition, plus M13 recovery state/reconciliation barrier | vendor drivers, remote transport, storage implementation, UI |
| src/Ganglion.Recovery | deterministic lifecycle recovery-checkpoint serialization/deserialization; kept separate to enforce dependency isolation from Safety | safety evaluation, dispatch, hardware/network/storage provider, runtime stepping |
| src/Ganglion.Hardware | vendor-neutral connection/snapshot/frame ingress protocol, reference recoverable action boundary, and the public `Ganglion.Vendors.Abstractions` compatibility namespace | runtime/control/safety, vendor SDK, network protocol, persistence, background polling |
| src/Ganglion.Production | headless production host kernel, deployment activation, recovery orchestration, checkpoint persistence fence, health, graceful stop, deterministic operational limits | compiler/authoring/simulation, vendor SDK, service framework, remote API |
| src/Ganglion.Release | top-level product release compatibility matrix and deterministic release-baseline output | control/runtime semantics, hardware behavior, compilation, deployment mutation |
| src/Ganglion.Vendors.Virtual | deterministic built-in Virtual Vendor signal state, frames, dispatch/outcome/reconciliation reference behavior and explicit fault injection | real hardware I/O, runtime/control/safety, background scheduling, vendor SDK |
| src/Ganglion.LogSchema | immutable execution-log record schema, canonical encoding and hash-chain primitives | runtime/control/production mutation, verifier rules, NCS expected behavior |
| src/Ganglion.LocalHost | thin standalone process carrier for the Ganglion Execution Domain; under M22 it opens Ganglion.LocalCore in Owner mode and owns only executable/file-lifecycle composition | semantic shortcuts, UI logic, alternate execution state, `.gngp`/analysis knowledge, service/remote deployment |
| src/Ganglion.LocalControl | BCL-only local wire contract plus named-pipe transport primitives used internally by the Client path | Runtime/Control/Safety semantics, Owner placement policy, remote transport, semantic identity |
| src/Ganglion.LocalCore | M22 shared process-placement facade; explicit Owner/Client startup mode, authoritative Owner composition over existing Production/Control/Safety/Recovery path, and Client proxy over LocalControl | new Runtime semantics, Safety bypass, UI presentation, remote transport, live ownership transfer |
| src/Ganglion.Operator | local metadata-driven terminal operator presentation and user interaction over Ganglion.LocalCore | Runtime/Hosting/Control/Safety/Hardware/Production semantics, direct IPC framing, semantic authority |
| src/Ganglion.ControlCli | thin `ganglionctl` shell over Ganglion.LocalCore in Client mode | LocalHost internals, Runtime/Control/Safety semantics, duplicated IPC protocol logic |
| src/Ganglion.Analysis | offline read-only engineering analysis: M19 `.gnga` validation/compilation and `.gngp` artifact ownership plus M26 Capability Catalog / Capability Usage Profile analysis and canonical report serialization | runtime execution, log production, verifier result evaluation, source/project mutation, vendor/control/safety/runtime mutation |
| src/Ganglion.LogVerifier | offline immutable-log integrity, universal Ganglion conformance, NCS-specific compiled-pattern evaluation, M27 design-execution evidence reconciliation, and deterministic reports | LocalHost/Production/Runtime/Control/Safety/Hardware/Vendor execution or callbacks |
| tests | executable verification | production semantics not described by specs |
| docs/SDD | system design ownership/boundaries | duplicate canonical runtime rules |
| docs/ADR | durable design decisions | broad requirements/spec replacement |

## Naming

Public namespaces follow project names. Cross-module contracts should live in Core only when they are genuinely shared semantic concepts; do not turn Core into a miscellaneous utility package.

## New project rule

A new project/package requires:
1. clear responsibility not already owned;
2. dependency direction analysis;
3. update to this document;
4. ADR if cross-cutting or long-lived.


## Post-M19 assembly consolidation

To reduce assembly-per-concept overhead without changing public semantics:

- the public `Ganglion.Observability` namespace is compiled into `Ganglion.Runtime`;
- the public `Ganglion.Vendors.Abstractions` namespace is compiled into `Ganglion.Hardware`.

`Ganglion.Recovery` remains a separate assembly because the M13 dependency audit relies on that physical boundary to keep recovery serialization independent of `Ganglion.Safety`. The consolidated namespaces/API surfaces remain unchanged. `Ganglion.Vendors.Abstractions` adds no new dependency to Hardware because the contract already depended on Hardware types. This packaging consolidation does not change runtime semantics, checkpoint bytes, vendor contract version, or other compatibility versions.


## Equipment semantic rule — M21

`Ganglion.Equipment` is above the execution substrate. `Ganglion.Runtime` MUST NOT reference it.

Compiler lowering may consume Equipment contracts and project them onto existing Core/Circuits/Adapters contracts. Hosting/Production may consume immutable compiled projection metadata, but Runtime behavior remains defined only by the existing executable substrate.

Do not move Equipment/Product/Studio concepts into `Ganglion.Core` merely to make them widely referenceable.

## M22 process-placement and operator boundary

M22 adopts the generic `docs/PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md` pattern for the Ganglion **Execution Domain**.

New shared facade:

~~~text
src/Ganglion.LocalCore/
~~~

Startup roles supported by M22:

~~~text
Owner
Client
~~~

`Auto` ownership and live ownership transfer are not part of M22.

Conceptual dependency/placement:

~~~text
Ganglion.Operator --------+
Ganglion.ControlCli ------+--> Ganglion.LocalCore
future Monitor -----------+         |
                                    +-- Owner mode
                                    |     -> existing Production / Control /
                                    |        Safety / Recovery / Vendor path
                                    |
                                    +-- Client mode
                                          -> Ganglion.LocalControl
                                          -> named pipe
                                          -> current Execution Owner
~~~

M22 introduces:

~~~text
src/Ganglion.Operator/
~~~

Ownership:

| Path | Owns | Must not own |
| --- | --- | --- |
| src/Ganglion.LocalCore | process-placement facade, explicit Owner/Client startup choice, Owner hosting composition, Client proxy selection | Runtime semantic rules, Safety policy, UI semantics, remote transport, live handoff |
| src/Ganglion.Operator | local metadata-driven operator presentation and user interaction over Ganglion.LocalCore | Runtime/Hosting/Control/Safety/Hardware/Production semantics, direct IPC framing, semantic authority |

The exact UI framework is not semantic.

Development profile:

~~~text
Ganglion.LocalHost.exe   Owner
Ganglion.Operator.exe    Client
ganglionctl              Client
future Monitor           Client
~~~

Compact deployment profile:

~~~text
Ganglion.Operator.exe    Owner
ganglionctl              Client
future Monitor           Client
~~~

Changing placement MUST NOT change the authoritative execution path or semantic identities.

M22 Equipment Seed parsing/generation remains build/tooling behavior owned by `Ganglion.Cli` plus existing Authoring/Compiler/Deployment APIs unless implementation evidence justifies another project and updates this SDD first.

Generated pilot material belongs under `examples/` (or test fixtures under `tests/`) and is never runtime authority.


## M23 Equipment Project Document boundary

M23 keeps the single-file Project surface above the existing semantic authorities:

~~~text
.ganglion Project Document
    |
    +-- Ganglion.Authoring
    |     Project syntax + deterministic parsing
    |
    +-- Equipment section
    |     existing Authoring v2 -> Ganglion.Compiler
    |
    +-- Deployment section
    |     Ganglion.Cli project-build orchestration
    |     -> existing compiled EquipmentProjection
    |     -> existing local-host/deployment contracts
    |
    +-- Analysis section
          existing M19 Analysis Source v1 projection
          -> Ganglion.Analysis
~~~

`Ganglion.Cli` may validate references between Project sections and orchestrate existing compilers/serializers, but it does not redefine Equipment semantics, Analysis rule semantics, Safety decisions, Runtime behavior, or recovery behavior.

M23 Project build has no dependency on Equipment Pilot Seed input. The M22 seed/generate path remains compatibility/test tooling.


## M24 local web engineering boundary

```text
Browser HTML/JS
      |
      v
Ganglion.WebApi
  |       |
  |       +--> Ganglion.LocalCore Client --> existing Owner
  |
  +--> Ganglion.Authoring Project parse/serialize
  |
  +--> existing M23 GanglionProjectGenerator
```

`Ganglion.WebApi` is an application/presentation host. It may hold editor session state and map typed HTTP DTOs, but it must not become a semantic compiler, Safety authority, Runtime host, direct LocalControl client, or remote deployment plane.

## M26 capability-usage analysis boundary

M26 extends the existing `Ganglion.Analysis` assembly instead of adding another thin analysis project.

Conceptual dependency and ownership:

```text
.ganglion source / Project
      |
      +--> existing Authoring / Compiler / M23 Project validation
      |        |
      |        +--> canonical syntax / artifact / M7 report
      |
      +--> Ganglion.Analysis
               CapabilityCatalog
               CapabilityUsageAnalyzer
               canonical CapabilityUsageReport
                    |
                    +--> Ganglion.Cli presentation
                    +--> Ganglion.WebApi Profile presentation
```

`Ganglion.Analysis` may consume immutable Authoring/Compiler/Deployment/LogSchema contracts needed for offline analysis, but it MUST NOT gain Runtime, Hosting, Control, Safety, Hardware, Production, LocalCore, vendor-mutation, or source/project-mutation authority.

M26 declared/configured capability usage is derived from canonical source/project models. Compiler-generated neurons/synapses/bindings are structural evidence only and MUST NOT be reclassified as user-authored capability usage.

The WebApi Profile is presentation over server-side analysis. Browser code remains unable to parse or serialize `.ganglion`. The Profile describes the current ProjectSession design and is not Live execution evidence.

## M27 design-execution evidence reconciliation boundary

M27 composes existing offline authorities without adding a new evidence assembly.

```text
Ganglion.Cli
  |
  +--> existing M23 Project generator
  +--> existing M26 CapabilityUsageAnalyzer
  +--> Ganglion.LogVerifier
          |
          +--> existing M19 canonical log verification
          +--> exact embedded target artifact
          +--> DesignExecutionReconciler
                  |
                  +--> Observation evidence
                  +--> Operation lifecycle evidence
                  +--> AnalysisRule verification evidence
```

`Ganglion.LogVerifier` remains execution-side independent. It MUST NOT reference or instantiate LocalHost, Production, Hosting, Runtime, Control, Safety, Hardware, Vendors, LocalCore, or Simulation in order to reconcile evidence.

The M27 reconciler MUST share M19 canonical parsed-log/verification authority rather than implement a second parser, hash validator, target checker, or pattern evaluator.

`Ganglion.Cli` may reference `Ganglion.LogVerifier` as an offline tooling dependency to orchestrate `ganglion evidence`. This does not permit runtime execution or activation from the CLI evidence path.

M27 v1 supports direct evidence only for Observation, Operation lifecycle, and AnalysisRule. Procedure-step and Condition-state inference are forbidden until a later specification introduces direct authoritative evidence.
