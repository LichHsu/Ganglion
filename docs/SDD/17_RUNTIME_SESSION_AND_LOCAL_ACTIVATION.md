# Runtime Session and Local Activation — M10

**Status:** Implemented normative design — M10 Complete  
**Runtime SemanticVersion:** remains 0.4  
**Acceptance gate:** `docs/M10_ACCEPTANCE.md`

## 1. Purpose

M10 introduces the first production-oriented in-process host boundary around the validated Ganglion runtime.

It turns validated deployment bytes into an active deterministic runtime session:

```text
.gngc + optional .gngm
  -> M9 validation
  -> validated runtime artifact
  -> runtime session
  -> SemanticInput
  -> ReferenceRuntime
  -> ActionIntent
```

The session stops at `ActionIntent`. Safety authorization and physical execution remain downstream responsibilities.

## 2. Project

M10 introduces:

```text
src/Ganglion.Hosting/
```

Allowed dependencies:

```text
Ganglion.Hosting
  -> Ganglion.Deployment
  -> Ganglion.Adapters
  -> Ganglion.Runtime
  -> Ganglion.Core
```

Ganglion.Hosting MUST NOT depend on:

- Ganglion.Safety;
- Ganglion.Simulation;
- IActionExecutor implementations;
- hardware/vendor drivers;
- network transports;
- databases;
- CLI.

## 3. Artifact activation

`RuntimeArtifactLoader` accepts canonical artifact bytes plus optional manifest bytes.

Without a manifest it uses `DeploymentArtifactInspector.Inspect`.

With a manifest it uses `DeploymentArtifactInspector.ValidateWithManifest`.

Activation succeeds only when the M9 result is fully valid.

A successful load produces an immutable `ValidatedRuntimeArtifact` containing at least:

```text
ArtifactFileDigest
ArtifactVersion
NetworkVersion
NetworkDefinition
ActionBindings
Manifest?
```

The host MUST NOT independently reimplement artifact compatibility or hashing rules.

Invalid/non-canonical/incompatible artifacts are rejected before a `ReferenceRuntime` instance exists.

## 4. Session lifecycle

A runtime session has exactly these externally visible states:

```text
Active
Faulted
Stopped
```

A newly created/restored session is Active.

A semantic runtime fault transitions Active -> Faulted.

`Stop()` transitions Active -> Stopped.

Faulted and Stopped are terminal in M10. Restart requires creating/restoring a new session object.

No implicit auto-restart exists.

## 5. Runtime encapsulation

The mutable `ReferenceRuntime` instance is private to the session.

Ganglion.Hosting MUST NOT expose a public property/method that lets callers call `InjectExternalSpike` directly or otherwise bypass `SemanticInput`.

Read-only diagnostic projections MAY expose:

- CurrentTime;
- CurrentMicrostep;
- semantic fault;
- generated spikes;
- evaluations;
- trace;
- spike causality;
- snapshot/checkpoint.

Reading them MUST have no observer effect.

## 6. Input contract

`Submit(SemanticInput)` is allowed only while Active.

It MUST inject through `RuntimeInputGateway.Inject`.

The session does not reinterpret ObservationQuality, SemanticInputKind, BindingId, or correlation fields.

Existing runtime rules remain authoritative:

- no logical time reversal;
- no injection into a timestamp whose execution has begun;
- source neuron must exist.

M10 adds no queue ahead of ReferenceRuntime and no wall-clock buffering.

## 7. Caller-driven execution

M10 has no background thread, timer, task loop, `Thread.Sleep`, or `Task.Delay`.

Execution is caller-driven through operations such as:

```text
RunNextTimestamp()
RunUntil(NcsTime inclusiveTime)
RunUntilIdle()
TryGetNextScheduledTime(out NcsTime timestamp)
```

The run operations delegate to the existing ReferenceRuntime behavior. TryGetNextScheduledTime is a read-only projection used by higher orchestration layers to observe whether work remains without consuming it.

The hosting layer MUST NOT invent an alternate scheduler or event ordering.

## 8. ActionIntent projection

The session owns one `ActionIntentProjector` created from the activated artifact's NetworkVersion and ActionBindings.

After each execution operation, the session processes generated spikes not previously projected.

For each new generated spike, projection uses the existing M4 `ActionIntentProjector` exactly once.

The session maintains a deterministic `ProcessedGeneratedSpikeCount` cursor.

Repeated execution/observation when no new spike exists MUST NOT duplicate an ActionIntent.

