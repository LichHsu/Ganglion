# Ganglion Agent Instructions

This repository is specification-first. AI coding agents must treat the normative documents as contracts, not suggestions.

## Authority order

Read `docs/SDD/00_SPECIFICATION_GOVERNANCE.md` before making architectural or behavioral changes. It defines the complete conflict-resolution policy.

Semantic precedence begins with:

1. `docs/EXECUTION_SEMANTICS.md`
2. `docs/SAFETY_BOUNDARY.md`
3. specification governance
4. `docs/DOMAIN_MODEL.md`
5. normative `docs/SDD/` documents
6. accepted `docs/ADR/`
7. `docs/TESTING.md`

Lower-level architecture, roadmap, vision, README, tests, and implementation cannot silently override higher-order contracts.

Do not silently change execution semantics in code. If a semantic change is required, change the relevant specification first and make the implementation/test change in the same work item.

## Non-negotiable runtime rules

- Core execution uses logical time only.
- No `DateTime.Now`, `DateTime.UtcNow`, `Thread.Sleep`, or `Task.Delay` inside semantic runtime logic.
- Runtime ordering must not depend on thread scheduling, hash iteration order, object addresses, wall-clock timing, or random GUID generation.
- Runtime-generated IDs and tie-breakers must be deterministic.
- Zero-delay propagation must go through the scheduler; never recurse directly into a target neuron.
- External inputs may enter only through defined adapter/input boundaries.
- Neural outputs are `ActionIntent`; they never directly operate physical hardware.
- Hard safety is outside the neural runtime and cannot be bypassed by neural topology or weights.
- The current semantic baseline (0.4) has no online learning, stochastic firing, adaptive parameters, or live topology mutation.

## Implementation approach

Prefer a small single-threaded deterministic reference runtime first. Optimizations are allowed only after equivalence tests prove the observable behavior matches the reference runtime.

Each behavioral change must include deterministic tests. Tests must use virtual logical time and must not sleep.

Do not add runtime special cases for concepts that can be expressed as reusable circuits. Timer, watchdog, latch, debounce, sequence, and ordinary interlock behavior should be compositions of standard primitives unless the specification explicitly says otherwise.

## Scope discipline

Do not introduce UI, databases, distributed execution, ML training, GPU acceleration, hardware drivers, or vendor integration before the core acceptance scenarios are passing.

## Milestone design gate

Before generating code for a new milestone, read the milestone-owning SDD and its acceptance contract. If implementation needs an undefined semantic choice, update design/specification first rather than inventing behavior in code.

M1-M16 are complete and constitute the Ganglion v1.0.0 baseline.

For any M5 maintenance, the owning design remains `docs/SDD/08_AUTHORING_AND_COMPILATION.md` and `docs/M5_ACCEPTANCE.md`. M5 code must not introduce hidden temporal/PLC semantics. Every source construct must lower deterministically to existing Core/Circuits/Adapters contracts. Stable compiled IDs must not depend on file path, source span, unrelated declaration order, randomness, culture, timezone, or current time.

For M6 maintenance, use `docs/SDD/13_ADVANCED_NEURAL_SEMANTICS.md` and `docs/M6_ACCEPTANCE.md` as the owning contracts. Do not reinterpret `LeakyAccumulator` as exponential floating-point LIF or expand it into online learning, STDP, stochastic firing, or live topology mutation.

For M7 maintenance, use `docs/SDD/14_STATIC_VERIFICATION.md` and `docs/M7_ACCEPTANCE.md` as the owning contracts. M7 remains compiler analysis only: do not change Runtime SemanticVersion 0.4, scheduler behavior, or the Safety Kernel boundary.

For M8 maintenance, use `docs/SDD/15_BUILD_AND_DEPLOYMENT_TOOLING.md` and `docs/M8_ACCEPTANCE.md` as the owning contracts. The CLI remains a thin shell: do not duplicate compiler semantics or add remote deployment. The legacy Authoring v1 compiler path remains CompilerVersion 1.2.0; M21 separately defines the Equipment v2 compiler contract.

