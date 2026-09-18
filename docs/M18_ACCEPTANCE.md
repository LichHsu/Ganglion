# M18 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/25_LOCAL_EXECUTABLE_AND_IMMUTABLE_LOG.md`

## M18-A — Canonical record round trip

Create one ExecutionLogRecord with unsorted attribute input.

Canonical serialization MUST use fixed property order, ordinal attribute order, no BOM/newline, and parse -> serialize byte identity.

## M18-B — Hash chain is deterministic

Build the same record sequence twice.

All RecordHash values and final root hash MUST be byte-identical.

## M18-C — Chain mutation is detectable

Change one historical record body while keeping later stored hashes unchanged.

Independent hash recomputation utilities MUST show the stored chain is inconsistent.

M18 does not need to produce the final user-facing verifier report; it must make verification possible.

## M18-D — Append-only writer refuses overwrite

Creating a writer for an existing log path MUST fail rather than truncate/replace it.

## M18-E — Writer sequence advances only after successful append

A failed append MUST NOT advance in-memory sequence/root state.

A successful next append uses the expected contiguous sequence.

## M18-F — Local Start records activation facts

Fresh local session Start MUST produce SessionStarted, ArtifactActivated, and durable CheckpointCommitted evidence without vendor dispatch.

## M18-G — Vendor snapshot facts are passive

Connect Virtual Vendor and apply its snapshot through Production.

Log MUST contain VendorConnected, HardwareSnapshotAccepted, produced SemanticInputAccepted facts, and checkpoint evidence while preserving normal Production results.

## M18-H — Incremental vendor frame facts are passive

One Virtual Vendor signal mutation followed by DrainVendorFrames MUST record the accepted hardware frame and semantic input exactly once.

## M18-I — Runtime/control evidence is complete

A run that creates an allowed action MUST record runtime advancement, generated spike/action intent, arbitration decision, safety decision, and action dispatch evidence with stable IDs matching the returned Production/Virtual Vendor evidence.

## M18-J — Denied action is not logged as dispatched

A Safety-denied action may record ActionIntentProduced/ArbitrationDecision/SafetyDecision but MUST NOT record ActionDispatched.

## M18-K — Outcome/feedback facts are idempotent

Accepted external outcome MUST produce one ActionOutcomeAccepted and configured FeedbackInputAccepted.

Exact duplicate outcome submission MUST NOT append a second ActionOutcomeAccepted.

## M18-L — Recovery evidence is recorded without hidden polling

Explicit Reconcile MUST record returned accepted outcomes/feedback and one ReconciliationCompleted status. No reconcile record appears without a caller Reconcile operation.

## M18-M — Checkpoint evidence follows persistence fence

For each successful local mutation that M15 defines as durably committed, CheckpointCommitted MUST contain the exact SHA-256 of current checkpoint bytes.

## M18-N — Fault evidence is stable

A hardware/control/persistence fault MUST append FaultRaised with stable host/control/hardware fault identity and MUST NOT fabricate later normal action facts.

## M18-O — Graceful stop is terminal in the log

Stop/quit/Ctrl+C path MUST produce one SessionStopped final normal record and no later append through the closed local session.

Repeated Stop MUST not duplicate SessionStopped.

## M18-P — Identical operation sequence produces byte-identical log

Two clean local sessions with identical artifact/vendor/safety/manual operation sequence and separate output paths MUST produce byte-identical execution-log bytes.

## M18-Q — Logging has no semantic observer effect

Run one sequence through GanglionLocalSession and an equivalent direct Production/Vendor composition.

Production state, dispatcher execution identity/count, logical time, and accepted outcome evidence MUST match.

## M18-R — No verifier/pattern dependency

Ganglion.LogSchema and Ganglion.LocalHost MUST NOT reference a LogVerifier, PatternCompiler, analysis-pattern artifact, or application PASS/FAIL expectation.

## M18-S — Local-only executable boundary

The executable must support manual start/stop with Virtual Vendor and contain no ASP.NET/server listener, Windows Service/systemd framework, remote deployment, background polling loop, or dynamic plugin discovery.

## M18-T — Version/regression gate

ExecutionLogSchemaVersion and LocalHostContractVersion MUST be 1.

VendorAdapterContractVersion remains 1; frozen Ganglion v1.0.0 versions remain unchanged.

M1-M17 tests, CLI deployment smoke, and release-baseline smoke remain green.

## Exit criteria

M18 is complete only when M18-A through M18-T pass, full CI is green, and the repository clearly separates immutable fact production from future M19 static conformance verification.
