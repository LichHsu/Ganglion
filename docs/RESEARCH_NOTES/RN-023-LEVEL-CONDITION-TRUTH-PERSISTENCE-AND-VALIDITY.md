# RN-023 — Level Condition Truth, Persistence, and Validity Semantics

**Status:** Concluded — first canonical Condition model is three-valued, persistent for level Conditions, and explicitly validity-scoped  
**Research parent:** RFC-003 — Control Contract Model  
**Date:** 2026-09-21  
**Implementation commitment:** None

---

## 1. Research Question

> What minimum Condition truth/validity model is required by Procedure and Contract evaluation, especially for `await ClampClosed`?

User-selected TransferCell semantics:

~~~text
ClampClosed was true 5 seconds ago and no new data arrived
    -> it still counts as true

sensor reports Unknown
    -> unresolved

ClampClosed
    -> persistent level Condition
~~~

RN-023 turns those decisions into a bounded semantic model.

---

## 2. Canonical Truth Domain

The first Condition truth domain is:

~~~text
Satisfied
Unsatisfied
Unknown
~~~

This is controller knowledge, not physical truth.

Mapping from a good Boolean observation is conceptually:

~~~text
Good + true
    -> Satisfied

Good + false
    -> Unsatisfied

Unknown / Bad
    -> Unknown
~~~

`Bad` may retain distinct diagnostic quality metadata, but it does not become a fourth logical truth value in the first model.

---

## 3. Level Condition Persistence

`ClampClosed` is a **level Condition**.

For one valid observation epoch:

~~~text
new Satisfied evidence
    -> current level = Satisfied

new Unsatisfied evidence
    -> current level = Unsatisfied

new Unknown/Bad evidence
    -> current level = Unknown

no new evidence
    -> current level unchanged
~~~

Therefore:

~~~text
ClampClosed = Satisfied at T0
no later observation through T0 + 5 s
-> ClampClosed remains Satisfied
~~~

Elapsed logical time alone does not decay a level Condition.

---

## 4. No Implicit Freshness Timeout

RN-023 rejects an implicit rule such as:

~~~text
older than N milliseconds
-> automatically stale
~~~

unless the Equipment/Contract model explicitly declares a validity/freshness requirement.

Examples of stronger explicit semantics that may be introduced when required:

~~~text
ClampClosed validFor 500 ms
HeartbeatFresh within 1000 ms
require fresh ClampClosed after dispatch
~~~

Without such a declaration, `await ClampClosed` uses the persistent current level.

This avoids hidden wall-clock/time semantics.

---

## 5. Unknown Is Unresolved, Not False

When current evidence says:

~~~text
ObservationQuality.Unknown
or
ObservationQuality.Bad
~~~

the Condition becomes:

~~~text
Unknown
~~~

not:

~~~text
Unsatisfied
~~~

Therefore:

~~~text
await ClampClosed
    with ClampClosed = Unknown
    -> does not progress
~~~

but diagnostics must preserve that the blocker was unresolved knowledge rather than a proven open clamp.

---

## 6. `await` Semantics for a Level Condition

For first Procedure semantics:

~~~text
await C
~~~

evaluates the current Condition value at the Procedure boundary.

### If Satisfied

~~~text
progress immediately
~~~

including when satisfaction was established before the `await` boundary and remained valid.

### If Unsatisfied

~~~text
remain waiting
~~~

until later evidence changes the value or another Procedure termination condition applies.

### If Unknown

~~~text
remain waiting unresolved
~~~

until later evidence changes the value or another Procedure termination condition applies.

`await C` does not by itself require a post-entry transition or fresh observation.

A stronger operator/qualifier would be required for that.

---

## 7. Bounded `await`

For:

~~~text
await C within D
~~~

the truth semantics are:

~~~text
C = Satisfied at or before deadline
    -> AwaitSatisfied

C = Unsatisfied at deadline
    -> DeadlineExpired
       terminal knowledge = Unsatisfied

C = Unknown at deadline
    -> DeadlineExpired
       terminal knowledge = Unknown
~~~

This preserves the distinction:

~~~text
condition known false
!=
condition not known
~~~

Both fail to satisfy the bounded Procedure requirement, but for different diagnostic reasons.

---

## 8. Validity Epoch / Reconciliation Boundary

`no new data` and `new evidence epoch` are not the same situation.

M14 already defines connection generations and requires an authoritative snapshot before a new generation becomes Ready.

Therefore first Equipment-level validity rule is:

~~~text
within one established observation epoch
    no new data -> retain current level

new connection generation / reconciliation epoch
    old generation is not new-generation evidence
    authoritative reconciliation establishes the new level
~~~

This prevents a five-second-old value from being silently reinterpreted as evidence from a newly connected sensor session.

RN-023 does not define the concrete implementation that invalidates or projects the Condition during Synchronizing; it only establishes that cross-generation validity must be explicit.

---

## 9. Explicit Freshness Policy

