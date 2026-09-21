# RN-047 — RFC-007 Research Closure Assessment

**Status:** Concluded — first Evidence / Assurance semantic direction is research-complete; physical bundle/container remains intentionally unselected  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Decision Question

> Are RN-041 through RN-046 sufficient to close RFC-007 against its stated promotion criteria without selecting a physical Evidence Bundle container?

---

## 2. Promotion Criterion — Mandatory Evidence Inventory

**SATISFIED by RN-041.**

Accepted model:

~~~text
Run Evidence Core
    immutable run/configuration/evidence identity

Assessments[]
    zero-or-more later verification/analysis results
~~~

Core groups cover executed semantics, authority/configuration, fresh/recovered origin, immutable execution facts, and claim-specific external authority evidence.

---

## 3. Promotion Criterion — Reference Rules

**SATISFIED by RN-042.**

Accepted rule:

~~~text
semantic role
+ exact content identity
+ schema/contract identity as required
+ optional retrieval hints
~~~

Physical embedding is not required for semantic completeness.

Retrieval location is not evidence identity.

---

## 4. Promotion Criterion — Offline Verification

**SATISFIED by existing M19 architecture plus RN-041/RN-043.**

Essential verification can remain offline when the Run Evidence Core closure and assessment contract/tool semantics are available.

Verification does not require live callbacks into Runtime/Control/Safety/Hardware/Vendor to repair or recreate historical evidence.

Missing retained evidence produces an explicit frontier rather than live evidence mutation.

---

## 5. Promotion Criterion — Partial-Evidence Behavior

**SATISFIED by RN-043.**

Accepted evidence statuses:

~~~text
Complete
Partial(frontier)
Unavailable(reason)
Invalid / Contradictory
~~~

Completeness is claim-relative and orthogonal to semantic PASS/FAIL.

Semantic Unknown remains valid evidence content rather than missing evidence.

---

## 6. Promotion Criterion — Cryptographic Separation

**SATISFIED by RN-044.**

Accepted assurance dimensions:

~~~text
T0 ExactContentIdentity
T1 SequenceIntegrity / TamperEvidence
T2 SourceAuthenticity
T3 PlatformOrDeviceAttestation
T4 VerifierIndependence
T5 SemanticEvidenceAuthority
T6 Freshness / AntiReplay
~~~

No generic `trusted` flag or ordinal assurance rank is accepted.

Cryptographic authenticity does not upgrade semantic physical authority.

---

## 7. Redaction / Disclosure

RN-045 adds a compatible non-blocking extension:

~~~text
Original Core
    immutable

Redacted Evidence View
    new derived identity
    binds source Core + disclosure policy
~~~

Redaction does not mutate original evidence identity or conceal known contradictions.

---

## 8. Retention

RN-046 adds the evidence-lifecycle boundary:

~~~text
historical Core identity
    immutable

retention state
    affects future availability / reproducibility
~~~

Deletion/expiration creates later evidence frontiers; prior Assessment reports do not replace missing source evidence for independent recomputation.

---

## 9. Physical Evidence Bundle Container Is Not a Closure Requirement

The RFC originally calls the direction an Evidence Bundle, but the promotion criteria require semantic evidence inventory/reference/verification/frontier/trust rules, not one mandatory file/archive representation.

RN-042 shows:

~~~text
content-addressed evidence closure
!=
single giant archive
~~~

A future implementation may choose:

~~~text
self-contained package
manifest + external content store
hybrid archive
stream/export profile
~~~

without changing the accepted first semantic model.

Choosing a container now would be premature implementation design.

---

## 10. Accepted First RFC-007 Direction

~~~text
Run Evidence Core
    immutable semantic index / closure

Evidence objects
    role-bound exact content identities
    embedded or referenced

Assessments[]
    derived, repeatable, version-bound

Evidence status
    Complete | Partial | Unavailable | Invalid

Assurance dimensions
    integrity/authenticity/attestation/independence/
    semantic authority/freshness kept separate

Redacted View
    derived identity, never in-place mutation

Retention
    availability lifecycle, not semantic rewrite
~~~

---

## 11. Deferred / Not Authorized

Not selected or authorized:

- Evidence Bundle physical file/container schema;
- evidence database/object store;
- signature format / PKI / key management;
- TPM/TEE/remote-attestation integration;
- certificate/trust-store model;
- selective-disclosure cryptography;
- regulatory/domain retention periods;
- export service/UI;
- Runtime/Control/Safety/Hardware changes.

These are not blockers for the first semantic direction.

---

## 12. Cross-RFC Outputs

RFC-009 / future audit tooling receives a stable evidence model to project/visualize.

Future assurance profiles may declare explicit required RFC-005 capabilities plus RFC-007 assurance dimensions, but may not collapse them into certification-like scores without separate evidence.

RFC-004 counterexample/replay artifacts may later be represented as another assessment/evidence role without redefining physical run evidence.

---

## 13. Conclusion

**RFC-007 first research direction: ACCEPTED.**

All stated promotion criteria have research-level answers.

Physical packaging remains intentionally deferred because it does not change the semantic decision.

Closed under current assumptions; reopen only on an explicit evidence-bearing trigger.

No implementation is authorized.

---

## 14. Reopening Conditions

Reopen RFC-007 if:

- a mandatory audit/assurance claim cannot be represented by the Run Core + Assessment model;
- a target regulatory/security regime requires a different trust dimension;
- real adapter/device attestation cannot fit source-authenticity/platform-attestation separation;
- selective disclosure becomes a concrete product requirement that derived views cannot satisfy;
- Evidence Core content references prove operationally insufficient and a semantic container invariant becomes necessary;
- or downstream RFC-009/audit work exposes a missing evidence identity/frontier.