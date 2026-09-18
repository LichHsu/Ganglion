# M4 Acceptance Contract

**Status:** Complete — validated by CI

This file is a concise implementation gate. Detailed design is owned by `docs/SDD/07_EXTERNAL_BOUNDARIES.md`.

M4 is complete only when deterministic tests prove:

1. startup level reconciliation emits correct semantic input;
2. reconnect reconciliation reconstructs a level changed while disconnected;
3. allowed intent reaches virtual executor and produces correlated completion feedback;
4. denied intent never invokes executor;
5. missing/stale required safety context fails closed;
6. same-time conflicting intents are arbitrated deterministically independent of task/thread order;
7. executor failure returns correlated outcome and can re-enter the network through the sensory/input boundary;
8. repeated closed-loop simulation produces identical semantic output, intent IDs, safety decisions, outcomes, and final runtime snapshot.

M4 does not include real hardware drivers, UI, DB, distributed transport, learning, or certification claims.
