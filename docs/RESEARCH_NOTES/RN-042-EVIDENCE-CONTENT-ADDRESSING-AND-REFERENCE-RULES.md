# RN-042 — Evidence Content Addressing, Embedding, and Reference Rules

**Status:** Concluded — Evidence Core identity is content-addressed closure over semantic roles and exact object identities; embedding is a portability choice, not semantic authority  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> Which evidence items should be embedded versus referenced by exact content identity, and what reference/integrity rules make an Evidence Core self-consistent without requiring one giant duplicated archive?

---

## 2. Core Principle — Content Closure, Not Container Closure

The Evidence Model should require:

~~~text
all mandatory evidence objects
are identified by exact content identity
and are resolvable/verified for the claim being evaluated
~~~

not:

~~~text
all bytes must physically live inside one file
~~~

A self-contained container may be useful for portability, but physical embedding is not the semantic definition of completeness.

---

## 3. Evidence Object Reference

Every referenced evidence object conceptually binds:

~~~text
semantic role
object/media kind
schema/contract version where applicable
exact content digest / identity
optional semantic version identities
optional retrieval hints
~~~

Examples of roles:

~~~text
ControlArtifact
DeploymentManifest
EquipmentDefinition
SemanticConfiguration
DeploymentBinding
SafetyPolicy
SafetyContext
RecoveryCheckpoint
ExecutionLog
ExternalEffectEvidence
VerificationContract
VerificationReport
~~~

One content object may satisfy more than one role only when the semantic contract explicitly allows that.

---

## 4. Retrieval Location Is Not Identity

Paths, URLs, object-store keys, database row IDs, or archive entry names are retrieval hints only.

~~~text
/logs/run42.gnglog
https://example/evidence/...
s3://bucket/key
~~~

must never be the authority for object identity.

Relocation or archival re-layout must not change Evidence Core semantic identity when referenced bytes/roles are unchanged.

---

## 5. Exact-Byte Identity Versus Semantic Identity

Preserve the repository's existing distinction:

~~~text
ArtifactFileDigest
    exact canonical bytes

ArtifactVersion / NetworkVersion
    defined semantic identity domains
~~~

An Evidence Core may bind both when both claims matter.

Do not replace an exact-byte requirement with only a semantic version.

Do not assume two byte-different objects with equal higher-level semantic identity are interchangeable for evidence integrity.

---

## 6. Embedding Rule

Any evidence object may be embedded when portability/self-containment is useful, provided its exact content identity is still explicit and verified.

Conceptually:

~~~text
Reference(role, digest, ...)
+ optional EmbeddedBytes(digest)
~~~

Embedded bytes are valid only if recomputation matches the declared digest.

Changing only physical placement:

~~~text
external reference
<-> embedded copy
~~~

must not change the semantic identity of the Run Evidence Core when the same role/content digest is bound.

Container-format bytes may of course have their own separate file digest.

---

## 7. M19 Self-Contained `.gngp` Is a Packaging Policy

M19 embeds exact `.gngc` bytes inside `.gngp` so the verifier needs no separate artifact file.

This is a valid self-contained verifier-artifact policy.

It does not imply RFC-007 must embed every Evidence Core object.

RFC-007 generalizes the semantic rule to:

~~~text
exact role + exact content identity + resolvability
~~~

with embedding optional by packaging profile.

---

## 8. Evidence Core Identity

Run Evidence Core identity should be derived from a canonical semantic index of:

~~~text
core schema/version
run-origin classification
mandatory semantic roles
each role's exact content identity / semantic identity as required
declared adapter capability set
other normative core metadata
~~~

and must exclude:

~~~text
file system paths
URLs
archive member order
compression method
download cache location
wall-clock packaging time
machine/user name
random package UUID
~~~

Exact canonical serialization/hash representation remains future design.

---

## 9. Duplicate Content

Two physically separate copies with the same verified digest represent the same exact content object for evidence reference purposes.

Do not multiply semantic evidence merely because the same bytes are stored twice.

Different evidence roles may still reference that same content object.

---

## 10. Reference Resolution

For an Assessment to use a referenced object:

~~~text
1. resolve candidate bytes
2. recompute exact content identity
3. validate schema/contract compatibility
4. confirm semantic role constraints
5. only then consume the object
~~~

A retrieval hint yielding bytes with the wrong digest is not a fallback match.

Do not search by filename/content similarity and silently substitute another object.

---

## 11. Broken / Missing References

A missing mandatory referenced object means the evidence closure required by the Assessment is incomplete.

It must never be treated as:

~~~text
verified by digest alone despite unavailable bytes
or
equivalent to semantic Unknown inside the control evidence
~~~

Exact result classification is deferred to the next partial-evidence note.

A digest mismatch is stronger than absence: supplied bytes contradict the declared exact reference and therefore invalidate that object binding.

---

## 12. Large Logs / Checkpoints

Large immutable objects such as:

~~~text
execution log
recovery checkpoint
external device evidence stream
~~~

may remain externally stored and content-addressed.

The core need not duplicate them merely to be portable.

A packaging/export profile may choose to embed them.

Semantic completeness depends on verified availability for the target claim, not package size.

---

## 13. Assessments Reference the Core

Every Assessment binds the exact Run Evidence Core identity plus its own input objects:

~~~text
VerificationContract / pattern
verifier/tool semantic version
report/result
~~~

If an Assessment embeds copies of core objects for convenience, those copies must resolve to the same declared content identities.

The Assessment does not fork or mutate core run identity.

---

## 14. Integrity Is Not Authenticity

Content addressing proves:

~~~text
these are the exact bytes named by this digest
~~~

assuming the digest algorithm and canonicalization are trusted.

It does not prove:

~~~text
who produced them
device truthfulness
signer identity
physical correctness
independent verifier execution
~~~

Those claims remain separate RFC-007 questions.

---

## 15. Conclusion

**Hypothesis result: CONTENT-ADDRESSED EVIDENCE CLOSURE SUPPORTED; EMBED-EVERYTHING REJECTED.**

Accepted rule:

~~~text
Run Evidence Core
    canonical semantic index
    -> exact role-bound content identities
    -> objects may be embedded or externally referenced
~~~

Embedding versus reference is packaging/portability policy.

Retrieval location is never evidence identity.

No Evidence Core serializer, bundle container, object store, URI scheme, digest algorithm change, or export implementation is authorized.

---

## 16. Next RFC-007 Research Question

> How should Complete / Partial / Unavailable / Invalid evidence outcomes be defined relative to one assessment/claim when mandatory references are missing, unsupported, corrupted, or semantically Unknown?

---

## 17. Reopening Conditions

Reopen RN-042 if a required verifier cannot operate without physical co-location of all evidence, if an evidence object's semantic authority depends on storage location, or if a target security model requires container identity to be inseparable from evidence semantic identity.