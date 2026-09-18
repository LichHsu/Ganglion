# System Architecture

**Status:** Normative module boundaries

## Logical architecture

```text
                    +----------------------+
external world ---> | Ganglion.Adapters    |
                    | observations/encoding|
                    +----------+-----------+
                               |
                        semantic input
                               v
+----------------+    +--------+---------+    +----------------------+
| Ganglion.      |<---| Ganglion.Runtime |--->| action-intent        |
| Observability  |    | deterministic    |    | projection/gateway   |
+----------------+    +--------+---------+    +----------+-----------+
                               ^                         |
                               |                         v
                    +----------+-----------+    +--------+---------+
                    | Ganglion.Circuits    |    | Ganglion.Safety  |
                    | definitions/builders |    | authorization     |
                    +----------------------+    +--------+---------+
                                                        |
                                                   allowed action
                                                        v
                                               virtual/physical
                                                  executor

Ganglion.Simulation composes Runtime + virtual time + virtual boundaries.
Ganglion.Core owns shared semantic contracts/value types.
```

## Module responsibilities

### Ganglion.Core
Owns stable semantic contracts and value types. MUST NOT depend on runtime, adapters, safety, UI, persistence, transport, or hardware.

### Ganglion.Runtime
Owns deterministic execution: scheduler, neuron state transitions, propagation, sequencing, semantic faults, snapshot state. MUST NOT know concrete hardware or safety policies.

### Ganglion.Circuits
Owns reusable network patterns that compile/expand into standard definitions. MUST NOT receive scheduler privileges.

### Ganglion.Simulation
Owns virtual-time orchestration, replay harnesses, snapshot serialization helpers, and closed-loop virtual test composition.

### Ganglion.Observability
Logical compatibility namespace compiled into the `Ganglion.Runtime` assembly. It owns passive queries/projections over runtime trace, causality, and diagnostics and MUST NOT mutate semantic state or consume semantic sequence numbers. It is not a separate deployment or version boundary.

### Ganglion.Adapters
Owns external observation contracts, sensory encoding, action-boundary bindings, executor contracts, and outcome-to-input adaptation. Vendor-specific implementations should remain separate extensions.

### Ganglion.Safety
Owns deterministic authorization policies and safety decisions. It is not neural and MUST NOT depend on mutable neuron internals.

## Dependency rule

Allowed base direction:

```text
Core
 ^  ^  ^  ^  ^  ^
 |  |  |  |  |  |
Runtime Circuits Simulation Adapters Safety
```

Additional allowed dependencies:
- Simulation MAY depend on Runtime, Adapters, Safety, Circuits, Observability for test composition.
- Adapters MAY depend on Runtime only through public semantic input/output contracts; avoid scheduler internals.
- Safety MAY depend on Core contracts only unless a later ADR explicitly expands this.

Forbidden:
- Core -> any higher module.
- Runtime -> concrete adapters, Safety, UI, DB, transport.
- Safety -> Runtime mutable internals.
- Adapter/executor -> direct neuron-state mutation.

## Topology

The reference topology is in-process and one logical runtime thread. Physical threads/processes may exist around it, but all semantic input must be serialized into deterministic runtime operations before affecting network state.