For M9 maintenance, use `docs/SDD/16_DEPLOYMENT_INTEGRITY_AND_COMPATIBILITY.md` and `docs/M9_ACCEPTANCE.md` as the owning contracts. Keep artifact integrity/compatibility separate from runtime execution. Do not add remote deployment or signatures/key management. Legacy Authoring v1 artifacts remain compiler 1.2.0 / schema 2; M21 separately adds deterministic Equipment v2 schema-3 compatibility.

For M10 maintenance, use `docs/SDD/17_RUNTIME_SESSION_AND_LOCAL_ACTIVATION.md` and `docs/M10_ACCEPTANCE.md` as the owning contracts. Ganglion.Hosting must stop at ActionIntent, encapsulate mutable ReferenceRuntime, use RuntimeInputGateway for SemanticInput, and must not reference Ganglion.Safety, Ganglion.Simulation, or executor/hardware implementations.

For M11 maintenance, use `docs/SDD/18_SAFETY_GATED_CONTROL_COMPOSITION.md` and `docs/M11_ACCEPTANCE.md` as the owning contracts. `Ganglion.Control` must preserve the explicit arbitration -> Safety Kernel -> executor order, validate outcomes before feedback, never retry implicitly, and must not add Simulation, vendor-driver, remote-transport, or persistence dependencies.

For M12 maintenance, use `docs/SDD/19_ASYNCHRONOUS_ACTION_LIFECYCLE.md` and `docs/M12_ACCEPTANCE.md` as the owning contracts. Preserve the existing synchronous M11 path. The M12 lifecycle path must separate dispatch from later ActionOutcome evidence, enforce ledger identity/state transitions, deduplicate exact repeated outcomes, and must not add persistence, reconciliation, cancellation, vendor-driver, or background-polling behavior.

For M13 maintenance, use `docs/SDD/20_EXECUTION_RECONCILIATION_AND_RESTART_RECOVERY.md` and `docs/M13_ACCEPTANCE.md` as the owning contracts. Recovery must fail closed before new actuation, preserve accepted-outcome deduplication, and use deterministic ActionIntentId external idempotency through DispatchOrRecover. Do not claim restart safety for plain IActionDispatcher, and do not add background polling, vendor drivers, storage providers, retry, or cancellation.

For M14 maintenance, use `docs/SDD/21_HARDWARE_INTEGRATION_BOUNDARY.md` and `docs/M14_ACCEPTANCE.md` as the owning contracts. Hardware ingress must use explicit generation + authoritative snapshot + global sequence; never use wall-clock arrival order as freshness. Ganglion.Hardware must stay vendor-neutral and must not depend on Runtime, Hosting, Control, Safety, Simulation, network protocols, databases, or vendor SDKs.

For M15 maintenance, use `docs/SDD/22_PRODUCTION_HOST_KERNEL.md` and `docs/M15_ACCEPTANCE.md` as the owning contracts. Production success must cross the checkpoint persistence fence; recovery remains explicit/caller-driven; invalid deployment or persistence faults fail-stop. Do not add vendor SDKs, background polling, remote APIs, hot reload, service frameworks, or compiler dependencies.

For M16/v1 maintenance, use `docs/SDD/23_PRODUCTION_HARDENING_AND_V1_RELEASE.md` and `docs/M16_ACCEPTANCE.md` as the owning contracts. M16 is a hardening/release gate, not a feature-expansion milestone. Keep Runtime SemanticVersion 0.4; enforce production limits deterministically; preserve M13 idempotent crash recovery; do not add vendor drivers, distributed runtime, service frameworks, UI, learning, or certification claims.

Post-v1 scope is intentionally focused: M17 replaceable vendor adapter + Virtual Vendor; M18 manually operated local executable + immutable execution log; M19 compiled NCS-specific analysis patterns + independent offline static log verification/pilot. Do not expand these milestones into service deployment, remote management, HA, UI, or dynamic plugin discovery.

