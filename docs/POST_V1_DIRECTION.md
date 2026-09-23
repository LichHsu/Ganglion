# Focused Post-v1 Direction

**Status:** Historical focused direction — M17 through M19 are complete; current lifecycle state is owned by `docs/PROJECT_LIFECYCLE.md`.

Ganglion v1.0.0 is frozen at M1-M16. Post-v1 work is intentionally constrained to making the system locally usable with replaceable vendors and independently auditable execution evidence.

## M17

Pluggable vendor adapter contract plus a built-in deterministic Virtual Vendor reference implementation. **M17 is complete and CI-validated.**

Vendor replacement is dependency injection through an explicit contract, not reflection-based dynamic plugin discovery.

## M18

A manually started/stopped local executable that composes Ganglion.Production with one vendor adapter and emits an append-only immutable execution log. **M18 is complete and CI-validated.**

It is not a Windows Service/systemd/container/remote-deployment milestone.

## M19

Offline conformance over frozen evidence with strict execution/verifier separation. **M19 is complete and CI-validated.**

The NCS never loads or knows about `.gngp`. It runs its ordinary `.gngc` and emits the ordinary M18 immutable log with no analysis-pattern configuration.

Separately, an analysis source is compiled against the target `.gngc`:

```text
target.gngc + target.gnga -> target.gngp
```

M19 v1 `.gngp` is self-contained: it embeds the exact canonical target `.gngc`, target identity, and normalized analysis rules.

Only after execution does LogVerifier consume:

```text
immutable execution log
+ compiled analysis pattern (.gngp)
```

The embedded target `.gngc` gives the verifier original static configuration/topology context but is never executed or returned to the NCS.

Integrity, generic Ganglion conformance, and NCS-specific pattern conformance remain separate result classes.

## Deferred

Service managers, remote deployment/management, HA/distributed execution, Studio/UI, dynamic vendor discovery, and certification programs remain outside this focused sequence.


## Lifecycle closure

M17-M19 completed this focused post-v1 sequence. M20, M21, and M22 were later promoted through their own specification/acceptance cycles and are also complete.

The repository is maintenance-by-default after M22. Deferred capabilities are not unfinished M19/M20/M21/M22 work and require a new specification cycle before implementation.

See `docs/PROJECT_LIFECYCLE.md` for the current repository-wide closure and reopening rules.
