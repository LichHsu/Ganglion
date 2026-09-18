# Focused Post-v1 Direction

**Status:** Planning context only — milestone SDDs remain authoritative once committed.

Ganglion v1.0.0 is frozen at M1-M16. Post-v1 work is intentionally constrained to making the system locally usable with replaceable vendors and independently auditable execution evidence.

## M17

Pluggable vendor adapter contract plus a built-in deterministic Virtual Vendor reference implementation. **M17 is complete and CI-validated.**

Vendor replacement is dependency injection through an explicit contract, not reflection-based dynamic plugin discovery.

## M18

A manually started/stopped local executable that composes Ganglion.Production with one vendor adapter and emits an append-only immutable execution log. **M18 is complete and CI-validated.**

It is not a Windows Service/systemd/container/remote-deployment milestone.

## M19

Offline conformance over frozen evidence.

Each NCS may have a separately versioned analysis-pattern source/artifact. The compiled analysis artifact binds to the intended network/artifact identity and defines application-specific properties such as invariants, forbidden transitions, eventual outcomes, logical-time windows, lifecycle, cardinality/concurrency, correlation, and causality.

The final verifier consumes:

```text
immutable execution log
+ NCS/artifact identity
+ compiled analysis pattern (.gngp)
```

and returns deterministic integrity, generic-conformance, and NCS-specific pattern-conformance findings.

The verifier is never part of the execution under judgment.

## Deferred

Service managers, remote deployment/management, HA/distributed execution, Studio/UI, dynamic vendor discovery, and certification programs remain outside this focused sequence.
