# ADR-031 — Procedure Semantic Slice

**Status:** Accepted  
**Date:** 2026-09-27  
**Related:** RFC-003, M21 Equipment Semantic Slice, M25 Procedure Semantic Slice

## Context

Ganglion has canonical Equipment Operations and Conditions, but only leaf Operation admission exists as an executable equipment-facing behavior.

RFC-003 research established a bounded first Procedure model with a strict authority split:

```text
Procedure
    causal progression

Control Contract
    observational verification

Safety
    independent physical authority
```

Future Product/Job semantics from RFC-008 require a real Procedure occurrence to bind to, but introducing Job before Procedure would create product orchestration without an execution-semantic anchor.

## Decision

Promote a bounded Procedure semantic slice before Product/Job implementation.

M25 Procedure is:

- a canonical Equipment-level causal definition;
- instantiated as a deterministic ProcedureInstance occurrence;
- limited to ordered `invoke`, `await`, bounded await, and terminal result;
- lowered into existing Ganglion deterministic execution semantics;
- required to invoke canonical Equipment Operations through the existing ActionIntent -> arbitration -> Safety -> dispatch/recovery path.

M25 does not add a second runtime engine.

Identity is explicit:

```text
ProcedureInstance
-> OperationInvocation
-> ActionIntent
-> ActionExecution
```

`CorrelationSequence` remains context/grouping and is not repurposed as semantic occurrence identity.

## Consequences

- Equipment gains executable multi-step behavior without weakening existing Runtime/Safety boundaries.
- Recovery must preserve enough Procedure occurrence state to prevent duplicate external effects.
- Future Job/ProductParameterSet work can bind to one canonical ProcedureInstance rather than inventing a second workflow engine.
- Branching, parallelism, retry, compensation, cancellation, Job state, Alarm state, Jog semantics, and hardware/deployment scope remain deferred.
- Any implementation need for a second scheduler, wall-clock procedure semantics, or Safety bypass is a stop condition requiring specification revision.
