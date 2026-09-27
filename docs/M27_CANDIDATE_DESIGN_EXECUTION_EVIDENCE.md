# M27 Candidate — Design–Execution Evidence Reconciliation

**Status:** Promoted research basis — normative implementation owner is `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`  
**Depends on:** M18 Immutable Execution Log, M19 Static Log Verification, M21/M25 Equipment + Procedure identity, M26 Capability Usage Profile  
**Posture:** pure software, offline/read-only, specification-first

## 1. Purpose

M27 explores one question that neither static profiling nor log analysis can answer alone:

> Does the supplied execution evidence correspond to this design, and which design subjects are directly evidenced by that execution?

The intended evidence chain is:

```text
Declared
   |
   +-- static structure / reachability where authoritative evidence exists
   |
   +-- observed in this supplied execution evidence
   |
   +-- verified by existing M19 rules where applicable
```

M27 is not runtime coverage scoring. It is deterministic reconciliation between already-existing static design evidence and already-existing immutable execution evidence.

## 2. Existing authorities to reuse

M27 must compose existing authorities rather than reproduce them:

```text
M26 CapabilityUsageReport
  owns declared/configured usage
  owns static entities / relationships / metrics

M18 ExecutionLog
  owns immutable observed execution facts

M19 StaticLogVerifier
  owns log integrity
  owns generic Ganglion conformance
  owns Analysis Pattern evaluation

Compiled artifact / EquipmentProjection
  owns canonical mapping between Equipment semantic IDs
  and generated binding/runtime IDs
```

The Execution Log already records exact activation identity:

```text
artifactFileDigest
artifactVersion
networkVersion
```

and M19 already requires the supplied `.gngp` to bind the exact canonical target artifact and validates that the log activation matches it.

M27 must use those identities. It must not introduce a parallel session/design identity system.

## 3. Core semantics

### 3.1 Declared

Declared state comes only from the M26 Capability Usage Profile.

M27 does not redefine `Used`, `NotUsed`, `NotApplicable`, or `Undetermined`.

### 3.2 Reachable

Reachability comes only from existing authoritative M7 evidence when M26 exposes it.

M27 does not add a second reachability algorithm.

### 3.3 Observed

`Observed` means:

> one or more records in the supplied immutable execution log can be directly attributed to the design subject through an existing canonical identity/projection.

Absence means only:

> not observed in this supplied execution evidence.

It must never be rendered or serialized as:

```text
unused
dead
unreachable
never executed
missing coverage
failure
```

### 3.4 Verified

Verification status comes only from M19 `StaticLogVerifier`.

M27 may associate existing M19 rule results/findings with their canonical Project Analysis rule subjects, but it must not create another rule engine.

## 4. Candidate v1 input boundary

The smallest useful first slice is **Project evidence reconciliation**.

Candidate inputs:

```text
one valid ganglion project 1 document
the exact generated/compatible .gngp
one frozen canonical .gnglog
```

The Project is used to produce the current M26 Capability Usage Report through existing M23/M26 authorities.

The `.gngp` provides the exact canonical target `.gngc` identity and existing M19 rule context.

The `.gnglog` provides immutable execution evidence.

Before any design/execution association is accepted, M27 must require:

1. valid M26 Project profile;
2. valid/canonical Analysis Pattern artifact;
3. valid/canonical immutable log;
4. M19 artifact-target reconciliation;
5. M26 report ArtifactVersion / NetworkVersion compatibility with the target artifact.

Failure of identity reconciliation produces no authoritative entity-observation join.

## 5. Candidate v1 evidence links

M27 v1 should map only facts already explicit in current artifacts/log records.

### 5.1 Observation evidence

Current `SemanticInputAccepted.bindingId` can be matched against canonical Equipment observation projections.

Result:

```text
ObservationId
Observed | NotObservedInEvidence
RecordSequences[]
```

### 5.2 Operation evidence

Current `ActionIntentProduced.bindingId` can be matched against canonical Equipment operation action-binding projections.

Result:

```text
OperationId
Observed | NotObservedInEvidence
RecordSequences[]
```

Later lifecycle records already correlate through IntentId / ExecutionId, so an observed Operation may expose its existing requested/selected/safety/dispatch/outcome evidence without inventing a new execution identity.

