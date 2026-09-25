# M24 Final Acceptance Evidence — Local Web Engineering Surface

**Status:** PASS — M24-A through M24-AD satisfied  
**Closure date:** 2026-09-25  
**Owner:** `docs/SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md`  
**Acceptance:** `docs/M24_ACCEPTANCE.md`  
**PR:** #53 — M24: add local web engineering surface

## Final implementation

M24 adds `Ganglion.WebApi` as a loopback-only ASP.NET Core local engineering application over one M23 `.ganglion` Project Document.

The browser surface is static multi-page HTML/CSS/vanilla JavaScript. Project syntax/serialization remains in `Ganglion.Authoring`; M23 whole-project build remains owned by `GanglionProjectGenerator`; Live read/commands use only `Ganglion.LocalCore` Client mode.

The implemented pages are:

```text
index.html
design.html
deployment.html
analysis.html
live.html
```

## Acceptance evidence

- **M24-A / B / C / D** — `Ganglion.WebApi` is in `Ganglion.slnx`, uses the ASP.NET Core Web SDK, exposes an explicit `http://127.0.0.1:<port>` listen URL, serves committed multi-page static assets, and keeps Project parsing out of browser JavaScript.
- **M24-E / F** — `M24ProjectSerializerTests` proves deterministic canonical Project serialization, parse/serialize/parse stability, string escaping, unordered semantic collection canonicalization, and acceptance by the existing M23 project builder.
- **M24-G / H / I / J / K** — `M24WebEngineeringTests` proves one ProjectSession, monotonic revisions, typed Equipment/Deployment/Analysis whole-section replacement, coordinated invalid working drafts, diagnostics, and stale-revision rejection.
- **M24-L / M** — ProjectSession tests cover full M23 validation before Save/Save As, canonical save, Dirty reset, successful path transfer, and failed Save As preserving the active path; implementation writes through a same-directory temporary file before replacement.
- **M24-N / O / P** — ProjectSession calls the existing `GanglionProjectGenerator` in memory, tracks Current/Outdated BuildState, and Project editing leaves a separately running LocalCore Owner artifact identity unchanged.
- **M24-Q / R** — `M24LiveGatewayUsesExistingLocalCoreOwnerPath` exercises Client -> named pipe -> existing Owner for Describe, Observation, Operation, Run, and Outcome; Reconcile is mapped directly to the existing LocalCore command.
- **M24-S** — assembly-reference validation requires `Ganglion.LocalCore` and rejects a direct `Ganglion.LocalControl` WebApi reference; M24 introduces no Owner election or transfer.
- **M24-T** — LocalCore read-model enums/nullable values cross the API unchanged; the Live UI renders null as unavailable rather than false, and the WebApi smoke verifies explicit Disconnected state without an Owner.
- **M24-U / V** — WebApi mutation handlers require `application/json` and `If-Match`; CI smoke proves stale revision -> 409, non-JSON mutation -> 415, and no `Access-Control-Allow-Origin` is exposed for an external-origin preflight.
- **M24-W / X / Y / Z** — static-page tests bind Design, Deployment, Analysis, and Live to their typed M24 endpoints; Live JavaScript uses only the M24 Live API surface for live control.
- **M24-AA / AB** — browser code contains no Ganglion DSL parser or direct LocalControl protocol; release/regression gates preserve Runtime SemanticVersion `0.4` and existing artifact/checkpoint/log/LocalCore contracts.
- **M24-AC / AD** — the full regression suite, WebApi local smoke, Cross-run Determinism, and Performance Characterization all pass.

## Implementation validation

Validation at commit `9fcdcd434c00b21147120f1823de97079db8f786`:

- CI run `36142356972` — PASS; 466/466 tests, 0 failed, 0 skipped; CLI compile/verify/manifest/deployment/release smokes and WebApi local smoke PASS.
- Cross-run Determinism run `36142356942` — PASS.
- Performance Characterization run `36142356982` — PASS.

## Compatibility result

M24 adds an application/presentation layer only. It does not change Project Document Format v1, Authoring v1/v2 semantics, EquipmentDefinitionVersion rules, Runtime SemanticVersion `0.4`, compiled artifact schemas, Safety authority, recovery/checkpoint/log authority, or LocalCore contract semantics.

M24 completion does not promote M25. Repository posture returns to maintenance-by-default; deployment/hardware remains paused.
