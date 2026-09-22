# M22 Manual Pilot Checklist

**Status:** Template — not yet executed  
**Owning milestone:** M22 Equipment Usability and Operator Pilot  
**Primary pilot:** 3-axis / 3-face stocker, 8×4 slots per face, Virtual Vendor only

Record one dated execution per milestone acceptance pass. Do not pre-mark items complete.

## Environment

- Commit / ArtifactVersion:
- Generated seed file:
- Generated project directory:
- Operator UI build/version:
- Tester:
- Date:

## Startup / placement

- [ ] Start `Ganglion.LocalHost.exe` as Execution Owner.
- [ ] Start Operator in Client mode and confirm it attaches to the existing Owner.
- [ ] Restart the Operator Client and confirm authoritative execution state remains unchanged.
- [ ] Separately validate compact placement with Operator configured as Execution Owner.
- [ ] Confirm equivalent logical inputs produce the same semantic identities under both placements.
- [ ] Generate the stocker project from the committed Equipment Pilot Seed v1.
- [ ] Confirm generated `.ganglion`, `.gngc`, `.gngm`, `local-host.json`, `.gnga`, and `operator-ui.json` are present.
- [ ] Start LocalHost without editing generated neuron IDs or binding IDs.
- [ ] Start the operator UI without entering raw named-pipe commands or constructing LocalControl frames.
- [ ] UI confirms its `operator-ui.json` ArtifactVersion matches the active LocalHost ArtifactVersion.

## Equipment understanding

- [ ] Equipment identity/version is visible.
- [ ] Roles are understandable without viewing generated topology.
- [ ] Virtual signals/Observations are identifiable by equipment-level names.
- [ ] Direct Conditions are identifiable by equipment-level names.
- [ ] Available leaf Operations are identifiable by equipment-level names.
- [ ] Unknown/unavailable/stale evidence is shown explicitly rather than as satisfied truth.

## Pilot operation

- [ ] Connect the Virtual Vendor.
- [ ] Change representative virtual sensor state through UI controls without typing JSON/CLI syntax.
- [ ] Invoke one allowed leaf Operation through the UI.
- [ ] Confirm the Operation produces the expected ActionIntent/dispatch/outcome path.
- [ ] Invoke one Safety-denied scenario.
- [ ] Confirm denial is visible and no external execution is created.
- [ ] Confirm UI controls remain disabled or fail explicitly when artifact identity does not match the descriptor.

## Recovery

- [ ] Stop and restart the local pilot using the existing checkpoint.
- [ ] Complete reconciliation when required.
- [ ] Confirm no duplicate physical/virtual execution is created.
- [ ] Confirm the UI reconnects to the restored session without inventing state.

## Independent verification

- [ ] Stop/freeze the pilot execution log.
- [ ] Compile the generated `.gnga` against the exact generated `.gngc`.
- [ ] Run LogVerifier only after execution has completed.
- [ ] Confirm the expected deterministic result/findings.
- [ ] Confirm LocalHost/NCS was never configured with `.gnga`, `.gngp`, or expected verifier output.

## Usability findings

For every issue found, record it in `docs/M22_PILOT_GAP_REPORT.md` and classify it before designing a fix:

- `U` — usability/presentation
- `T` — tooling/generation
- `I` — integration/binding
- `S` — semantic-model gap
- `H` — hardware/deployment evidence gap

An `S` or `H` finding is a stop signal for the corresponding implementation scope, not permission to patch around the boundary.
