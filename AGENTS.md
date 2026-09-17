# Ganglion Agent Instructions

This repository is specification-first. AI coding agents must treat the normative documents as contracts, not suggestions.

## Authority order

When documents disagree, use this precedence:

1. `docs/EXECUTION_SEMANTICS.md`
2. `docs/SAFETY_BOUNDARY.md`
3. `docs/DOMAIN_MODEL.md`
4. `docs/ARCHITECTURE.md`
5. `docs/TESTING.md`
6. `docs/VISION.md`
7. `README.md`

Do not silently change execution semantics in code. If a semantic change is required, change the relevant specification first and make the implementation/test change in the same work item.

## Non-negotiable runtime rules

- Core execution uses logical time only.
- No `DateTime.Now`, `DateTime.UtcNow`, `Thread.Sleep`, or `Task.Delay` inside semantic runtime logic.
- Runtime ordering must not depend on thread scheduling, hash iteration order, object addresses, wall-clock timing, or random GUID generation.
- Runtime-generated IDs and tie-breakers must be deterministic.
- Zero-delay propagation must go through the scheduler; never recurse directly into a target neuron.
- External inputs may enter only through defined adapter/input boundaries.
- Neural outputs are `ActionIntent`; they never directly operate physical hardware.
- Hard safety is outside the neural runtime and cannot be bypassed by neural topology or weights.
- Version 0.1 has no online learning or live topology mutation.

## Implementation approach

Prefer a small single-threaded deterministic reference runtime first. Optimizations are allowed only after equivalence tests prove the observable behavior matches the reference runtime.

Each behavioral change must include deterministic tests. Tests must use virtual logical time and must not sleep.

Do not add runtime special cases for concepts that can be expressed as reusable circuits. Timer, watchdog, latch, debounce, sequence, and ordinary interlock behavior should be compositions of standard primitives unless the specification explicitly says otherwise.

## Scope discipline

Do not introduce UI, databases, distributed execution, ML training, GPU acceleration, hardware drivers, or vendor integration before the core acceptance scenarios are passing.
