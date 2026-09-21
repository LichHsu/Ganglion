# RFC-009 — Studio and Causal Twin Model

**Status:** Researching  
**Research ID:** R9  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Graphical Studio/UI is intentionally deferred, but future tooling architecture should be researched before UI choices harden around the wrong abstractions.

## 2. Motivation

Ganglion's likely engineering surface is not merely a flow editor or 3D telemetry display.

It should expose deterministic causality, replay, source provenance, verification, and physical-effect evidence.

## 3. JohnnyArchive Lessons

Useful patterns include independent DigitalTwin process, read-only remote telemetry, self-describing machine topology, Equipment/Station visualization, execution visualization, engineering pages, and facades that hide IPC details.

Ganglion should preserve the read-only observer principle for visualization.

## 4. Candidate Tool Surfaces

Research possible separation among:

~~~text
Engineering Studio
Causal Inspector
Causal Twin
Commissioning Console
Deployment / Artifact Inspector
Verifier / Report Viewer
~~~

They do not need to be one executable.

## 5. Causal Twin Direction

Instead of only showing state:

~~~text
TransferAxis = AtProcess
~~~

also expose:

~~~text
WHY?
MoveToProcess
  → Safety Allowed
  → Execution A17
  → MotionStarted
  → AxisAtProcess
~~~

Replay must clearly distinguish historical evidence from simulated branches.

## 6. Key Research Questions

- What self-describing metadata can LocalHost expose safely?
- Which clients are read-only versus command-capable?
- Should Studio primarily operate on offline artifacts, live sessions, or both?
- How is source mapping rendered?
- How are topology, causal graph, timeline, and physical view synchronized?
- How are provenance gaps shown?
- How should LocalControl evolve without exposing transport details?
- What belongs in semantic evidence versus high-rate telemetry?

## 7. Process Boundary

Preferred principle:

~~~text
Runtime owner
   ↕ stable client facade
UI / observer process
~~~

UI crashes/restarts must not affect execution. Causal Twin should be read-only by default.

## 8. Non-goals

Choosing WPF/Web/Avalonia, implementing GUI now, Internet remote management, embedding verifier logic into Runtime, or using UI state as control state.

## 9. Cross-RFC Dependencies

Should follow semantic stabilization of RFC-001, RFC-002, RFC-006, RFC-007, and RFC-008.

## 10. Promotion Criteria

Client authority boundaries, self-describing metadata, runtime-independent UI contracts, and stable causal/source/effect data contracts must exist before framework selection.

## 11. Current Recommendation

Continue RFC-009 in **Convergence** mode.

RN-056 selected RFC-009 after RFC-008 closure because all explicit semantic dependencies are now accepted.

First locked question:

> What client authority classes and data contracts let read-only Studio/Causal Twin clients inspect live or historical semantic state, causality, source provenance, evidence frontiers, and product context without gaining accidental control authority or coupling UI availability to execution?

Start from authority/process/data boundaries before UI framework or transport choices.

## 12. Decision

Not decided.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-056-POST-RFC008-NEXT-RESEARCH-SELECTION.md`

No UI framework, process implementation, transport extension, or control-client implementation is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-009 — Multiple time semantics in timelines
- IDEA-017 — Opacity / observer-specific information release
- IDEA-021 — MBSE / digital-thread navigation
- IDEA-022 — Visualization of degraded guarantees/modes

The Causal Twin should explain not only state, but what is known, when it became known, and which information is intentionally not exposed to the current observer.
