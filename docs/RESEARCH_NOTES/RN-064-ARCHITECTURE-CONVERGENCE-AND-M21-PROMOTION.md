# RN-064 — Architecture Convergence and M21 Specification Promotion

**Status:** Concluded — architecture slice selected and specification promotion explicitly authorized
**Date:** 2026-09-22
**Research parents:** RFC-001 / 002 / 003 / 005 / 006 / 007 / 008 / 009
**Implementation commitment:** M21 specification cycle authorized; implementation remains gated by committed SDD + Acceptance

## 1. Trigger

RN-063 selected strict no-implementation convergence while research remained the active task.

On 2026-09-22 the user explicitly changed the task from research convergence to architecture convergence and then authorized execution of the selected next step.

This is not evidence that reopens the accepted/deferred RFC conclusions. It is an explicit lifecycle promotion decision: convert accepted research into the smallest owning SDD/Acceptance slice before code changes.

## 2. Architecture decision

The first implementation slice is:

```text
EquipmentRole / Observation / Condition / leaf Operation
    -> canonical Equipment identity
    -> deterministic semantic projection/lowering
    -> existing Network / SensoryBinding / ActionBinding
    -> existing Runtime
    -> ActionIntent
    -> existing Control / Safety / ActionExecution
```

No second execution engine is introduced.

## 3. Key repository mismatch selected for closure

Accepted RFC-003 requires semantic occurrence identity:

```text
ProcedureInstance -> OperationInvocation -> ActionIntent -> ActionExecution
```

Current code has ActionIntent/ActionExecution identity but no OperationInvocation identity.

`CorrelationSequence` is not suitable because RN-024 rejects it as semantic occurrence identity and current Runtime may merge correlation context during fan-in.

M21 therefore selects the minimum identity rule:

```text
OperationInvocationId = deterministic identity from OperationId + admitted root Spike.Sequence
```

The existing Runtime root Spike remains the canonical admitted occurrence identity per RN-009.

## 4. First-slice scope

M21 owns:

- canonical Equipment semantics;
- explicit semantic/executable projection;
- Equipment-first Authoring v2 minimal subset;
- artifact/version identity;
- leaf Operation admission and causal correspondence.

M21 explicitly defers:

- Procedure engine;
- Job/ProductParameterSet runtime orchestration;
- Alarm;
- Studio/Causal Twin UI;
- RFC-004 explorer;
- RFC-010 formal/AI/attestation;
- RFC-011 target/deployment performance work;
- full offline Evidence Bundle/log-schema realization.

## 5. Specification artifacts

The promotion creates:

- `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`
- `docs/M21_ACCEPTANCE.md`
- `docs/ADR/ADR-026-equipment-semantics-above-runtime.md`

Implementation is allowed only after these documents are committed and must remain inside their scope.

## 6. Relationship to RN-063

RN-063 remains historically correct for the research-convergence checkpoint.

RN-064 supersedes only its no-implementation operating mode because the user explicitly authorized the next lifecycle phase. It does not reopen deferred RFC-004/RFC-011 or untriggered RFC-010.

## 7. Conclusion

Architecture convergence is complete for the first implementation slice.

The next valid repository action after the specification commit is M21 implementation in the order defined by SDD 28. Any requirement for Runtime-native Equipment interpretation, Procedure execution, CorrelationSequence overloading, Safety-boundary change, or unplanned checkpoint/log schema change returns the work to specification review.