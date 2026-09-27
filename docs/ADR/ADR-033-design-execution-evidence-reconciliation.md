# ADR-033 — Reconcile Design and Execution Evidence Offline Using Existing Identity Authorities

**Status:** Accepted  
**Date:** 2026-09-27  
**Related:** M18 Immutable Execution Log, M19 Independent Analysis, M21 Equipment Semantics, M25 Procedure Semantics, M26 Capability Usage Profile, M27 Design–Execution Evidence Reconciliation

## Context

M26 can deterministically describe what a Project declares and how its static structure is composed. M18/M19 can deterministically prove what a frozen execution log contains and whether that evidence conforms to the exact compiled target and Analysis rules.

Neither alone answers:

> Which semantic design subjects are directly evidenced by this exact execution?

The repository already carries enough canonical identity for a bounded first join:

- ArtifactFileDigest / ArtifactVersion / NetworkVersion;
- Equipment Observation InputBindingId;
- Equipment Operation ActionBindingIds;
- log bindingId / intentId / executionId;
- Analysis RuleId;
- immutable log record Sequence.

The main risk is overengineering: introducing another runtime tracing system, universal coverage semantics, Procedure reconstruction, a new evidence database, or another verifier.

## Decision

M27 is an offline, deterministic, read-only reconciliation layer.

### Exact identity before evidence

M27 accepts entity evidence only after the current Project/M26 profile, generated M19 pattern/embedded artifact, and log ArtifactActivated identity agree exactly.

No fuzzy fallback is allowed.

Canonical log integrity and exact target identity gate reconciliation availability. Generic and Pattern conformance statuses remain evidence inside the report: a Generic failure with intact integrity/identity may still expose direct immutable record evidence, while M19 keeps Analysis rules NotEvaluated; Pattern Pass/Fail never becomes a second M27 success policy.

### Reuse M19 log authority

Canonical log parsing, hash-chain integrity, generic conformance, artifact-target reconciliation, and Analysis rule evaluation remain owned by Ganglion.LogVerifier.

M27 may refactor LogVerifier internals to expose one shared parsed-record pipeline, but it does not implement a second parser or verifier.

### Reconcile only directly observable subject kinds

M27 v1 supports:

- Observation through Observation InputBindingId -> SemanticInputAccepted.bindingId;
- Operation through ActionBindingId -> ActionIntentProduced.bindingId, then existing intentId/executionId lifecycle references;
- AnalysisRule through existing M19 RuleId findings/status.

Absence means NotObservedInEvidence only.

### No Procedure or Condition reconstruction

Current log schema does not directly preserve ProcedureDefinitionId, ProcedureInstanceId, OperationInvocationId, StepIndex, or canonical Condition evaluation state.

M27 therefore does not infer these from downstream runtime events.

### No new assembly initially

Ganglion.LogVerifier owns the reconciliation engine because it already owns the necessary immutable evidence authority and depends on Ganglion.Analysis.

Ganglion.Cli orchestrates Project/M26/log inputs and may reference LogVerifier as offline tooling.

A new evidence assembly is deferred until real responsibility/dependency pressure justifies it.

### Separate report version

M27 introduces DesignExecutionEvidenceReportContractVersion 1.

It does not change M26 CapabilityUsageReportContractVersion or ExecutionLogSchemaVersion.

### CLI first

The first product surface is:

```text
ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]
```

Web UI is deferred until report semantics are stable.

## Alternatives considered

### Add runtime coverage fields to CapabilityUsageReport

Rejected.

M26 authored/configured usage and M27 observed execution are different evidence domains. Combining them would make NotUsed and NotObservedInEvidence easy to confuse and would force a version/meaning expansion of an already closed M26 contract.

### Add Procedure/Condition records to ExecutionLog immediately

Rejected for M27 v1.

That changes execution evidence contracts merely to enrich an analysis view and expands the milestone into runtime/log schema design.

### Reconstruct Procedure execution from existing intents/spikes

Rejected.

That creates a second post-hoc Procedure interpreter and risks disagreeing with execution authority.

### Create Ganglion.Evidence immediately

Rejected for the first slice.

The initial responsibility fits LogVerifier plus CLI orchestration. A package split should follow demonstrated code pressure, not predicted future expansion.

### Add history database and cross-run dashboards

Rejected.

One Project + one frozen log already proves the core value. Persistence, aggregation, baselines, and dashboards are independent future concerns.

## Consequences

- Ganglion can link static Equipment design subjects to immutable execution evidence without changing Runtime or log production.
- M26 NotUsed remains static authored evidence and cannot be confused with runtime absence.
- M19 remains the only log integrity/conformance/rule authority.
- Artifact identity mismatch becomes an explicit barrier to design/execution association.
- Procedure/Condition execution views remain unavailable until direct authoritative evidence exists.
- The first M27 implementation remains small, deterministic, CLI-first, and pure software.
