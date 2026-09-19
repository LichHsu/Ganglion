# Project Lifecycle Closure

**Status:** M0-M19 complete; focused M20 local-control extension opened  
**Lifecycle state:** Maintenance by default, with explicit M20 named-pipe scope active  
**Baseline:** Ganglion v1.0.0 remains frozen at M1-M16; M17-M19 remain the completed post-v1 closure sequence.

Ganglion's planned implementation lifecycle is complete through M19. This document records the closure boundary so future maintenance does not silently become a new feature milestone.

## Lifecycle summary

| Phase | Milestones | Outcome |
| --- | --- | --- |
| Specification and deterministic execution | M0-M3 | Normative semantics, deterministic reference runtime, temporal circuits, recovery, replay, and observability |
| External control and authoring | M4-M8 | Explicit external boundaries, safety boundary, authoring DSL/compiler, static topology verification, and CLI tooling |
| Deployment and local control | M9-M13 | Artifact integrity, runtime activation, safety-gated control, asynchronous action lifecycle, and restart-safe reconciliation |
| Production baseline | M14-M16 | Vendor-neutral hardware boundary, production host kernel, production hardening, and frozen v1.0.0 compatibility baseline |
| Post-v1 completion | M17-M19 | Replaceable vendor adapter, Virtual Vendor, local executable, immutable execution evidence, and independent offline verification |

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

The Ganglion v1.0.0 baseline remains the M1-M16 compatibility matrix. M17-M19 add post-v1 composition and independent evidence verification without redefining that frozen baseline.

The following rules remain authoritative:

- Runtime semantic behavior changes require specification-first review.
- Canonical artifact, snapshot, manifest, checkpoint, log, and analysis formats may not change implicitly.
- Safety authorization remains outside neural execution.
- External physical dispatch remains explicit, idempotent where restart safety is claimed, and fail-closed when evidence is insufficient.
- Deterministic execution must not depend on wall-clock time, scheduler timing, randomness, unstable iteration order, or process-local identity.

## Maintenance mode

After M19, ordinary work is limited to:

- defect fixes that preserve the documented contracts;
- test, documentation, diagnostics, and tooling corrections;
- dependency/CI maintenance that does not change semantic outputs;
- security and reliability fixes that preserve the safety and deterministic boundaries;
- refactoring proven behavior-preserving by the regression suite.

There is no implicit next milestone. M20 exists only because the local named-pipe control surface was explicitly resumed and its owning SDD/acceptance contract were committed before implementation.

Any additional feature milestone or expansion beyond that M20 scope must first commit:

1. a detailed owning SDD;
2. an explicit acceptance contract;
3. compatibility/versioning impact;
4. safety-boundary impact;
5. deterministic/replay impact;
6. migration or backward-compatibility rules when applicable.

Implementation begins only after those artifacts define the new boundary.

## Deferred capabilities

The following remain intentionally outside the completed M0-M19 lifecycle:

- Windows Service / systemd service wrappers;
- container orchestration and remote deployment;
- remote management/control APIs;
- HA/failover and distributed runtime/remote synapses;
- graphical Studio/UI;
- automatic vendor discovery/loading frameworks;
- functional-safety certification;
- online learning, stochastic firing, adaptive parameters, and live topology mutation.

These are not unfinished M19 work. They require a future specification cycle if the project is deliberately reopened.

## Closure definition

The project lifecycle is complete when M19 acceptance is green and the repository records M0-M19 as the finished planned sequence.

From that point forward, the default posture is preservation: maintain the deterministic, safety, recovery, deployment, and independent-verification contracts rather than expanding them without a new specification cycle.
