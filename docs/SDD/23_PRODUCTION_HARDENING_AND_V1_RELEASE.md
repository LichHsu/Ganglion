# Production Hardening and v1 Release Gate — M16

**Status:** Implemented normative design — M16 Complete / Ganglion v1.0.0 baseline  
**Ganglion Release Version:** 1.0.0  
**Runtime SemanticVersion:** remains 0.4  
**Acceptance gate:** `docs/M16_ACCEPTANCE.md`

## 1. Purpose

M16 freezes the first production baseline. It does not add a new control feature, neuron semantic, hardware protocol, or background service model.

The milestone hardens the existing M1-M15 stack through:

- deterministic operational resource limits;
- fault-injection coverage;
- stale-checkpoint crash-window recovery;
- long deterministic ingress soak;
- dependency/version audits;
- a machine-readable v1 compatibility baseline.

## 2. Product release identity

Ganglion product release identity is independent from Runtime SemanticVersion.

M16 introduces:

```text
GanglionReleaseVersion = "1.0.0"
```

Release 1.0.0 identifies the tested combination of subsystem contracts. It does not rename Runtime SemanticVersion 0.4 to 1.0.

## 3. Release project

M16 introduces top-level:

```text
src/Ganglion.Release/
```

It may depend on public version owners:

- Ganglion.Runtime;
- Ganglion.Compiler;
- Ganglion.Deployment;
- Ganglion.Hosting;
- Ganglion.Control;
- Ganglion.Recovery;
- Ganglion.Hardware;
- Ganglion.Production;
- Ganglion.Cli.

No lower-layer project may depend on Ganglion.Release.

The project owns only release compatibility metadata and deterministic serialization/output.

## 4. v1 compatibility baseline

The machine-readable baseline contains:

```text
ReleaseVersion                  1.0.0
RuntimeSemanticVersion          0.4
SnapshotFormatVersion           2
CompilerVersion                 1.2.0
CompiledArtifactSchema          2
AuthoringLanguageVersion        1
StandardLibraryVersion          1
DeploymentManifestSchema        1
CliVersion                      1.1.0
RuntimeSessionContractVersion   1
ControlSessionContractVersion   1
ActionLifecycleContractVersion  1
RecoveryContractVersion         1
RecoveryCheckpointFormatVersion 1
HardwareIntegrationContractVersion 1
ProductionHostContractVersion   1
```

Ganglion.Release MUST source these values from the public owning constants where available rather than duplicating mutable values.

## 5. Release baseline output

`Ganglion.Release` is also a tiny executable.

With no arguments it writes one compact deterministic JSON object followed by a newline.

Repeated runs under one build MUST produce byte-identical JSON.

No hostname, timestamp, file path, process ID, environment variable, or random value is included.

## 6. Production resource limits

M16 adds immutable `ProductionHostLimits`.

Default v1 limits:

```text
MaxArtifactBytes            16,777,216
MaxManifestBytes             1,048,576
MaxRecoveryCheckpointBytes  67,108,864
MaxHardwareBindings              4,096
MaxTimestampStepsPerRun          4,096
```

All limits must be positive.

The host constructor accepts an optional limits object; omitted means the v1 defaults.

## 7. Limit enforcement

### Deployment bytes

Before RuntimeArtifactLoader:

- artifact length > MaxArtifactBytes -> ResourceLimitExceeded;
- manifest length > MaxManifestBytes -> ResourceLimitExceeded;
- hardware binding count > MaxHardwareBindings -> ResourceLimitExceeded.

No dispatcher call or checkpoint write occurs.

### Recovery bytes

After checkpoint-store read and before JSON deserialize:

- checkpoint bytes > MaxRecoveryCheckpointBytes -> ResourceLimitExceeded.

### Checkpoint write

After deterministic serialization and before IRecoveryCheckpointStore.WriteAtomic:

- serialized bytes > MaxRecoveryCheckpointBytes -> ResourceLimitExceeded;
- the oversized bytes are not written.

