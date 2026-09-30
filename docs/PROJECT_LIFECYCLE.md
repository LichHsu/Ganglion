# Project Lifecycle Closure

**Status:** M0-M27 complete; M28 Product Activation Context active; maintenance-by-default outside M28  
**Lifecycle state:** M27 Design–Execution Evidence Reconciliation is complete; M28 is explicitly promoted under `docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md` and `docs/M28_ACCEPTANCE.md`  
**Baseline:** Ganglion v1.0.0 remains frozen at M1-M16; M17-M27 are completed post-v1 extensions.

Ganglion's implemented lifecycle is complete through M27. M27 is closed under `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`, `docs/M27_ACCEPTANCE.md`, ADR-033, and `docs/M27_FINAL_ACCEPTANCE_EVIDENCE.md`. M28 is the only currently active promoted feature milestone; work outside its bounded scope remains maintenance-by-default and deployment/hardware work remains paused.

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
| Local web engineering surface | M24 | Loopback-only ASP.NET Core WebApi, canonical Project editing/session/build APIs, static multi-page browser UI, and LocalCore Client live surface complete; M24-A through M24-AD PASS |
| Procedure semantic slice | M25 | Bounded deterministic Procedure definition/instance/invocation semantics, logical await progression, and restart-safe recovery integration complete; M25-A through M25-AH PASS |
| Capability usage introspection | M26 | Deterministic read-only Capability Usage Profile, canonical report/CLI/Web Profile, and static structural evidence complete; no Runtime/Safety authority change |
| Design–execution evidence reconciliation | M27 | Deterministic offline join of M26 design evidence with one frozen M18/M19 execution log using exact canonical identity; Observation/Operation/AnalysisRule first slice complete |

| Product activation context | M28 | Active specification/implementation gate for immutable ProductParameterSet and one Job-owned top-level Procedure; not completed implementation |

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

The Ganglion v1.0.0 baseline remains the M1-M16 compatibility matrix. M17-M20 add post-v1 composition/control surfaces without redefining that frozen baseline. M21-M27 add Equipment semantics, usability, the single-file Project authoring/build surface, the local web engineering surface, bounded Procedure semantics, offline/read-only Capability Usage Profile, and offline design–execution evidence reconciliation. The historical v1.0.0 matrix and Runtime SemanticVersion 0.4 remain unchanged.

The following rules remain authoritative:

- Runtime semantic behavior changes require specification-first review.
- Canonical artifact, snapshot, manifest, checkpoint, log, and analysis formats may not change implicitly.
- Safety authorization remains outside neural execution.
- External physical dispatch remains explicit, idempotent where restart safety is claimed, and fail-closed when evidence is insufficient.
- Deterministic execution must not depend on wall-clock time, scheduler timing, randomness, unstable iteration order, or process-local identity.

## Post-M27 maintenance boundary

M28 Product Activation Context is explicitly promoted and active under its owning SDD, acceptance contract, and ADR-034. This promotion does not reopen M27 or authorize broader Product Engineering scope. Maintenance-by-default work outside M28 is limited to:

- defect fixes that preserve the documented contracts;
- test, documentation, diagnostics, and tooling corrections;
- dependency/CI maintenance that does not change semantic outputs;
- security and reliability fixes that preserve the safety and deterministic boundaries;
- refactoring proven behavior-preserving by the regression suite.

There is no implicit feature expansion beyond the bounded, explicitly promoted M28. Any additional scope requires a separately promoted owning SDD and acceptance contract.

Any additional feature milestone or expansion beyond the admitted M28 scope must first commit:

1. a detailed owning SDD;
2. an explicit acceptance contract;
3. compatibility/versioning impact;
4. safety-boundary impact;
5. deterministic/replay impact;
6. migration or backward-compatibility rules when applicable.

Implementation begins only after those artifacts define the new boundary.

## Deferred capabilities

The following remain deferred after M27:

- Windows Service / systemd service wrappers;
- container orchestration and remote deployment;
- remote management/control APIs;
- HA/failover and distributed runtime/remote synapses;
- full visual/graphical Studio authoring beyond the completed M24 typed local web surface;
- automatic vendor discovery/loading frameworks;
- functional-safety certification;
- online learning, stochastic firing, adaptive parameters, and live topology mutation.

These are not unfinished M19-M27 work. They require a separate future specification cycle if deliberately reopened.

## Closure definition

M0-M27 are completed implementation milestones. M27-A through M27-AP pass; its owning SDD/Acceptance and `docs/M27_FINAL_ACCEPTANCE_EVIDENCE.md` record closure. M28 is active and remains subject to its implementation and acceptance gates.

The default posture is preservation: maintain deterministic execution, Safety authority, recovery, deployment, and evidence contracts rather than expanding them implicitly.

M28 is the only currently active promoted feature scope; outside M28 the repository remains maintenance-by-default. M28 promotion is not an implementation-completion or hardware/deployment-resumption claim.
