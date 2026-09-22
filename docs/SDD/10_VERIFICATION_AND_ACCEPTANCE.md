# Verification and Acceptance

**Status:** Normative release-gate map

Canonical testing rules are owned by `docs/TESTING.md`.

## Verification layers

### Semantic tests
Protect scheduler, neuron, synapse, time, determinism, faults, snapshot/replay.

### Circuit tests
Prove reusable temporal/control patterns without wall-clock waits.

### Boundary contract tests
Protect adapter/action/safety envelopes and forbidden direct mutation/actuation.

### Closed-loop simulation tests
Exercise sensor -> runtime -> intent -> safety -> virtual executor -> outcome -> runtime.

### Equivalence tests
Any optimized execution path must match the single-threaded reference runtime for supported semantic versions.

## Current release gates

M1:
- acceptance A, C, D.

M2:
- acceptance B and no wall-clock waits.

M3:
- snapshot/restore equivalence;
- pending delay/timeout preservation;
- JSON snapshot round-trip;
- deterministic operation-journal replay;
- passive trace/causal queries.

M4:
- all scenarios M4-A through M4-G in `07_EXTERNAL_BOUNDARIES.md`.

M5:
- all scenarios M5-A through M5-N in `docs/M5_ACCEPTANCE.md`;
- deterministic canonical artifact bytes;
- exact standard-circuit lowering;
- execution equivalence against hand-built M1-M4 definitions.

## CI policy

Every normative behavioral change MUST have a deterministic test. CI must at least restore/build/test the full solution.

Performance is not allowed to weaken semantic assertions.

## Property/invariant candidates

Future property tests should cover:
- deterministic results across insertion permutations;
- no observer effect;
- safety denial prevents executor invocation;
- missing safety context fails closed;
- resource arbitration independent of thread order;
- level-source reconciliation reconstructs persistent state after missed edges;
- ActionOutcome correlation survives replay.
- compiler output is invariant to source-unit discovery order;
- compiler output is invariant to comments/whitespace/file path;
- stable compiler IDs do not depend on source spans;
- canonical artifact/hash output is culture/timezone independent.


M6:
- all scenarios M6-A through M6-M in `docs/M6_ACCEPTANCE.md`;
- pre-M6 neuron-profile regression equivalence;
- leaky snapshot/replay continuity;
- canonical compiler/hash sensitivity to leak parameters;
- no observer effect and no wall-clock/floating-point semantic dependency.


M7:
- all scenarios M7-A through M7-L in `docs/M7_ACCEPTANCE.md`;
- deterministic reachability and SCC normalization;
- Advisory/Strict policy equivalence of report content;
- verification hash-neutrality;
- M1-M6 runtime regression preservation.


M8:
- all scenarios M8-A through M8-L in `docs/M8_ACCEPTANCE.md`;
- deterministic CLI discovery and report serialization;
- failed compile does not overwrite deployment artifact;
- full CI performs CLI compile/verify smoke after tests;
- M1-M7 semantic regression preservation.


M9:
- all scenarios M9-A through M9-M in `docs/M9_ACCEPTANCE.md`;
- canonical artifact byte verification;
- exact-byte ArtifactFileDigest stability;
- manifest round-trip and mismatch detection;
- compatibility failures preserve inspectable artifact metadata;
- M1-M8 regression and CLI smoke preservation.


M10:
- all scenarios M10-A through M10-M in `docs/M10_ACCEPTANCE.md`;
- invalid deployment evidence cannot instantiate runtime state;
- ActionIntent projection is exactly-once across normal execution and checkpoint restore;
- no observer effect or background/wall-clock execution;
- Ganglion.Hosting dependency graph excludes Safety/Simulation/executor ownership;
- M1-M9 regression and deployment smoke preservation.


M11:
- all scenarios M11-A through M11-O in `docs/M11_ACCEPTANCE.md`;
- safety denial and missing/stale context prevent executor invocation;
- resource arbitration consumes complete same-step intent batches;
- executor outcomes are identity/correlation/time validated before feedback;
- runtime and control integration faults fail-stop without retry;
- deterministic quiescence guard replaces wall-clock timeout;
- M1-M10 regression and deployment smoke preservation.


M12:
- all scenarios M12-A through M12-T in `docs/M12_ACCEPTANCE.md`;
- dispatch is separated from later outcome evidence;
- lifecycle ledger validates identity/correlation/status/timestamps;
- exact duplicate outcomes are idempotent and conflicting duplicates fail-stop;
- pending external executions do not block runtime quiescence;
- M1-M11 regression and deployment smoke preservation.


