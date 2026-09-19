# Ganglion.VendorConformance

Reusable maintenance-time conformance kit for implementations of `IVendorAdapter`.

The product contract remains `IVendorAdapter`. This tool adds a **test-only driver** interface so an adapter package can expose controlled signal mutation and outcome-evidence injection in a simulator, vendor SDK test mode, or bench-hardware environment.

The runner checks six contract groups:

- stable descriptor and canonical immutable-observation bindings;
- disconnected mutation, authoritative connect snapshot, and incremental frame preservation;
- strictly increasing reconnect generations and old-queue isolation;
- direct compatibility with `HardwareSensoryGateway`;
- `DispatchOrRecover` idempotency and Missing reconciliation;
- duplicate/conflicting outcome behavior and canonical reconciliation evidence order.

The executable included here self-validates the built-in Virtual Vendor. A future real vendor package should reference/reuse the runner with its own `IVendorConformanceDriver`; no reflection, dynamic plugin loading, or vendor registry is required.

Passing this kit is necessary evidence for a real adapter pilot, but it does not prove physical timing, network reliability, electrical safety, or vendor-device correctness.
