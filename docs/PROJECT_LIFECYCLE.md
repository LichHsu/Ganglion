# Project Lifecycle Closure

**Status:** M0-M23 complete  
**Lifecycle state:** Maintenance by default; no post-M23 milestone currently promoted  
**Baseline:** Ganglion v1.0.0 remains frozen at M1-M16; M17-M23 are completed post-v1 extensions.

Ganglion's implemented lifecycle is complete through M23. M23 closed under `docs/SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md` and `docs/M23_ACCEPTANCE.md`, with final evidence in `docs/M23_FINAL_ACCEPTANCE_EVIDENCE.md`; the repository has returned to maintenance-by-default and deployment/hardware work remains paused.

## Lifecycle summary

| Phase | Milestones | Outcome |
| --- | --- | --- |
| Specification and deterministic execution | M0-M3 | Normative semantics, deterministic reference runtime, temporal circuits, recovery, replay, and observability |
| External control and authoring | M4-M8 | Explicit external boundaries, safety boundary, authoring DSL/compiler, static topology verification, and CLI tooling |
| Deployment and local control | M9-M13 | Artifact integrity, runtime activation, safety-gated control, asynchronous action lifecycle, and restart-safe reconciliation |
| Production baseline | M14-M16 | Vendor-neutral hardware boundary, production host kernel, production hardening, and frozen v1.0.0 compatibility baseline |
| Post-v1 completion | M17-M19 | Replaceable vendor adapter, Virtual Vendor, local executable, immutable execution evidence, and independent offline verification |
| Focused local control | M20 | Local named-pipe process separation and thin `ganglionctl` client |
| Equipment semantic evolution | M21 | Equipment-first Authoring v2, canonical semantics, deterministic lowering/projection, schema-3 artifacts, leaf Operation admission, live correspondence, and Safety-gated vertical slice complete |
| Equipment usability pilot | M22 | Bounded CLI/LocalCore Owner-Client placement/seed/generator/Virtual Vendor/self-analysis/operator-UI pilot complete; M22-A through M22-BJ PASS |
| Equipment project document | M23 | Single-file `.ganglion` Equipment Project Document, deterministic `project-build`, Virtual Vendor deployment projection, embedded Analysis Source v1 projection, and Stocker control/recovery validation complete; M23-A through M23-AH PASS |

## M19 closure gate

M19 is considered complete only while all of the following remain true:

- `docs/M19_ACCEPTANCE.md` M19-A through M19-T remain satisfied.
- Runtime/LocalHost/Production remain completely blind to `.gngp` and verifier configuration.
- `.gngp` remains verifier-side, self-contained, and bound to one exact canonical `.gngc`.
- LogVerifier consumes only frozen immutable log evidence plus `.gngp`.
- LogVerifier does not instantiate or reference execution-side Runtime, Hosting, Control, Safety, Hardware, Vendor, Production, LocalHost, or Simulation assemblies.
- Integrity, generic Ganglion conformance, and NCS-specific property conformance remain separate verification phases.
- The end-to-end black-box pilot remains covered by deterministic automated acceptance tests.
- The full regression suite, CLI deployment smoke, and release-baseline smoke remain green.

At lifecycle closure, CI on the M19 completion commit passes 298 tests with zero failures.

## Frozen compatibility boundary

The Ganglion v1.0.0 baseline remains the M1-M16 compatibility matrix. M17-M20 add post-v1 composition/control surfaces without redefining that frozen baseline. M21-M23 add Equipment semantics, usability, and the single-file Project authoring/build surface while preserving the historical v1.0.0 matrix and Runtime SemanticVersion 0.4.

The following rules remain authoritative:

- Runtime semantic behavior changes require specification-first review.
- Canonical artifact, snapshot, manifest, checkpoint, log, and analysis formats may not change implicitly.
- Safety authorization remains outside neural execution.
- External physical dispatch remains explicit, idempotent where restart safety is claimed, and fail-closed when evidence is insufficient.
- Deterministic execution must not depend on wall-clock time, scheduler timing, randomness, unstable iteration order, or process-local identity.

## Maintenance mode

With no post-M23 milestone currently promoted, ordinary work is limited to:

- defect fixes that preserve the documented contracts;
- test, documentation, diagnostics, and tooling corrections;
- dependency/CI maintenance that does not change semantic outputs;
- security and reliability fixes that preserve the safety and deterministic boundaries;
- refactoring proven behavior-preserving by the regression suite.

There is no implicit milestone beyond explicitly promoted work. M23 completed under SDD 30 / M23 Acceptance; closure does not automatically promote M24.

Any additional feature milestone or expansion beyond completed M23 must first commit:

1. a detailed owning SDD;
2. an explicit acceptance contract;
3. compatibility/versioning impact;
4. safety-boundary impact;
5. deterministic/replay impact;
6. migration or backward-compatibility rules when applicable.

Implementation begins only after those artifacts define the new boundary.

## Deferred capabilities

The following remain deferred after M23:

- Windows Service / systemd service wrappers;
- container orchestration and remote deployment;
- remote management/control APIs;
- HA/failover and distributed runtime/remote synapses;
- graphical Studio engineering environment (M22 permits only a bounded local operator UI);
- automatic vendor discovery/loading frameworks;
- functional-safety certification;
- online learning, stochastic firing, adaptive parameters, and live topology mutation.

These are not unfinished M19/M20/M21/M22/M23 work. They require a separate future specification cycle if deliberately reopened.

## Closure definition

M0-M23 are completed implementation milestones. M23-A through M23-AH pass; its owning SDD/Acceptance and final evidence are committed.

The default posture is preservation: maintain deterministic execution, Safety authority, recovery, deployment, and evidence contracts rather than expanding them implicitly.

After M23 closure, the repository returns to maintenance-by-default unless another feature is separately promoted through the specification lifecycle.