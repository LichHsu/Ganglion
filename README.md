# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Lifecycle status

Ganglion's planned M0-M19 implementation lifecycle is complete. M1-M16 remain the frozen v1.0.0 compatibility baseline; M17-M19 complete the focused post-v1 sequence with a replaceable vendor boundary, immutable execution evidence, and independent offline verification.

The repository is now in maintenance mode. There is no implicit M20: new feature development requires a new specification cycle with an owning SDD and acceptance contract before implementation. See `docs/PROJECT_LIFECYCLE.md`.

## Current implementation

M1 through M16 provide the deterministic reference runtime, temporal circuit semantics, state recovery/observability, deterministic external control boundaries, a deterministic authoring compiler, deterministic time-decaying neural evidence, deterministic static topology verification, a CI-ready build CLI, an offline deployment-integrity boundary, a validated local runtime-session host, deterministic safety-gated local control composition, an asynchronous external action lifecycle, restart-safe execution reconciliation, a vendor-neutral hardware integration boundary, a headless production host kernel, deterministic production resource limits, and the Ganglion v1.0.0 release compatibility baseline:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, accumulator/timeout/latch/leaky-accumulator neuron kinds, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, quantized lazy leak, positive-delay delivery, zero-delay microsteps, generic temporal wakeups, snapshot format v2, and propagation-cycle protection.
- Ganglion.Circuits: resettable timeout, heartbeat/watchdog, debounce, set/reset latch, and timed sequence builders.
- Ganglion.Simulation: explicit virtual-time control, snapshot JSON round-trip, operation journaling, and deterministic replay.
- Ganglion.Observability: passive trace capture and causal explanation over generated spikes.
- Ganglion.Adapters: sensory encoding/reconciliation, ActionIntent projection, deterministic resource arbitration, synchronous executor contracts, asynchronous `IActionDispatcher` receipts, and outcome feedback.
- Ganglion.Safety: deterministic fail-closed policy evaluation with explicit safety context and stable denial reasons.
- Ganglion.Simulation: closed-loop virtual sensor -> runtime -> intent -> safety -> executor -> outcome -> runtime simulation.
- Ganglion.Authoring: deterministic lexer/parser, source spans, syntax trees, and syntax diagnostics for Ganglion Authoring Language v1.
- Ganglion.Compiler: deterministic symbol binding/lowering, stable IDs, source maps, canonical artifact schema v2, content-addressed NetworkVersion/ArtifactVersion values, runtime-semantic target enforcement, reachability analysis, conservative zero-delay SCC detection, action/resource topology reporting, and Advisory/Strict verification modes.
- Ganglion.Deployment: canonical `.gngc` validation, embedded hash verification, compatibility checks, exact-byte SHA-256 identity, deterministic `.gngm` manifests, and manifest matching.
- Ganglion.Hosting: validated artifact activation, caller-driven deterministic runtime sessions, `SemanticInput` admission, exactly-once `ActionIntent` projection, and in-memory session checkpoint/restore.
- Ganglion.Control: deterministic synchronous and asynchronous safety-gated orchestration. The M12 lifecycle path separates authorized dispatch from later external `ActionOutcome` ingress; M13 adds recovery checkpoints, a `Reconciling` actuation barrier, external execution reconciliation, and replay-safe `DispatchOrRecover` using deterministic `ActionIntentId` idempotency.
- Ganglion.Recovery: deterministic compact UTF-8 recovery-checkpoint serialization for runtime/ledger/outcome restart state without owning storage or external execution.
- Ganglion.Hardware: vendor-neutral connection-generation/snapshot/sequence ingress plus an in-memory reference recoverable dispatcher implementing M13 idempotency/reconciliation contracts without vendor SDK dependencies.
- Ganglion.Production: validated artifact+manifest activation, explicit recovery orchestration, hardware ingress composition, atomic recovery-checkpoint persistence fences, passive health, graceful stop, and deterministic artifact/manifest/checkpoint/binding/run limits.
- Ganglion.Release: top-level Ganglion v1.0.0 compatibility matrix and deterministic compact JSON release-baseline output sourced from subsystem-owned version constants.
- Ganglion.Vendors.Abstractions: post-v1 `IVendorAdapter` contract composing M14 hardware ingress with M13 recoverable action dispatch through explicit dependency injection.
- Ganglion.Vendors.Virtual: built-in deterministic vendor semantic reference with reconnect snapshots, caller-driven frames, fault injection, action dispatch, outcome evidence, and reconciliation.
- Ganglion.LogSchema: post-v1 immutable execution-log schema with canonical compact JSON records, contiguous sequence identity, and deterministic SHA-256 hash chaining independent of runtime/control mutation semantics.
- Ganglion.LocalHost: manually operated local executable/session that composes Production + one vendor adapter, supports graceful local stop, and emits immutable execution facts without verifier/pattern participation.
- Ganglion.Analysis: offline `.gnga` compiler and canonical self-contained `.gngp` artifact. Each pattern embeds the exact target canonical `.gngc`, binds deployment identity, normalizes property rules, and computes a deterministic PatternArtifactVersion.
- Ganglion.LogVerifier: independent offline verifier over frozen immutable log + `.gngp`; validates integrity, universal Ganglion conformance, then NCS-specific Forbid/RequireCount/Before/EventuallyAfter/MaxOpen rules without executing the NCS.
- Ganglion.Cli: deterministic `compile`, `verify`, `inspect`, `manifest`, `validate`, and `version` commands, strict UTF-8 input, canonical deployment outputs, JSON/text reporting, and stable exit codes.
- Ganglion.Runtime.Tests: M1-M16 semantic, temporal, recovery, causality, external-boundary, safety, compiler, artifact, leaky-neural, topology-verification, deployment-integrity, hosting, control-composition, asynchronous-lifecycle, restart-reconciliation, CLI, and closed-loop determinism tests.

