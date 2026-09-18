# ADR-006: Circuits Before Runtime Special Cases

**Status:** Accepted

## Decision

Industrial constructs are expressed as compositions of standard neuron/synapse semantics whenever possible. Familiar names do not grant scheduler privileges.

## Rationale

A small runtime is easier to verify; expressiveness should grow through composition.

## Consequences

Timer/watchdog/debounce/latch/sequence patterns live in Ganglion.Circuits unless an explicit semantic limitation justifies a versioned runtime extension.
