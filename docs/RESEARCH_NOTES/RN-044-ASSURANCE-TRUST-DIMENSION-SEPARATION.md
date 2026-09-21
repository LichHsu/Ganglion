# RN-044 — Integrity, Authenticity, Attestation, Independence, and Evidence Authority

**Status:** Concluded — assurance dimensions are independent claims; no generic `trusted` flag is semantically valid  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> Which assurance claims are provided by content hashes/hash chains, digital signatures, device/platform attestation, architectural verifier independence, and source-specific evidence authority, and which claims must never be collapsed into one generic `trusted` flag?

---

## 2. Prior-Art Constraint

NIST separates cryptographic hash/integrity mechanisms from digital-signature origin authentication. A bare hash can identify/check content, but by itself does not authenticate who produced the content; digital signatures can provide origin authentication plus integrity when keys/trust anchors are valid.

IETF RATS likewise separates Evidence, Verifier appraisal, Attestation Results, Endorsements, reference values, and Relying Party policy. Attestation is therefore an appraisal pipeline over claims and evidence, not a generic declaration that all statements from a device are true.

Ganglion adopts only this separation principle, not either external schema.

---

## 3. T0 — Exact Content Identity

Mechanism examples:

~~~text
SHA-256 content digest
ArtifactFileDigest
content-addressed evidence reference
~~~

Supported claim:

> these bytes are exactly the bytes identified by this digest, assuming the digest algorithm/canonicalization are correctly applied.

Does NOT prove:

~~~text
who produced the bytes
that the bytes were produced by the claimed device/process
that the content is physically true
that the producer was uncompromised
that the verifier is independent
~~~

---

## 4. T1 — Internal Sequence / Tamper-Evidence

Mechanism example:

~~~text
M18 PreviousRecordHash / RecordHash chain
~~~

Supported claim:

> given a trusted/known root or final identity and valid canonical records, record ordering/content changes are detectable within the chained sequence.

Important limit:

A self-generated hash chain without an externally trusted anchor does not prove the log came from the claimed machine/process. An adversary able to replace the entire log can in principle recompute a new self-consistent chain.

Therefore:

~~~text
hash-chain integrity
!=
origin authenticity
~~~

---

## 5. T2 — Source / Signer Authenticity

Mechanism examples:

~~~text
digital signature
MAC under an established trust relationship
authenticated secure-channel binding
~~~

Supported claim, subject to key/trust policy:

> this evidence object was authenticated as originating from an entity controlling the accepted signing/authentication credential, and its protected content was not modified undetectably.

Does NOT by itself prove:

~~~text
the signer observed physical truth correctly
the signer was uncompromised
the software measurement was expected
the evidence is fresh/current
the evidence semantically proves E3 physical effect
~~~

A signature authenticates an assertion/source under a credential policy; it does not automatically validate the assertion's domain truth.

---

## 6. T3 — Platform / Device Attestation

Conceptual claim:

> an attester presents measurements/claims bound to an attestation identity/environment, and a verifier appraises them against reference values/endorsements/policy.

This can support claims such as:

~~~text
measured firmware/software identity
boot/configuration state
presence of an expected trusted component
binding of evidence to a particular attesting environment
~~~

depending on the attestation mechanism and appraisal policy.

Does NOT automatically prove:

~~~text
the physical actuator actually moved
a sensor reading is physically correct
a particular ActionExecution caused an effect
the verifier's policy is appropriate
the whole control run is conformant
~~~

Platform attestation is therefore orthogonal to RFC-005 physical-effect evidence authority.

---

## 7. T4 — Verifier Independence

M19 already establishes an architectural claim:

~~~text
normal NCS execution path
does not load or depend on the analysis pattern/verifier

offline verifier
does not invoke Runtime/Control/Safety/Hardware/Vendor
to recreate or influence execution
~~~

This supports:

> the verifier/analysis contract cannot influence the run through the defined architecture, and the assessment is performed over frozen evidence rather than by executing the control system.

It does NOT prove:

~~~text
the log producer is honest
the evidence is authentic
the verifier binary itself is uncompromised
the verifier policy is correct
the underlying physical claims are true
~~~

Architectural independence is an assurance property, not cryptographic authenticity.

---

## 8. T5 — Source-Specific Evidence Authority

RFC-005 defines semantic authority classes such as:

~~~text
E1 external lifecycle evidence
E2 controller-observed Equipment Condition
A2 execution-bound effect evidence
E3 physical-effect truth claim
~~~

Evidence authority answers:

