# Local Named-Pipe Control Surface — M20

**Status:** Implemented normative design — M20 Complete  
**Ganglion v1.0.0 baseline:** unchanged  
**LocalControlContractVersion:** 1  
**Transport:** local named pipe only  
**Acceptance gate:** `docs/M20_ACCEPTANCE.md`

## 1. Purpose

M20 separates the local operator/control client from the running Ganglion LocalHost process.

The LocalHost remains the sole owner of:

- `GanglionLocalSession`;
- the selected vendor adapter;
- checkpoint persistence;
- immutable execution-log writing;
- Safety/Production execution state.

Operator clients no longer require direct access to these objects. They send explicit commands through a local named-pipe protocol.

Conceptual composition:

```text
future UI -----+
               |
ganglionctl ---+--> Ganglion.LocalControl client
                       |
                       | local named pipe
                       v
                Ganglion.LocalHost
                       |
                       v
                GanglionLocalSession
```

M20 provides no graphical UI. It creates the process/API boundary that a future UI may consume without depending on CLI implementation.

## 2. Scope

M20 adds:

- `Ganglion.LocalControl`: transport-neutral request/response contract, canonical JSON codec, and named-pipe client;
- `Ganglion.ControlCli`: a thin local control CLI (`ganglionctl`) built only on `Ganglion.LocalControl`;
- a named-pipe server in `Ganglion.LocalHost`;
- configuration of the local pipe name;
- explicit request/response handling for the existing M18 manual operations.

M20 does not add:

- TCP/HTTP/gRPC;
- remote management;
- authentication/authorization service;
- Windows Service/systemd integration;
- background Runtime scheduling;
- UI framework or graphical UI;
- dynamic vendor discovery;
- deployment orchestration.

## 3. Compatibility and versioning

M20 is post-v1 composition work.

The frozen M1-M16 Ganglion v1.0.0 baseline remains unchanged.

M20 MUST NOT change:

- Runtime SemanticVersion;
- RuntimeSession/Control/Recovery/Hardware/Production contracts;
- canonical `.gngc`, `.gngm`, snapshot, checkpoint, execution-log, or `.gngp` formats;
- `Ganglion.Cli.ToolVersion`.

M20 introduces:

```text
LocalControlContractVersion = 1
```

The new `ganglionctl` executable is intentionally separate from the existing build/deployment `ganglion` CLI so the frozen CLI baseline is not silently redefined.

## 4. Dependency boundary

Allowed direction:

```text
Ganglion.LocalControl
  -> BCL only

Ganglion.ControlCli
  -> Ganglion.LocalControl

Ganglion.LocalHost
  -> existing M18 dependencies
  -> Ganglion.LocalControl
```

`Ganglion.LocalControl` MUST NOT reference Runtime, Hosting, Control, Safety, Hardware, Production, Vendor, LocalHost, Compiler, Deployment, LogSchema, Analysis, or LogVerifier.

Under the completed M20 topology, a UI may reference `Ganglion.LocalControl` without referencing `Ganglion.ControlCli` or `Ganglion.LocalHost`. M22 supersedes this as the application-facing recommendation: UI/CLI/monitor applications use `Ganglion.LocalCore`, while `Ganglion.LocalControl` remains the Client-mode wire/transport implementation.

## 5. Transport and endpoint

The transport is `System.IO.Pipes`.

Configuration adds one local pipe name:

```json
{
  "controlPipeName": "ganglion-local"
}
```

Rules:

- pipe name is non-empty;
- one LocalHost process owns one configured pipe endpoint;
- endpoint is local-machine only;
- no network address is accepted;
- one request is processed at a time;
- each connection carries exactly one request and one response, then closes;
- the LocalHost command execution order is therefore the server acceptance order.

Transport scheduling and wall-clock connection timing MUST NOT participate in logical time or semantic identity.

## 6. Wire framing

Each connection uses UTF-8 compact JSON terminated by exactly one `\n`.

Request envelope:

```text
contractVersion
requestId
command
arguments
```

Response envelope:

```text
contractVersion
requestId
success
result
error
```

Rules:

- `contractVersion` must equal `1`;
- `requestId` is supplied by the client and echoed verbatim;
- LocalHost MUST NOT generate semantic identities from requestId;
- duplicate request IDs have no dedupe semantics;
- unknown command, invalid JSON, invalid version, or invalid arguments return a failed response and do not mutate Ganglion state;
- one response is emitted for every successfully framed request.

The protocol codec uses fixed property order and ordinal argument-key ordering so protocol evidence is deterministic for the same logical request/response content.

