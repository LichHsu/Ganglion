# M27 Overengineering Review — Design–Execution Evidence Reconciliation

**Status:** Accepted scope review — incorporated into M27 SDD 34 / Acceptance  
**Candidate:** `docs/M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md`  
**Normative owner:** `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`  
**Review basis:** KISS, YAGNI, existing authority reuse, deterministic evidence boundaries, dependency direction

## Executive result

The core M27 idea is **not overengineered**:

> join M26 static design evidence with M18/M19 immutable execution evidence using existing canonical identities.

The broad form of the idea **would become overengineered** if M27 simultaneously adds universal capability coverage, Procedure/Condition reconstruction, history storage, live streaming, a new evidence database, a new generic graph/query engine, and a large Web UI.

The recommended M27 is therefore a deliberately narrow offline reconciliation slice.

## Review matrix

| Proposed direction | Review | Decision |
| --- | --- | --- |
| Reconcile one M26 profile with one frozen log | Directly answers a missing question using existing evidence | **Keep** |
| Require existing artifact/version/network identity agreement | Already available; prevents accidental cross-design joins | **Keep** |
| Reuse M19 integrity/generic/pattern verification | Avoids a second log parser/verifier authority | **Keep** |
| Observation -> log evidence through existing binding projection | Existing canonical IDs make the join authoritative | **Keep** |
| Operation -> intent/lifecycle evidence through action-binding + intent/execution IDs | Existing evidence chain is already explicit | **Keep** |
| AnalysisRule -> M19 result/finding association | Existing RuleId and verifier status are authoritative | **Keep** |
| Universal Declared/Reachable/Observed/Verified row for every capability | Different capabilities have different runtime observability; encourages false coverage semantics | **Reject for v1** |
| Procedure-step execution trace | Current log schema does not record Procedure step/instance progression | **Defer** |
| Condition Satisfied/Unsatisfied/Unknown reconstruction | Would require replay/reverse inference or new evidence records | **Reject for v1** |
| New Execution Log record types | Changes an existing evidence contract just to improve reporting | **Reject for v1** |
| New `Ganglion.Evidence` assembly | Responsibility is not yet large enough to justify another package | **Defer** |
| Extend `Ganglion.LogVerifier` with read-only reconciliation | Fits existing dependency direction and reuses parsed/verified evidence | **Keep initially** |
| Main CLI orchestration over Project + profile + log/pattern | CLI already owns Project build/orchestration and file I/O | **Keep** |
| WebApi/Profile integration in first slice | Adds presentation work before evidence semantics prove useful | **Defer** |
| Database/history/baseline persistence | No first-slice requirement | **Reject** |
| Cross-run aggregation | Different problem from one evidence reconciliation | **Defer** |
| Completion/test-coverage percentage | Semantically misleading for Safety/recovery/error paths | **Reject** |
| Recommendations/automatic edits | Not required to reconcile evidence | **Reject** |
| Live/background log watching | Violates the simple frozen-evidence model and adds lifecycle complexity | **Reject** |

## Where overengineering pressure appears

### 1. Treating every capability as runtime-observable

M26 capabilities describe authored/configured constructs. The current immutable log records runtime facts.

Those domains do not have a one-to-one mapping.

For example:

```text
equipment.operation
```

has an authoritative path to existing ActionBinding / ActionIntent evidence.

But:

```text
authoring.circuit.latch
project.deployment.local-host
procedure.await-within
```

do not all have equivalent direct runtime evidence in the current log schema.

Creating a universal `Observed` boolean would either:

- invent heuristics;
- confuse generated execution with authored usage; or
- force new runtime records purely for reporting.

All three are unnecessary for the first slice.

**Review decision:** M27 v1 reports observed evidence only for subject kinds with direct current identity linkage. Everything else remains unavailable, not false.

### 2. Procedure trace is attractive but currently unsupported

A Procedure execution explanation is useful, but the current immutable log does not directly record:

