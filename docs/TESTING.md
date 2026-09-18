# Testing Strategy

Testing exists primarily to protect execution semantics.

## Test pyramid

### Semantic unit tests
Test value objects, ordering keys, numeric validation, batching, neuron integration, reset policy, refractory behavior, synapse delays, and deterministic sequence allocation.

### Runtime scenario tests
Build small networks and verify complete traces. Scenarios must use virtual logical time and exact expected output.

### Snapshot/replay tests
Run to a checkpoint, snapshot, continue, restore into a fresh runtime, replay the same subsequent operations, and assert identical generated spikes, evaluations, traces, causal records, and final state. Snapshot JSON round-trip must preserve resumability.

### Property/invariant tests
Important invariants include:

- Insertion order does not change same-batch output.
- Observers do not change semantic output.
- Snapshot serialization round-trip preserves execution.
- Snapshot/restore preserves pending positive-delay and temporal-wakeup events.
- Capturing trace or causal explanations does not mutate a runtime snapshot.
- Replaying the same simulation operation journal reproduces semantic sequence identities.
- Logical time never decreases.
- Disabled synapses never contribute.
- Positive-delay delivery never arrives early.
- Zero-delay propagation increments microstep.
- Cycle limits fault deterministically.

## Forbidden testing patterns

Semantic tests must not use:

```text
Thread.Sleep
Task.Delay
DateTime.Now / UtcNow
retry-until-eventually assertions based on wall time
random unrecorded seeds
```

## Golden acceptance scenarios

The minimum release gate for the first runtime is the four scenarios defined in `EXECUTION_SEMANTICS.md`:

1. Accumulation and threshold firing.
2. Heartbeat timeout using virtual time.
3. Same-time excitatory/inhibitory batching independent of insertion order.
4. Zero-delay feedback terminates as `PropagationCycleFault`.

## Determinism regression

For representative networks, tests should serialize a canonical trace representation and compare repeated executions byte-for-byte where practical. If serialization format changes, semantic comparison must still prove event/state equality.

## Performance tests

Performance comes after semantic correctness. Benchmarks must never relax ordering or correctness assertions. Sparse-event throughput, queue size, allocations, and large fan-out networks are useful later, but they are not v0.1 acceptance criteria.


## M16 v1 hardening gate

The v1 release gate adds deterministic operational hardening rather than elapsed-time benchmarks:

- production byte/count/step limits are exact and tested;
- fault injection uses explicit exceptions/evidence, never retry-until-eventually loops;
- crash-window recovery proves external create count remains one;
- soak uses at least 256 explicitly sequenced logical hardware frames;
- two identical soak runs must end with byte-identical recovery checkpoint bytes;
- release compatibility metadata must serialize byte-identically.

These tests MUST NOT introduce Thread.Sleep, Task.Delay, DateTime.Now/UtcNow, or wall-clock pass/fail thresholds.
