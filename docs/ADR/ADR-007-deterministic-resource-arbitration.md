# ADR-007: Deterministic Exclusive-Resource Arbitration

**Status:** Accepted

## Decision

M4 uses a minimal exclusive-resource arbiter. Intents are ordered by:

```text
(LogicalTimestamp, Priority, TargetResourceId, ActionIntentId)
```

Lower numeric `Priority` has higher precedence. Equal-priority conflicts are resolved by ordinal `ActionIntentId`. For one resource at one logical timestamp, only the first ordered intent is selected.

## Rationale

Physical-resource access must not depend on arrival order, task scheduling, or last-writer-wins behavior.

## Consequences

Rejected conflicting intents are explicit arbitration results and never reach safety evaluation or the executor. More advanced multi-resource planning requires a future design/ADR and must preserve deterministic ordering.