### 5.3 Analysis-rule evidence

Existing M19 rule identity and findings may be associated back to M26 Project `AnalysisRule` entities.

Possible status is limited to existing verifier authority:

```text
Pass
Fail
NotEvaluated
```

with existing record sequence evidence where M19 supplies it.

## 6. Explicitly unavailable evidence in candidate v1

Some desirable views are not authoritatively derivable from the current log contract.

### Procedure step execution

The current Execution Log schema does not record ProcedureDefinitionId, ProcedureInstanceId, current Procedure step, or OperationInvocationId progression.

Therefore M27 v1 must not claim:

```text
Procedure step 2 executed
Procedure step 3 timed out
Procedure completed at record N
```

from indirect Runtime facts.

Adding Procedure-specific log records is a separate semantic/evidence decision and is not part of the candidate v1 baseline.

### Condition evaluation

Current immutable log evidence does not provide a canonical Condition evaluation record.

M27 must not reconstruct Condition Satisfied/Unsatisfied/Unknown by re-running or reverse-engineering execution semantics from spikes.

### Generic capability runtime coverage

M27 must not assign an `Observed` state to every M26 capability merely because some downstream generated structure executed.

Authored capability usage and observed execution remain separate dimensions.

## 7. Candidate report shape

The exact contract remains unpromoted, but the minimal conceptual output is:

```text
DesignExecutionEvidenceReport
  ContractVersion
  ArtifactVersion
  NetworkVersion
  LogRootHash
  Verification
    IntegrityStatus
    GenericStatus
    PatternStatus
  EntityEvidence[]
    EntityKind
    EntityId
    EvidenceAvailability
    ObservationState
    RecordSequences[]
  AnalysisRuleEvidence[]
    RuleId
    VerificationStatus
    RecordSequences[]
```

The report may reference the M26 report contract/version but should not duplicate or redefine M26 capability assessments.

No percentage, aggregate score, grade, risk rank, or recommendation belongs in the contract.

## 8. Candidate ownership

The first implementation should avoid a new project unless dependency evidence proves one necessary.

`Ganglion.Analysis` cannot depend on `Ganglion.LogVerifier` without reversing the existing M19 dependency direction.

The lowest-overhead candidate is therefore:

```text
Ganglion.Cli
  prepares validated Project/M26 report
  passes M26 report + .gngp + .gnglog

Ganglion.LogVerifier
  keeps existing log parse / integrity / pattern authority
  adds read-only design-execution reconciliation over
  CapabilityUsageReport + embedded canonical artifact + verified records
```

If this responsibility becomes large enough to distort `Ganglion.LogVerifier`, a later split can be justified by actual code pressure rather than predicted architecture.

## 9. Candidate product surface

First slice:

```text
CLI only
canonical JSON
deterministic text
```

A Web Profile/Trace UI is deferred until the evidence model proves useful and stable.

A possible later UI may present:

```text
Design subject
  -> static declaration/relationship
  -> observed immutable records
  -> existing M19 verification result
```

but it must remain read-only and distinct from Live runtime state.

## 10. Non-scope

M27 candidate v1 does not include:

- execution coverage percentage;
- test adequacy scoring;
- source recommendations or automatic edits;
- database/history storage;
- Git/baseline comparison;
- cross-run aggregation;
- live streaming or background log watching;
- runtime callbacks into analysis;
- new Runtime/Control/Safety behavior;
- new Execution Log record types;
- Procedure-step reconstruction;
- Condition-state reconstruction;
- a general graph/query engine;
- agent protocol;
- real hardware or deployment work.

## 11. Promotion outcome

M27 was promoted after this candidate and its overengineering review were accepted as the research basis. Normative implementation requirements now live in `docs/SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md` and `docs/M27_ACCEPTANCE.md`.

The promoted SDD + Acceptance contract preserve these requirements:

- exact input/identity reconciliation rules;
- deterministic canonical report semantics;
- which subject kinds are authoritatively observable from current evidence;
- no false meaning is assigned to NotObservedInEvidence;
- no Runtime/Safety/recovery/log authority changes are required for the first slice;
- dependency ownership remains smaller than introducing a new generic evidence framework.