A Condition may later declare a freshness/validity policy.

If such a policy expires before replacement evidence arrives:

~~~text
Condition
    -> Unknown
~~~

not Unsatisfied.

Reason:

> expiry removes justified knowledge; it does not prove the physical opposite.

Any freshness deadline must use an explicitly selected time domain.

RN-023 does not create a default freshness duration.

---

## 10. Level Versus Occurrence Condition

RFC-003 also needs a minimal distinction between persistent level and event/occurrence semantics.

### Level Condition

Examples:

~~~text
ClampClosed
VacuumEstablished
DoorClosed
HasWafer
~~~

Properties:

~~~text
has current Satisfied / Unsatisfied / Unknown value
persists until contradictory/new validity evidence
can satisfy `await C` immediately if already Satisfied
~~~

### Occurrence Condition

Examples:

~~~text
WaferDetected occurrence
OperationFailed occurrence
AlarmRaised occurrence
~~~

Properties:

~~~text
exists at a logical occurrence boundary
does not remain Satisfied forever merely because it occurred once
requires an explicit temporal scope such as
    after anchor
    since boundary
    within interval
~~~

Therefore an occurrence is not represented as a persistent Boolean level.

---

## 11. Why the Distinction Matters

These two requirements are different:

~~~text
await ClampClosed
~~~

and:

~~~text
await ClampClosed transition after dispatch
~~~

The first is a level predicate and may complete immediately from existing valid satisfaction.

The second requires fresh occurrence/transition semantics and cannot be inferred from the level predicate alone.

Likewise:

~~~text
WaferDetected happened yesterday
~~~

must not make an unscoped occurrence Condition permanently true.

---

## 12. Contract Evaluation

At an evaluation boundary `B`, a Contract that requires level Condition `C` uses the current valid value:

~~~text
Satisfied
    -> requirement satisfied

Unsatisfied
    -> requirement not satisfied

Unknown
    -> requirement unresolved/not satisfied
       with epistemic reason preserved
~~~

For frozen evidence, the verifier must be able to reconstruct the Condition value at `B` under the same declared semantics.

If retained evidence cannot establish that value:

~~~text
Partial / Unavailable
~~~

rather than guessing `Unknown` or `Unsatisfied`.

Semantic Unknown and evidence gap remain different.

---

## 13. Current Ganglion Compatibility

The existing hardware/input boundary already supports the required distinction:

~~~text
ObservationQuality.Good
ObservationQuality.Unknown
ObservationQuality.Bad
~~~

and BooleanSensoryAdapter already maps Unknown/Bad to a dedicated unknown-quality source rather than false.

M14 also provides:

~~~text
LevelWithReconciliation
connection generation
authoritative snapshot
~~~

which is compatible with persistent level semantics plus explicit epoch reconciliation.

RN-023 therefore does not require a new low-level truth representation merely to state the semantic rule.

---

## 14. Safety Boundary

Persistent level semantics do not mean all uses are safe indefinitely.

Safety may require stronger validity than ordinary Procedure logic.

For example:

~~~text
Procedure Condition:
    ClampClosed persists until changed

Safety policy:
    require ClampClosed evidence valid within approved freshness policy
~~~

RFC-003 must not weaken the independent Safety Kernel by making an old Procedure-level level value automatically sufficient for Safety authorization.

---

## 15. Conclusion

**Hypothesis result: SUPPORTED.**

The first Condition model is:

~~~text
Truth:
    Satisfied | Unsatisfied | Unknown

Level Condition:
    persistent last valid value
    no new data -> unchanged
    Unknown/Bad -> Unknown
    no implicit time decay

Validity:
    optional explicit freshness
    expiry -> Unknown
    connection/reconciliation epoch is explicit

Occurrence Condition:
    scoped event, not persistent truth
~~~

For `ClampClosed` specifically:

~~~text
true five seconds ago + no new evidence
    -> Satisfied

explicit sensor Unknown
    -> Unknown / unresolved

`await ClampClosed`
    -> immediate success whenever the current valid level is Satisfied
~~~

No source syntax, Condition storage object, freshness timer, Runtime mutation, log schema change, or Safety policy change is authorized.

---

## 16. Next RFC-003 Research Question

With truth/validity semantics fixed, the next narrow question is correlation and obligation instance identity:

> When multiple Transfer/Vacuum operations overlap or repeat, what minimum identity connects ProcedureInstance -> OperationInvocation -> ActionExecution -> Condition evidence so `within`, `before`, and WHY-NOT do not accidentally match evidence from another instance?

This should be solved before broad temporal-operator expansion.

---

## 17. Reopening Conditions

Reopen RN-023 if a target domain requires default time-decaying sensor truth, if a Safety/equipment requirement requires all level evidence to be fresh by default, if connection-generation changes cannot be represented as explicit validity epochs, or if occurrence semantics cannot remain distinct from persistent level conditions.

Do not reopen merely because a UI wants to display last-update age.