> what is this source semantically entitled to assert?

Examples:

~~~text
ActionOutcome.Completed
    authority: external lifecycle completion assertion

authoritative hardware snapshot
    authority: current controller-known level observation

device-native A2 effect record
    authority: effect evidence for one ActionExecution, if contract says so
~~~

Cryptographic authenticity can strengthen confidence that the source really emitted the assertion, but cannot expand the source's semantic authority.

Therefore:

~~~text
signed E1 evidence
!=
E3 physical truth
~~~

unless a separate accepted device/effect contract explicitly grants that stronger authority.

---

## 9. T6 — Freshness / Anti-Replay

Authentic old evidence may still be inappropriate for a current claim.

Freshness may require mechanism-specific evidence such as:

~~~text
nonce/challenge binding
monotonic counter
connection generation
logical timestamp under declared semantics
trusted time source
fresh attestation session
~~~

depending on the claim.

Freshness is therefore another independent property.

Do not infer freshness merely because content is signed or hash-chained.

---

## 10. No Generic `Trusted` Flag

Reject:

~~~text
Trusted = true
AssuranceLevel = High
EvidenceTrusted
~~~

as a replacement for explicit claim dimensions.

One evidence object may be:

~~~text
content-integrity valid
source-authenticated
platform-attested
fresh
but semantically insufficient for physical-effect attribution
~~~

or:

~~~text
semantically authoritative sensor evidence
but unsigned / locally protected only
~~~

These are not representable faithfully by one boolean/rank.

---

## 11. First Assurance Claim Dimensions

Research-level dimensions:

~~~text
T0 ExactContentIdentity
T1 SequenceIntegrity / TamperEvidence
T2 SourceAuthenticity
T3 PlatformOrDeviceAttestation
T4 VerifierIndependence
T5 SemanticEvidenceAuthority
T6 Freshness / AntiReplay
~~~

These are not mandatory fields for every evidence object.

An Assessment declares which dimensions it requires for which evidence roles.

---

## 12. Relationship to Evidence Completeness

RN-043 completeness is authority-sensitive.

Example:

~~~text
claim requires:
    A2 execution-bound effect evidence
    + SourceAuthenticity
    + Freshness

available:
    unsigned A2 effect record
~~~

The evidence object may be structurally valid and semantically A2, but the Assessment is not Complete for a claim that explicitly requires authenticated/fresh A2 evidence.

Do not label the object itself Invalid merely because it lacks optional stronger assurances.

---

## 13. Trust Policy Belongs to the Assessment/Relying Context

Whether a signer, device attester, verifier, certificate chain, or endorsement is accepted depends on explicit policy/reference values.

Therefore:

~~~text
cryptographic verification success
!=
policy acceptance
~~~

A future Evidence/Assurance profile may bind:

~~~text
accepted trust anchors
reference values
endorsements
appraisal policy identity
~~~

without changing the underlying Run Evidence Core facts.

---

## 14. Conclusion

**Hypothesis result: MULTI-DIMENSION ASSURANCE MODEL SUPPORTED; GENERIC TRUST FLAG REJECTED.**

Hash/content identity, hash-chain integrity, source authentication, platform attestation, verifier independence, semantic evidence authority, and freshness are separate claims.

Cryptography may authenticate evidence but does not upgrade its physical/domain authority.

Verifier independence may reduce observer/circularity risk but does not authenticate producer evidence.

No signing format, certificate/PKI system, TPM/TEE integration, attestation protocol, key management, trust store, or cryptographic implementation is authorized.

---

## 15. Next RFC-007 Research Question

> What minimum redaction and disclosure rule can preserve evidence integrity and claim-relative verifiability when an exported evidence set intentionally omits sensitive or irrelevant content?

Do not design retention duration or storage service yet; first decide whether redacted exports are new derived evidence objects or mutations of the original core.

---

## 16. Reopening Conditions

Reopen RN-044 if a target assurance regime requires two dimensions to be inseparable, if a concrete attestation mechanism materially changes RFC-005 evidence authority, or if an external audit/certification requirement requires a different trust-claim taxonomy.

---

## 17. Prior Art

- NIST FIPS 186-5 / Digital Signature Standard: digital signatures support integrity and signatory/origin authentication claims.
- NIST SP 800-175B: a bare hash alone does not authenticate against an adversary able to replace content and recompute the hash.
- IETF RFC 9334 RATS Architecture: separates Evidence, Attester, Verifier, Attestation Result, Endorsement, Reference Values, and appraisal policy.