Actual vendor hardware drivers, UI, distributed execution, additional advanced neural profiles, and learning remain outside the v1.0.0 baseline. Post-v1 M17 now adds a replaceable vendor contract and built-in deterministic Virtual Vendor without changing the frozen v1 matrix. M6 intentionally does not include online learning, STDP, stochastic firing, or live topology mutation.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with `docs/SDD/README.md` for the system design map, then `docs/EXECUTION_SEMANTICS.md` for normative runtime behavior.

M1-M16 define the Ganglion **v1.0.0** baseline. Its compatibility matrix is CLI `1.1.0`, Runtime SemanticVersion `0.4`, snapshot format `2`, Compiler `1.2.0`, compiled artifact schema `2`, Authoring Language `1`, Standard Library `1`, Deployment Manifest schema `1`, Runtime Session contract `1`, Control Session contract `1`, Action Lifecycle contract `1`, Recovery contract `1`, Recovery Checkpoint format `1`, Hardware Integration contract `1`, and Production Host contract `1`. Ganglion Authoring Language v1 exposes pulse/Boolean inputs, accumulator and leaky-accumulator neurons, weighted/delayed connections, standard temporal circuits, qualified module references, and action bindings without hidden PLC-style temporal semantics. See `examples/TransferCell.ganglion`.


## CLI

Build a canonical deployment artifact:

    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- compile examples/TransferCell.ganglion --strict --output TransferCell.gngc

Verify source without writing an artifact:

    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- verify examples/TransferCell.ganglion --strict --format json

Show compatibility versions:

    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- version

A `.gngc` file is the canonical compiled artifact. Generate and validate its deterministic deployment manifest with:

    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- manifest TransferCell.gngc --output TransferCell.gngm
    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- validate TransferCell.gngc --manifest TransferCell.gngm --format json

Inspect an artifact without writing files:

    dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- inspect TransferCell.gngc --format json

M9 verifies integrity and compatibility. M10 activates a validated artifact as an in-process, caller-driven `GanglionRuntimeSession`. M11 provides a synchronous safety-gated control path. M12 adds an asynchronous dispatch/outcome lifecycle. M13 adds deterministic recovery checkpoints plus `IRecoverableActionDispatcher`, so stale-checkpoint replay adopts an existing external execution instead of re-sending the physical command. M14 defines the vendor-neutral hardware boundary, M15 composes the headless production host, and M16 hardens that stack into the v1.0.0 release baseline.


## v1 release baseline

Print the machine-readable Ganglion v1.0.0 compatibility matrix:

    dotnet run --project src/Ganglion.Release/Ganglion.Release.csproj

The v1.0.0 baseline is a deterministic control-platform release contract. It does **not** claim hard real-time guarantees on a general-purpose OS, functional-safety certification, or bundled vendor PLC/robot/drive drivers.


## Focused post-v1 direction

Post-v1 development is intentionally narrow:

```text
M17  replaceable vendor adapter + built-in Virtual Vendor — complete
M18  manually operated local executable + immutable execution log — complete
M19  verifier-side self-contained analysis patterns + independent static log verifier/pilot — complete
```

The next host is not a deployment/service platform. It is a local process that can be started and stopped manually. Service managers, remote deployment, HA, and UI remain deferred.

Final pilot acceptance will use frozen execution evidence. A normal NCS run sees only its `.gngc`/normal local configuration and produces an append-only/hash-chained immutable log; it never loads `.gngp` or verifier settings. Separately, analysis source is compiled against the exact target `.gngc` into a self-contained `.gngp` that embeds those canonical target bytes as verifier-side static context. After the run, the independent LogVerifier consumes only `.gngp` + frozen log and applies integrity, universal Ganglion conformance, and NCS-specific property rules. Patterns constrain invariants, lifecycle, causality, logical-time relationships, concurrency, and forbidden behavior rather than prescribing one exact golden trace.


## Offline analysis and log verification

M19 keeps execution and verification as mutual black boxes during the run:

```text
target.gngc ---------------------> normal NCS execution ---------------------> execution.gnglog

target.gngc + target.gnga ------> Ganglion.Analysis ------> target.gngp

target.gngp + execution.gnglog -> Ganglion.LogVerifier -> PASS / FAIL
```

The NCS/LocalHost never receives `.gngp` or verifier settings. M19 v1 `.gngp` embeds the exact canonical target `.gngc` so the verifier needs only the frozen log and pattern artifact.

Compile a verifier-side pattern:

    dotnet run --project src/Ganglion.Analysis/Ganglion.Analysis.csproj -- compile target.gnga --artifact target.gngc --output target.gngp --format json

Verify frozen execution evidence:

    dotnet run --project src/Ganglion.LogVerifier/Ganglion.LogVerifier.csproj -- verify execution.gnglog --pattern target.gngp --format json
