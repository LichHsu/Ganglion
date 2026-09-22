# RN-043 — Claim-Relative Evidence Completeness and Frontier Semantics

**Status:** Concluded — evidence completeness is assessment/claim-relative and orthogonal to PASS/FAIL; semantic Unknown is not missing evidence  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> How should Complete / Partial / Unavailable / Invalid evidence outcomes be defined relative to one assessment/claim when mandatory references are missing, unsupported, corrupted, or semantically Unknown?

---

## 2. Completeness Is Claim-Relative

A Run Evidence Core is not globally `complete` in the abstract.

Completeness is evaluated for:

~~~text
Assessment / Claim
+ required evidence roles
+ required authority strength
+ supported schema/tool semantics
~~~

The same Run Evidence Core may be complete for one assessment and partial/unavailable for another.

Example:

~~~text
generic execution-log integrity check
    may need only exact log + schema

per-command physical-effect confirmation
    additionally needs RFC-005 A2 evidence
~~~

---

## 3. Complete

`Complete` means:

~~~text
every evidence object mandatory for the target claim
    is resolvable
    matches its declared exact content identity
    is structurally/canonically valid
    uses supported semantics/schema
    satisfies the required evidence-authority class
~~~

`Complete` does **not** mean:

~~~text
PASS
safe
successful execution
all Conditions Satisfied
physical truth confirmed
~~~

A complete evidence set may deterministically prove a violation.

---

## 4. Partial(frontier)

`Partial(frontier)` means:

> enough valid evidence exists to evaluate a strict subset of the claim/scope, but one or more missing/unavailable evidence roles prevent the full claim from being decided.

The frontier must identify what blocks stronger evaluation.

Examples:

~~~text
execution lifecycle is fully known
but required A2 effect evidence is absent

first half of retained observation history is available
but a required interval crosses a missing segment

Equipment semantic identity is available
but source provenance required for source-level explanation is missing
~~~

A Partial result must not be surfaced as full PASS.

Partial findings inside the proven subset may still be reported if their semantics do not depend on the missing evidence.

---

## 5. Unavailable

`Unavailable` means:

> the target claim cannot be meaningfully evaluated because a required root/context/evidence object is unavailable or uninterpretable, while no contradiction/corruption has been established.

Examples:

~~~text
required execution log cannot be resolved
required Safety policy object is unavailable
required evidence object uses a well-formed but unsupported future schema/version
required Equipment semantic definition cannot be obtained
~~~

`Unavailable` is not a violation and not a PASS.

It is an assessment capability/evidence availability boundary.

---

## 6. Invalid / Contradictory

`Invalid / Contradictory` means the supplied evidence set makes an internally inconsistent or integrity-invalid claim.

Examples:

~~~text
referenced bytes do not match declared digest
log hash chain is invalid
manifest binds artifact digest A but activation evidence claims incompatible digest B
two mandatory singleton roles assert conflicting canonical identities
Assessment claims Core X but report inputs bind Core Y
malformed canonical object claims a supported schema but violates that schema
~~~

This is stronger than absence.

Do not downgrade integrity contradiction to Partial/Unavailable.

---

## 7. Unsupported Versus Invalid

Keep these separate:

~~~text
well-formed object with unsupported version
    -> Unavailable(UnsupportedVersion)

object claims supported version but violates its contract/canonical form
    -> Invalid
~~~

This prevents future-version evidence from being mislabeled as corrupted merely because the current tool cannot interpret it.

---

## 8. Semantic Unknown Is Valid Evidence

RFC-002/RFC-003/RFC-005 already define epistemic Unknown as a meaningful semantic value.

Example:

~~~text
ObservationQuality.Unknown
-> Condition = Unknown
~~~

If the evidence object containing that value is intact and complete:

~~~text
evidence completeness may still be Complete
~~~

while the assessment result may be:

~~~text
requirement not satisfied / unresolved because Condition is Unknown
~~~

Therefore:

~~~text
semantic Unknown
!=
missing evidence object
!=
Unavailable evidence
~~~

---

## 9. Missing Optional Evidence

Evidence not required by the target assessment does not reduce completeness.

Examples:

~~~text
source archive absent
but verifier uses only compiled semantic identity + log

UI metadata absent
but no claim depends on UI/operator presentation
~~~

Completeness requirements must be declared by the assessment/claim semantics rather than by a universal archive checklist.

---

## 10. Authority Insufficiency

Evidence may be present and valid but too weak for the requested claim.

Example:

~~~text
Completed lifecycle outcome present
current ClampClosed snapshot present
but claim asks whether this ActionExecution produced ClampClosed
~~~

Under RFC-005:

~~~text
E1 + A0
cannot satisfy A2-required claim
~~~

If the weaker evidence permits a bounded partial statement:

~~~text
-> Partial(frontier = missing execution-bound effect evidence)
~~~

If the target claim has no meaningful evaluable subset:

~~~text
-> Unavailable for that stronger claim
~~~

Presence of bytes alone does not create required authority.

---

## 11. Assessment Result Is Orthogonal

Conceptual evaluation has two axes:

~~~text
EvidenceStatus
    Complete | Partial | Unavailable | Invalid

SemanticAssessment
    PASS / FAIL / findings / diagnostic outcome
    only to the extent EvidenceStatus permits
~~~

A full PASS is allowed only when evidence requirements for that claim are Complete.

A deterministic FAIL may sometimes be sound from a complete decisive subset even when unrelated evidence is missing, but the resulting report must state the evidence frontier rather than pretending the whole assessment was Complete.

Exact report API/status composition remains design work.

---

## 12. Reference Failure Matrix

~~~text
required object resolved + digest matches + supported
    -> eligible for Complete

required object missing
    -> Partial or Unavailable depending evaluable remainder

required object well-formed but unsupported version
    -> Unavailable

required object digest mismatch
    -> Invalid

optional object missing
    -> no completeness impact

semantic value = Unknown inside valid object
    -> evidence can remain Complete
~~~

---

## 13. Offline Verification

Essential verification can remain offline when:

~~~text
Run Evidence Core index
+ all evidence objects required by the assessment
+ assessment contract/tool semantics
~~~

are available and validated.

No live NCS/Runtime/Hardware/Vendor callback is needed merely to repair missing evidence.

If required evidence was not retained, the result is a frontier; the verifier must not query the live machine and silently alter the historical evidence set.

---

## 14. Conclusion

**Hypothesis result: CLAIM-RELATIVE EVIDENCE FRONTIER SUPPORTED.**

Accepted evidence status model:

~~~text
Complete
Partial(frontier)
Unavailable(reason)
Invalid / Contradictory
~~~

Completeness is independent of semantic PASS/FAIL.

Semantic Unknown remains valid evidence content, not evidence absence.

No verifier result schema, Evidence Bundle API, storage lookup system, or automatic evidence repair mechanism is authorized.

---

## 15. Next RFC-007 Research Question

> Which assurance claims are provided by content hashes/hash chains, digital signatures, device/platform attestation, architectural verifier independence, and source-specific evidence authority, and which claims must never be collapsed into one generic `trusted` flag?

---

## 16. Reopening Conditions

Reopen RN-043 if a required assessment cannot express its evidence frontier with these classes, if decisive FAIL semantics require a different completeness composition rule, or if a supported evidence source has an integrity/availability state not representable without semantic ambiguity.