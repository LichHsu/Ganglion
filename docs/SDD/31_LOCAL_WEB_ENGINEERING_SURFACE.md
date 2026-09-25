# Local Web Engineering Surface — M24

**Status:** Implemented and accepted  
**Date:** 2026-09-25  
**Runtime SemanticVersion:** remains `0.4`  
**Acceptance gate:** `docs/M24_ACCEPTANCE.md`  
**Architecture decision:** `docs/ADR/ADR-030-local-web-engineering-surface.md`

## 1. Purpose

M24 adds one local engineering application surface for a Ganglion Equipment Project without changing Equipment, Runtime, Safety, recovery, or deployment semantics.

The application is:

```text
Ganglion.WebApi.exe
    +
static multi-page HTML
```

The user opens one M23 `.ganglion` Project Document and works through browser pages for Design, Deployment Configuration, Analysis, and Live observation/operation.

The browser is presentation only. C# remains the authority for Project parsing/serialization/building and live control.

## 2. User mental model

```text
stocker.dev.ganglion
        |
        v
Ganglion.WebApi.exe
        |
        +-- Design
        +-- Deployment
        +-- Analysis
        +-- Live
```

One WebApi process owns one active Project editing session.

M24 does not introduce Workspace, Solution, environment profile, overlay, browser-side project storage, or a second Equipment model.

## 3. Technology boundary

M24 v1 uses:

- ASP.NET Core on .NET 10;
- Minimal API;
- static files from `wwwroot`;
- multi-page HTML;
- CSS;
- vanilla JavaScript;
- browser `fetch()`.

Pages:

```text
index.html
design.html
deployment.html
analysis.html
live.html
```

M24 does not require Node.js, npm, React, Vue, Angular, a SPA router, client state framework, WebSocket, or a front-end build pipeline.

## 4. Local-only network boundary

`Ganglion.WebApi` is a local engineering surface, not a remote management API.

The process MUST bind only to loopback addresses. M24 does not expose a LAN/WAN listening mode.

No CORS policy allowing external origins is configured.

Mutating API requests MUST use JSON plus an explicit Project revision precondition. A stale revision fails without mutation.

M24 does not add authentication, authorization, TLS termination, remote user/session management, or remote deployment.

## 5. Ownership

### 5.1 Ganglion.Authoring

Owns:

- M23 Project parsing;
- canonical Project serialization required for editor Save;
- Project syntax/model validation and diagnostics.

It does not own HTTP, browser, LocalCore, or file-session state.

### 5.2 Ganglion.Cli / M23 project builder

The existing `GanglionProjectGenerator` remains the authoritative M23 whole-project build orchestration.

M24 may call that API to validate/build the current Project in memory. WebApi MUST NOT implement a parallel compiler or duplicate M23 cross-section rules.

### 5.3 Ganglion.WebApi

Owns:

- process startup/options;
- one in-memory `ProjectSession`;
- file open/save/save-as orchestration;
- revision/dirty/build state;
- HTTP DTO mapping;
- static web assets;
- adapter calls to M23 project build;
- adapter calls to `Ganglion.LocalCore` Client mode.

It must not own:

- Equipment semantics;
- Runtime semantics;
- Safety decisions;
- recovery semantics;
- direct LocalControl wire framing;
- vendor behavior;
- generated identity algorithms;
- remote deployment/management.

### 5.4 Browser

Owns only presentation and user interaction.

Browser JavaScript MUST NOT parse or serialize `.ganglion` syntax and MUST NOT infer Runtime/Safety state.

## 6. ProjectSession

The WebApi process owns one ProjectSession:

```text
ProjectSession
  Path
  Revision
  Dirty
  Project
  Diagnostics
  Valid
  BuildState
  BuildSnapshot?
```

### 6.1 Revision

Revision is a process-local monotonic integer.

- opening the Project starts at revision 1;
- each successful editor mutation increments revision exactly once;
- save does not change semantic content and does not increment revision;
- stale mutation preconditions fail before changing Project state.

Revision is editing concurrency metadata only and is never written into `.ganglion`.

### 6.2 Dirty

`Dirty` means current canonical Project bytes differ from the last successfully saved canonical bytes.

### 6.3 Build state

Build state is:

```text
Unbuilt
Current
Outdated
```

A successful in-memory build at revision N creates a BuildSnapshot for N.

Any later Project mutation makes that snapshot `Outdated`.

BuildSnapshot may contain generated M23 files and artifact identities in memory, but M24 build does not deploy or activate them.

## 7. Canonical Project serialization

M24 adds canonical Project Document v1 serialization to `Ganglion.Authoring`.

Serializer input is the parsed/edited Project model and output is valid canonical:

```text
ganglion project 1;
...
```

Requirements:

- ordinal deterministic ordering where the language does not preserve meaningful order;
- invariant numeric formatting;
- stable LF line endings and UTF-8 without BOM at file I/O boundary;
- strings escaped deterministically;
- parse -> serialize -> parse preserves Project meaning;
- serialized Project must pass the existing M23 parser and build validation.

