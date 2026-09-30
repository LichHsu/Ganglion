# ADR-034 — Product Activation Context

**Status:** Accepted
**Date:** 2026-09-29
**Related:** RFC-008, M25 Procedure Semantic Slice, M28 Product Activation Context

## Context

M25 established deterministic ProcedureDefinition / ProcedureInstance semantics and restart-safe progression. RFC-008 research established a product boundary where ProductParameterSet and JobExecution are immutable product/evidence context around one top-level Procedure, not a second workflow engine.

Without an explicit Job activation boundary, future product/recipe work could accidentally make mutable UI/database state normative control state or bypass existing Procedure/Safety/recovery authority.

## Decision

Promote a bounded Product Activation Context before broader Product Engineering features.

M28 defines:
- immutable ProductParameterSet identity and scalar bindings;
- deterministic JobExecutionId;
- immutable JobActivationContext;
- one Active JobExecution owning exactly one top-level ProcedureInstance;
- Job terminal state derived from the owned Procedure terminal state;
- restart preservation of Job/parameter/Procedure occurrence identity.

SDD 35 sections 4 and 6–11 own the admission decisions: I1-declared I4 schema validation and content-addressed parameter identity; a single checkpointed PrepareJob occurrence allocator; and reciprocal Job/Procedure ownership committed in the shared production activation fence. The acceptance contract verifies these rules without introducing a second execution engine.

M28 does not add parameter substitution into Operation payloads, a queue, scheduler, database, Alarm engine, commissioning workflow, Jog, remote management, or hardware scope.

## Consequences

- Product/recipe context gains deterministic semantic admission without becoming Runtime state.
- Mutable P0/P1 product state remains outside NCS semantics until explicit admission.
- ProductParameterSet is I4 Job context and remains distinct from I2 machine semantic configuration.
- Job remains a context/evidence boundary over M25 Procedure; causal step execution remains owned by Procedure/Runtime.
- Recovery must preserve historical admitted Job context rather than re-read current recipe/UI state.
- Future parameter consumption semantics require a separate promoted specification.
