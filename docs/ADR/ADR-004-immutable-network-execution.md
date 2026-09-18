# ADR-004: Immutable Network During an Execution

**Status:** Accepted

## Decision

Topology, weights, thresholds, delays, and immutable neuron configuration do not mutate during one execution boundary.

## Rationale

Determinism, replay, validation, and diagnosis require a stable definition.

## Consequences

Configuration changes create a new NetworkVersion/execution boundary. Online learning/live topology mutation is deferred.
