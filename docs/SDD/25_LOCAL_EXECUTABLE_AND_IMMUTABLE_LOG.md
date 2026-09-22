# Local Executable Host and Immutable Execution Log — M18

**Status:** Implemented normative design — M18 Complete  
**Ganglion v1.0.0 baseline:** unchanged  
**VendorAdapterContractVersion:** remains 1  
**ExecutionLogSchemaVersion:** 1  
**LocalHostContractVersion:** 1  
**Acceptance gate:** `docs/M18_ACCEPTANCE.md`

## 1. Purpose

M18 makes Ganglion locally runnable without introducing a deployment/service platform.

It adds:

- a manually started/stopped local executable;
- explicit composition of Ganglion.Production with one M17 vendor adapter;
- an append-only immutable execution log that records facts produced by normal execution;
- no verifier or expected analysis pattern inside the running process.

The governing evidence rule is:

```text
execution produces facts
verification happens later
the verifier never participates in the execution it judges
```

M19 owns static verification and NCS-specific analysis patterns.

## 2. Projects

M18 introduces:

```text
src/Ganglion.LogSchema/
src/Ganglion.LocalHost/
```

Dependency direction:

```text
Ganglion.LogSchema
  -> no Ganglion semantic/runtime/control project

Ganglion.LocalHost
  -> Ganglion.Core
  -> Ganglion.Adapters
  -> Ganglion.Safety
  -> Ganglion.Hardware
  -> Ganglion.Control
  -> Ganglion.Production
  -> Ganglion.Vendors.Virtual
  -> Ganglion.LogSchema
```

Ganglion.LogSchema MUST NOT depend on Runtime, Control, Production, Virtual Vendor, or a verifier.

Ganglion.LocalHost may reference Ganglion.Control only to project the immutable evidence types returned by Ganglion.Production; it does not own or bypass control semantics.

Ganglion.LocalHost MUST NOT depend on Compiler, Authoring, Simulation, Release, a service framework, remote API, or future LogVerifier/PatternCompiler projects.

## 3. Versions

M18 introduces:

```text
ExecutionLogSchemaVersion = 1
LocalHostContractVersion = 1
```

These are post-v1 contracts and do not change the frozen v1.0.0 compatibility matrix.

## 4. Immutable execution log

The execution log is newline-delimited canonical UTF-8 JSON.

Each line is one immutable `ExecutionLogRecord`.

Conceptual schema:

```text
SchemaVersion
Sequence
RecordType
LogicalTimestampNanoseconds?
Attributes
PreviousRecordHash
RecordHash
```

`Attributes` is a string-to-string map serialized in ordinal key order.

No record contains:

- wall-clock timestamp;
- hostname;
- username;
- PID;
- random GUID;
- environment-dependent path unless explicitly logged as domain data.

## 5. Record hash chain

Hash algorithm:

```text
sha256
```

The first record uses:

```text
PreviousRecordHash =
sha256:0000000000000000000000000000000000000000000000000000000000000000
```

For every record:

```text
RecordHash =
  "sha256:" +
  lowercase_hex(
    SHA256(
      canonical_record_body_without_RecordHash
    )
  )
```

The canonical body includes PreviousRecordHash.

Therefore modifying/reordering/inserting/removing records makes the original chain invalid.

The final RecordHash is the session root hash.

M18 produces the chain. M19 independently verifies it.

## 6. Sequence

Sequence begins at 1 and increases by exactly one for every appended record.

Sequence is log-record order, not Runtime spike sequence or hardware frame sequence.

No record may be rewritten in place.

## 7. Log record types

M18 reserves stable record-type names:

```text
SessionStarted
ArtifactActivated
VendorConnected
VendorDisconnected
HardwareSnapshotAccepted
HardwareFrameAccepted
SemanticInputAccepted
RuntimeTimestampAdvanced
SpikeEmitted
ActionIntentProduced
ArbitrationDecision
SafetyDecision
ActionDispatched
ActionOutcomeAccepted
FeedbackInputAccepted
ReconciliationCompleted
CheckpointCommitted
FaultRaised
SessionStopped
```

Future schema versions may add types.

M18 does not put expected PASS/FAIL assertions into the log.

## 8. Fact attributes

Attributes contain only evidence already available from the executed contracts.