## 7. Commands

M20 exposes only the manual operations already present in the M18 console shell:

```text
status
set
run
outcome
reconcile
connect
disconnect
stop
```

Arguments:

```text
set:
  signalId
  value
  logicalTimestampNanoseconds
  quality?

outcome:
  executionId
  status
  logicalTimestampNanoseconds

connect:
  generation
  logicalTimestampNanoseconds
```

`status`, `run`, `reconcile`, `disconnect`, and `stop` require no command-specific arguments.

M20 does not add any new Runtime, Safety, Hardware, Recovery, or Vendor semantic operation.

## 8. Command mapping

The LocalHost server maps requests to the same existing operations:

- `status` -> read `session.Health`;
- `set` -> mutate the configured Virtual Vendor signal, then `DrainVendorFrames`;
- `run` -> `RunUntilQuiescent`;
- `outcome` -> `vendor.RecordOutcome`, then `session.SubmitOutcome`;
- `reconcile` -> `session.Reconcile`;
- `connect` -> `session.ConnectVendor`;
- `disconnect` -> `session.DisconnectVendor`;
- `stop` -> `session.Stop`.

The transport layer MUST NOT bypass Safety, Production, Hardware gateway, checkpoint fences, or recovery reconciliation.

## 9. Serialization and state ownership

The named-pipe server serializes command execution.

There is no concurrent mutation of `GanglionLocalSession` through multiple client requests.

Ctrl+C and `stop` both converge on the same idempotent `session.Stop()` path.

The existing immutable execution log remains the execution evidence source. IPC traffic itself is not added to the execution log because transport requests are operator mechanism, not Ganglion execution facts.

## 10. Failure behavior

Transport/protocol errors are separated from production faults.

A malformed or unsupported request returns a failed protocol response without faulting Production.

If a valid requested Ganglion operation faults, the response reports failure/health state from the resulting existing contract behavior. M20 does not catch-and-retry control operations.

If the pipe endpoint cannot be created, LocalHost startup fails before accepting control requests.

Client connection failure returns a non-zero `ganglionctl` exit code and does not imply a Ganglion production fault.

## 11. Safety and determinism impact

Safety impact:

- none to the authorization model;
- every action still passes the existing SafetyKernel immediately before dispatch;
- IPC cannot submit an already-authorized physical command directly.

Determinism/replay impact:

- named-pipe timing does not enter Runtime logical time;
- explicit command arguments carry logical timestamps where required;
- the same accepted command sequence produces the same existing semantic behavior;
- request IDs and OS connection metadata are excluded from Runtime identities, checkpoints, artifacts, and immutable execution evidence.

## 12. Migration

The M18 stdin command shell is replaced by the named-pipe control server.

Existing local-host configuration remains schema 1 with one additive optional `controlPipeName` property defaulting to `ganglion-local`.

Existing artifact/manifest/checkpoint/log files require no migration.

Manual operation changes from:

```text
stdin -> LocalHost
```

to:

```text
ganglionctl -> named pipe -> LocalHost
```

## 13. Acceptance

Implementation must satisfy `docs/M20_ACCEPTANCE.md` before M20 is marked complete.

## M22 LocalControl v2 extension and placement evolution

M20's completed contract remains a fixed topology: LocalHost is the Owner and named-pipe callers are Clients.

M22 adopts the process-placement model defined in `docs/PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md` without rewriting the historical M20 behavior.

M22 advances the local-control wire contract to version `2` for Equipment usability while preserving support for M20 version `1` requests. The wire protocol becomes an implementation detail behind the M22 shared local-core facade when a caller is in Client mode.

Version 1 remains exactly the M20 command set.

Version 2 adds:

~~~text
operation
describe
~~~

`operation` required arguments:

~~~text
operationId
logicalTimestampNanoseconds
~~~

Optional:

~~~text
correlationSequence
~~~

A successful operation response returns at least:

~~~text
operationId
operationInvocationId
rootSpikeSequence
~~~

plus current health fields.

`describe` is read-only and accepts no arguments. Before implementation of M22 Sequence 8, its exact canonical response DTO/encoding MUST be committed to SDD 29 or this document; code MUST NOT invent that shape during UI implementation.

M22 UI, CLI, monitor, and owner-carrier applications use one shared Ganglion local-core facade. In Client mode that facade uses the same v2 LocalControl protocol. In Owner mode it invokes the same authoritative in-process Production path without serializing an IPC round trip.

Version 2 remains local named-pipe only and does not add remote transport, authentication service, background scheduling, live Owner transfer, or semantic identity from request IDs.
