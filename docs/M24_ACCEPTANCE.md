# M24 Acceptance — Local Web Engineering Surface

**Status:** Complete — M24-A through M24-AD PASS  
**Owner:** `docs/SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md`  
**Final evidence:** `docs/M24_FINAL_ACCEPTANCE_EVIDENCE.md`

- **M24-A** — `Ganglion.WebApi` is a .NET 10 ASP.NET Core application and is included in `Ganglion.slnx`.
- **M24-B** — WebApi binds only to loopback and exposes no M24 LAN/WAN mode.
- **M24-C** — static multi-page assets exist for index, Design, Deployment, Analysis, and Live without a Node/npm/front-end build dependency.
- **M24-D** — browser code does not parse or serialize `.ganglion`; Project syntax authority remains in C#.
- **M24-E** — `Ganglion.Authoring` provides deterministic canonical Project Document v1 serialization.
- **M24-F** — parse -> canonical serialize -> parse preserves Equipment/deployment/analysis meaning and remains accepted by M23 build.
- **M24-G** — ProjectSession opens exactly one valid M23 Project and exposes Path, Revision, Dirty, Diagnostics, and BuildState.
- **M24-H** — syntactically valid whole-section Equipment replacement commits one working revision; any resulting cross-section/compiler errors are exposed as diagnostics instead of preventing coordinated follow-up edits.
- **M24-I** — syntactically valid whole-section Deployment replacement commits one working revision and refreshes full Project validation diagnostics.
- **M24-J** — syntactically valid whole-section Analysis replacement commits one working revision and refreshes full Project validation diagnostics.
- **M24-K** — stale revision mutation is rejected without changing Project state.
- **M24-L** — Save requires the current working Project to pass full M23 project-build validation, then writes canonical Project bytes atomically to the active path and clears Dirty without changing Project semantics.
- **M24-M** — Save As requires full M23 validation, writes canonical bytes first, then changes the active path; failure preserves the original active path.
- **M24-N** — Build uses the existing M23 `GanglionProjectGenerator` and does not duplicate Project compile/build semantics.
- **M24-O** — Build is in-memory only for M24 and records Current/Outdated state against the exact Project revision.
- **M24-P** — Project edits after a successful build mark that build Outdated and do not affect any running Equipment.
- **M24-Q** — `GET /api/live/describe` uses `Ganglion.LocalCore` Client mode and preserves explicit connection/evidence/quality state.
- **M24-R** — live Observation/Operation/Run/Outcome/Reconcile API calls map only to existing LocalCore commands.
- **M24-S** — WebApi does not reference/use LocalControl directly for live commands and introduces no Owner election/transfer behavior.
- **M24-T** — unavailable or stale Live state is surfaced explicitly; UI never treats missing/unknown/stale evidence as false.
- **M24-U** — mutating HTTP APIs require JSON and a current Project revision precondition; stale requests return conflict without mutation.
- **M24-V** — no CORS policy enables external origins; remote authentication/TLS/management/deployment are absent from M24.
- **M24-W** — Design page consumes typed Equipment JSON and supports the M23 Equipment fields.
- **M24-X** — Deployment page consumes typed Project deployment JSON and does not perform deployment activation.
- **M24-Y** — Analysis page consumes typed Project analysis JSON and preserves existing M19 rule semantics.
- **M24-Z** — Live page renders LocalCore read state and invokes only M24 Live API endpoints.
- **M24-AA** — WebApi/project editing introduces no Runtime/Safety/recovery semantic dependencies into browser code.
- **M24-AB** — Runtime SemanticVersion remains `0.4`; existing artifact/checkpoint/log/LocalCore contracts remain compatible.
- **M24-AC** — full M1-M23 regression suite and M24 tests pass.
- **M24-AD** — Cross-run Determinism and Performance Characterization gates remain green.
