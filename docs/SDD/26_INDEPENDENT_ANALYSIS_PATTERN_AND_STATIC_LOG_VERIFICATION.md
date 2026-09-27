# Independent Analysis Pattern and Static Log Verification — M19

**Status:** Implemented normative design — M19 Complete  
**Ganglion v1.0.0 baseline:** unchanged  
**ExecutionLogSchemaVersion:** remains 1  
**AnalysisPatternSourceVersion:** 1  
**AnalysisPatternArtifactSchemaVersion:** 1  
**LogVerifierContractVersion:** 1  
**Acceptance gate:** `docs/M19_ACCEPTANCE.md`

## 1. Purpose

M19 adds independent, post-execution verification of a Ganglion NCS from frozen immutable execution evidence.

The central architectural rule is:

```text
the NCS never knows that an analysis pattern exists
```

A normal NCS executes only its validated `.gngc`/deployment configuration and emits the ordinary M18 immutable execution log.

It does not load, receive, reference, query, configure, or adapt to `.gngp`.

Only after execution ends does the independent LogVerifier load:

```text
analysis pattern artifact (.gngp)
+
frozen immutable execution log
```

and determine whether the recorded NCS behavior conforms.

## 2. Cause/effect relationship

The intended relationship is:

```text
                  normal execution path
.gngc ----------------------------------------> NCS / LocalHost
                                                  |
                                                  v
                                           immutable log
                                                  |
                                                  |
                                                  +----------------------+
                                                                         |
                  offline analysis-authoring path                        v
.gngc ---> analysis source (.gnga) ---> compiler ---> .gngp ---> LogVerifier
                                                             +------^
```

The same `.gngc` therefore has two independent downstream uses:

1. it is the cause/configuration executed by the NCS;
2. it is static reference input used offline to construct a verifier-side `.gngp`.

The two branches do not communicate during execution.

They meet only after the run, when LogVerifier compares the frozen execution evidence against the separately prepared analysis contract.

## 3. Black-box invariant

During an NCS run:

- LocalHost MUST NOT load a `.gngp`;
- Production MUST NOT know whether verification will occur;
- Runtime/Control/Safety/Hardware/Vendor MUST NOT reference analysis contracts;
- no verifier callback, observer hook, expected-result API, instrumentation command, or pattern-derived input may influence execution;
- log production remains exactly the M18 fact producer.

LogVerifier likewise does not invoke LocalHost, Production, Runtime, Control, Safety, Hardware, or Vendor code to recreate behavior.

Verification is static analysis over frozen bytes.

## 4. Projects

M19 introduces:

```text
src/Ganglion.Analysis/
src/Ganglion.LogVerifier/
```

Dependency direction:

```text
Ganglion.Analysis
  -> Ganglion.Deployment
  -> Ganglion.Compiler
  -> Ganglion.Core
  -> Ganglion.LogSchema

Ganglion.LogVerifier
  -> Ganglion.LogSchema
  -> Ganglion.Analysis
  -> Ganglion.Deployment
```

Ganglion.Analysis is an offline artifact compiler/serializer.

Ganglion.LogVerifier is an offline reader/evaluator.

Neither M19 project may depend on:

- Ganglion.LocalHost
- Ganglion.Production
- Ganglion.Hosting
- Ganglion.Runtime
- Ganglion.Control
- Ganglion.Safety
- Ganglion.Hardware
- Ganglion.Vendors.*
- Ganglion.Simulation

No existing runtime-side project gains a dependency on Ganglion.Analysis or Ganglion.LogVerifier.

### 4.1 M26 additive offline-analysis dependency note

M26 broadens `Ganglion.Analysis` into the owner of offline read-only engineering analysis and may add a direct dependency on `Ganglion.Authoring` for canonical source/Project syntax models.

