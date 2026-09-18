# ADR-024: Analysis Patterns Are Verifier-Side and Invisible to NCS Execution

**Status:** Accepted

## Decision

A Ganglion NCS never loads or receives an analysis-pattern artifact.

The NCS runs its ordinary validated `.gngc` and emits the ordinary immutable M18 execution log.

A separately prepared `.gngp` is loaded only by the offline LogVerifier after execution.

For M19 v1, `.gngp` is self-contained and embeds the exact canonical target `.gngc` bytes plus their deployment identity and compiled analysis rules.

## Relationship

```text
.gngc -> normal NCS execution -> immutable log

.gngc + analysis source -> .gngp

immutable log + .gngp -> independent static verifier
```

The first two paths are independent during execution.

They meet only in post-run analysis.

## Rationale

If the NCS knows the expected analysis pattern, acceptance risks becoming self-fulfilling instrumentation or a scenario-specific integration test.

Keeping `.gngp` outside the execution makes the NCS and verifier mutual black boxes during the run.

Embedding the target `.gngc` in `.gngp` lets the verifier recover original static configuration/topology without requiring additional runtime configuration or a separate artifact file.

## Consequences

- LocalHost and Production remain pattern-blind.
- M18 log format is not changed to carry expected behavior.
- one frozen log can be re-evaluated with later compatible patterns without rerunning the NCS;
- target identity is proven by comparing `.gngp` target identity with ArtifactActivated log evidence;
- embedded target bytes are supplemental static evidence only and are never used to execute/replay the NCS;
- LogVerifier remains a pure offline consumer.
