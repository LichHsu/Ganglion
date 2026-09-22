# RFC-010 — External Formal Methods, AI, and Attestation

**Status:** Proposed  
**Research ID:** R10  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Formal verification interoperability, adaptive/AI control, and cryptographic attestation could extend Ganglion substantially, but each can distract from the core product if pursued prematurely.

## 2. Motivation

Ganglion should understand how these technologies could connect to its deterministic/evidence model without treating them as current commitments.

This RFC is intentionally an umbrella and may later split.

## 3. Track A — Formal Tool Interoperability

Candidate direction:

~~~text
Ganglion bounded semantic subset
      ↓
stable transition representation
      ↓
export / translation
      ↓
UPPAAL / SMT / Lustre-like tools
~~~

Research questions:

- Which subset maps cleanly?
- How are logical time/microsteps represented?
- How are side effects abstracted?
- Can proof/results bind to exact artifact identity?
- Can external counterexamples import as replay scenarios?

Do not build a custom theorem prover first.

## 4. Track B — Assured AI / Adaptive Controller

Candidate architecture:

~~~text
AI / Adaptive Controller
        ↓
ActionProposal
        ↓
Ganglion semantic boundary
        ↓
ActionIntent
        ↓
deterministic Safety / Runtime Assurance
        ↓
physical actuation
        ↓
effect evidence
~~~

Research questions:

- How is direct physical authority prevented?
- How are nondeterministic proposals recorded?
- Can replay consume recorded proposals instead of rerunning a model?
- How is model identity captured?
- Which guarantees remain deterministic?

Online learning inside current Runtime remains out of scope.

## 5. Track C — Cryptographic Attestation

Potential layers:

~~~text
Evidence Bundle
  + signature
  + machine/device identity
  + secure-boot / TPM evidence
  + verifier identity
~~~

Research questions include signature scope, claim ownership, key rotation, offline verification, and separation between authenticity and semantic correctness.

## 6. Prior Art to Compare

UPPAAL/Kind 2/synchronous formal methods, Runtime Assurance/Simplex, software supply-chain provenance/attestation, TPM/remote attestation, and deterministic replay systems that isolate nondeterministic activities.

## 7. Must Preserve

The trusted control kernel remains deterministic, adaptive systems cannot bypass Safety, cryptographic trust cannot substitute for semantic verification, imported formal results bind to exact model/artifact identity, and nondeterministic external computation remains explicit evidence.

## 8. Non-goals

Adding online learning now, selecting an AI provider, claiming current formal proof, designing production PKI now, or replacing LogVerifier.

## 9. Split Criteria

Split this umbrella into dedicated RFCs only when a concrete triggering use case exists.

## 10. Promotion Criteria

A concrete use case must exist and demonstrate a gap not better addressed by the core causal/equipment/evidence RFCs.

## 11. Current Recommendation

Hold at research level until core semantic work stabilizes.

## 12. Decision

Not decided.

## Cross-domain research hooks

Explicitly research:

- IDEA-007 — Translation validation / proof-carrying artifact
- IDEA-012 — Hybrid systems / Control Barrier Functions
- IDEA-018 — Signal Temporal Logic / quantitative robustness
- IDEA-020 — Runtime Assurance / Simplex
- IDEA-022 — Graceful degradation / resilience
- IDEA-026 — WCET / schedulability / real-time assurance

This RFC remains an umbrella until concrete use cases justify splitting these external-assurance tracks.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-028 — explicit trusted boundary as part of the assurance case
- IDEA-031 — minimal runtime/allocation-discipline profile
- IDEA-032 — explicit fatal-failure strategy
- IDEA-033 — specialized trusted-boundary audit tooling
- IDEA-034 — safety-critical toolchain/assured-subset governance

A second implementation language is not a current direction; maintainability and machine-level value must dominate any future reconsideration.

## Implementation-language policy

C#/.NET remains Ganglion's implementation baseline.

Research in this RFC may study external formal tools, qualified toolchains, embedded targets, and real-time assurance, but should not treat Rust or another second language as a default performance path.

A second language introduces maintenance, tooling, FFI, duplicated-semantic, debugging, deployment, and staffing costs. Given Ganglion's target Job-oriented equipment workloads, these costs are not justified by microbenchmark speed differences that do not materially change machine cycle time.

IDEA-035 records the rejected second-language/Rust implementation path as architecture memory.
