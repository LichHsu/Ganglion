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
│  ├─ Ganglion.ControlCli/
│  ├─ Ganglion.Analysis/
│  ├─ Ganglion.LogVerifier/
│  └─ Ganglion.Cli/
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
| src/Ganglion.Authoring | source text, tokens, syntax trees, spans, parser diagnostics | runtime execution, hardware, safety decisions |
| src/Ganglion.Compiler | symbol binding, validation, deterministic lowering, artifacts, source maps, canonical hashing | mutable runtime state, safety authorization, UI/hardware |
| src/Ganglion.Cli | command parsing, deterministic source discovery, UTF-8 file I/O, report presentation, build artifact writes | parsing/lowering semantics, runtime hosting, safety, hardware/network deployment |
| src/Ganglion.Deployment | compiled-artifact integrity, compatibility, exact-byte digest, deployment manifest serialization/verification | runtime execution, remote transport, signatures/keys, hardware activation |
| src/Ganglion.Hosting | validated local activation, SemanticInput admission, caller-driven runtime session, intent projection, session checkpoint/restore | safety authorization, executor/hardware, remote transport, background scheduling |
| src/Ganglion.Control | deterministic RuntimeSession -> arbitration -> safety -> synchronous executor or asynchronous dispatcher/outcome lifecycle -> feedback composition, plus M13 recovery state/reconciliation barrier | vendor drivers, remote transport, storage implementation, UI |
| src/Ganglion.Recovery | deterministic lifecycle recovery-checkpoint serialization/deserialization; kept separate to enforce dependency isolation from Safety | safety evaluation, dispatch, hardware/network/storage provider, runtime stepping |
| src/Ganglion.Hardware | vendor-neutral connection/snapshot/frame ingress protocol, reference recoverable action boundary, and the public `Ganglion.Vendors.Abstractions` compatibility namespace | runtime/control/safety, vendor SDK, network protocol, persistence, background polling |
| src/Ganglion.Production | headless production host kernel, deployment activation, recovery orchestration, checkpoint persistence fence, health, graceful stop, deterministic operational limits | compiler/authoring/simulation, vendor SDK, service framework, remote API |
| src/Ganglion.Release | top-level product release compatibility matrix and deterministic release-baseline output | control/runtime semantics, hardware behavior, compilation, deployment mutation |
| src/Ganglion.Vendors.Virtual | deterministic built-in Virtual Vendor signal state, frames, dispatch/outcome/reconciliation reference behavior and explicit fault injection | real hardware I/O, runtime/control/safety, background scheduling, vendor SDK |
| src/Ganglion.LogSchema | immutable execution-log record schema, canonical encoding and hash-chain primitives | runtime/control/production mutation, verifier rules, NCS expected behavior |
| src/Ganglion.LocalHost | manually operated local executable/session composition, Vendor+Production orchestration, projection of returned Control evidence, and immutable fact logging | control-semantic ownership/bypass, `.gngp`/analysis knowledge, service/remote deployment, dynamic plugin discovery |
| src/Ganglion.LocalControl | BCL-only local request/response contract plus named-pipe client/server transport primitives | Runtime/Control/Safety semantics, remote transport, semantic identity |
| src/Ganglion.ControlCli | thin `ganglionctl` command shell over Ganglion.LocalControl | LocalHost internals, Runtime/Control/Safety semantics |
| src/Ganglion.Analysis | offline `.gnga` validation/compilation, exact target `.gngc` embedding/identity binding, canonical `.gngp` serialization and PatternArtifactVersion | runtime execution, log production, verifier result evaluation, vendor/control mutation |
| src/Ganglion.LogVerifier | offline immutable-log integrity, universal Ganglion conformance, NCS-specific compiled-pattern evaluation and deterministic reports | LocalHost/Production/Runtime/Control/Safety/Hardware/Vendor execution or callbacks |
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

## M22 planned project boundary

M22 may introduce one local operator application project:

~~~text
src/Ganglion.Operator/
~~~

Ownership:

| Path | Owns | Must not own |
| --- | --- | --- |
| src/Ganglion.Operator | local metadata-driven operator presentation and user command composition over `Ganglion.LocalControl` | Runtime/Hosting/Control/Safety/Hardware/Production semantics, direct artifact mutation, semantic authority, remote management |

Dependency rule:

~~~text
Ganglion.Operator
    -> Ganglion.LocalControl
    -> BCL / selected UI framework only
~~~

The exact UI framework is not semantic. Any framework dependency must remain above LocalControl and must not introduce a reverse dependency into Ganglion execution assemblies.

M22 Equipment Seed parsing/generation remains build/tooling behavior owned by `Ganglion.Cli` plus existing Authoring/Compiler/Deployment APIs unless implementation evidence justifies a separate project and updates this SDD first.

Generated pilot material belongs under `examples/` (or test fixtures under `tests/`) and is never a runtime authority.
