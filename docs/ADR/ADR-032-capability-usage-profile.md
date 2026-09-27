# ADR-032 — Capability Usage Profile Is Advisory Offline Evidence

**Status:** Accepted  
**Date:** 2026-09-27  
**Related:** M7 Static Verification, M19 Independent Analysis, M23 Project Document, M24 Web Engineering Surface, M26 Capability Usage Profile

## Context

Ganglion now contains multiple user-facing semantic and tooling layers:

- low-level Authoring v1 primitives and standard circuits;
- Equipment v2 Roles/Observations/Conditions/Operations;
- bounded Procedure semantics;
- Project deployment and analysis configuration;
- compiler-generated executable structure;
- M7 static verification;
- runtime/recovery/log evidence.

A user can inspect each layer separately, but there is no deterministic summary answering:

> Which currently implemented Ganglion capabilities does this design explicitly use, and how are those capabilities structurally composed?

A naive “feature completion” dashboard would be misleading. Not every project should use every capability, compiler-generated runtime primitives are not the same as user-authored features, and static source cannot prove that runtime paths were exercised.

The result also must not become another verifier or warning system.

## Decision

Introduce M26 Capability Usage Profile as read-only offline engineering evidence.

### Explicit capability catalog

Ganglion will maintain a versioned, explicit catalog of implemented user-facing capabilities.

The catalog is not inferred through reflection, assembly/type discovery, or source keyword scanning.

Only currently implemented capabilities belong in the catalog. Deferred Roadmap/research items are not displayed as “missing features”.

### Separate authored usage from generated structure

Capability usage is derived only from direct authored/configured constructs in an applicable source grammar.

Compiler-generated neurons, synapses, bindings, and Procedure lowering artifacts are reported only as generated structural evidence.

They do not cause source-level capabilities to become Used.

### Separate applicability, evidence, and usage

A capability assessment keeps these dimensions distinct:

```text
Applicability
EvidenceAvailability
Usage
```

`NotUsed` is allowed only when the capability is applicable to the active input and the analyzer has complete evidence of absence.

Capabilities outside the active input language are `NotApplicable`, not `NotUsed`.

### Structural facts are descriptive

Reference counts, Procedure shape, generated topology, and M7 structural facts may be included.

A zero inbound reference is not automatically a dead/unused declaration when the entity may be externally activated or observed.

### No completion score

The report will not compute a percentage, grade, maturity score, ranking, recommendation target, or “ideal feature coverage”.

More used capabilities are not considered better.

### Reuse Ganglion.Analysis

M26 expands the existing `Ganglion.Analysis` assembly into the owner of offline read-only engineering analysis.

This avoids creating another thin assembly while preserving M19's runtime-independent black-box boundary.

`Ganglion.Analysis` remains forbidden from controlling or mutating Runtime, Safety, Hardware, Production, or LocalCore execution.

### Presentation

The main CLI receives an additive read-only command:

```text
ganglion capabilities <input>... [--format text|json]
```

The local WebApi receives a read-only Project Profile endpoint/page over the current ProjectSession.

The Profile page is separate from M19 Analysis rule editing and from Live runtime state.

## Alternatives considered

### Emit compiler warnings for unused features

Rejected.

A project that does not use Latch, LeakyAccumulator, Procedure Fail, or deployment analysis is not necessarily defective. Turning absence into diagnostics would create false pressure to use unnecessary features and blur compiler correctness with descriptive profiling.

### Extend M7 verification diagnostics

Rejected.

M7 answers structural correctness/reachability questions. M26 answers capability inventory/composition questions. Combining them would make verification severity carry product-usage meaning it does not own.

### Implement the feature only in browser JavaScript

Rejected.

Browser parsing would duplicate Authoring/Compiler semantics, weaken deterministic reuse, and make non-Web consumers unavailable.

### Scan source text using keywords or regular expressions

Rejected.

Comments, formatting, generated names, language evolution, and identifier text would make this non-authoritative and nondeterministic relative to the actual parser/compiler model.

### Create a new Ganglion.Capabilities/Inspection assembly immediately

Rejected for M26.

The first capability profile fits the existing offline `Ganglion.Analysis` dependency direction. A new project would add packaging/ownership overhead without a demonstrated independent lifecycle.

A future split remains possible if the analysis responsibility becomes materially larger and the project-structure rule is revisited.

## Consequences

- Ganglion gains deterministic self-description without changing Runtime semantics.
- Users can see both used and provably unused capabilities without receiving a quality judgment.
- Generated executable complexity remains visible without being misrepresented as authored feature usage.
- Operation/Condition/Procedure relationship depth can be inspected without inventing dead-code semantics.
- Canonical JSON can support CLI, WebApi, and future external read-only dashboards from one analysis authority.
- Future runtime-exercise or historical analysis can be added as separate evidence dimensions without redefining static `NotUsed`.
- `Ganglion.Analysis` gains broader offline-analysis ownership and its path documentation must be updated.
- M19 black-box execution independence, Safety authority, recovery authority, and Runtime SemanticVersion `0.4` remain unchanged.
