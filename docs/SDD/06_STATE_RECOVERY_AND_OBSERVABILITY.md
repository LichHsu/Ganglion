# State Recovery and Observability

**Status:** Normative as-built design for M3

## Runtime checkpoint

A RuntimeSnapshot captures sufficient semantic state to resume execution exactly:
- semantic version;
- network version;
- logical time/microstep;
- deterministic counters;
- neuron states;
- pending scheduler events and their original sequence identities;
- temporal generations;
- causal provenance needed by pending/future firing;
- diagnostic continuity required by the reference runtime.

A snapshot is not a physical-machine snapshot.

## Restore

Restore MUST reject incompatible semantic/network versions. A valid restore followed by identical subsequent operations MUST produce identical semantic output.

The v0.3 reference runtime creates restart snapshots only from healthy executions.

## Replay

Replay preserves external simulation operation order, including the interleaving of:
- Inject;
- AdvanceTo / AdvanceBy;
- RunUntilIdle.

Inputs must not be globally preloaded if doing so changes sequence allocation or interleaving.

## Trace

Trace is passive. It has a diagnostic identity domain separate from semantic event/spike sequence numbers. Capturing, reading, serializing, or explaining trace MUST NOT change a RuntimeSnapshot.

## Causality

Generated spikes retain a deterministic primary cause and may retain multiple diagnostic contributors. Accumulated potential provenance must survive until the firing/reset that consumes it.

## Physical restart

Production restart requires a later integration procedure:
1. restore or start semantic runtime;
2. obtain authoritative external state;
3. reconcile level-based sensory sources;
4. refresh safety context;
5. only then allow controlled action processing.

Runtime restore alone MUST NOT imply that the physical machine has been restored to the same state.
