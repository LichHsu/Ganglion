# ADR-001: Deterministic Logical Time

**Status:** Accepted

## Decision

Semantic execution uses explicit monotonic `NcsTime`; the core runtime does not read wall-clock APIs.

## Rationale

This makes simulation, replay, ordering, timeout behavior, and snapshot recovery reproducible.

## Consequences

Physical timestamps must be mapped at the adapter boundary. Tests use virtual time. Hard real-time precision is not implied by nanosecond representation.
