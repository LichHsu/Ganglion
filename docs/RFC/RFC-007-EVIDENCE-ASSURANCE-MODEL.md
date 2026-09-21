# RFC-007 — Evidence and Assurance Model

**Status:** Accepted  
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

### Resolved in RN-041

- Evidence is split into an immutable Run Evidence Core plus zero-or-more later Assessments.
- Mandatory core groups are: executed semantic identity; runtime/control authority identity; start/recovery origin; immutable execution facts; claim-specific external authority evidence when needed.
- Exact artifact identity, Equipment Definition / Bound Semantic Configuration / Deployment Binding identity, Safety policy identity, adapter/vendor identity/capabilities, recovery origin, and exact frozen execution-log identity are core concerns.
- Verification/analysis results are derived Assessments and do not redefine the run core.
- SafetyContext stable identity/version is mandatory when materially used; full context content is additionally required when offline re-evaluation is claimed.
- A recovered run must bind its recovery/checkpoint/reconciliation origin and must not collapse into a fresh-run identity merely because later state converges.
- Packaging evidence does not upgrade E0/E1/E2 claims into E3 physical truth.

### Resolved in RN-042

- Run Evidence Core uses content-addressed evidence closure over semantic roles rather than requiring every object to be physically embedded.
- Evidence references bind semantic role, object/media kind, schema/contract version where applicable, exact content identity, and optional retrieval hints.
- Paths/URLs/object-store keys are retrieval hints only and do not participate in semantic evidence identity.
- Existing exact-byte versus semantic identity domains remain distinct; exact-byte requirements cannot be replaced by only higher-level semantic versions.
- Embedding versus external reference is packaging/portability policy and must not change Run Evidence Core semantic identity when role/content identities are unchanged.
- M19 self-contained `.gngp` is one packaging policy, not a universal RFC-007 rule.
- Missing mandatory references make the required evidence closure incomplete; digest mismatch invalidates the referenced object binding.
- Content addressing proves exact-byte association, not authenticity, physical truth, or source authority.

### Resolved in RN-043

- Evidence completeness is relative to one Assessment/Claim and its required evidence roles/authority strength.
- First evidence status model: `Complete`, `Partial(frontier)`, `Unavailable(reason)`, `Invalid / Contradictory`.
- Evidence completeness is orthogonal to semantic PASS/FAIL.
- Semantic `Unknown` inside valid evidence does not mean evidence is missing or unavailable.
- Missing required content yields Partial or Unavailable depending on whether a meaningful subset remains evaluable.
- Unsupported but well-formed future schema/version yields Unavailable rather than Invalid.
- Digest mismatch, hash-chain corruption, or contradictory mandatory identities yield Invalid/Contradictory.
- Optional evidence absence does not reduce completeness for a claim that does not require it.
- Authority-insufficient evidence may be present but still leave a stronger claim Partial/Unavailable.

### Resolved in RN-044

- Assurance dimensions are independent claims: exact content identity, sequence/tamper integrity, source authenticity, platform/device attestation, verifier independence, semantic evidence authority, and freshness/anti-replay.
- Bare hashes/hash chains do not authenticate producer identity by themselves.
- Digital signatures authenticate protected content/signatory under a key/trust policy but do not prove physical truth or expand domain authority.
- Platform/device attestation can support measured platform/environment claims but does not prove physical actuation/effect correctness by itself.
- Verifier independence is an architectural assurance property, not source authenticity.
- RFC-005 semantic evidence authority remains separate from cryptographic authenticity; signed E1 evidence does not become E3 physical truth.
- Freshness is independent of authenticity and may require claim-specific anti-replay evidence.
- A generic `trusted` flag or ordinal trust level is rejected.

### Resolved in RN-045

- The original Run Evidence Core is immutable; redaction never mutates or reuses the original Core identity.
- A redacted export is a new derived Evidence View binding source Core identity and DisclosurePolicy identity.
- Object-level include/omit is the preferred first disclosure primitive.
- Field/record transformation creates a new derived object with its own exact identity and does not preserve original exact-byte/hash-chain claims automatically.
- A redacted view explicitly distinguishes intentional withholding/transformation from original absence and later loss.
- Claim-relative completeness is re-evaluated for the redacted view; a disclosure policy cannot declare itself Complete by fiat.
- Known contradictions cannot be hidden by redaction and reclassified as Partial/Unavailable.
- Selective-disclosure cryptography is deferred until a concrete requirement needs it.

### Resolved in RN-046

- Historical Run Evidence Core identity does not change when referenced evidence later expires, is deleted, or becomes unavailable.
- Retention is an evidence-availability policy, not a redefinition of run/control semantics.
- Later missing retained evidence produces claim-relative Partial/Unavailable frontiers rather than semantic Unknown.
- Prior Assessments remain historical derived facts but do not substitute for deleted source evidence when independent re-verification is required.
- Redaction and retention remain distinct: redaction intentionally withholds from a view; retention may remove original resolvability.
- Archive tier/location/latency do not participate in semantic evidence identity.
- RetentionPolicy identity is assurance context only when a claim explicitly promises future preservation/reproducibility.

### Active next

- Perform RFC-007 closure assessment against the stated promotion criteria.
- Do not design a physical Evidence Bundle container unless closure shows it is semantically required.

### Deferred until closure assessment

- physical container/file format;
- regulatory/domain-specific retention periods;
- storage technology;
- PKI/attestation implementation.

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



RFC-007 first-phase Evidence / Assurance semantics research is complete.



Accepted boundary:



~~~text

Run Evidence Core

    immutable content-addressed semantic closure



Assessments[]

    zero-or-more later derived evaluations



Evidence status

    Complete | Partial(frontier) | Unavailable | Invalid/Contradictory



Assurance dimensions

    exact content identity

    sequence/tamper integrity

    source authenticity

    platform/device attestation

    verifier independence

    semantic evidence authority

    freshness/anti-replay



Redacted Evidence View

    derived identity, never in-place mutation



Retention

    future availability/reproducibility, not historical semantic mutation

~~~



## 13. Decision



**Accepted — first Evidence / Assurance semantic direction.**



Evidence chain:



- `docs/RESEARCH_NOTES/RN-040-POST-RFC004-NEXT-RESEARCH-SELECTION.md`

- `docs/RESEARCH_NOTES/RN-041-MINIMUM-RUN-LEVEL-EVIDENCE-INVENTORY.md`

- `docs/RESEARCH_NOTES/RN-042-EVIDENCE-CONTENT-ADDRESSING-AND-REFERENCE-RULES.md`

- `docs/RESEARCH_NOTES/RN-043-CLAIM-RELATIVE-EVIDENCE-COMPLETENESS.md`

- `docs/RESEARCH_NOTES/RN-044-ASSURANCE-TRUST-DIMENSION-SEPARATION.md`

- `docs/RESEARCH_NOTES/RN-045-REDACTED-EVIDENCE-VIEWS.md`

- `docs/RESEARCH_NOTES/RN-046-EVIDENCE-RETENTION-AND-AVAILABILITY.md`

- `docs/RESEARCH_NOTES/RN-047-RFC-007-RESEARCH-CLOSURE-ASSESSMENT.md`



Physical Evidence Bundle container, storage technology, PKI/attestation implementation, selective-disclosure cryptography, and retention periods remain deliberately deferred.



Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.



No implementation is authorized.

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