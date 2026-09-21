# RFC-007 — Evidence and Assurance Model

**Status:** Researching  
**Research ID:** R7  
**Date:** 2026-09-20  
**Implementation commitment:** None  
**Direction baseline:** docs/GANGLION_EVOLUTION_DIRECTION_BASELINE.md

## 1. Problem

Ganglion already produces canonical artifacts, manifests, checkpoints, immutable logs, and verifier reports, but has no single run-level evidence model that identifies all configuration and assurance context behind one physical execution.

## 2. Motivation

A production investigation should be able to answer:

~~~text
Which control artifact ran?
Which equipment definition applied?
Which parameter set was active?
Which safety policy authorized actions?
Which adapter guarantees applied?
What physical effects were observed?
Which verification contract was applied?
What was the verifier result?
~~~

## 3. Existing Ganglion Baseline

Existing identity-bearing material includes canonical .gngc, deployment .gngm, recovery checkpoints, immutable .gnglog, self-contained .gngp, content-addressed versions/digests, and hash-chained log records.

## 4. Candidate Direction

Research a run-level Evidence Bundle containing or binding:

~~~text
control artifact identity
equipment-model identity
parameter-set identity
safety-policy identity
vendor/adapter identity
adapter assurance capabilities
initial/recovery identity
immutable execution evidence
verification contract identity
verifier report
~~~

The physical bundle/container format is secondary.

## 5. Key Research Questions

- Which identities are mandatory?
- Which evidence is embedded versus referenced by digest?
- Can all essential verification remain offline?
- How is partial evidence represented?
- What is the trust boundary of vendor evidence?
- Does Safety policy need canonical identity?
- Are Equipment Model and Parameter Set separately addressable?
- How can redaction coexist with integrity claims?
- What is the retention/export model?

## 6. Assurance Levels

Do not invent certification-like scores. Any future descriptive profile must be grounded in explicit technical capabilities from RFC-005.

## 7. Cryptographic Direction

Digital signatures, TPM/device identity, secure boot evidence, remote attestation, and certificate chains are later layers.

A hash chain provides tamper evidence relative to its root; it does not establish who produced the record or whether a hardware observation was truthful.

## 8. Must Preserve

Exact identity, deterministic reports, verifier independence, no execution dependency on verifier artifacts, and clear separation between semantic fact and external attestation.

## 9. Non-goals

Immediate PKI, certification claims, blockchain, or cloud evidence services.

## 10. Cross-RFC Dependencies

Consumes RFC-001, RFC-002, RFC-003, and RFC-005. Feeds RFC-009 and future audit tooling.

## 11. Promotion Criteria

Mandatory evidence inventory, reference rules, offline verification, partial-evidence behavior, and cryptographic separation must be explicit.

## 12. Current Recommendation

Continue RFC-007 in **Convergence** mode.

RN-040 selected RFC-007 after RFC-005 closure and RFC-004 empirical defer.

First locked question:

> What is the minimum mandatory run-level evidence inventory that binds one run to exact control semantics, Equipment/configuration semantics, Safety authority, adapter capabilities, recovery origin, execution evidence, and verification result without duplicating or overstating trust?

Start with semantic inventory/reference rules before container or cryptography.

## 13. Decision

Not decided.

Active evidence note:

- `docs/RESEARCH_NOTES/RN-040-POST-RFC004-NEXT-RESEARCH-SELECTION.md`

No Evidence Bundle schema, signature/PKI work, storage format, export service, or implementation is authorized.

## Cross-domain research hooks

Explicitly research:

- IDEA-004 — STPA hazard/control-action traceability
- IDEA-007 — Translation validation / proof-carrying artifact
- IDEA-008 — Assurance cases
- IDEA-009 — Multiple time semantics
- IDEA-013 — Process-mining evidence use
- IDEA-017 — Opacity / controlled information release
- IDEA-019 — Fault-tree evidence linkage
- IDEA-021 — MBSE / digital-thread traceability
- IDEA-023 — Fault containment / independence assumptions
- IDEA-025 — Provenance algebra

Evidence integrity, semantic correctness, authenticity, independence, and confidentiality are separate claims and must not be collapsed.

## Type-system and trusted-boundary research hooks

Explicitly research:

- IDEA-028 — trusted/unsafe boundary inventory
- IDEA-029 — transfer/sharing marker capabilities for evidence/replay safety
- IDEA-030 — exhaustive evidence-state modeling
- IDEA-033 — specialized audit/analyzer tooling
- IDEA-034 — certified-subset / safety-manual governance

The systems-language lesson here is primarily that assurance scope should be explicit and mechanically constrained, not that Rust itself proves Ganglion correct.