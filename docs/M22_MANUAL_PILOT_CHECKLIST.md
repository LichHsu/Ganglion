# M22 Manual Pilot Checklist

**Status:** Executed — software-only terminal pilot; Sequence 12 gap closure revalidated  \
**Owning milestone:** M22 Equipment Usability and Operator Pilot  \
**Primary pilot:** 3-axis / 3-face stocker, 8×4 slots per face, Virtual Vendor only

This execution records the software-only M22 operator walkthrough. It uses the same generated Stocker project, `Ganglion.Operator` terminal surface, LocalCore Owner/Client placements, Virtual Vendor, recovery path, and offline verifier exercised by the repository validation suite. No real hardware/HIL claim is made.

## Execution record — 2026-09-23

- Commit: `f0bf9b2e18dacd335a51e17e00c195f374ca59a6` plus Sequence 11 validation branch
- ArtifactVersion: exact generated descriptor/active-owner equality verified by the ArtifactVersion gate; the content-addressed value is not copied into this checklist
- Generated seed file: `examples/M22/Stocker.seed.json`
- Generated project directory: deterministic temporary pilot directory produced from the committed seed
- Operator UI build/version: `Ganglion.Operator 1.0.0`
- Pilot operator/reviewer: ChatGPT software-only repository pilot
- Automated companion evidence: CI run `35820607868`, 434/434 tests PASS
- Date: 2026-09-23

## Startup / placement

- [x] Start `Ganglion.LocalHost.exe` / LocalCore as Execution Owner.
- [x] Start Operator in Client mode and attach to the existing Owner.
- [x] Restart/reconnect the Operator Client without changing authoritative execution state.
- [x] Validate compact placement with Operator configured as Execution Owner.
- [x] Confirm equivalent logical inputs produce the same semantic identities under both placements.
- [x] Generate the stocker project from the committed Equipment Pilot Seed v1.
- [x] Confirm generated `.ganglion`, `.gngc`, `.gngm`, `local-host.json`, `.gnga`, and `operator-ui.json` are present.
- [x] Start the Owner path without editing generated neuron IDs or binding IDs.
- [x] Start the operator UI without entering raw named-pipe commands or constructing LocalControl frames.
- [x] Confirm `operator-ui.json` ArtifactVersion matches the active Owner before controls are enabled.

## Equipment understanding

- [x] Equipment identity/version is visible.
- [ ] Roles are directly visible in the operator surface. **Finding M22-GAP-001:** Role metadata exists but the terminal renderer does not display it.
- [x] Observations are identifiable by equipment-level names.
- [x] Direct Conditions are identifiable by equipment-level names.
- [x] Available leaf Operations are identifiable by equipment-level names.
- [x] Unknown/unavailable/stale evidence is shown explicitly rather than as satisfied truth.

## Pilot operation

- [x] Connect the Virtual Vendor through the existing generated Owner startup path.
- [ ] Change representative virtual sensor state through UI controls without typing JSON/CLI syntax. **Finding M22-GAP-002:** Operator has no virtual-signal control surface/mapping.
- [x] Invoke one allowed leaf Operation through the UI using a numbered control.
- [ ] Complete and observe the full ActionIntent/dispatch/successful-outcome path from the Operator alone. **Finding M22-GAP-004:** outcome/recovery lifecycle controls required to complete a pending execution are not exposed by the Operator.
- [x] Execute a Safety-denied pilot scenario with `PermitMotion=false`.
- [ ] Confirm the denied Operation is explicitly identified as Safety-denied by the UI. **Finding M22-GAP-003:** the denying Safety fact is visible and no dispatch occurs, but the UI does not surface a recent SafetyDecision/denial result.
- [x] Confirm descriptor/active ArtifactVersion mismatch disables mutating controls explicitly.

## Recovery

- [x] Stop and restart the local pilot using the existing checkpoint path.
- [ ] Complete reconciliation from the Operator without CLI/raw control syntax. **Finding M22-GAP-004:** lifecycle reconciliation is not exposed by the Operator.
- [x] Confirm existing recovery evidence creates no duplicate physical/virtual execution.
- [x] Confirm Client reconnect does not invent or replace authoritative state.

## Independent verification

- [x] Stop/freeze the pilot execution log.
- [x] Compile the generated `.gnga` against the exact generated `.gngc`.
- [x] Run LogVerifier only after execution has completed.
- [x] Confirm deterministic PASS/finding behavior at the level intended by M22.
- [x] Confirm LocalHost/NCS was never configured with `.gnga`, `.gngp`, or expected verifier output.

## Recorded findings

| ID | Initial class | Evidence |
| --- | --- | --- |
| M22-GAP-001 | U | Role metadata exists in descriptor/read model but is omitted from the terminal rendering. |
| M22-GAP-002 | I | LocalCore has `Set`, but Operator has no descriptor-backed virtual-signal control mapping/surface. |
| M22-GAP-003 | I | Safety fact denial prevents dispatch, but the read/UI surface does not identify the recent Operation as Safety-denied. |
| M22-GAP-004 | I | Operator lacks the lifecycle controls/evidence required to complete successful outcome and reconciliation without CLI/raw identifiers. |

Detailed disposition is owned by Sequence 12 in `docs/M22_PILOT_GAP_REPORT.md`. No fix is authorized by this checklist alone.

## Sequence 12 gap-closure revalidation — 2026-09-23

The original unchecked items above are retained as discovery evidence. The same software-only terminal pilot surfaces were revalidated after the classified U/I fixes:

- [x] **M22-GAP-001:** Roles are now rendered from canonical active Equipment metadata.
- [x] **M22-GAP-002:** `s<number>=true|false` mutates the selected canonical Observation through LocalCore v2 `set-observation`; no raw signal/binding/neuron ID is typed or displayed.
- [x] **M22-GAP-003:** a denied `Run` now reports `result=safety-denied` with the existing Safety reason code, while external dispatch remains zero.
- [x] **M22-GAP-004 / outcome:** after an allowed dispatch, `o` submits a Completed outcome using the authoritative ActionExecutionId returned by the existing run path; the user does not type the ID.
- [x] **M22-GAP-004 / recovery:** while Recovering, `c` invokes the existing reconciliation path; completed external evidence is accepted without duplicate dispatch.
- [x] The fixes do not change Runtime SemanticVersion, Safety authority, recovery authority, artifact schema, checkpoint format, or immutable-log schema.

Final classification/disposition is recorded in `docs/M22_PILOT_GAP_REPORT.md`.

Sequence 12 validation evidence: PR #48 merged as `8fffe5f9176b47865f02edb0c0948b4b72dad2dc`; CI run `35824978892`, 439/439 tests PASS plus all smoke gates.

