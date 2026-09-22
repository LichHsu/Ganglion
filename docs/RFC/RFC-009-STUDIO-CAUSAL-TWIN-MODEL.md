# RFC-009 — Studio and Causal Twin Model

**Status:** Accepted  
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

### Resolved in RN-057

- Client authority is surface-specific, not application-specific.
- First authority classes: O1 Observer, O2 Diagnostic/Analysis, O3 Engineering Authoring, O4 Product/Commissioning Control.
- Causal Twin is O1/O2 and read-only by default.
- Command-capable O4 remains a separate explicit contract and still passes RFC-008/RFC-003/Safety/recovery boundaries.
- The first self-describing read model is Equipment/product/evidence semantic rather than generated-topology-first.
- Live projections require explicit run/session/evidence frontier context and must not present last-displayed value as physical truth.
- Historical views bind exact Run Evidence Core/evidence identities and never call live production components to fill gaps.
- Simulation/model-exploration origin must remain visually/semantically distinct from live or historical evidence.
- Observer-specific disclosure uses RFC-007 derived/redacted views rather than changing underlying evidence.
- M20 LocalControl is a process-boundary precedent, not the final rich Studio read model.

### Resolved in RN-058

- Every dynamic Twin projection binds one explicit SemanticProjectionBoundary under one immutable semantic context.
- Mixed-latest views that combine unrelated frontiers while implying simultaneity are invalid.
- Live projections may use snapshot + ordered deltas with predecessor/gap detection; gap forces stale/resync rather than silent continuation.
- UI lag/staleness never enters control logical time.
- Historical views are evaluated `as-of` an exact Run Evidence Core/evidence prefix boundary.
- Topology/source mapping must match the exact artifact/Equipment semantic identity of the dynamic evidence.
- WHY/causal views terminate at explicit evidence frontiers rather than guessed edges.
- Simulation/exploration branches retain separate origin after the branch boundary.

### Resolved in RN-059

- Control/claim-relevant information must cross an explicit deterministic semantic admission/projection boundary; Runtime must not read hidden telemetry caches.
- High-rate telemetry may remain a separate observational plane when no accepted semantic/assurance claim depends on every sample.
- Raw samples are retained only when the target claim requires waveform/window evidence or no sufficient authority-bearing summary exists.
- Telemetry-derived semantic summaries require explicit source/window/coverage/quality/projection semantics.
- Telemetry gaps remain chart gaps/staleness unless a semantic summary requires complete coverage, in which case the declared Unknown/frontier semantics apply.
- Causal graphs do not infer edges from telemetry timing alone.
- Telemetry may use different time domains and must not be silently equated with Ganglion logical time.

### Resolved in RN-060

- Cross-view navigation uses typed, scope-aware references rather than one global EntityId.
- First reference classes: DefinitionSubjectRef, RunOccurrenceRef, EvidenceRef, SourceProvenanceRef, plus explicit FrontierRef.
- Run occurrences require outer run/evidence scope because deterministic IDs may repeat across replay/independent runs.
- Historical source navigation binds the exact deployed artifact/source-provenance identity rather than current workspace paths.
- Cross-view graph edges use accepted typed semantic/provenance/effect relations, not generic `caused` links.
- UI renderer/node/row/request IDs remain implementation-local and have no semantic authority.
- Reference semantics are transport-independent.

### Active next

- Perform RFC-009 closure assessment against promotion criteria.
- Do not choose a UI framework or transport during closure.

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



RFC-009 first-phase Studio / Causal Twin semantics research is complete.



Accepted boundary:



~~~text

O1 Observer

O2 Diagnostic / Analysis

O3 Engineering Authoring

O4 Product / Commissioning Control



read-only Causal Twin by default

one explicit SemanticProjectionBoundary

stable typed cross-view references

semantic evidence / telemetry separation

live / historical / simulation origin separation

~~~



## 12. Decision



**Accepted — first Studio / Causal Twin semantic direction.**



Evidence chain:



- `docs/RESEARCH_NOTES/RN-056-POST-RFC008-NEXT-RESEARCH-SELECTION.md`

- `docs/RESEARCH_NOTES/RN-057-STUDIO-CLIENT-AUTHORITY-AND-READ-MODEL.md`

- `docs/RESEARCH_NOTES/RN-058-CAUSAL-TWIN-PROJECTION-BOUNDARY.md`

- `docs/RESEARCH_NOTES/RN-059-SEMANTIC-EVIDENCE-VS-TELEMETRY.md`

- `docs/RESEARCH_NOTES/RN-060-STABLE-CROSS-VIEW-SEMANTIC-REFERENCES.md`

- `docs/RESEARCH_NOTES/RN-061-RFC-009-RESEARCH-CLOSURE-ASSESSMENT.md`



UI framework, transport, streaming/cache implementation, telemetry historian, and control-capable UI remain deliberately deferred.



Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.



No implementation is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-009 — Multiple time semantics in timelines
- IDEA-017 — Opacity / observer-specific information release
- IDEA-021 — MBSE / digital-thread navigation
- IDEA-022 — Visualization of degraded guarantees/modes

The Causal Twin should explain not only state, but what is known, when it became known, and which information is intentionally not exposed to the current observer.