For M19, the verifier must be observationally independent: the NCS/LocalHost/Production side must never load, receive, reference, or configure `.gngp`. The NCS runs only its normal `.gngc` and emits the unchanged M18 immutable log. Separately, `.gngp` is compiled offline against the exact target `.gngc`; M19 v1 `.gngp` embeds those exact canonical `.gngc` bytes as verifier-side static context. LogVerifier starts after execution and consumes only frozen log + `.gngp`. It must not inject inputs, control scheduling, instantiate runtime/control/vendor execution, mock the run, or participate in the behavior it judges. Generic Ganglion conformance and NCS-specific analysis-pattern conformance are separate result classes. Analysis patterns constrain properties/relationships rather than encode one exact golden trace.

For M17 maintenance, use `docs/SDD/24_PLUGGABLE_VENDOR_AND_VIRTUAL_VENDOR.md` and `docs/M17_ACCEPTANCE.md` as the owning contracts. Vendor replacement uses `IVendorAdapter` dependency injection, not reflection/dynamic plugin loading. `Ganglion.Vendors.Virtual` is a deterministic reference implementation, not a test-only mock. It must preserve M14 generation/snapshot/sequence and M13 idempotent dispatch/reconciliation semantics and must not depend on Runtime, Hosting, Control, Safety, Production, Simulation, Compiler, Authoring, Release, CLI, network protocols, or vendor SDKs.

For M18 maintenance, use `docs/SDD/25_LOCAL_EXECUTABLE_AND_IMMUTABLE_LOG.md` and `docs/M18_ACCEPTANCE.md`. The local process may compose Production + IVendorAdapter and record immutable execution facts, but must remain completely analysis-pattern/verifier-blind: no `.gngp` loading, expected PASS/FAIL logic, service/remote APIs, background polling, or dynamic vendor discovery. `Ganglion.LogSchema` stays independent of Runtime/Control/Production and verifier code.

For M19 maintenance, use `docs/SDD/26_INDEPENDENT_ANALYSIS_PATTERN_AND_STATIC_LOG_VERIFICATION.md` and `docs/M19_ACCEPTANCE.md`. Preserve the black-box split: `.gngp` is verifier-side only and must never become an NCS/LocalHost runtime input. M19 v1 `.gngp` is self-contained and embeds the exact canonical target `.gngc`; the embedded artifact is static analysis context only and must never be executed by LogVerifier. `Ganglion.LogVerifier` must not reference LocalHost, Production, Hosting, Runtime, Control, Safety, Hardware, Vendors, or Simulation.

M20 is complete under `docs/SDD/27_LOCAL_NAMED_PIPE_CONTROL.md` and `docs/M20_ACCEPTANCE.md`.

M21 is complete. For M21 maintenance, use `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md` and `docs/M21_ACCEPTANCE.md` as the owning contracts. Preserve canonical Equipment semantics, Authoring v2 lowering/projection, schema-3 compatibility, leaf Operation admission, Runtime SemanticVersion 0.4, and existing Safety/recovery boundaries. Do not expand M21 into Procedure/Job/Alarm/Studio runtime state or overload `CorrelationSequence` as Operation identity.

M22 is complete. For M22 maintenance, read `docs/SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md`, `docs/M22_ACCEPTANCE.md`, `docs/M22_FINAL_ACCEPTANCE_EVIDENCE.md`, ADR-027, ADR-028, and `docs/PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md`. Preserve the completed M22 boundaries: seed/UI are derived surfaces only; Operator/CLI use Ganglion.LocalCore; Client placement uses LocalControl internally; explicit startup Owner/Client remains the only supported placement mode; Runtime SemanticVersion remains 0.4; Safety/recovery authority remains unchanged.

M23 is complete. For M23 maintenance, read `docs/SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md`, `docs/M23_ACCEPTANCE.md`, `docs/M23_FINAL_ACCEPTANCE_EVIDENCE.md`, and ADR-029. Preserve the single-file Project Document boundary, existing Authoring v2 Equipment semantics, M19 analysis semantics, Runtime SemanticVersion 0.4, Safety/recovery authority, and the hardware/deployment pause.

