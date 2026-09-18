# ADR-005: Replay Preserves External Operation Order

**Status:** Accepted

## Decision

Deterministic replay records/replays externally invoked simulation operations in order rather than preloading/sorting all inputs.

## Rationale

Generated semantic work consumes deterministic sequences between external operations; changing interleaving can change identities and trace.

## Consequences

Replay journals include Inject and time/run operations, not only a flat spike list.
