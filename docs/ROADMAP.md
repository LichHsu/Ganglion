# Roadmap

The roadmap is ordered to minimize semantic drift when code is generated with AI assistance.

## Current planning status — M28 Product Activation Context ACTIVE; deployment/hardware remains PAUSED

**Status:** M27 Design–Execution Evidence Reconciliation is complete. M28 Product Activation Context is the active promoted pure-software milestone under `docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md` and `docs/M28_ACCEPTANCE.md`. Deployment/hardware work remains PAUSED.

M22 uses the completed M21 Equipment semantics in a realistic pure-software stocker pilot. It adds usability/tooling/local-control/UI surfaces only and does not authorize new Runtime semantics, Procedure/Job/Alarm engines, real hardware, remote management, or target-specific performance work.

Deployment- and hardware-dependent work remains paused because there is currently no target hardware/test environment available for authoritative validation. These items MUST NOT be treated as the default next milestone.

Paused scope includes:

- real hardware vendor adapters and field/HIL validation;
- Windows Service / systemd packaging;
- container orchestration and remote deployment;
- remote management/control APIs or management plane;
- HA/failover, distributed runtime, and remote synapses;
- automatic vendor discovery/loading frameworks;
- deployment signing/key-management work tied to a future deployment design;
- hardware- or deployment-dependent certification claims.

Work that remains active during this hold is maintenance, evidence-preserving validation, and the explicitly promoted pure-software M28 Product Activation Context. Other new feature work still requires a separately promoted specification/acceptance cycle.

Deployment/hardware work resumes only after it has a concrete target/test environment and its own owning SDD, acceptance contract, versioning impact, and safety/determinism analysis.

## M28 — Product Activation Context — Active

Detailed design: `docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md`  
Acceptance gate: `docs/M28_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-034-product-activation-context.md`  
Research basis: RFC-008, RN-049, RN-050, RN-053, RN-054, RN-055

- Add immutable ProductParameterSet identity and bounded scalar bindings.
- Add deterministic JobExecutionId and JobActivationContext.
- Bind one JobExecution to exactly one top-level ProcedureInstance.
- Preserve ProductParameterSet / Job / Procedure identities across restart.
- Derive Job terminal result from the owned Procedure terminal result.
- Keep Product state outside Runtime until explicit semantic admission.
- Preserve Runtime SemanticVersion 0.4, Safety/recovery authority, and deployment/hardware pause.
- Do not add parameter substitution, queue/scheduler, multi-Job concurrency, Alarm, Commissioning, Jog, database, RBAC, MES, remote management, or hardware work.

Exit: M28-A through M28-AJ pass with full M1-M27 regression green.

## M27 — Design–Execution Evidence Reconciliation — Complete

Detailed design: `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`  
Acceptance gate: `docs/M27_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-033-design-execution-evidence-reconciliation.md`  
Research basis: `docs/M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md`, `docs/M27_OVERENGINEERING_REVIEW.md`

- Reconcile one valid Project + current M26 static profile with one frozen immutable execution log.
- Require exact ArtifactFileDigest / ArtifactVersion / NetworkVersion agreement before authoritative joins.
- Reuse M19 canonical log parsing, hash-chain integrity, generic conformance, target-artifact validation, and Analysis rule evaluation.
- Map Observation evidence through canonical InputBindingId -> SemanticInputAccepted.bindingId.
- Map Operation evidence through canonical ActionBindingId -> ActionIntentProduced.bindingId and existing intentId/executionId lifecycle records.
- Associate Project AnalysisRule subjects with existing M19 Pass/Fail/NotEvaluated results.
- Introduce a separate deterministic DesignExecutionEvidenceReportContractVersion 1.
- Add a read-only CLI-first surface: `ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]`.
- Keep `NotObservedInEvidence` distinct from NotUsed, unreachable, failed, untested, and never executed.
- Do not reconstruct Procedure steps or Condition state from indirect runtime evidence.
- Do not add ExecutionLog records/schema changes, database/history, cross-run aggregation, generic graph/query infrastructure, scoring/recommendations, live watching, or Web UI in v1.
- Keep Runtime SemanticVersion at `0.4`, ExecutionLog schema at `1`, and M26 report/catalog contracts unchanged.

Exit: M27-A through M27-AP PASS with full M1-M26 regression, Cross-run Determinism, and Performance Characterization green. Final evidence: `docs/M27_FINAL_ACCEPTANCE_EVIDENCE.md`.

