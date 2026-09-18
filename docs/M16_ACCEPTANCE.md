# M16 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/23_PRODUCTION_HARDENING_AND_V1_RELEASE.md`

## M16-A — Release baseline is exact

Ganglion.Release MUST report ReleaseVersion 1.0.0 and the exact compatibility matrix defined by the owning public constants.

## M16-B — Release baseline JSON is deterministic

Serializing the baseline repeatedly MUST be byte-identical and compact.

## M16-C — Default production limits are exact

ProductionHostLimits defaults MUST equal the M16 SDD values and all fields MUST be positive.

## M16-D — Artifact size limit fails before activation side effects

Artifact bytes over MaxArtifactBytes MUST fault ResourceLimitExceeded before dispatcher use or checkpoint write.

## M16-E — Manifest and hardware-binding limits fail before activation

Oversized manifest or binding count MUST fail ResourceLimitExceeded before control activation side effects.

## M16-F — Oversized recovery checkpoint is rejected before deserialize

Checkpoint-store bytes above MaxRecoveryCheckpointBytes MUST fault ResourceLimitExceeded without reconciliation/dispatch.

## M16-G — Oversized generated checkpoint is not written

If serialized current state exceeds MaxRecoveryCheckpointBytes, the host MUST fault ResourceLimitExceeded and MUST NOT call WriteAtomic with oversized bytes.

## M16-H — Timestamp-step request is capped before runtime execution

RunUntilQuiescent with non-positive or greater-than-limit maxTimestampSteps MUST fault ResourceLimitExceeded without logical-time advancement or dispatch.

## M16-I — Safety denial remains fail-closed

Under production host composition, a denied intent MUST create no external execution.

## M16-J — Hardware sequence gap remains fail-stop

A M14 sequence gap MUST fault the host before runtime work/dispatch for the faulting frame.

## M16-K — Storage fault injection remains fail-stop

Checkpoint read/write exceptions MUST retain stable CheckpointReadFailure/CheckpointWriteFailure identities and reject later mutation.

## M16-L — Stale-checkpoint crash window creates no duplicate external action

Inject a checkpoint-write failure after a physical dispatch, restart from the previous durable checkpoint with the same recoverable dispatcher, replay the deterministic intent, and prove external create count remains exactly one.

## M16-M — Crash-window execution can reconcile to Ready

Continue M16-L with authoritative terminal outcome/reconciliation.

The recovered host MUST return to Ready without a second external create.

## M16-N — Deterministic 256-frame soak completes

Process at least 256 sequential hardware frames and explicit runtime runs without wall-clock waits.

No host/runtime/hardware fault may occur for the valid sequence.

## M16-O — Repeated soak final checkpoints are byte-identical

Two identical soak runs MUST produce identical final recovery checkpoint bytes and equivalent Health.

## M16-P — Runtime propagation protection remains deterministic

A zero-delay cycle through the production composition MUST still terminate as a control/runtime fault; M16 limits MUST NOT mask or replace Runtime SemanticVersion behavior.

## M16-Q — Dependency direction audit

Forbidden lower-layer/release dependencies described by the M16 SDD MUST be absent.

## M16-R — Custom limits are deterministic and immutable-by-use

Two hosts with equal custom ProductionHostLimits and equal inputs MUST make identical limit decisions; changing the caller's unrelated state cannot mutate the host's captured limits.

## M16-S — Full v1 clean lifecycle

Fresh Start -> hardware snapshot -> explicit run -> authorized dispatch -> terminal outcome -> feedback run -> graceful Stop MUST complete with durable checkpoints and no fault.

## M16-T — Full release/regression gate

ReleaseVersion MUST be 1.0.0.

Runtime remains 0.4; all documented schema/contract/tool/compiler versions match the release baseline.

M1-M15 tests, CLI compile/verify/manifest/validate smoke, and release-baseline smoke MUST all be green.

## Exit criteria

M16 is complete only when M16-A through M16-T pass, full CI is green, release baseline output is stable, and README/ROADMAP/SDD declare Ganglion v1.0.0 baseline without overstating certification or vendor-driver scope.