ActionIntents are returned to the caller. The session does not arbitrate, authorize, execute, acknowledge, or feed them back automatically.

## 9. Step result

Conceptual immutable result:

```text
RuntimeSessionStep
  State
  CurrentTime
  Advanced
  NewGeneratedSpikes[]
  NewActionIntents[]
  Fault?
```

`NewGeneratedSpikes` and `NewActionIntents` contain only outputs newly observed by that execution operation.

Ordering follows existing runtime generated-spike order and ActionBinding ordinal projection order.

## 10. Fault behavior

If ReferenceRuntime enters a semantic fault:

- the hosting session transitions to Faulted;
- the step returns the semantic fault;
- existing trace/causality remain inspectable;
- Submit and further run operations are rejected;
- no runtime checkpoint may be newly created because the underlying v0.4 runtime does not snapshot faulted executions.

The hosting layer MUST NOT catch a semantic fault and continue execution.

## 11. Stop behavior

`Stop()` does not mutate logical runtime state or synthesize events.

After Stop:

- Submit is rejected;
- run operations are rejected;
- read-only diagnostics remain available;
- no further intents are projected.

Calling Stop on a Stopped session is idempotent.

Stopping a Faulted session does not change Faulted to Stopped.

## 12. Session checkpoint

M10 defines an in-memory immutable `RuntimeSessionCheckpoint`:

```text
RuntimeSessionContractVersion
ArtifactFileDigest
ArtifactVersion
NetworkVersion
ProcessedGeneratedSpikeCount
RuntimeSnapshot
```

The checkpoint captures a healthy Active session only.

`ProcessedGeneratedSpikeCount` is required because RuntimeSnapshot already contains generated spikes. Without this cursor a restored host could re-project historical spikes and duplicate ActionIntents.

M10 does not define checkpoint JSON/file serialization.

## 13. Restore

Restore requires a `ValidatedRuntimeArtifact` plus a checkpoint.

Restore MUST reject if any identity differs:

- RuntimeSessionContractVersion;
- ArtifactFileDigest;
- ArtifactVersion;
- NetworkVersion.

It then delegates semantic state restoration to `ReferenceRuntime.Restore`.

The processed-spike cursor MUST satisfy:

```text
0 <= ProcessedGeneratedSpikeCount <= RuntimeSnapshot.GeneratedSpikes.Length
```

After restore, already-processed generated spikes are not projected again.

## 14. Determinism

Given identical:

- validated artifact bytes;
- optional manifest bytes;
- initial checkpoint or empty state;
- SemanticInput sequence;
- sequence of caller-driven run operations;

the session MUST produce identical:

- runtime logical state;
- generated spikes;
- ActionIntents;
- semantic fault;
- checkpoint content.

No wall clock, environment data, process ID, machine identity, culture, timezone, or thread scheduling may affect output.

## 15. Safety boundary

M10 intentionally stops before safety.

Canonical external flow remains:

```text
RuntimeSession
  -> ActionIntent
  -> deterministic arbitration
  -> Safety Kernel
  -> executor
  -> ActionOutcome
  -> adapter
  -> SemanticInput
  -> RuntimeSession
```

Ganglion.Hosting MUST NOT reference `Ganglion.Safety` or `IActionExecutor`.

This prevents a convenience host from collapsing the safety boundary.

## 16. Versioning

M10 introduces one hosting contract version:

```text
RuntimeSessionContractVersion = "1"
```

It changes no existing version domain:

```text
CLI = 1.1.0
CompilerVersion = 1.2.0
Runtime SemanticVersion = 0.4
SnapshotFormatVersion = 2
CompiledArtifactSchema = 2
DeploymentManifestSchema = 1
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
```

The hosting contract version identifies lifecycle/checkpoint semantics, not neural execution semantics.

## 17. Non-scope

M10 does not implement:

- remote deployment/activation;
- daemon/service process;
- HTTP/gRPC;
- real-time OS scheduling;
- background execution loop;
- Safety Kernel hosting;
- arbitration hosting;
- executor/hardware hosting;
- automatic ActionOutcome feedback;
- persistent checkpoint files;
- hot artifact replacement;
- multiple concurrent networks in one session;
- high availability/failover;
- UI.

## 18. Implementation order

```text
1. Ganglion.Hosting project
2. validated artifact loader
3. session lifecycle/value contracts
4. SemanticInput submission
5. caller-driven runtime stepping
6. one-time ActionIntent projection cursor
7. checkpoint/restore
8. fault/stop guards
9. M10 acceptance tests
10. docs synchronization
```
