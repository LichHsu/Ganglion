# RN-046 — Evidence Retention and Availability Semantics

**Status:** Concluded — retention changes future evidence availability, not historical run semantics; deletion/expiration must surface as an evidence frontier  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum retention semantics are needed so evidence deletion, archival tiering, and expiration never get confused with semantic Unknown, redaction, or successful verification?

---

## 2. Historical Core Identity Does Not Change

A Run Evidence Core identifies the evidence/configuration closure associated with a historical run.

If a referenced evidence object is later deleted or becomes unavailable:

~~~text
historical Core identity
    remains the same

current resolvability / evidence availability
    changes
~~~

Do not mint a new historical run identity merely because retention state changed.

---

## 3. Retention Is Availability Policy

Retention policy governs:

~~~text
how long evidence objects are expected to remain resolvable
where archival copies may exist
when deletion/expiration is permitted
which evidence roles require longer preservation
~~~

It does not redefine:

~~~text
what happened in the run
what a Condition meant
what authority an evidence source had
what a verifier previously concluded
~~~

---

## 4. Availability States

Research-level availability states are sufficient as:

~~~text
Available
IntentionallyExpired
IntentionallyDeleted
TemporarilyUnavailable
LostOrUnknownAvailability
~~~

These are operational/evidence-lifecycle states, not control-semantic truth values.

Exact enum/API is not authorized.

---

## 5. Deletion / Expiration Produces Future Frontiers

If a later Assessment requires an object that retention has removed:

~~~text
Assessment evidence status
    -> Partial(frontier) or Unavailable
~~~

according to RN-043.

Deletion does not retroactively invalidate an Assessment that was previously produced from Complete evidence, provided that Assessment itself remains intact and correctly binds the original Core/input identities.

But independent reproduction may no longer be possible.

Therefore preserve the distinction:

~~~text
historically assessed
!=
currently independently reproducible
~~~

---

## 6. Prior PASS Does Not Satisfy Future Evidence Requirements

A retained verifier report saying PASS cannot automatically substitute for deleted raw evidence when a future Assessment requires independent recomputation.

Allowed claim:

> verifier V, under contract/tool identity X, produced result R against Core C.

Not automatically allowed:

> any future verifier can independently reproduce R.

That stronger claim requires the necessary evidence objects to remain available.

---

## 7. Redaction Versus Retention

RN-045 redaction means:

~~~text
original may still exist
but this derived view intentionally withholds content
~~~

Retention deletion means:

~~~text
the original evidence object may no longer be resolvable at all
~~~

These must remain distinguishable.

One exported Redacted Evidence View does not prove the original still exists.

---

## 8. Semantic Unknown Versus Availability

Preserve:

~~~text
Condition = Unknown
    valid semantic content in available evidence

required object unavailable
    evidence frontier
~~~

Retention expiration must never be converted into a synthetic `Unknown` sensor/Condition value.

---

## 9. Archive Tiering

Moving content between storage tiers does not change evidence identity when bytes remain exact and resolvable.

~~~text
online
-> cold archive
-> offline archive
~~~

is storage policy.

Retrieval latency is not semantic identity.

If the object cannot be obtained within an Assessment's operational process, that process may report temporary unavailability without redefining the historical Core.

---

## 10. Retention Policy Identity

When a product/audit claim promises future evidence availability, the applicable RetentionPolicy identity becomes assurance context.

Example claim:

~~~text
raw execution evidence retained for N years
~~~

cannot be inferred from current object existence alone.

However RFC-007 does not define domain/legal periods.

RetentionPolicy is only required when an assurance claim depends on promised preservation.

---

## 11. Evidence Required for Long-Term Reproducibility

To claim future independent reproducibility, retain all objects needed by the target Assessment, including:

~~~text
Run Evidence Core semantic index
required exact content objects
assessment/verifier contract semantics
required trust/reference material
tool/version interpretation material where necessary
~~~

Retention of only the final PASS/FAIL report is insufficient for independent recomputation.

---

## 12. Cryptographic Material Retention

Signature/attestation verification may require:

~~~text
certificate chain / trust anchor history
endorsements/reference values
revocation/status evidence under the applicable verification model
attestation appraisal policy
~~~

if the future Assessment intends to reproduce those assurance claims.

RN-046 does not define PKI archival policy.

---

## 13. Conclusion

**Hypothesis result: RETENTION-AS-AVAILABILITY MODEL SUPPORTED.**

Accepted first rule:

~~~text
historical Core identity
    immutable

retention state
    affects future evidence availability/reproducibility

missing retained object
    -> claim-relative Partial / Unavailable frontier
~~~

Prior Assessments remain historical derived facts but do not replace deleted source evidence for new independent verification.

No storage tier, retention duration, deletion API, archival service, legal retention policy, or PKI archival implementation is authorized.

---

## 14. Next RFC-007 Research Question

> Are RN-041 through RN-046 sufficient to close RFC-007 against its stated promotion criteria without selecting a physical Evidence Bundle container?

Do not design a container unless closure reveals it is semantically necessary.

---

## 15. Reopening Conditions

Reopen RN-046 if a regulatory/contractual requirement makes retention duration itself part of run semantic identity, if immutable historical assessments cannot be interpreted without retained live services, or if target evidence systems cannot distinguish intentional expiry from accidental loss.