# M10 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/17_RUNTIME_SESSION_AND_LOCAL_ACTIVATION.md`

## M10-A — Valid artifact activation

Load a canonical compatible `.gngc`.

A ValidatedRuntimeArtifact and Active session MUST be created with matching ArtifactFileDigest, ArtifactVersion, and NetworkVersion.

## M10-B — Invalid deployment evidence never creates runtime

Attempt activation using:

- non-canonical artifact;
- incompatible artifact;
- mismatched manifest.

Each MUST be rejected before a runtime session is created.

## M10-C — SemanticInput enters through existing runtime semantics

Submit a valid SemanticInput to an Active session and run until idle.

The resulting runtime spike/state behavior MUST match direct reference-runtime execution through `RuntimeInputGateway`.

## M10-D — ActionIntent projection exactly once

Use an artifact with one ActionBinding.

Cause its source neuron to emit one spike.

The session MUST emit the exact deterministic ActionIntent defined by M4 projection.

Calling RunUntilIdle again without new events MUST return zero new intents.

## M10-E — Caller-driven timestamp stepping

Schedule inputs/events at multiple logical times and repeatedly call RunNextTimestamp.

Each call MUST process exactly the next logical timestamp according to ReferenceRuntime and return only outputs newly produced by that step.

No wall-clock waits are permitted.

## M10-F — Repeated-session determinism

Create two sessions from identical validated artifact bytes, submit identical SemanticInputs, and apply identical run operations.

Step results, generated spikes, intents, fault state, and final checkpoints MUST be identical.

## M10-G — Checkpoint/restore continuation

Checkpoint a healthy Active session after at least one ActionIntent was already projected.

Restore a new session from the same validated artifact and checkpoint.

Continue both original and restored sessions with identical inputs/operations.

Future outputs and final checkpoints MUST match, and the restored session MUST NOT re-emit historical ActionIntents.

## M10-H — Checkpoint identity mismatch

Attempt restore with a checkpoint whose ArtifactFileDigest, ArtifactVersion, NetworkVersion, or RuntimeSessionContractVersion differs.

Restore MUST fail before semantic execution resumes.

## M10-I — Stop is terminal and non-semantic

Stop an Active session.

Submit/run operations MUST be rejected afterward.

Read-only diagnostics remain readable.

A second Stop is idempotent and stopping MUST NOT add runtime events/spikes/intents.

## M10-J — Semantic fault transitions session

Run a network that deterministically reaches PropagationCycleFault.

The session MUST enter Faulted, expose the underlying fault/trace, reject further Submit/run operations, and refuse checkpoint creation.

## M10-K — Safety/executor dependency prohibition

The Ganglion.Hosting project dependency graph MUST contain no reference to:

- Ganglion.Safety;
- Ganglion.Simulation;
- IActionExecutor implementation project.

Hosting emits ActionIntent only.

## M10-L — Observer effect prohibited

Repeatedly read current time, state, trace, generated spikes, causality, and checkpoint metadata without executing.

No read operation may advance logical time, consume scheduled events, move the intent cursor, or alter a later step result.

## M10-M — Version and regression gate

RuntimeSessionContractVersion MUST be 1.

Runtime SemanticVersion remains 0.4, snapshot format 2, Compiler 1.2.0, artifact schema 2, manifest schema 1, and CLI 1.1.0.

M1-M9 tests and deployment CI smoke remain green.

## Exit criteria

M10 is complete only when M10-A through M10-M pass, full CI is green, hosting has no safety/executor dependency, and README/ROADMAP/SDD/ADR reflect the implemented session boundary.
