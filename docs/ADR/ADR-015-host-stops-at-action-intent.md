# ADR-015: Runtime Host Stops at ActionIntent

**Status:** Accepted

## Decision

Ganglion.Hosting owns artifact activation, SemanticInput admission, deterministic ReferenceRuntime stepping, ActionIntent projection, lifecycle state, and session checkpoint/restore.

It deliberately stops at ActionIntent.

The hosting project does not own arbitration, Safety Kernel evaluation, IActionExecutor execution, ActionOutcome feedback, or physical hardware.

The mutable ReferenceRuntime instance remains encapsulated rather than being exposed to host callers.

## Rationale

A runtime host is operational infrastructure, not a reason to collapse established semantic/safety boundaries.

Exposing ReferenceRuntime directly would allow callers to bypass SemanticInput contracts.

Embedding Safety Kernel/executor behavior inside the host would couple neural execution to authorization and physical side effects, undermining the explicit M4 safety architecture.

A narrow session also makes deterministic checkpoint/restore and future process hosting easier to reason about.

## Consequences

- Runtime SemanticVersion remains 0.4.
- RuntimeSessionContractVersion begins at 1.
- A higher-level machine host may compose RuntimeSession + arbitration + Safety + executor later, but that composition requires its own design.
- Checkpoints include the generated-spike projection cursor so restore cannot duplicate historical intents.
- No background execution loop is introduced in M10.