## M26 — Capability Usage Profile — Complete

Detailed design: `docs/SDD/33_CAPABILITY_USAGE_PROFILE.md`  
Acceptance gate: `docs/M26_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-032-capability-usage-profile.md`

- Add an explicit versioned catalog of currently implemented user-facing Ganglion capabilities.
- Analyze existing `.ganglion` Authoring v1, Equipment v2, and Project v1 inputs through existing parser/compiler/project authorities.
- Distinguish Applicable / NotApplicable from evidence availability and Used / NotUsed / Undetermined.
- Report only direct authored/configured capability usage; keep compiler-generated executable structure separate.
- Add deterministic entity, relationship, Procedure-depth, Project-configuration, and existing M7 structural metrics.
- Reuse M7 NetworkVerificationReport rather than inventing a second reachability/verifier implementation.
- Add canonical JSON plus deterministic text output through `ganglion capabilities`.
- Add a read-only WebApi Project Profile surface derived from the current ProjectSession, separate from Live state and M19 Analysis rule editing.
- Do not produce completion percentages, grades, maturity/risk scores, “use more features” recommendations, warnings for NotUsed capabilities, or runtime-exercise claims from static source.
- Keep Runtime SemanticVersion at `0.4` and preserve existing Safety/recovery/log/LocalCore authority.

Exit: M26-A through M26-AQ PASS with full M1-M25 regression, Cross-run Determinism, and Performance Characterization green. Final evidence: `docs/M26_FINAL_ACCEPTANCE_EVIDENCE.md`.


## M25 — Procedure Semantic Slice — Complete

Detailed design: `docs/SDD/32_PROCEDURE_SEMANTIC_SLICE.md`  
Acceptance gate: `docs/M25_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-031-procedure-semantic-slice.md`

- Promote the research-complete RFC-003 first Procedure direction.
- Add canonical ProcedureDefinition / ProcedureInstance / OperationInvocation identity.
- Support only ordered invoke, await, bounded await, Complete, and Fail.
- Lower Procedure progression into existing deterministic Runtime semantics.
- Preserve the existing Operation -> ActionIntent -> arbitration -> Safety -> dispatch/recovery path.
- Preserve explicit Condition Satisfied / Unsatisfied / Unknown behavior.
- Preserve restart idempotency across Procedure progression.
- Keep Runtime SemanticVersion at `0.4` unless a separately governed semantic change is proven necessary.
- Do not add branching, loops, parallelism, retry, compensation, Job/ProductParameterSet, Alarm, Jog, real hardware, remote management, or owner mobility.

Exit: M25-A through M25-AH pass with full M1-M24 regression green. Final evidence: `docs/M25_FINAL_ACCEPTANCE_EVIDENCE.md`.


## M0 — Specification freeze

- Execution semantics v0.1 reviewed.
- Domain terminology agreed.
- Safety boundary explicit.
- Golden acceptance scenarios written before runtime implementation.

## M1 — Deterministic reference runtime — Complete

- Logical time value object.
- Deterministic event/spike sequence allocation.
- Immutable spike and synapse definitions.
- Network validation.
- Priority scheduler with timestamp/microstep/phase ordering.
- Same-batch integration and neuron firing.
- Zero-delay propagation and cycle limits.

Exit: acceptance scenarios A, C, and D pass.

## M2 — Temporal circuits — Complete

- Virtual-time simulation harness.
- Generic deterministic temporal wakeups.
- Resettable timeout profile and timer/timeout circuit primitives.
- Set/reset latch profile.
- Debounce and heartbeat/watchdog patterns.
- Simple timed sequence pattern.

Exit: acceptance scenario B passes without wall-clock waits.

## M3 — State recovery and observability — Complete

- Snapshot/restore.
- Passive trace recorder.
- Deterministic replay.
- Causal explanation primitives.

Exit: snapshot/replay equivalence tests pass.

## M4 — External boundaries — Complete

- Sensory adapter contracts with explicit edge/level reconciliation semantics.
- Deterministic `ActionIntent` projection and independent intent identity.
- Exclusive-resource deterministic arbitration.
- Deterministic fail-closed safety-kernel skeleton.
- Virtual action executor and correlated outcome feedback.
- Closed-loop virtual simulation advancing one logical timestamp at a time.

