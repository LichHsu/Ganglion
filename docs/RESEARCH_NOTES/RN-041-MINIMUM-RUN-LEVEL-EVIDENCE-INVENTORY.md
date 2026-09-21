# RN-041 — Minimum Run-Level Evidence Inventory

**Status:** Concluded — run evidence must separate immutable core execution evidence from zero-or-more later assessments  
**Research parent:** RFC-007 — Evidence / Assurance Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What is the minimum mandatory run-level evidence inventory that binds one run to exact control semantics, Equipment/configuration semantics, Safety authority, adapter capabilities, recovery origin, execution evidence, and verification result without duplicating or overstating trust?

---

## 2. Core / Assessment Split

Do not model one mutable Evidence Bundle that changes whenever a new verifier/property is applied.

First model:

~~~text
Run Evidence Core
    immutable facts/context produced or fixed by the run

Assessment
    zero or more later verifier/analysis results
    each binds the exact Run Evidence Core
~~~

One frozen run may therefore receive multiple independent assessments without changing the identity of what physically/execution-wise occurred.

---

## 3. Core Group A — Executed Semantic Identity

Mandatory:

~~~text
exact compiled artifact identity
    ArtifactFileDigest
    ArtifactVersion
    NetworkVersion

exact deployment-manifest identity/content reference

RFC-002 Equipment Definition identity (I1)
RFC-002 Bound Semantic Configuration identity (I2)
RFC-002 Deployment Binding identity (I3) where physical deployment exists
~~~

Concrete future representation of I1/I2/I3 remains unresolved by RFC-002, but the evidence requirement is already clear.

ArtifactFileDigest and semantic version identities remain distinct claims.

---

## 4. Core Group B — Runtime / Control Authority Identity

Mandatory for a physical/control run:

~~~text
Runtime / control / recovery contract versions
Safety policy identity
adapter/vendor identity
declared RFC-005 adapter capability set
~~~

Safety decision records already preserve policyVersion and contextVersion.

Run evidence must bind the exact Safety policy identity used.

For every SafetyContext that materially participates, at minimum its stable identity/version must be bound.

If offline re-evaluation of Safety decisions is claimed, the corresponding SafetyContext facts/content must also be available by content or trusted reference; a contextVersion string alone is insufficient for recomputation.

---

## 5. Core Group C — Start / Recovery Origin

Mandatory classification:

~~~text
FreshStart
or
RecoveredStart
~~~

For RecoveredStart, bind:

~~~text
exact recovery checkpoint identity/content reference
recovery contract/version
reconciliation evidence/results required to become RecoveryReady
authoritative observation-epoch evidence required by RFC-005
~~~

Do not allow a recovered run to appear indistinguishable from a fresh run merely because later execution converged.

---

## 6. Core Group D — Immutable Execution Facts

Mandatory:

~~~text
ExecutionLogSchemaVersion
exact frozen execution-log bytes or content reference
log root/final hash
integrity result or independently recomputable integrity material
~~~

The existing M18 hash chain is evidence-integrity material.

It does not establish source authenticity or physical truth.

---

## 7. Core Group E — External Authority Evidence

Conditionally mandatory when a run-level claim depends on it.

Examples:

~~~text
authoritative observation snapshot/frame evidence
device/external lifecycle evidence
RFC-005 A2 execution-bound effect evidence
manual/external intervention evidence
adapter-native evidence used during reconciliation
~~~

If normalized facts in the execution log are sufficient for the claim, exact log binding may be enough.

If the claim depends on stronger source authority/authenticity than the normalized log itself proves, the underlying external evidence or attestation must be separately bound.

Do not let the bundle upgrade E0/E1/E2 evidence into E3 by packaging it.

---

## 8. Assessment Group — Not Core Run Identity

Verification/analysis is zero-to-many and may occur later.

Each Assessment binds:

~~~text
exact Run Evidence Core identity
verification/analysis contract identity
verifier/tool semantic version
exact report/result identity/content
findings
~~~

For current M19 this includes:

~~~text
PatternArtifactVersion / exact .gngp
LogVerifierContractVersion
deterministic verification report
~~~

RFC-003 future Contracts may add another versioned assessment form.

A later stricter assessment must not rewrite the original run core.

---

## 9. Why Verification Result Is Not Mandatory Core Evidence

A physical/control run exists whether or not a verifier is ever run.

M19 explicitly permits:

~~~text
same frozen log
-> verify later
-> verify multiple times
-> verify with different compatible patterns
~~~

Therefore:

~~~text
verification result
!=
intrinsic fact required to identify the run
~~~

It is a derived assessment over frozen evidence.

---

## 10. Raw Source Is Not Mandatory Core Evidence

Source text may be useful for engineering/audit, but execution identity is bound by deployed canonical artifact and accepted Equipment semantic identity/provenance.

Do not make source file paths/comments/workspace layout part of run semantic identity.

Source archives may be optional referenced engineering material.

---

## 11. Operator / UI Metadata Is Conditional

Human/operator identity, commissioning notes, UI display metadata, or manual-action evidence become mandatory only when a run claim depends on them.

Example:

~~~text
manual intervention changed ClampClosed
~~~

requires evidence of that intervention if attribution/audit matters.

Generic UI metadata does not.

---

## 12. Minimum Inventory Summary

~~~text
RUN EVIDENCE CORE

A. Executed semantics
   artifact exact + semantic identities
   Equipment definition/configuration
   deployment binding

B. Authority/configuration
   runtime/control/recovery versions
   Safety policy/context identities
   adapter/vendor identity + capabilities

C. Origin
   FreshStart | RecoveredStart
   recovery/checkpoint/reconciliation references when recovered

D. Immutable execution facts
   exact frozen log
   schema + hash-chain/root identity

E. Claim-specific external authority evidence
   only where required by the claimed effect/observation/recovery strength

ASSESSMENTS[]
   exact contract/tool/report bindings
~~~

---

## 13. Conclusion

**Hypothesis result: IMMUTABLE RUN CORE + ATTACHED ASSESSMENTS SUPPORTED.**

The Evidence Model should identify what happened/configured independently of what later verifier says about it.

Packaging does not increase evidence authority.

No Evidence Bundle schema, manifest extension, file container, database, report API, PKI, or signature mechanism is authorized.

---

## 14. Next RFC-007 Research Question

> Which evidence items should be embedded versus referenced by exact content identity, and what reference/integrity rules make an Evidence Core self-consistent without requiring one giant duplicated archive?

---

## 15. Reopening Conditions

Reopen RN-041 if offline verification proves impossible without moving an Assessment artifact into core run identity, if a mandatory control/effect claim lacks a place in groups A-E, or if future execution semantics require source-level material to be part of deployed semantic identity.