This is an additive offline dependency only. It does not alter the M19 analysis-pattern compiler semantics, `.gngp` format, LogVerifier dependency direction, or the black-box rule above. Runtime/Hosting/Control/Safety/Hardware/Production/LocalCore/Vendor projects still MUST NOT gain a dependency on `Ganglion.Analysis`, and `Ganglion.Analysis` still MUST NOT participate in NCS execution.

## 5. Versions

M19 introduces:

```text
AnalysisPatternSourceVersion = 1
AnalysisPatternArtifactSchemaVersion = 1
LogVerifierContractVersion = 1
```

A compiled pattern also has a deterministic content-addressed:

```text
PatternArtifactVersion = sha256:<lowercase hex>
```

These are post-v1 contracts and do not change the frozen Ganglion v1.0.0 release matrix.

## 6. Analysis source

M19 source uses deterministic UTF-8 JSON with conventional extension:

```text
.gnga
```

Conceptual source:

```json
{
  "sourceVersion": 1,
  "profileId": "TransferCell.acceptance",
  "rules": [
    {
      "id": "no-faults",
      "kind": "forbid",
      "match": {
        "recordType": "FaultRaised",
        "attributes": {}
      }
    }
  ]
}
```

The source is human-authored verifier configuration.

It is not read by the NCS.

## 7. Compiled .gngp is self-contained

M19 v1 deliberately makes `.gngp` self-contained.

Every compiled `.gngp` MUST contain:

```text
SchemaVersion
AnalysisPatternSourceVersion
ProfileId
TargetArtifactFileDigest
TargetArtifactVersion
TargetNetworkVersion
EmbeddedArtifactEncoding = "base64"
EmbeddedArtifact
Rules[]
PatternArtifactVersion
```

`EmbeddedArtifact` is the exact canonical target `.gngc` bytes encoded as base64.

The compiler validates those bytes through the existing Deployment boundary before embedding them.

This serves two purposes:

1. LogVerifier needs no separate target-artifact file or external NCS configuration;
2. the verifier may use the original static network/action configuration as supplemental analysis context.

The embedded `.gngc` is verifier-side evidence only.

It is never sent back into LocalHost or used to start the NCS.

## 8. Target identity binding

The compiler derives from the embedded canonical `.gngc`:

- ArtifactFileDigest;
- ArtifactVersion;
- NetworkVersion.

LogVerifier MUST find the log's `ArtifactActivated` record and require those identities to match the `.gngp` target.

A log produced by another artifact/network is incompatible even if its events happen to satisfy the rules.

Pattern rules are therefore scoped to the NCS for which they were compiled.

## 9. Pattern artifact identity

`PatternArtifactVersion` is SHA-256 over canonical compiled pattern content excluding the PatternArtifactVersion field itself.

Same source semantics + same target exact `.gngc` bytes produce byte-identical `.gngp`.

Changes to target artifact bytes, target identity, profile, or compiled rules change PatternArtifactVersion.

No timestamp/path/user/machine/random value participates.

## 10. Match selector

Rules operate on immutable log records using:

```text
Match
  RecordType
  Attributes { exact string equality }
```

RecordType is required.

Attributes are optional exact predicates.

Pattern v1 intentionally does not execute arbitrary code, regex engines, scripts, expressions, plugins, or runtime callbacks.

This keeps evaluation deterministic and bounded.

## 11. Pattern rule kinds

M19 v1 defines five NCS-specific rule kinds.

### 11.1 Forbid

```text
Forbid(match)
```

No matching record may exist.

Example: this NCS must never emit a `FaultRaised` record.

### 11.2 RequireCount

```text
RequireCount(match, min, max?)
```

The number of matching records must be within the inclusive bounds.

This expresses required occurrence/cardinality without requiring exact whole-trace equality.

### 11.3 Before

```text
Before(prerequisite, target, correlateBy[])
```

For every matching target, a matching prerequisite must already have appeared.

When `correlateBy` is non-empty, each named attribute must exist on both records and have equal value.

Example: an ActionDispatched record requires an earlier allowed SafetyDecision for the same intentId.