Exit: M4-A through M4-G and repeated closed-loop determinism tests pass.

## M5 — Industrial authoring layer — Complete

Detailed design: `docs/SDD/08_AUTHORING_AND_COMPILATION.md`  
Acceptance gate: `docs/M5_ACCEPTANCE.md`

- Ganglion Authoring Language v1 textual DSL.
- Deterministic parser, symbol table, semantic validation, and lowering.
- Stable symbolic executable IDs independent of source location/order.
- Standard circuit lowering to existing Core/Circuits semantics.
- Sensory/action binding manifests.
- Canonical compiled artifact serialization.
- Content-addressed NetworkVersion and ArtifactVersion.
- Deterministic diagnostics and source maps.
- Execution-equivalence verification against hand-built M1-M4 definitions.

Exit: M5-A through M5-N, decimal canonicalization, and compiler-target compatibility tests pass with no runtime SemanticVersion change.

## M6 — Deterministic advanced neural semantics — Complete

Detailed design: `docs/SDD/13_ADVANCED_NEURAL_SEMANTICS.md`  
Acceptance gate: `docs/M6_ACCEPTANCE.md`

- Add one explicit `LeakyAccumulator` profile with deterministic quantized linear decay.
- Preserve sparse event-driven execution; no scan/tick loop.
- Persist independent leak-anchor state through snapshot/replay.
- Add authoring/compiler support and canonical leak-parameter hashing.
- Advance runtime SemanticVersion to 0.4 and compiled artifact/snapshot schemas explicitly.
- Keep existing Accumulator/Timeout/Latch behavior unchanged.
- Keep online learning, STDP, probabilistic firing, adaptive parameters, and live topology mutation out of scope.

Exit: M6-A through M6-M, causal-expiry coverage, and M1-M5 regressions pass with Runtime SemanticVersion 0.4, snapshot format 2, Compiler 1.1.0, and artifact schema 2.

## Deferred

- Distributed runtime and remote synapses.
- GPU acceleration.
- Full visual/graphical Studio authoring beyond the completed M24 typed local web surface.
- Real hardware vendor adapters.
- Persistent configuration/database.
- Functional-safety certification program.


## M7 — Static verification and topology analysis — Complete

Detailed design: `docs/SDD/14_STATIC_VERIFICATION.md`  
Acceptance gate: `docs/M7_ACCEPTANCE.md`

- Deterministic reachability from explicit external roots.
- Unreachable-neuron and unreachable-action diagnostics.
- Conservative zero-delay SCC detection.
- Shared exclusive-resource contention groups.
- Cross-module dependency graph.
- Advisory and strict verification policies.
- Hash-neutral machine-readable verification report.
- No runtime SemanticVersion change.

Exit: M7-A through M7-L pass with M1-M6 regressions green, CompilerVersion 1.2.0, Runtime SemanticVersion 0.4, snapshot format 2, and artifact schema 2.


## M8 — Build and deployment tooling — Complete

Detailed design: `docs/SDD/15_BUILD_AND_DEPLOYMENT_TOOLING.md`  
Acceptance gate: `docs/M8_ACCEPTANCE.md`

- `ganglion compile` produces canonical `.gngc` deployment artifacts.
- `ganglion verify` exposes deterministic M7 verification in CI.
- Advisory/Strict behavior maps directly to Compiler options.
- Deterministic directory discovery and strict UTF-8 input.
- Stable text/JSON reporting and process exit codes.
- CI smoke validates the executable surface.
- No remote deployment, runtime hosting, or semantic version change.

Exit: M8-A through M8-L and full CLI compile/verify smoke pass with CLI 1.0.0, Compiler 1.2.0, Runtime SemanticVersion 0.4, and artifact schema 2.


## M9 — Deployment integrity and compatibility — Complete

Detailed design: `docs/SDD/16_DEPLOYMENT_INTEGRITY_AND_COMPATIBILITY.md`  
Acceptance gate: `docs/M9_ACCEPTANCE.md`

- Independently validate canonical `.gngc` bytes.
- Verify embedded NetworkVersion/ArtifactVersion integrity.
- Enforce runtime/language/standard-library compatibility.
- Compute exact-byte ArtifactFileDigest.
- Generate deterministic `.gngm` deployment manifests.
- Verify artifact/manifest identity and provenance.
- Add `inspect` / `manifest` / `validate` CLI commands.
- No remote deployment or digital signing.

