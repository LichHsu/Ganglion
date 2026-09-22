# RN-045 — Redacted Evidence Views and Disclosure Semantics

**Status:** Concluded — redaction creates a derived evidence view; it never mutates or impersonates the original Run Evidence Core  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum redaction and disclosure rule can preserve evidence integrity and claim-relative verifiability when an exported evidence set intentionally omits sensitive or irrelevant content?

---

## 2. Immutable Original Core

The canonical Run Evidence Core remains immutable.

Reject:

~~~text
open original evidence object
remove sensitive fields
save it back under the same evidence identity
~~~

because:

- exact content identity changes;
- original integrity/hash-chain claims no longer apply to the modified bytes;
- later investigators cannot distinguish intentional omission from corruption;
- claim-relative completeness becomes ambiguous.

---

## 3. Redacted Export Is a Derived Evidence View

Accepted first model:

~~~text
Original Run Evidence Core C

DisclosurePolicy P
    -> deterministic projection

Redacted Evidence View V
~~~

`V` has its own exact content identity.

`V` binds:

~~~text
SourceCoreIdentity = C
DisclosurePolicyIdentity = P
disclosed evidence-role/object references
explicit omission/redaction metadata
view content identity
~~~

`V` must never reuse the original Core identity.

---

## 4. Object-Level Disclosure Is the First Safe Primitive

First-version disclosure should prefer whole evidence-object inclusion/omission:

~~~text
include exact artifact
include exact execution log
omit source archive
omit optional operator note
~~~

because exact-object identities remain directly verifiable.

Object-level omission is semantically simpler than rewriting canonical evidence objects.

---

## 5. Field / Record Redaction Creates a New Object

If an object itself is transformed:

~~~text
execution log with fields removed
SafetyContext with facts redacted
external evidence record with payload masked
~~~

the transformed bytes are a **new derived object**.

It may reference:

~~~text
source object digest
projection/redaction policy identity
~~~

but must not claim:

~~~text
transformed digest == original digest
original hash chain remains valid over transformed records
~~~

unless a future selective-disclosure proof mechanism explicitly establishes such a claim.

---

## 6. M18 Hash Chain Consequence

Current execution-log record hashes cover canonical record content.

Removing/changing fields or records breaks the original exact canonical chain.

Therefore a field-redacted log cannot be passed off as an original M18 log.

Allowed options at research level:

~~~text
A. disclose original exact log

B. omit the original log entirely
   -> affected assessments become Partial/Unavailable

C. create a derived redacted-log projection
   -> own schema/identity
   -> explicit source-log reference
   -> only assessments defined for that projection may use it
~~~

Option C does not inherit original-log completeness automatically.

---

## 7. Explicit Omission Metadata

A redacted view must distinguish:

~~~text
not present in original
from
present in original but intentionally undisclosed
from
required object unavailable/lost
~~~

At minimum, the view needs deterministic omission semantics such as:

~~~text
role/object intentionally withheld by policy
field/section transformed by policy
~~~

Do not reveal sensitive values merely to prove they were omitted.

Exact omission metadata representation is deferred.

---

## 8. Completeness Is Re-Evaluated for the View

RN-043 applies independently to a redacted view.

Example:

~~~text
Original Core:
    Complete for full Safety re-evaluation

Redacted View:
    SafetyContext facts withheld
~~~

Then:

~~~text
generic log-integrity assessment
    may remain Complete

Safety-policy re-evaluation
    -> Partial or Unavailable
~~~

A disclosure policy cannot declare a view Complete by fiat.

The target Assessment determines required evidence.

---

## 9. Redaction Does Not Downgrade Contradictions

If disclosed evidence is invalid/contradictory:

~~~text
digest mismatch
broken derived-object schema
incompatible identity
~~~

the result remains Invalid for the affected assessment.

Redaction must not convert known contradiction into:

~~~text
withheld
Partial
Unavailable
~~~

merely to hide an unfavorable finding.

---

## 10. Disclosure Policy Identity

The projection rule itself is evidence-relevant.

Two views over the same source Core with different disclosure rules are distinct derived evidence products.

A DisclosurePolicy concept must at research level identify:

~~~text
which roles/objects/fields may be disclosed
which transformations are permitted
deterministic projection semantics
policy/version identity
~~~

This does not imply a policy language or implementation yet.

---

## 11. Sensitive Evidence and Assessment Placement

Where possible, sensitive evidence may remain in a trusted assessment environment:

~~~text
full Core
    -> independent verifier
    -> derived Assessment report

export:
    selected Assessment
    + redacted Evidence View
~~~

This can reduce disclosure while retaining a separately attributable verifier result.

But the recipient's ability to independently reproduce that Assessment depends on whether required underlying evidence is disclosed.

Therefore:

~~~text
verifier-attested result
!=
recipient independently re-verifiable result
~~~

These assurance claims remain separate under RN-044.

---

## 12. Selective-Disclosure Cryptography Is Deferred

Techniques such as:

~~~text
Merkle proofs
selective-disclosure credentials
zero-knowledge proofs
cryptographic commitments
~~~

might later prove relationships to withheld content.

They are not required for the first Evidence Model.

Do not design them until a concrete disclosure requirement cannot be satisfied by derived views plus claim-relative frontiers.

---

## 13. Retention Is Separate

Redaction/disclosure answers:

> what is intentionally exposed in this derived view?

Retention answers:

> what original evidence continues to exist and for how long?

Deleting original evidence after exporting a redacted view changes future evidence availability and may turn later assessments Partial/Unavailable.

That is a retention decision, not a redaction semantic.

---

## 14. Conclusion

**Hypothesis result: DERIVED REDACTED VIEW MODEL SUPPORTED; IN-PLACE REDACTION REJECTED.**

Accepted first rule:

~~~text
Original Run Evidence Core
    immutable

Redacted Evidence View
    new derived identity
    binds source Core identity
    binds disclosure policy identity
    explicitly identifies intentional omission/transformation
    is re-evaluated claim-by-claim for completeness
~~~

Object-level include/omit is the preferred first primitive.

Field/record transformation creates a new derived object and does not preserve original exact-byte/hash-chain claims automatically.

No redaction schema, policy language, selective-disclosure cryptography, export tool, or storage implementation is authorized.

---

## 15. Next RFC-007 Research Question

> What minimum retention semantics are needed so evidence deletion, archival tiering, and expiration never get confused with semantic Unknown, redaction, or successful verification?

Focus on evidence availability/lifecycle semantics, not storage technology or regulatory retention periods.

---

## 16. Reopening Conditions

Reopen RN-045 if a required external auditor must cryptographically verify selected original-log fields without receiving the original log, if object-level disclosure is operationally insufficient, or if a target privacy regime requires a specific stronger selective-disclosure proof model.