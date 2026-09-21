# ADR-026 — Equipment Semantics Are a Compile-Time Layer Above the Existing Runtime

**Status:** Accepted

## Context

Post-M20 research converged on Equipment semantics as the primary engineering surface while preserving Neuron/Spike/Circuit as Ganglion's deterministic execution substrate.

The repository already has a mature Runtime/Control/Safety/recovery chain. Introducing an Equipment-native runtime or separate workflow engine would duplicate execution authority and create semantic drift.

## Decision

Add canonical Equipment semantics above the existing execution substrate.

```text
EquipmentRole / Observation / Condition / Operation
    -> deterministic compiler lowering + explicit semantic projection
    -> existing Network / SensoryBinding / ActionBinding
    -> existing Runtime / Control / Safety
```

`Ganglion.Runtime` will not depend on `Ganglion.Equipment` and will not interpret Equipment objects during execution.

Leaf Operation invocation will enter through the existing SemanticInput admission boundary. Its semantic occurrence identity will be derived from the canonical Operation identity plus the admitted Runtime root `Spike.Sequence`; `CorrelationSequence` remains contextual grouping only.

Canonical Equipment identity/projection is deployment-relevant artifact content. Source maps remain source provenance and are not the authority for Equipment meaning.

## Consequences

- Equipment engineers gain a higher-level semantic surface without replacing the reference runtime.
- Runtime SemanticVersion need not change when only the high-level authoring/artifact layer changes.
- compiled artifact schema must advance when Equipment semantics/projection become canonical content;
- compiler/lowering code becomes the primary architectural integration point;
- generated topology may evolve while canonical Equipment identity remains stable under a declared lowering contract;
- Procedure/Job/Alarm/Studio remain separate later slices and are not pulled into M21.

## Rejected alternatives

### Put Equipment semantics directly into Runtime

Rejected because it creates a second semantic authority and couples product vocabulary to the deterministic substrate.

### Treat SymbolMap/source locations as the Equipment model

Rejected because source provenance does not preserve canonical semantic relations or deployment-bound Equipment identity.

### Use CorrelationSequence as OperationInvocationId

Rejected because correlation is grouping context, can be shared/reused, and current Runtime fan-in semantics may select a representative correlation value. It is not semantic occurrence identity.

### Add Procedure/Job execution together with Equipment semantics

Rejected for M21 under KISS/YAGNI. The first slice proves leaf Operation admission/lowering and preserves extension points without implementing the full research model.

## Related specifications

- `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`
- `docs/M21_ACCEPTANCE.md`
- `docs/RFC/RFC-002-EQUIPMENT-SEMANTIC-MODEL.md`
- `docs/RFC/RFC-003-CONTROL-CONTRACT-MODEL.md`
- `docs/RESEARCH_NOTES/RN-019-MINIMUM-DETERMINISTIC-EQUIPMENT-LOWERING-CONTRACT.md`
- `docs/RESEARCH_NOTES/RN-024-PROCEDURE-OPERATION-AND-OBLIGATION-INSTANCE-IDENTITY.md`