Exit: M9-A through M9-M, full regression suite, manifest smoke, and artifact+manifest validation smoke pass with CLI 1.1.0 and Deployment Manifest schema 1.


## M10 — Runtime session and local activation — Complete

Detailed design: `docs/SDD/17_RUNTIME_SESSION_AND_LOCAL_ACTIVATION.md`  
Acceptance gate: `docs/M10_ACCEPTANCE.md`

- Activate only M9-validated canonical artifacts/manifests.
- Encapsulate ReferenceRuntime behind a caller-driven RuntimeSession.
- Accept external input only as SemanticInput through RuntimeInputGateway.
- Project each generated spike to ActionIntent exactly once.
- Deterministic Active/Faulted/Stopped lifecycle.
- Session checkpoint/restore preserves intent-projection cursor.
- Host stops at ActionIntent; no SafetyKernel/executor dependency.
- No background loop, remote transport, or semantic-version change.

Exit: M10-A through M10-M, full regression suite, and M9 deployment smoke pass with Runtime Session contract 1 and Runtime SemanticVersion 0.4.


## M11 — Safety-gated control composition — Complete

Detailed design: `docs/SDD/18_SAFETY_GATED_CONTROL_COMPOSITION.md`  
Acceptance gate: `docs/M11_ACCEPTANCE.md`

- Compose owned M10 RuntimeSession with M4 arbitration, Safety Kernel, executor, and outcome feedback.
- Process each runtime ActionIntent batch through arbitration exactly once.
- Enforce SafetyDecision Allowed immediately before executor invocation.
- Validate executor ActionOutcome identity/correlation/time before feedback.
- Close feedback through ordinary SemanticInput only.
- Fail-stop on runtime/integration faults and deterministic quiescence limit.
- No physical driver, retry, background loop, or control-session persistence.
- No runtime semantic-version change.

Exit: M11-A through M11-Q, full regression suite, and M9 deployment smoke pass with Control Session contract 1, Runtime Session contract 1, and Runtime SemanticVersion 0.4.


## M12 — Asynchronous action lifecycle — Complete

Detailed design: `docs/SDD/19_ASYNCHRONOUS_ACTION_LIFECYCLE.md`  
Acceptance gate: `docs/M12_ACCEPTANCE.md`

- Preserve M11 synchronous executor path.
- Add IActionDispatcher with validated ActionDispatchReceipt.
- Track pending ActionExecutionId -> ActionIntent lifecycle state.
- Accept ActionOutcome later through explicit SubmitOutcome ingress.
- Enforce identity, correlation, timestamp, and legal lifecycle transitions.
- Ignore exact duplicate outcomes idempotently; fault conflicting duplicates.
- Feed valid outcomes back only through SemanticInput.
- Runtime may quiesce while external executions remain pending.
- No persistence/reconciliation/cancellation/vendor driver yet.

Exit: M12-A through M12-T, full regression suite, and M9 deployment smoke pass with Action Lifecycle contract 1 and no Runtime/Hosting/Control contract version changes.


## M13 — Execution reconciliation and restart recovery — Complete

Detailed design: `docs/SDD/20_EXECUTION_RECONCILIATION_AND_RESTART_RECOVERY.md`  
Acceptance gate: `docs/M13_ACCEPTANCE.md`

- Persist deterministic lifecycle recovery checkpoint bytes.
- Restore runtime checkpoint + execution ledger + accepted outcome dedupe history.
- Enter a hard Reconciling barrier before any new runtime execution/actuation.
- Query known pending external executions explicitly and fail closed on missing/ambiguous evidence.
- Allow recovered outcome feedback only through SemanticInput.
- Use deterministic ActionIntentId as external idempotency key through DispatchOrRecover.
- Adopt existing execution instead of redispatching across stale-checkpoint crash windows.
- No background polling, vendor adapter, storage scheduling, retry, or cancellation.

Exit: M13-A through M13-T, full regression suite, and deployment CLI smoke pass with Recovery contract 1 and Recovery Checkpoint format 1.


## M14 — Hardware integration boundary — Complete

Detailed design: `docs/SDD/21_HARDWARE_INTEGRATION_BOUNDARY.md`  
Acceptance gate: `docs/M14_ACCEPTANCE.md`