### Run step count

Before lifecycle execution:

- requested maxTimestampSteps <= 0 or > MaxTimestampStepsPerRun -> ResourceLimitExceeded;
- runtime is not advanced.

## 8. Host resource fault

M16 adds:

```text
ProductionHostFaultKind.ResourceLimitExceeded
```

It is fail-stop and stable.

The fault identity does not include actual exception text.

## 9. Crash-window hardening scenario

The v1 gate MUST prove the production path across this failure:

```text
durable checkpoint contains admitted hardware input
 -> RunUntilQuiescent dispatches physical intent
 -> external execution is created
 -> checkpoint write fails before new state is durable
 -> process is restarted from stale checkpoint
 -> restored runtime replays same deterministic ActionIntentId
 -> DispatchOrRecover returns Existing
 -> external create count stays one
 -> host enters Recovering
 -> explicit reconciliation/outcome completes execution
 -> host returns Ready
```

This is the critical exactly-once-at-boundary v1 scenario.

## 10. Fault-injection matrix

Release acceptance covers at least:

- invalid artifact/manifest;
- checkpoint read failure;
- corrupt/oversized checkpoint;
- checkpoint write failure;
- hardware sequence gap;
- safety denial;
- runtime propagation-cycle fault;
- missing/ambiguous external execution;
- stale-checkpoint replay.

Each case must have stable fail-stop state and no unauthorized second dispatch.

## 11. Deterministic soak

M16 adds a long logical-operation soak test.

Requirements:

- at least 256 sequential hardware incremental frames;
- explicit logical timestamps/sequences;
- no Task.Delay/Thread.Sleep/wall-clock assertions;
- checkpoint persistence after each accepted mutation;
- final state remains deterministic;
- two identical runs produce byte-identical final recovery checkpoint bytes.

The soak measures semantic stability, not elapsed-time performance.

## 12. Runtime limits remain separate

Existing RuntimeConfiguration limits remain:

```text
MaxMicrostepsPerTimestamp = 1024
MaxEventsPerTimestamp = 1,000,000
```

M16 does not change their defaults or Runtime SemanticVersion.

ProductionHostLimits bound host-facing resources; RuntimeConfiguration bounds scheduler propagation.

## 13. Dependency hardening

The release gate verifies:

- Core/Runtime do not depend on Release/Production/Hardware/Control;
- Hardware remains independent of Runtime/Hosting/Control/Safety/Simulation;
- Production remains independent of Compiler/Authoring/Simulation/CLI;
- Release is top-level only.

## 14. Warning/build policy

Existing repository policy remains mandatory:

```text
Nullable = enable
TreatWarningsAsErrors = true
Deterministic = true
TargetFramework = net10.0
```

M16 does not suppress analyzers to pass the gate.

## 15. v1 release criteria

Ganglion v1.0.0 baseline is established only when:

- M16-A through M16-T pass;
- every M1-M15 regression remains green;
- CLI deployment smoke remains green;
- release-baseline executable smoke is green;
- docs and compatibility matrix match code;
- no known release-gate test is skipped.

## 16. Non-scope

v1.0.0 does not claim:

- hard real-time scheduling on general-purpose OS;
- functional-safety certification;
- included vendor PLC/robot/drive drivers;
- distributed runtime/remote synapses;
- HA/failover;
- hot topology mutation;
- online learning/STDP/RL;
- graphical Studio/UI;
- remote deployment/signing/key management.

Those require later versions/milestones.

## 17. Implementation order

```text
1. ProductionHostLimits + ResourceLimitExceeded
2. enforce deployment/recovery/checkpoint/run limits
3. Ganglion.Release compatibility baseline
4. canonical baseline JSON executable
5. crash-window end-to-end fault injection
6. long deterministic soak
7. dependency/version audits
8. CI release-baseline smoke
9. M16 acceptance
10. freeze v1 docs baseline
```
