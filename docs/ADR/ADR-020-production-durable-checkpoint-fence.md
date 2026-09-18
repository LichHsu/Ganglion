# ADR-020: Production Operations End at a Durable Checkpoint Fence

**Status:** Accepted

## Decision

Ganglion.Production treats successful caller-visible mutating operations as incomplete until the latest lifecycle recovery checkpoint has been accepted by the configured checkpoint store.

The host therefore persists after accepted hardware input, control execution, reconciliation progress, and action-outcome ingress.

## Rationale

M13 can safely recover stale checkpoints because dispatch is idempotent, but production operation still needs a clear boundary for what state the host reports as committed.

Returning success before persistence would make externally visible host success weaker than its restart state.

A checkpoint fence makes the host's operational contract explicit without changing deterministic runtime semantics.

## Consequences

- checkpoint-store failure is fail-stop;
- Reconciling sessions must be checkpointable;
- no background auto-save loop is required;
- storage durability remains the store implementation/application responsibility;
- external physical exactly-once still depends on M13 recoverable-dispatch semantics.
