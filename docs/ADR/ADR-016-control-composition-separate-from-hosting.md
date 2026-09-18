# ADR-016: Production Control Composition Is Separate from Runtime Hosting

**Status:** Accepted

## Decision

Create `Ganglion.Control` as a deterministic composition layer above `Ganglion.Hosting`.

Ganglion.Control owns the local orchestration order:

```text
RuntimeSession
 -> ActionIntent batch
 -> arbitration
 -> Safety Kernel
 -> executor
 -> validated ActionOutcome
 -> outcome feedback
 -> RuntimeSession
```

Ganglion.Hosting remains intentionally safety/executor-free.

Ganglion.Control does not own physical drivers and does not add a persistent checkpoint.

## Rationale

Runtime hosting and machine control have different trust boundaries.

Hosting must be usable without actuation and must not provide a path that silently bypasses safety.

The control layer is the first place where side effects may occur, so safety authorization must be explicit immediately before executor invocation.

Keeping physical drivers behind IActionExecutor preserves vendor independence and testability.

Persistent restart semantics cannot be correct without reconciling external/in-flight executor state; therefore a runtime checkpoint alone is not promoted to a control checkpoint.

## Consequences

- Runtime SemanticVersion remains 0.4.
- RuntimeSessionContractVersion remains 1.
- ControlSessionContractVersion begins at 1.
- Safety denial is ordinary deterministic evidence, not a control fault.
- Executor contract violations are fail-stop control faults.
- Future hardware/restart work must address executor reconciliation explicitly.