### 11.4 EventuallyAfter

```text
EventuallyAfter(
  trigger,
  target,
  correlateBy[],
  maxLogicalNanoseconds?)
```

For every trigger, a matching target must occur later in record order.

If `maxLogicalNanoseconds` is present, both records must have logical timestamps and target time - trigger time must be within the non-negative bound.

Correlation keys use exact attribute equality.

This expresses eventual response and logical-time windows.

### 11.5 MaxOpen

```text
MaxOpen(
  begin,
  end,
  correlateBy[],
  maximum)
```

Records matching begin open an obligation/resource instance; matching correlated end closes it.

At every record boundary, the total number of open instances must not exceed maximum.

This supports NCS-specific concurrency/cardinality constraints without prescribing an exact trace.

## 12. Rule IDs and findings

Rule IDs are non-empty and unique ordinal strings.

A pattern violation contains stable fields:

```text
Category = Pattern
RuleId
Code
RecordSequence?
RelatedRecordSequence?
MessageKey
```

Human-readable prose is presentation only.

Deterministic comparison/reporting uses stable fields.

## 13. Generic conformance is separate

LogVerifier performs three ordered phases:

```text
1. Integrity
2. Generic Ganglion conformance
3. NCS-specific pattern conformance
```

A result distinguishes categories:

```text
Integrity
Generic
Pattern
```

Generic conformance is not encoded inside each `.gngp`.

It belongs to the verifier implementation associated with ExecutionLogSchemaVersion 1.

This prevents every NCS pattern from duplicating universal Ganglion rules.

## 14. Integrity phase

Before semantic analysis, LogVerifier validates:

- strict UTF-8;
- one canonical JSON record per LF-terminated line;
- supported ExecutionLogSchemaVersion;
- contiguous sequence from 1;
- exact canonical record bytes;
- PreviousRecordHash chain;
- RecordHash recomputation.

Any integrity failure prevents generic/pattern PASS.

The verifier never silently repairs malformed evidence.

## 15. Generic conformance phase

M19 generic v1 checks universal relationships available from M18 facts, including:

- exactly one SessionStarted at sequence 1;
- at most one ArtifactActivated and it precedes operational execution facts;
- ArtifactActivated identity fields are non-empty;
- ActionIntentProduced intent IDs are unique;
- ArbitrationDecision references a produced intent;
- SafetyDecision references a produced intent;
- ActionDispatched references a produced intent;
- every ActionDispatched has an earlier Selected ArbitrationDecision and earlier allowed SafetyDecision for the same intentId;
- executionId is not assigned to conflicting intent IDs;
- ActionOutcomeAccepted references a known dispatched execution;
- outcome intentId/correlation remains consistent with dispatch evidence;
- outcome lifecycle does not regress or continue after terminal status;
- FeedbackInputAccepted carrying an action outcome is not observed before its outcome evidence;
- SessionStopped, if present, is the final normal record;
- no normal action-dispatch fact appears after FaultRaised.

These checks analyze log facts only.

They do not re-run NCS logic.

## 16. Static .gngc context

Because `.gngp` embeds the canonical target `.gngc`, the verifier may inspect static artifact information to supplement checks such as:

- target ActionBinding IDs are defined;
- network version matches activation evidence;
- rule selectors referring to known action binding IDs can be validated at pattern compile time;
- log ActionIntent binding IDs can be checked against the embedded target artifact.

Static artifact inspection remains read-only.

The verifier does not instantiate ReferenceRuntime or execute the network.

## 17. Pattern compiler validation

Compilation fails deterministically for:

- unsupported source version;
- invalid/noncanonical/incompatible target `.gngc`;
- empty/duplicate rule IDs;
- unknown rule kind;
- unknown record type;
- negative count/window/maximum;
- max < min;
- empty correlation key;
- duplicate correlation keys;
- source rules that cannot be normalized deterministically.

