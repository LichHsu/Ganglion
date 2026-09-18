# ADR-010: M5 Uses an Explicit Declarative Graph DSL

**Status:** Accepted

## Decision

Ganglion Authoring Language v1 exposes explicit graph/control constructs:

- pulse and Boolean sensory inputs;
- accumulator neurons;
- explicit weighted/delayed connections;
- timeout/watchdog/debounce/latch/sequence standard circuits;
- action bindings.

It does not initially expose ambiguous high-level Boolean/procedural rules such as:

```text
when A and B unless C then Action
```

## Rationale

Such syntax is only safe when persistence, temporal window, edge/level, reset, and concurrency semantics are defined precisely.

M1-M4 already provide deterministic primitives. M5 v1 should make those primitives authorable without inventing hidden execution behavior.

## Consequences

The first compiler is mechanically explainable: every construct has a specified lowering.

Higher-level industrial syntax may be added later as compiler sugar with its own exact lowering specification and acceptance tests, without changing runtime semantics.
