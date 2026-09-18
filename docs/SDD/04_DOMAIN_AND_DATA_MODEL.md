# Domain and Data Model

**Status:** Normative by reference plus ownership mapping

Canonical conceptual types are owned by `docs/DOMAIN_MODEL.md`.

## Ownership map

| Concept | Owning module | Persistence expectation |
| --- | --- | --- |
| NcsTime | Core | value |
| NeuronId / SynapseId / NetworkVersion | Core | stable definition |
| Spike | Core | trace/snapshot capable |
| NeuronDefinition / SynapseDefinition | Core | immutable network definition |
| NeuronState | Runtime semantic state | snapshot required |
| ScheduledEvent | Runtime internal | snapshot required |
| RuntimeSnapshot | Runtime/Core contract | serializable |
| RuntimeTraceRecord | Runtime/Observability | append-only/read-only |
| SpikeCausalityRecord | Runtime/Observability | diagnostic |
| SemanticInput | Adapters/Core contract (M4) | replayable input |
| ActionIntent | Core/Adapters contract (M4) | semantic output |
| SafetyContextSnapshot | Safety contract (M4) | decision evidence |
| SafetyDecision | Safety contract (M4) | audit/replay evidence |
| ActionOutcome | Adapters contract (M4) | external feedback |
| Network artifact / symbol map | Authoring/compiler (M5) | versioned artifact |

## Identity domains

Definition identity, semantic execution sequence, trace index, action-intent identity, safety-decision identity, and external-adapter identity are separate namespaces.

Observation/diagnostic features MUST NOT consume the runtime semantic sequence allocator.

## State categories

Ganglion distinguishes:
- immutable definition state;
- runtime semantic state;
- external physical state;
- safety context;
- execution-side action state;
- observational/diagnostic projections.

Only runtime semantic state belongs in `RuntimeSnapshot`. External/safety/action-system state must use their own snapshots or recorded evidence and must not be silently folded into neuron state.

## Rich payloads

Spikes remain small deterministic occurrences. Rich industrial data SHOULD be represented by typed boundary contracts or immutable referenced context rather than overloading spike strength with arbitrary domain payload.
