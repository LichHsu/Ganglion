# Execution Model

**Status:** Normative by reference

The canonical runtime semantics are owned by `docs/EXECUTION_SEMANTICS.md`. This document defines architectural consequences and MUST NOT redefine scheduler behavior.

## Architectural consequences

The reference runtime MUST:
- use logical time only for semantic decisions;
- use deterministic identities/tie-breakers;
- batch same-time deliveries according to the canonical scheduler key;
- route zero-delay propagation through microsteps;
- protect zero-delay feedback with deterministic limits;
- preserve future scheduled work in snapshots;
- produce identical semantic output after valid restore/replay;
- remain correct on a single logical thread.

## Semantic boundary

The runtime understands:
- network definitions;
- neuron definitions/state;
- synapses;
- spikes;
- scheduled semantic events;
- logical time;
- runtime faults;
- deterministic snapshot state.

The runtime does not understand:
- hardware protocols;
- physical IO addresses;
- user-interface state;
- database entities;
- certified safety meaning;
- vendor motion APIs;
- network transports.

## Extensions

New neuron behavior requires a versioned semantic definition. A familiar industrial concept such as timer, watchdog, debounce, latch, sequence, or interlock SHOULD first be implemented as a circuit/profile composition before any scheduler extension is considered.

## Performance

The single-threaded reference runtime is the semantic oracle. Optimized runtimes MAY batch/vectorize/parallelize internally only after equivalence tests prove identical observable behavior for the same semantic version.