```text
ProcedureDefinitionId
ProcedureInstanceId
OperationInvocationId
StepIndex
Procedure state transition
```

Inferring Procedure progression from SemanticInput / ActionIntent / timing would create a second Procedure interpreter after the fact.

That would be both complex and semantically dangerous.

**Review decision:** Procedure-step evidence is deferred until a separately justified evidence contract exists. M27 must not change ExecutionLog schema merely to make its first report richer.

### 3. A new generic evidence platform is premature

It is easy to turn the idea into:

```text
evidence store
query language
graph database
historical baseline service
dashboard
agent API
```

None of these is required to answer the first question.

The existing artifacts already give:

- canonical static design identity;
- canonical artifact projection;
- immutable ordered log records;
- verifier integrity/status/findings.

**Review decision:** one in-memory deterministic join first. No persistence layer.

### 4. New assembly versus existing dependency direction

Putting M27 in `Ganglion.Analysis` is structurally awkward because M19 already has:

```text
Ganglion.LogVerifier -> Ganglion.Analysis
```

Making Analysis consume LogVerifier would reverse that direction.

A new assembly could solve the dependency shape, but that is not yet sufficient reason to add one.

`Ganglion.LogVerifier` already owns:

- canonical log parsing;
- hash-chain validation;
- target artifact validation;
- generic execution conformance;
- pattern evaluation;
- access to the embedded canonical artifact.

Adding a small read-only reconciler that consumes a supplied `CapabilityUsageReport` stays close to existing evidence authority without a cycle.

**Review decision:** extend LogVerifier first. Split later only if actual code size/responsibility pressure appears.

### 5. UI-first implementation would hide semantic mistakes

A matrix, relationship graph, and trace page can make uncertain evidence look authoritative.

The risky semantic distinction is:

```text
NotObservedInEvidence
!= NotUsed
!= Unreachable
!= Failed
!= NeverExecuted
```

That contract should be proven in code/tests/canonical output before a visual surface is built.

**Review decision:** CLI + canonical JSON/text first. Web presentation later.

## Minimal M27 slice after review

The minimum useful implementation is:

```text
valid Project Document
        |
        +--> existing Project build + M26 CapabilityUsageReport
        |
        +--> existing .gngp
        |      contains exact canonical target .gngc
        |
        +--> frozen .gnglog
               |
               v
        existing StaticLogVerifier
               |
               v
        DesignExecutionReconciler
               |
               +--> Observation evidence
               +--> Operation evidence + existing lifecycle records
               +--> AnalysisRule verification association
               |
               v
        deterministic JSON/text
```

The first slice should require exact artifact reconciliation before emitting authoritative entity evidence.

## Minimal implementation ownership

Preferred initial ownership:

```text
Ganglion.Cli
  - file inputs
  - current Project validation/build
  - M26 profile preparation
  - output presentation

Ganglion.LogVerifier
  - existing log/pattern verification
  - verified record access
  - artifact projection access
  - DesignExecutionReconciler
  - evidence report model/canonical serializer if tightly coupled
```

This adds no Runtime, LocalHost, Safety, Control, Hardware, Production, or Vendor dependency in the evidence direction.

## Contract recommendation

Do not alter `CapabilityUsageReportContractVersion`.

M27 should define a separate small evidence-report contract because runtime observation is a different evidence domain from M26 authored usage.

The contract should contain only what can be proven from its inputs.

A subject that has no current authoritative mapping should be represented as unavailable or omitted according to the future SDD; it must not silently become `NotObserved`.

## Promotion recommendation

**Proceed with M27 only in the reduced scope above.**

The candidate passes the overengineering review if promotion keeps these limits:

```text
one Project
one frozen log
one exact target/pattern
offline
read-only
deterministic
no new runtime/log semantics
no database
no scoring
no Procedure/Condition inference
CLI first
```

If implementation requires new Execution Log record types, a new runtime callback, a new persistence system, or a general evidence graph in order to deliver the first useful result, stop and revise the M27 specification.
