# ADR-019: Hardware Data Must Cross an Explicit Connection Epoch

**Status:** Accepted

## Decision

Physical sensory data enters Ganglion through an explicit hardware connection generation with one authoritative snapshot followed by globally sequenced incremental frames.

No hardware callback may be treated as current solely because it arrived later in wall-clock time.

Older generations are ignored, gaps fault, duplicates are explicit, and level state is reconciled before normal delivery.

## Rationale

Industrial transports reconnect, buffer callbacks, duplicate frames, and may deliver stale data after a new connection is already active.

Wall-clock arrival order is not a deterministic or sufficiently safe freshness rule.

A connection generation plus monotonic frame sequence creates a small transport-neutral protocol that vendor adapters can satisfy before observations enter semantic control.

## Consequences

- HardwareIntegrationContractVersion begins at 1.
- Level signals require authoritative reconnect snapshots.
- Edge-only missed events are never fabricated.
- Sequence gaps become explicit faults rather than silent data loss.
- Vendor SDK threads/callbacks remain outside deterministic Ganglion control code.
