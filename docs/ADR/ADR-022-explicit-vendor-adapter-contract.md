# ADR-022: Vendor Replaceability Uses an Explicit Adapter Contract

**Status:** Accepted

## Decision

Vendor replaceability is implemented through ordinary dependency injection of `IVendorAdapter`.

The interface composes existing M14 sensory frames/bindings and M13 `IRecoverableActionDispatcher` semantics.

Ganglion does not introduce reflection-based plugin discovery, dynamic assembly loading, or vendor-specific types into Hardware/Production.

A built-in Virtual Vendor is the first complete reference implementation.

## Rationale

Replaceability requires a stable semantic boundary, not necessarily a runtime plugin framework.

Keeping adapter selection outside the control kernel preserves dependency direction and lets a small local host choose one adapter explicitly.

The Virtual Vendor then provides an executable oracle for what later real vendor packages must preserve.

## Consequences

- `Ganglion.Vendors.Abstractions` owns the post-v1 adapter contract.
- `Ganglion.Vendors.Virtual` is production-side reference integration code, not a test mock.
- M14/M13 remain authoritative for frame and restart-safe action semantics.
- M18 may choose/configure an adapter locally without changing Production.
- Dynamic discovery/loading is deferred.
