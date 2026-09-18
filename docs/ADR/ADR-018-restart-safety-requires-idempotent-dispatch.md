# ADR-018: Restart Safety Requires External Intent Idempotency

**Status:** Accepted

## Decision

Ganglion restart recovery requires a recoverable external dispatch boundary keyed by deterministic ActionIntentId.

A persisted checkpoint is not treated as proof that no command was emitted after the checkpoint.

After restore, replayed authorized intents use DispatchOrRecover:

- Created only if no execution for the ActionIntentId exists;
- Existing if the external boundary already owns that intent.

Existing immediately re-enters reconciliation and never emits a second physical command.

## Rationale

There is an unavoidable crash window:

```text
external command accepted
process crashes
local receipt/checkpoint not durably updated
```

No local checkpoint format can prove whether that side effect happened.

Exactly-once physical actuation therefore requires cooperation from the execution boundary: durable idempotency/lookup using a deterministic command identity.

Ganglion already provides deterministic ActionIntentId, so it is the correct idempotency key.

## Consequences

- RecoveryContractVersion begins at 1.
- A vendor adapter without idempotent intent lookup cannot claim restart-safe M13 behavior.
- Recovery remains caller-driven; no background poller is introduced.
- Missing/ambiguous pending execution evidence is fail-closed.
- Durable storage scheduling is deferred to the Production Host milestone.