- Vendor-neutral HardwareSignalId -> BooleanSensoryBinding mapping.
- Explicit Disconnected/Synchronizing/Ready/Faulted connection lifecycle.
- Strictly increasing connection generations.
- Authoritative startup/reconnect snapshots for level bindings.
- Global per-generation frame sequence with stale/duplicate/gap semantics.
- Explicit quality preservation through existing BooleanSensoryAdapter.
- Deterministic in-memory ReferenceRecoverableHardwareDispatcher.
- No vendor SDK, network protocol, wall-clock loop, or hardware claim.

Exit: M14-A through M14-T, full regression suite, and deployment CLI smoke pass with Hardware Integration contract 1.


## M15 — Production host kernel — Complete

Detailed design: `docs/SDD/22_PRODUCTION_HOST_KERNEL.md`  
Acceptance gate: `docs/M15_ACCEPTANCE.md`

- Validate and activate only artifact+manifest deployment pairs.
- Compose M14 hardware ingress with M13 restart-safe lifecycle control.
- Add deterministic host Created/Recovering/Ready/Faulted/Stopped state.
- Add IRecoveryCheckpointStore plus same-directory atomic file implementation.
- Persist checkpoint before successful caller-visible mutating operations return.
- Permit recovery checkpoint creation while lifecycle is Reconciling.
- Expose passive health/status and idempotent graceful stop.
- Remain caller-driven: no background polling, timers, service framework, or vendor SDK.

Exit: M15-A through M15-T, full regression suite, and deployment CLI smoke pass with Production Host contract 1.


## M16 — Production hardening and v1 release gate — Complete

Detailed design: `docs/SDD/23_PRODUCTION_HARDENING_AND_V1_RELEASE.md`  
Acceptance gate: `docs/M16_ACCEPTANCE.md`

- Freeze Ganglion product ReleaseVersion 1.0.0 as a compatibility matrix.
- Add deterministic ProductionHostLimits for artifact/manifest/checkpoint/binding/run bounds.
- Fail-stop with ResourceLimitExceeded before bounded operations exceed configured limits.
- Add machine-readable Ganglion.Release baseline output.
- Prove stale-checkpoint physical-dispatch crash window does not duplicate external action.
- Add 256+ frame deterministic soak and byte-identical final checkpoint comparison.
- Add dependency/fault-injection/release audits.
- Preserve Runtime SemanticVersion 0.4 and M1-M15 behavior.

Exit: M16-A through M16-T, full M1-M15 regression, CLI deployment smoke, and release-baseline smoke pass. Ganglion v1.0.0 baseline established.


# Post-v1 focused roadmap

The post-v1 direction deliberately stays local and compositional. Ganglion v1.0.0 remains frozen as the M1-M16 baseline.

## M17 — Pluggable vendor adapter + Virtual Vendor — Complete

- Define a vendor adapter contract that is injected above the vendor-neutral M14 boundary.
- Keep Ganglion.Core/Runtime/Hardware/Production free of concrete vendor dependencies.
- A vendor adapter supplies hardware bindings, explicit connect/disconnect/snapshot/incremental observation delivery, and M13-compatible recoverable action dispatch/reconciliation.
- Provide Ganglion.Vendors.Virtual as a first-class reference implementation, not a scattered test mock.
- Virtual Vendor supports explicit signal mutation, reconnect generations, sequenced frames, action dispatch, lifecycle outcomes, reconciliation, and deterministic fault injection.
- Do not add dynamic plugin discovery, service frameworks, remote APIs, or deployment management.

Detailed design: `docs/SDD/24_PLUGGABLE_VENDOR_AND_VIRTUAL_VENDOR.md`  
Acceptance gate: `docs/M17_ACCEPTANCE.md`

Exit: M17-A through M17-T, full M1-M16 regressions, CLI deployment smoke, and release-baseline smoke pass with Vendor Adapter contract 1.

## M18 — Local executable host + immutable execution log — Complete

- Add a small manually started/stopped local executable.
- Load local artifact/manifest/config and one injected/configured vendor adapter.
- Compose the existing Ganglion.Production kernel; do not introduce Windows Service/systemd/container orchestration yet.
- Support normal manual shutdown such as Ctrl+C through existing graceful-stop semantics.
- Emit an append-only immutable execution log representing execution facts only.
- Log production must not alter runtime scheduling or control decisions.
- Execution-log records use canonical encoding, monotonic record sequence, and a hash chain/root identity suitable for offline verification.
- Do not add remote control, auto-update, daemon management, HA, or a management plane.

