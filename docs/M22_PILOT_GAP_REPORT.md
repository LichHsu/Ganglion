# M22 Pilot Gap Report

**Status:** Pilot findings recorded — Sequence 12 disposition pending  
**Owning milestone:** M22 Equipment Usability and Operator Pilot

This document records gaps discovered by the real-use software pilot. It is evidence, not a feature backlog by itself.

## Classification

| Class | Meaning | Allowed response inside M22 |
| --- | --- | --- |
| U | usability / presentation | fix if semantic contracts stay unchanged |
| T | tooling / deterministic generation | fix if semantic contracts stay unchanged |
| I | integration / binding | fix if existing ownership/safety/recovery boundaries stay unchanged |
| S | semantic-model gap | STOP; open/update owning research/specification before semantic implementation |
| H | hardware / deployment evidence gap | record/defer until target/HIL evidence exists |

## Findings

| ID | Class | Date | Surface | Reproduction | Expected | Observed | Decision / owner | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| M22-GAP-001 | U | 2026-09-23 | Operator rendering | Open generated Stocker UI and inspect Equipment metadata sections. | Roles from generated metadata are visible. | Roles exist in descriptor/read model but are not rendered. | Sequence 12 disposition | Open |
| M22-GAP-002 | I | 2026-09-23 | Operator / Virtual Vendor | Attempt to change `XAxisReady` from the Operator without CLI/JSON. | Representative virtual sensor state can be changed through UI controls. | No descriptor-backed signal control exists; LocalCore `Set` is only reachable outside the Operator UI. | Sequence 12 disposition | Open |
| M22-GAP-003 | I | 2026-09-23 | Operator / Safety | Run `MoveX` with `PermitMotion=false`. | UI identifies the admitted Operation as Safety-denied and no dispatch occurs. | No dispatch occurs and the false Safety fact is visible, but no recent SafetyDecision/denial result is exposed. | Sequence 12 disposition | Open |
| M22-GAP-004 | I | 2026-09-23 | Operator lifecycle / recovery | Dispatch an Operation, then attempt successful outcome completion and restart reconciliation using Operator controls only. | Pilot can complete outcome and required reconciliation without CLI/raw IDs. | Operator exposes Operation + Run only; outcome completion/reconciliation require surfaces not currently present. | Sequence 12 disposition | Open |

No finding should be implemented before its class is assigned. These findings are classified for triage only; implementation response is deferred to Sequence 12.

## Closure summary

Complete this section only after the manual and automated pilot passes.

- U findings:
- T findings:
- I findings:
- S findings:
- H findings:
- Semantic stop condition triggered: Yes / No
- Hardware/deployment stop condition triggered: Yes / No
- Recommended next lifecycle action:
