# ADR-002: Single Logical Thread as Semantic Oracle

**Status:** Accepted

## Decision

The reference runtime defines behavior as one deterministic logical thread.

## Rationale

Thread scheduling must not become part of control semantics.

## Consequences

Parallel/optimized implementations are allowed only when equivalence tests prove identical observable behavior.