Comments, whitespace, and original source formatting are semantically insignificant Authoring trivia and are not preserved by canonical Save. Source spans are parser provenance and do not participate in canonical serialization.

## 8. Editing API

M24 exposes typed JSON; source text is not edited by the browser.

Read endpoints:

```text
GET /api/project
GET /api/project/equipment
GET /api/project/deployment
GET /api/project/analysis
```

Mutation endpoints:

```text
PUT /api/project/equipment
PUT /api/project/deployment
PUT /api/project/analysis
POST /api/project/save
POST /api/project/save-as
POST /api/build
```

Mutations require the current revision.

A section PUT is whole-section replacement. The replacement must serialize and parse as a valid Project Document structure before it is committed to the working session.

Cross-section/compiler/build validation is then evaluated and exposed as Project diagnostics. A working draft MAY temporarily contain cross-section or compiler errors so a user can complete coordinated edits across Equipment, Deployment, and Analysis in more than one step.

Save and Build require the current working Project to pass the complete existing M23 project-build validation.

Section PUT is not merge/patch/overlay behavior.

`save-as` changes the active Project path only after the new file is successfully written.

## 9. Save semantics

Save is explicit.

The server serializes the entire current Project canonically, validates the result, then writes it using same-directory temporary-file replacement so caller-visible success never represents a partial Project file.

M24 does not autosave.

## 10. Build semantics

`POST /api/build`:

1. snapshots the current canonical Project bytes and revision;
2. invokes the existing M23 `GanglionProjectGenerator` entirely in memory;
3. stores the resulting generated files/identities in BuildSnapshot;
4. marks BuildState Current only if the session revision is still the built revision.

No M24 build endpoint performs deployment, process activation, or remote transfer.

## 11. Live boundary

Live access uses only:

```text
Ganglion.WebApi
    -> Ganglion.LocalCore Client
    -> existing Execution Owner
```

Read:

```text
GET /api/live/describe
```

Actions:

```text
POST /api/live/observation
POST /api/live/operation
POST /api/live/run
POST /api/live/outcome
POST /api/live/reconcile
```

Every command maps to the existing LocalCore command path.

The WebApi does not call LocalControl directly.

M24 does not automatically create/elect/transfer an Owner.

## 12. Live identity and state

The Live page presents `GanglionEquipmentReadModel` as authoritative runtime read state.

It preserves explicit states including:

- Owner/Connected/Stale/Disconnected connection state;
- Current/Historical/Stale/Unavailable evidence state;
- Good/Unknown/Bad Observation quality;
- Host state;
- Safety facts;
- recent Operation and Outcome.

The UI MUST NOT convert missing/unknown/stale values to false.

Project/build/live identities are displayed separately. An edited or rebuilt Project does not mutate a currently running Equipment.

## 13. Static UI

Shared navigation:

```text
Ganglion | <project file>
Design | Deployment | Analysis | Live
```

### Design

Shows and edits:

- Equipment name;
- Roles;
- Observations;
- Conditions;
- Operations.

### Deployment

Shows and edits existing M23 deployment fields only.

This is configuration editing, not deployment execution.

### Analysis

Shows and edits existing M19-backed M23 Analysis rules.

### Live

Shows current LocalCore read model and permits existing local operator commands.

Initial Live refresh uses bounded polling. Push transport is not required by M24.

## 14. Failure rules

M24 fails explicitly for:

- invalid Project at startup;
- invalid section replacement;
- stale revision;
- failed canonical round-trip;
- Save/Save As attempted while the working Project fails full M23 validation;
- failed M23 build;
- unavailable/stale LocalCore;
- rejected/Safety-denied LocalCore commands.

HTTP errors return machine-readable JSON and must not silently coerce invalid input.

## 15. Compatibility and safety

M24 does not change:

- Project Document Format v1;
- Authoring v1/v2 semantics;
- EquipmentDefinitionVersion rules;
- Runtime SemanticVersion `0.4`;
- compiled artifact schemas;
- Safety authority;
- recovery/checkpoint/log authority;
- LocalCore contract semantics.

The web surface is operational/editor presentation only.

## 16. Implementation order

1. commit this SDD, acceptance gate, ADR, lifecycle promotion, and path ownership;
2. add canonical Project serializer in `Ganglion.Authoring`;
3. add `Ganglion.WebApi` project and loopback-only host;
4. add ProjectSession and typed Project API;
5. add in-memory M23 build endpoint;
6. add Live LocalCore Client adapter/endpoints;
7. add static multi-page HTML/CSS/vanilla-JS UI;
8. add API/integration/static-page tests;
9. run full regression, determinism, performance, and closure review.

## 17. Exit

M24 is implementation-complete. Every item in `docs/M24_ACCEPTANCE.md` passes; final evidence is recorded in `docs/M24_FINAL_ACCEPTANCE_EVIDENCE.md`. Runtime SemanticVersion remains `0.4`, and existing Safety/recovery/LocalCore authority is unchanged.