Detailed design: `docs/SDD/25_LOCAL_EXECUTABLE_AND_IMMUTABLE_LOG.md`  
Acceptance gate: `docs/M18_ACCEPTANCE.md`

Exit: M18-A through M18-T and M1-M17 regressions pass; a local process can run without verifier intervention, stop cleanly, and produce a frozen immutable execution log.

## M19 — Independent analysis pattern + static log verification — Complete

- NCS execution remains completely unaware of analysis patterns.
- LocalHost runs only the validated `.gngc`/manifest/vendor configuration and emits the normal immutable M18 log.
- Define Analysis Pattern Source v1 (`.gnga`) and compile it offline against one exact canonical target `.gngc`.
- Produce a self-contained canonical `.gngp` that embeds the exact target `.gngc` bytes, target identity, normalized rules, and PatternArtifactVersion.
- Define independent LogVerifier integrity, generic Ganglion conformance, and NCS-specific pattern-conformance phases.
- LogVerifier consumes only frozen log + `.gngp`; it never starts or calls LocalHost/Production/Runtime/Control/Safety/Hardware/Vendor code.
- Support invariant/property rules rather than requiring one exact golden trace: Forbid, RequireCount, Before, EventuallyAfter, and MaxOpen.
- Permit the same frozen log to be re-evaluated later with different compatible patterns targeting the same exact `.gngc`.
- Final pilot acceptance starts the verifier only after the normal NCS run has produced frozen evidence.

Detailed design: `docs/SDD/26_INDEPENDENT_ANALYSIS_PATTERN_AND_STATIC_LOG_VERIFICATION.md`  
Acceptance gate: `docs/M19_ACCEPTANCE.md`

Conceptual model:

```text
              normal execution
target.gngc ---------------------> NCS / LocalHost
                                      |
                                      v
                               immutable log
                                      |
                                      +---------------------+
                                                            |
target.gngc + target.gnga ---> target.gngp                  |
                                |                           |
                                +------> LogVerifier <------+
                                           |
                         integrity + generic + pattern
                                           |
                                    PASS / FAIL
```

The NCS/LocalHost side has no `.gngp` input or setting.

Exit: M19-A through M19-T, full M1-M18 regressions, CLI deployment smoke, and release-baseline smoke pass; independent offline verification proves frozen evidence conforms without pattern/verifier participation in execution.

## M20 — Local named-pipe control surface — Complete

- Separate LocalHost ownership from operator clients with a local named-pipe request/response boundary.
- Add a BCL-only `Ganglion.LocalControl` contract/client library.
- Add a thin `ganglionctl` executable that does not reference LocalHost internals.
- Keep the existing build/deployment `ganglion` CLI and frozen v1.0.0 compatibility baseline unchanged.
- Preserve caller-driven semantics, Safety, recovery, checkpoint fences, deterministic logical time, and immutable execution evidence.
- Do not add GUI implementation, TCP/HTTP/gRPC, remote management, OS service wrappers, vendor discovery, or deployment orchestration.

Detailed design: `docs/SDD/27_LOCAL_NAMED_PIPE_CONTROL.md`  
Acceptance gate: `docs/M20_ACCEPTANCE.md`

## M21 — Equipment semantic slice — Complete

- Add canonical Equipment Definition / Role / Observation / Condition / leaf Operation semantics.
- Add `Ganglion.Equipment` as a high-level semantic contract layer without Runtime dependency.
- Add the minimal Equipment-first Authoring Language v2 surface.
- Lower deterministically onto existing Network / SensoryBinding / ActionBinding / Runtime semantics.
- Carry canonical Equipment identity and semantic-to-executable projection in a new compiled artifact schema.
- Admit leaf Operation requests through the existing SemanticInput boundary.
- Derive `OperationInvocationId` from `OperationId + admitted root Spike.Sequence`; do not overload `CorrelationSequence`.
- Preserve existing Runtime 0.4, Control, Safety, recovery, and physical-effect authority boundaries.
- Do not add Procedure engine, Job/Product runtime state, Alarm, Studio/UI, Model Explorer, RFC-010 features, RFC-011 performance work, or real hardware/vendor work.

