# ADR-003: ActionIntent Before Safety and Actuation

**Status:** Accepted

## Decision

Neural output produces an immutable ActionIntent. Deterministic safety authorization occurs before any executor/physical actuation.

## Rationale

Neural computation expresses desired behavior but is not the hard safety authority.

## Consequences

Runtime code does not call hardware directly. Safety denial is explicit and testable. Certified safety remains outside Ganglion's neural semantics.