M24 is complete. For M24 maintenance, read `docs/SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md`, `docs/M24_ACCEPTANCE.md`, `docs/M24_FINAL_ACCEPTANCE_EVIDENCE.md`, and ADR-030. Preserve Ganglion.WebApi as loopback-only; preserve Project syntax authority in Ganglion.Authoring, M23 build authority in the existing project generator, and live execution access through Ganglion.LocalCore Client only.

M25 is complete. For M25 maintenance, read `docs/SDD/32_PROCEDURE_SEMANTIC_SLICE.md`, `docs/M25_ACCEPTANCE.md`, ADR-031, RFC-003, and RN-021 through RN-026. Preserve the bounded first Procedure model: ordered invoke/await/bounded-await/terminal progression only; Procedure must lower to existing deterministic execution semantics and invoke canonical Equipment Operations through the existing ActionIntent/arbitration/Safety/dispatch/recovery path. Keep ProcedureInstance and OperationInvocation identities explicit; do not overload CorrelationSequence. Do not add branching, loops, parallelism, retry, compensation, Job/ProductParameterSet, Alarm, Jog, hardware/deployment work, remote management, or owner mobility unless a later owning specification explicitly promotes them.


M26 is complete. For M26 maintenance, read `docs/SDD/33_CAPABILITY_USAGE_PROFILE.md`, `docs/M26_ACCEPTANCE.md`, `docs/M26_FINAL_ACCEPTANCE_EVIDENCE.md`, and ADR-032. Preserve the report as deterministic, read-only advisory evidence: direct authored/configured usage is separate from compiler-generated structure; NotUsed is allowed only when applicability and evidence completeness prove absence; zero Procedure references are descriptive and do not prove an Operation/Condition is unused. Reuse existing Authoring/Compiler/Project and M7 verification authorities. Do not add completion/quality/maturity scores, compiler warnings for NotUsed capabilities, runtime-exercise claims from static source, browser-side `.ganglion` parsing, source mutation, or Runtime/Safety/recovery authority.

M27 is complete. For M27 maintenance, read `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`, `docs/M27_ACCEPTANCE.md`, ADR-033, `docs/M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md`, and `docs/M27_OVERENGINEERING_REVIEW.md`, and `docs/M27_FINAL_ACCEPTANCE_EVIDENCE.md`. Preserve M19 as the only immutable-log integrity/generic/pattern authority; reuse the exact artifact/network identity already carried by Project/pattern/log evidence. `NotObservedInEvidence` means only absence from the supplied frozen log and must never become NotUsed, unreachable, failed, untested, or never-executed. M27 v1 is limited to Observation, Operation lifecycle, and AnalysisRule evidence. Do not infer Procedure steps or Condition state, add ExecutionLog schema/records, databases/history, generic graph/query infrastructure, scoring/recommendations, live watching, Web UI, or Runtime/Safety/recovery dependencies.

M28 is active. For M28 implementation, read `docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md`, `docs/M28_ACCEPTANCE.md`, ADR-034, RFC-008, and RN-049/RN-050/RN-053/RN-054/RN-055. Preserve the bounded first Product activation model: immutable ProductParameterSet, deterministic JobExecutionId, one JobExecution -> one top-level ProcedureInstance, Job terminal state derived from Procedure, and restart preservation of the same Job/parameter/Procedure identities. Job is context/evidence, not a second workflow engine. Keep ProductParameterSet as I4 Job context distinct from I2 machine semantic configuration. Do not add Operation parameter substitution, arbitrary expressions, Job queue/scheduler, multi-Job concurrency, Alarm, Commissioning, Teach storage, Jog, databases, RBAC, MES, remote management, hardware/deployment work, or mutable product-service reads during active execution unless a later owning specification explicitly promotes them.


For any Ganglion.WebApi HTML/CSS/JavaScript UI change, read root `DESIGN.md` first. Treat it as the visual/interaction source of truth. Preserve its visual-first, read-first/edit-on-demand, semantic-state, relationship, density, and Project/Build/Live separation rules. Functional SDD/Acceptance contracts still own behavior when a visual rule and product contract intersect.
