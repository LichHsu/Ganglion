# M22 Pilot Gap Report

**Status:** Classified and closed for the M22 software pilot  
**Owning milestone:** M22 Equipment Usability and Operator Pilot  
**Disposition date:** 2026-09-23

This document records gaps discovered by the real-use software pilot. It is evidence, not a feature backlog by itself.

## Classification

| Class | Meaning | Allowed response inside M22 |
| --- | --- | --- |
| U | usability / presentation | fix if semantic contracts stay unchanged |
| T | tooling / deterministic generation | fix if semantic contracts stay unchanged |
| I | integration / binding | fix if existing ownership/safety/recovery boundaries stay unchanged |
| S | semantic-model gap | STOP; open/update owning research/specification before semantic implementation |
| H | hardware / deployment evidence gap | record/defer until target/HIL evidence exists |

## Findings and disposition

| ID | Class | Date | Surface | Reproduction | Expected | Observed | Decision / owner | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| M22-GAP-001 | U | 2026-09-23 | Operator rendering | Open generated Stocker UI and inspect Equipment metadata sections. | Roles from generated metadata are visible. | Roles existed in descriptor/read model but were not rendered. | Closed in Sequence 12 by rendering canonical Roles from the active Equipment read model. No semantic contract changed. | Closed |
| M22-GAP-002 | I | 2026-09-23 | Operator / Virtual Vendor | Attempt to change `XAxisReady` from the Operator without CLI/JSON. | Representative virtual sensor state can be changed through UI controls. | Operator had no descriptor-backed signal control surface. | Closed in Sequence 12 with LocalControl v2 `set-observation`: Operator sends canonical ObservationId; Owner resolves the active Equipment projection/binding to the existing Virtual Vendor channel and reuses normal Hardware ingress. No generated binding/neuron IDs enter the UI. | Closed |
| M22-GAP-003 | I | 2026-09-23 | Operator / Safety | Run `MoveX` with `PermitMotion=false`. | UI identifies the admitted Operation as Safety-denied and no dispatch occurs. | No dispatch occurred and the false Safety fact was visible, but no denial result was presented. | Closed in Sequence 12 by returning the already-produced SafetyDecision evidence from LocalCore `run` and rendering `result=safety-denied` with existing reason codes. Safety authority is unchanged. | Closed |
| M22-GAP-004 | I | 2026-09-23 | Operator lifecycle / recovery | Dispatch an Operation, then complete successful outcome and restart reconciliation using Operator controls only. | Pilot can complete outcome and required reconciliation without CLI/raw IDs. | Operator exposed Operation + Run only. | Closed in Sequence 12: `run` returns the existing dispatch receipt; Operator retains its ActionExecutionId only as command-routing evidence, `o` submits the existing outcome command, and `c` invokes the existing reconcile command. Owner-side lifecycle validation remains authoritative. | Closed |

## Boundary review

Sequence 12 required no Runtime, Safety, recovery, artifact, checkpoint, or immutable-log semantic change.

The integration additions are limited to:

- one additive LocalControl v2 command for Virtual Vendor pilot observation mutation by canonical ObservationId;
- additive `run` response evidence copied from existing SafetyDecision and ActionDispatchReceipt values;
- Operator presentation/control wrappers over existing LocalCore `outcome` and `reconcile` commands;
- Role rendering.

The `set-observation` path remains:

~~~text
Operator canonical ObservationId
  -> Ganglion.LocalCore
  -> LocalControl v2 set-observation
  -> active Equipment projection binding lookup
  -> existing Virtual Vendor hardware channel
  -> existing Hardware ingress
  -> accepted SemanticInput
~~~

It is not a second Runtime ingress path.

## Closure summary

- U findings: **1 closed** — M22-GAP-001
- T findings: **0**
- I findings: **3 closed** — M22-GAP-002, M22-GAP-003, M22-GAP-004
- S findings: **0**
- H findings: **0**
- Semantic stop condition triggered: **No**
- Hardware/deployment stop condition triggered: **No**
- Runtime SemanticVersion impact: **None; remains 0.4**
- Safety authority impact: **None**
- Recovery authority impact: **None**
- Hardware/deployment scope resumed: **No**
- Recommended next lifecycle action: **maintenance-by-default after Sequence 13 closure; no post-M22 milestone is currently promoted**

## Validation evidence

Sequence 12 automated acceptance covers:

- canonical Role rendering;
- canonical Observation UI control without raw HardwareSignalId / binding / neuron identity;
- Client-mode `set-observation`;
- explicit Safety denial result with zero external dispatch;
- successful outcome completion without user-supplied ActionExecutionId;
- restart reconciliation through the existing LocalCore reconcile command;
- no duplicate external execution during reconciliation.

PR #48 merged as `8fffe5f9176b47865f02edb0c0948b4b72dad2dc`; CI run `35824978892` passed 439/439 tests plus all smoke gates.