Examples:

- artifact file digest/version/network version;
- vendor adapter ID/generation/frame sequence/signal ID/quality;
- semantic binding/source neuron/correlation;
- runtime logical timestamp/spike sequence;
- action intent ID/binding/resource/correlation;
- arbitration status;
- safety decision ID/allowed/policy;
- execution/outcome identity/status;
- checkpoint exact-byte SHA-256 when available;
- host/control/hardware fault kind.

M18 does not invent semantic facts that were not observed.

## 9. Canonical serializer

Ganglion.LogSchema owns canonical record serialization and hash calculation.

Rules:

- UTF-8;
- compact JSON;
- fixed property order;
- attributes ordinal by key;
- invariant integer/string formatting;
- no BOM;
- one record serializer emits no trailing newline;
- the file writer adds exactly one `\n` after each record.

Serialize -> parse -> serialize for a valid record MUST be byte-identical.

## 10. Append-only file writer

M18 local hosting provides a writer that:

- creates the log with CreateNew semantics;
- refuses to overwrite an existing log;
- appends one complete canonical record plus newline;
- requests durable flush after each appended record;
- retains current sequence/hash only after the write succeeds;
- never truncates or rewrites a previous record.

M18 does not implement multi-process concurrent writers.

## 11. Local execution session

`GanglionLocalSession` is the reusable local orchestration class behind the executable.

It owns:

- one GanglionProductionHost;
- one IVendorAdapter;
- one append-only execution-log writer;
- explicit SafetyContextSnapshot supplied by the local composition.

It exposes caller-driven operations that mirror the existing contracts:

```text
Start()
ConnectVendor(generation, logicalTime)
DrainVendorFrames()
RunUntilQuiescent()
SubmitOutcome()
Reconcile()
DisconnectVendor()
Stop()
```

No operation starts a background loop.

## 12. Start

Start:

1. appends SessionStarted;
2. calls ProductionHost.Start;
3. on success appends ArtifactActivated and CheckpointCommitted;
4. on host fault appends FaultRaised.

A recovered ProductionHost may enter Recovering; LocalHost does not hide this.

## 13. Vendor connect

ConnectVendor:

1. calls `vendor.Connect(request)`;
2. calls `ProductionHost.BeginHardwareConnection`;
3. calls `ApplyHardwareSnapshot`;
4. records VendorConnected, HardwareSnapshotAccepted, each returned SemanticInputAccepted, and CheckpointCommitted.

If any boundary faults, append FaultRaised and preserve the production fail-stop result.

## 14. Incremental drain

DrainVendorFrames repeatedly calls `TryReceiveIncremental` until false.

For each returned frame:

1. submit through `ProductionHost.AcceptHardwareIncremental`;
2. append HardwareFrameAccepted only if M14 accepts/ignores it as represented by the returned evidence;
3. append each SemanticInputAccepted produced by an Accepted frame;
4. append CheckpointCommitted after a successful admitted mutation;
5. stop draining when Production faults.

Drain is caller-triggered; it is not a polling thread.

## 15. Runtime run evidence

RunUntilQuiescent delegates to Production.

For each returned control step, append facts in deterministic evidence order:

1. RuntimeTimestampAdvanced when the runtime advanced;
2. SpikeEmitted for newly generated spikes in returned order;
3. ActionIntentProduced for newly projected intents in returned order;
4. ArbitrationDecision in returned order;
5. SafetyDecision in returned order;
6. ActionDispatched in returned order.

After a successful production run append CheckpointCommitted.

The logger does not alter the order or content of production evidence.

## 16. Outcome and reconciliation evidence

SubmitOutcome:

- records a newly Accepted ActionOutcomeAccepted;
- records FeedbackInputAccepted when present;
- exact duplicate outcome ingress does not fabricate another accepted-outcome fact;
- append CheckpointCommitted after successful host mutation.

Reconcile:

- records accepted outcomes/feedback returned by reconciliation;
- records ReconciliationCompleted with Completed/Pending status;
- appends CheckpointCommitted after successful host mutation.

## 17. Graceful stop

Stop:

1. calls ProductionHost.Stop;
2. disconnects the vendor if needed;
3. records VendorDisconnected when applicable;
4. appends CheckpointCommitted if the final production stop persisted state;
5. appends SessionStopped as the last normal record;
6. closes the log.

