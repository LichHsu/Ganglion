# Ganglion NCS

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**. Neural computation may decide an action intent; a separate deterministic safety boundary decides whether that intent may reach the physical world.

## Current implementation

M1 through M11 now provide the deterministic reference runtime, temporal circuit semantics, state recovery/observability, deterministic external control boundaries, a deterministic authoring compiler, deterministic time-decaying neural evidence, deterministic static topology verification, a CI-ready build CLI, an offline deployment-integrity boundary, a validated local runtime-session host, and a deterministic safety-gated local control composition:

- Ganglion.Core: logical time, stable IDs, immutable network definitions, accumulator/timeout/latch/leaky-accumulator neuron kinds, spikes, neuron state, and semantic faults.
- Ganglion.Runtime: deterministic priority scheduler, same-time batching, threshold integration, quantized lazy leak, positive-delay delivery, zero-delay microsteps, generic temporal wakeups, snapshot format v2, and propagation-cycle protection.
- Ganglion.Circuits: resettable timeout, heartbeat/watchdog, debounce, set/reset latch, and timed sequence builders.
- Ganglion.Simulation: explicit virtual-time control, snapshot JSON round-trip, operation journaling, and deterministic replay.
- Ganglion.Observability: passive trace capture and causal explanation over generated spikes.
- Ganglion.Adapters: sensory encoding/reconciliation, ActionIntent projection, deterministic resource arbitration, executor contracts, and outcome feedback.
- Ganglion.Safety: deterministic fail-closed policy evaluation with explicit safety context and stable denial reasons.
- Ganglion.Simulation: closed-loop virtual sensor -> runtime -> intent -> safety -> executor -> outcome -> runtime simulation.
- Ganglion.Authoring: deterministic lexer/parser, source spans, syntax trees, and syntax diagnostics for Ganglion Authoring Language v1.
- Ganglion.Compiler: deterministic symbol binding/lowering, stable IDs, source maps, canonical artifact schema v2, content-addressed NetworkVersion/ArtifactVersion values, runtime-semantic target enforcement, reachability analysis, conservative zero-delay SCC detection, action/resource topology reporting, and Advisory/Strict verification modes.
- Ganglion.Deployment: canonical `.gngc` validation, embedded hash verification, compatibility checks, exact-byte SHA-256 identity, deterministic `.gngm` manifests, and manifest matching.
- Ganglion.Hosting: validated artifact activation, caller-driven deterministic runtime sessions, `SemanticInput` admission, exactly-once `ActionIntent` projection, and in-memory session checkpoint/restore.
- Ganglion.Control: deterministic `RuntimeSession -> arbitration -> Safety Kernel -> executor -> ActionOutcome -> feedback` orchestration with fail-stop integration faults and no implicit retry.
- Ganglion.Cli: deterministic `compile`, `verify`, `inspect`, `manifest`, `validate`, and `version` commands, strict UTF-8 input, canonical deployment outputs, JSON/text reporting, and stable exit codes.
- Ganglion.Runtime.Tests: M1-M11 semantic, temporal, recovery, causality, external-boundary, safety, compiler, artifact, leaky-neural, topology-verification, deployment-integrity, hosting, control-composition, CLI, and closed-loop determinism tests.

Real hardware, UI, persistence, distributed execution, additional advanced neural profiles, and learning remain later milestones. M6 intentionally does not include online learning, STDP, stochastic firing, or live topology mutation.

## Build and test

Requires .NET 10 SDK.

    dotnet test Ganglion.slnx

Start with `docs/SDD/README.md` for the system design map, then `docs/EXECUTION_SEMANTICS.md` for normative runtime behavior.

M1-M11 are implemented and green. The current compatibility matrix is CLI `1.1.0`, Runtime SemanticVersion `0.4`, snapshot format `2`, Compiler `1.2.0`, compiled artifact schema `2`, Authoring Language `1`, Standard Library `1`, Deployment Manifest schema `1`, Runtime Session contract `1`, and Control Session contract `1`. Ganglion Authoring Language v1 exposes pulse/Boolean inputs, accumulator and leaky-accumulator neurons, weighted/delayed connections, standard temporal circuits, qualified module references, and action bindings without hidden PLC-style temporal semantics. See `examples/TransferCell.ganglion`.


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

M9 verifies integrity and compatibility. M10 activates a validated artifact as an in-process, caller-driven `GanglionRuntimeSession`. M11 optionally composes that runtime with deterministic arbitration, `ISafetyKernel`, an injected `IActionExecutor`, and outcome feedback. No vendor hardware driver, remote deployment, signing, automatic retry, or persistent machine restart semantics are implemented.