Detailed design: `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`  
Acceptance gate: `docs/M21_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-026-equipment-semantics-above-runtime.md`

Exit: M21-A through M21-AP pass with full M1-M20 regression green.

## M22 — Equipment usability and operator pilot — Complete

Detailed design: `docs/SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md`  
Acceptance gate: `docs/M22_ACCEPTANCE.md`  
Final evidence: `docs/M22_FINAL_ACCEPTANCE_EVIDENCE.md`  
Authority decision: `docs/ADR/ADR-027-seed-and-ui-derived-surfaces.md`

Implementation order:

1. CLI Authoring v2 routing;
2. LocalControl v2 leaf Operation admission;
3. Ganglion.LocalCore explicit Owner/Client startup placement;
4. Equipment Pilot Seed v1;
5. deterministic seed -> real Ganglion project generation;
6. 3-axis / 3-face / 8×4 stocker pilot with Virtual Vendor;
7. deterministic unit/integration/E2E validation across Owner/Client placements;
8. independent Ganglion.Analysis + LogVerifier validation;
9. read-only Equipment description through Ganglion.LocalCore;
10. metadata-driven local operator UI;
11. automated + manual UI validation;
12. classified gap report;
13. final regression/documentation closure.

The seed and UI are derived surfaces, not semantic authority. Ganglion Execution ownership is also independent from carrier process: M22 supports explicit startup Owner/Client placement through Ganglion.LocalCore, but not Auto election or live Owner transfer. Any semantic-model gap or hardware/deployment requirement stops M22 and returns to specification/research before implementation.

Exit: M22-A through M22-BJ pass with full M1-M21 regression green.

## Paused deployment/product scope outside M22

The following items are not part of M21. They remain paused and require a separate explicit resume decision plus a new specification cycle before implementation.

- Windows Service / systemd wrappers.
- Container orchestration and remote deployment.
- Remote management/control APIs.
- HA/failover and distributed runtime/remote synapses.
- Real hardware vendor adapters and field/HIL validation.
- Graphical Studio/UI.
- Automatic vendor discovery/loading frameworks.
- Functional-safety certification.


## Project lifecycle posture

M0-M27 are complete. M1-M16 remain the frozen Ganglion v1.0.0 compatibility baseline. M25 completed the bounded Procedure semantic slice without changing Runtime SemanticVersion 0.4, Safety authority, or recovery authority.

M28 Product Activation Context is the only currently active promoted feature milestone under `docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md` and `docs/M28_ACCEPTANCE.md`. Work outside this bounded M28 scope remains maintenance-by-default; broader Product/Studio and deployment/hardware work remains deferred.

See `docs/PROJECT_LIFECYCLE.md` for the governing boundary.

## M23 — Equipment Project Document v1 — Complete

Detailed design: `docs/SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md`  
Acceptance gate: `docs/M23_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-029-single-file-equipment-project-document.md`

- Make one `.ganglion` file the user-facing project/configuration snapshot for one Equipment.
- Add `ganglion project 1;` without reinterpreting Authoring v1/v2.
- Reuse Authoring v2 Equipment semantics inside the Project.
- Embed the current Virtual Vendor/local deployment configuration and M19 Analysis Source v1 projection.
- Deterministically rebuild existing generated artifacts/configuration from the Project.
- Keep Runtime SemanticVersion 0.4, Safety authority, recovery, artifact schemas, and hardware pause unchanged.

Exit: M23-A through M23-AH pass with full M1-M22 regression, cross-run determinism, and performance characterization green.


## M24 — Local Web Engineering Surface — Complete

Detailed design: `docs/SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md`  
Acceptance gate: `docs/M24_ACCEPTANCE.md`  
Architecture decision: `docs/ADR/ADR-030-local-web-engineering-surface.md`

- Add loopback-only `Ganglion.WebApi`.
- Use static multi-page HTML/CSS/vanilla JavaScript.
- Keep one active M23 ProjectSession in the server.
- Add canonical Project serialization, typed section editing, explicit Save/Save As, and in-memory M23 build.
- Expose Live read/operation endpoints only through Ganglion.LocalCore Client mode.
- Keep Runtime SemanticVersion 0.4, Safety/recovery authority, and deployment/hardware pause unchanged.

Exit: M24-A through M24-AD PASS with full regression, WebApi local smoke, cross-run determinism, and performance characterization green.