Where a rule includes an exact known action binding identity, the compiler SHOULD validate it against the embedded target artifact.

## 18. Verifier result

Conceptual result:

```text
LogVerificationResult
  IsValid
  LogRootHash?
  PatternArtifactVersion
  TargetArtifactFileDigest
  IntegrityStatus
  GenericStatus
  PatternStatus
  Findings[]
```

Findings are normalized by:

```text
Category
RuleId
Code
RecordSequence
RelatedRecordSequence
```

Same log bytes + same `.gngp` bytes produce byte-identical machine-readable report bytes.

## 19. Black-box re-evaluation

One frozen log may be verified repeatedly with:

- the same `.gngp`;
- a stricter later `.gngp` targeting the same exact `.gngc`;
- a differently scoped analysis profile targeting the same exact `.gngc`.

No NCS rerun is required.

This is a core reason patterns do not participate in execution.

## 20. No golden-trace requirement

M19 does not define a single exact expected event sequence for an NCS.

Patterns specify properties and relationships.

Two execution logs may differ in permitted irrelevant records or permitted counts/order and both pass the same pattern when all invariants hold.

An exact count/order can still be expressed explicitly when a particular NCS truly requires it.

## 21. Verifier CLI

M19 provides separate offline executables/surfaces.

Conceptual pattern compilation:

```text
ganglion-analysis compile <source.gnga>
  --artifact <target.gngc>
  --output <pattern.gngp>
  [--format text|json]
```

Conceptual verification:

```text
ganglion-logverifier verify <execution.gnglog>
  --pattern <pattern.gngp>
  [--format text|json]
```

Verification requires no LocalHost config and no separate `.gngc`, because v1 `.gngp` embeds it.

## 22. Exit codes

For both offline tools:

```text
0 success / conformance PASS
1 validation or conformance failure
2 usage error
3 I/O error
4 internal error
```

Pattern violations are normal verification failure, not internal errors.

## 23. Pilot acceptance model

The final pilot follows this sequence:

```text
A. Build target.gngc normally.

B. Separately author/compile:
   target.gngc + target.gnga -> target.gngp

C. Start NCS normally.
   NCS receives no .gngp and no verifier configuration.

D. Execute workload against Virtual Vendor or future real vendor.

E. Stop NCS normally.
   Freeze execution.gnglog.

F. Start LogVerifier separately:
   target.gngp + execution.gnglog -> PASS/FAIL + deterministic findings.
```

The verifier process may start after the NCS process has exited.

## 24. Observer independence audit

M19 acceptance MUST prove:

- Ganglion.LocalHost has no Analysis/LogVerifier assembly reference;
- Ganglion.Production has no Analysis/LogVerifier assembly reference;
- Runtime/Control/Safety/Hardware/Vendors have no Analysis/LogVerifier assembly reference;
- LogVerifier has no LocalHost/Production/Runtime/Control/Safety/Hardware/Vendor assembly reference;
- no `.gngp` path or bytes exist in LocalSessionDefinition/configuration;
- no analysis rule influences log creation.

This is architectural, not merely a testing convention.

## 25. Non-scope

M19 does not implement:

- live/in-process verification;
- verifier callbacks into NCS;
- runtime assertions derived from `.gngp`;
- automatic remediation/control;
- remote verifier service;
- distributed log aggregation;
- signing/PKI;
- arbitrary scripts/regex/plugins in patterns;
- probabilistic anomaly detection/ML;
- service deployment/UI.

## 26. Implementation order

```text
1. Ganglion.Analysis source/domain contracts
2. deterministic source parsing/validation
3. canonical self-contained .gngp serializer + artifact hash
4. target .gngc validation/embedding
5. Ganglion.LogVerifier immutable-log parser/integrity phase
6. generic conformance phase
7. five pattern evaluators
8. deterministic report serializer
9. offline compile/verify CLI surfaces
10. M19 black-box/pilot acceptance
11. docs synchronization
```