M13:
- all scenarios M13-A through M13-T in `docs/M13_ACCEPTANCE.md`;
- checkpoint round-trip preserves runtime/ledger/deduplication state;
- restored sessions block actuation until explicit reconciliation;
- missing/ambiguous external execution evidence fails closed;
- replayed ActionIntentId uses DispatchOrRecover and cannot duplicate physical command;
- M1-M12 regression and deployment smoke preservation.


M14:
- all scenarios M14-A through M14-T in `docs/M14_ACCEPTANCE.md`;
- level state is authoritative only after generation snapshot reconciliation;
- old generations/duplicates/gaps have explicit deterministic outcomes;
- reference recoverable hardware dispatcher satisfies M13 idempotent intent lookup;
- Ganglion.Hardware remains independent of Runtime/Hosting/Control/Safety/Simulation;
- M1-M13 regression and deployment smoke preservation.


M15:
- all scenarios M15-A through M15-T in `docs/M15_ACCEPTANCE.md`;
- artifact+manifest validation precedes host side effects;
- every successful mutating production operation crosses a checkpoint persistence fence;
- restored sessions remain actuation-blocked until explicit reconciliation completes;
- graceful stop preserves restart state without synthesizing physical actions;
- M1-M14 regression and deployment smoke preservation.


M16:
- all scenarios M16-A through M16-T in `docs/M16_ACCEPTANCE.md`;
- deterministic production resource-limit enforcement;
- stale-checkpoint dispatch crash-window recovery with exactly one external create;
- at least 256 valid sequential hardware frames without wall-clock waits;
- byte-identical final checkpoint under repeated soak;
- live release compatibility matrix from subsystem constants;
- M1-M15 regression, deployment CLI smoke, and release-baseline smoke preservation.


M17:
- all scenarios M17-A through M17-T in `docs/M17_ACCEPTANCE.md`;
- vendor replacement is proven through `IVendorAdapter` rather than concrete Virtual Vendor dependencies;
- Virtual Vendor reconnect/snapshot/frame semantics satisfy M14 unchanged;
- Virtual Vendor recoverable dispatch/reconciliation satisfies M13 unchanged;
- no background/wall-clock/vendor-SDK dependency is introduced;
- M1-M16 v1.0.0 regressions, CLI smoke, and release-baseline smoke remain green.


M18:
- all scenarios M18-A through M18-T in `docs/M18_ACCEPTANCE.md`;
- immutable execution records use canonical JSON, contiguous record sequence, and SHA-256 hash chaining;
- producer records observed facts only and contains no verifier/pattern expectations;
- local Vendor/Production orchestration remains caller-driven and manually stoppable;
- identical operational history yields byte-identical log bytes;
- logging has no semantic observer effect;
- M1-M17 regression, CLI smoke, and release-baseline smoke preservation.


M19:
- all scenarios M19-A through M19-T in `docs/M19_ACCEPTANCE.md`;
- runtime-side dependency audit proves NCS/LocalHost/Production remain completely `.gngp`-blind;
- compiled `.gngp` self-contains exact canonical target `.gngc` and binds ArtifactFileDigest/ArtifactVersion/NetworkVersion;
- verifier validates immutable-log integrity before generic or pattern conformance;
- generic and NCS-specific findings remain separate;
- verifier is offline/static and has no runtime/control/vendor execution dependencies;
- same frozen log may be evaluated by different compatible patterns without rerun;
- end-to-end pilot launches verifier only after normal NCS execution produces frozen log evidence.

M20:
- all scenarios M20-A through M20-T in `docs/M20_ACCEPTANCE.md`;
- LocalHost and `ganglionctl` remain separated through the local named-pipe contract;
- manual local control does not bypass Production/Control/Safety authority;
- local control request/transport identities do not enter Runtime semantic identity;
- M1-M19 regression, deployment CLI smoke, release-baseline, determinism, and performance characterization remain green.

M21:
- all scenarios M21-A through M21-AP in `docs/M21_ACCEPTANCE.md`;
- Authoring v2 Equipment semantics lower deterministically onto the existing executable substrate without Runtime-native Equipment interpretation;
- schema-3 Equipment artifacts preserve explicit semantic projection while schema-2 legacy artifacts remain supported;
- leaf Operation admission uses the existing SemanticInput -> RuntimeInputGateway -> ReferenceRuntime path and derives OperationInvocationId from OperationId + admitted root Spike.Sequence;
- Operation-produced ActionIntent still traverses existing Control/Safety and recovery boundaries;
- full M1-M20 regression, deployment CLI smoke, frozen v1.0.0 release baseline, and cross-run Equipment byte/identity determinism remain green.
