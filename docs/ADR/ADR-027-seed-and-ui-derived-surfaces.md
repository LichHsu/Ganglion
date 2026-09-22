# ADR-027 — Seed and Operator UI Are Derived Surfaces, Not Semantic Authority

**Status:** Accepted  
**Date:** 2026-09-22  
**Related:** M22, SDD 29, M21 Equipment semantics, M20 LocalControl

## Context

M22 introduces two convenience surfaces that could accidentally become parallel semantic models:

1. Equipment seed data used to generate a runnable pilot project;
2. a local operator UI generated/rendered from Equipment metadata.

If either surface owns semantic truth independently, Ganglion would gain duplicate definitions that can drift from canonical Authoring/artifact/runtime contracts.

## Decision

The Equipment seed is tooling input only.

The operator UI is presentation/control-client state only.

Canonical execution authority remains:

~~~text
Authoring v2 source
 -> Compiler
 -> schema-3 canonical artifact
 -> validated EquipmentDefinition / EquipmentProjection
 -> existing Runtime / Control / Safety
~~~

The generator MUST obtain generated execution identities from explicit compiled EquipmentProjection.

The UI MUST obtain Equipment identity/read data from the active validated artifact through a local read/control boundary and MUST submit commands through Ganglion.LocalControl.

Neither seed nor UI may be interpreted by Runtime as a second Equipment model.

## Consequences

- seed edits require regeneration/recompilation before they can affect execution;
- generated Virtual Vendor bindings cannot be guessed from generated names;
- UI can be replaced without changing equipment semantics;
- CLI and UI operation paths remain behaviorally equivalent at LocalControl;
- a semantic gap discovered by the pilot cannot be patched only in seed/UI; it must return to the owning specification;
- real hardware/deployment remains outside M22.

## Rejected alternatives

### Runtime consumes seed directly

Rejected because it creates a second semantic input/interpretation path.

### UI owns a separate equipment configuration model

Rejected because UI state could drift from the active canonical artifact.

### Reconstruct bindings from naming conventions

Rejected because generated topology/names are not semantic authority and may change while explicit projection remains stable.
