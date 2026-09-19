# M20 Acceptance — Local Named-Pipe Control Surface

**Status:** Pending implementation  
**Owning design:** `docs/SDD/27_LOCAL_NAMED_PIPE_CONTROL.md`

M20 is accepted only when all items below pass.

## Contract and dependency

- **M20-A** — `LocalControlContract.Version == "1"`.
- **M20-B** — `Ganglion.LocalControl` has no Ganglion project dependency.
- **M20-C** — `Ganglion.ControlCli` depends on `Ganglion.LocalControl` but not `Ganglion.LocalHost`.
- **M20-D** — existing `Ganglion.Cli.ToolVersion` and v1 release baseline remain unchanged.

## Protocol

- **M20-E** — request serialize/parse/serialize is byte-identical for valid canonical requests.
- **M20-F** — response serialize/parse/serialize is byte-identical for valid canonical responses.
- **M20-G** — unsupported contract version, malformed JSON, unknown command, and invalid arguments fail without invoking a Ganglion operation.
- **M20-H** — response requestId exactly matches the accepted request requestId.

## Named pipe

- **M20-I** — a local named-pipe client can issue `status` and receive LocalHost health.
- **M20-J** — one connection contains exactly one request/response and subsequent requests use independent connections.
- **M20-K** — sequential accepted requests execute in server acceptance order.
- **M20-L** — client connection failure produces a client-side failure without changing Production state.

## Existing operation mapping

- **M20-M** — `set` + `run` reaches the same existing Virtual Vendor -> Hardware -> Production -> Safety path and does not bypass Safety.
- **M20-N** — `connect` / `disconnect` preserve existing generation/snapshot semantics.
- **M20-O** — `outcome` and `reconcile` preserve existing execution identity, checkpoint, and reconciliation behavior.
- **M20-P** — `stop` and Ctrl+C converge on the same idempotent LocalHost stop behavior.

## Separation

- **M20-Q** — `ganglionctl` can control a running LocalHost without referencing LocalHost implementation types.
- **M20-R** — LocalHost no longer requires stdin command parsing for normal manual operation.
- **M20-S** — protocol request IDs, pipe name, OS timing, PID, username, or machine identity never enter Runtime semantic IDs, canonical artifacts, checkpoints, or immutable execution-log facts.

## Regression

- **M20-T** — full regression suite, CLI deployment smoke, release baseline, Cross-run Determinism, and Performance Characterization remain green with no frozen contract/schema change.