Stop is idempotent at the session API; it MUST NOT append a second SessionStopped.

Ctrl+C handling in the console executable calls this same Stop path.

## 18. Checkpoint digest evidence

The local executable uses FileRecoveryCheckpointStore.

After a successful production operation that crossed the M15 persistence fence, LocalHost may read exact checkpoint bytes and append:

```text
CheckpointCommitted
  digest = sha256:<lowercase hex>
```

The digest is evidence only and does not participate in recovery behavior.

If checkpoint bytes cannot be read after a reported successful fence, LocalHost treats this as a local-host fault and records FaultRaised.

## 19. Executable scope

`Ganglion.LocalHost` is a normal console executable.

It supports local files and explicit manual operation.

M18 may provide simple stdin commands for Virtual Vendor use, but it does not become:

- Windows Service;
- systemd daemon;
- container orchestrator;
- remote API server;
- auto-start manager;
- remote deployment agent.

Ctrl+C and an explicit quit/stop command both use graceful Stop.

## 20. Local configuration

M18 configuration is local-only and intentionally small.

It identifies:

- artifact path;
- manifest path;
- checkpoint path;
- execution-log path;
- one explicitly selected/injected vendor adapter;
- required hardware bindings/vendor definitions for the built-in Virtual Vendor;
- outcome-feedback binding;
- deterministic Safety policy/context used by the local process.

Configuration parsing is operational, not part of Runtime semantics.

M18 does not define a remote or persistent configuration service.

## 21. Manual Virtual Vendor operations

The local executable may expose minimal explicit commands such as:

```text
set <signal> <true|false> <logical-nanoseconds> [quality]
run
outcome <execution-id> <status> <logical-nanoseconds>
reconcile
status
quit
```

These are operator/workload inputs only.

They do not contain expected verifier results.

## 22. Observer-effect rule

Logging MUST NOT:

- inject SemanticInput;
- change SafetyContext;
- call vendor dispatch/reconcile except as required by the requested local operation;
- advance Runtime;
- reorder returned evidence;
- catch-and-retry failed control operations.

For identical operational inputs, enabling M18 logging produces the same Production/Vendor semantic results as direct composition.

## 23. M19 boundary

M18 contains no:

- generic conformance verifier;
- NCS-specific pattern evaluator;
- `.gngp` parser/compiler;
- PASS/FAIL rule engine.

Those consume the frozen log later in M19.

The producer and verifier therefore cannot share application-behavior implementation by accident.

## 24. Versioning

M18 introduces:

```text
ExecutionLogSchemaVersion = 1
LocalHostContractVersion = 1
```

VendorAdapterContractVersion remains 1.

The Ganglion v1.0.0 compatibility matrix remains unchanged.

## 25. Non-scope

M18 does not implement:

- analysis pattern language/artifact;
- static log verifier;
- exact expected trace assertions;
- remote/service deployment;
- dynamic vendor plugin loading;
- HA/distributed execution;
- UI;
- automatic autonomous Virtual Vendor scenario engine.

## 26. Implementation order

```text
1. Ganglion.LogSchema record/canonical/hash-chain contract
2. append-only file writer
3. GanglionLocalSession evidence wrapper
4. Production/Vendor fact projection
5. checkpoint digest evidence
6. console executable + graceful Ctrl+C/quit
7. minimal Virtual Vendor local configuration/manual commands
8. M18 acceptance
9. docs synchronization
```

## M22 local Equipment admission and evidence

M22 extends the local manual-control composition with a leaf Equipment Operation request while preserving the M18 execution-evidence boundary.

`GanglionLocalSession.SubmitOperation` MUST:

1. require a started/open session;
2. delegate to `GanglionProductionHost.SubmitOperation`;
3. return the admitted M21 OperationInvocation identity/evidence;
4. append the admitted `SemanticInput(kind=OperationInvocation)` through the existing `SemanticInputAccepted` execution-log record path;
5. add no new ExecutionLogSchemaVersion-1 record type;
6. never invoke ActionIntent dispatch directly.

The immutable log remains observed execution evidence only. LocalControl request IDs, UI control IDs, seed file paths, and operator-ui descriptor IDs MUST NOT enter semantic/log identities.
