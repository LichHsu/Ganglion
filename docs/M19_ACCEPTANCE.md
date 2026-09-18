# M19 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/26_INDEPENDENT_ANALYSIS_PATTERN_AND_STATIC_LOG_VERIFICATION.md`

## M19-A — Runtime side is pattern-blind

Audit Ganglion.LocalHost, Production, Hosting, Runtime, Control, Safety, Hardware, Vendors, and their public configuration contracts.

They MUST contain no dependency/API/configuration input for `.gngp`, Ganglion.Analysis, or Ganglion.LogVerifier.

## M19-B — Pattern compilation binds one exact canonical target

Compile a valid `.gnga` against canonical target `.gngc`.

The resulting `.gngp` MUST contain the exact target ArtifactFileDigest, ArtifactVersion, NetworkVersion, and exact target bytes encoded in EmbeddedArtifact.

## M19-C — .gngp is self-contained

Delete/move the original target `.gngc` after compiling `.gngp`.

LogVerifier MUST still be able to validate target identity/static context using only `.gngp` + log.

## M19-D — Pattern artifact determinism

Compile identical source semantics against identical exact target bytes twice.

Canonical `.gngp` bytes and PatternArtifactVersion MUST be identical.

A target byte/identity or normalized-rule change MUST change PatternArtifactVersion.

## M19-E — Embedded target tampering is rejected

Modify EmbeddedArtifact bytes without updating the rest of the `.gngp`, or supply an embedded artifact whose computed deployment identity disagrees with target identity fields.

Pattern loading MUST fail deterministically.

## M19-F — Log target identity mismatch fails before pattern PASS

Verify a valid immutable log produced by artifact A using a `.gngp` targeting artifact B.

Verifier MUST report deterministic incompatibility and MUST NOT report overall PASS even if all pattern rules happen to match.

## M19-G — Log integrity precedes semantic analysis

Tamper/reorder/remove an M18 log record while retaining stored hashes.

Integrity phase MUST fail.

Generic/pattern status MUST not be reported as PASS.

## M19-H — Generic conformance detects universal dispatch violation

Construct validly hash-chained evidence containing ActionDispatched without an earlier allowed SafetyDecision for that intent.

Integrity may pass, but Generic conformance MUST fail independently of NCS-specific rules.

## M19-I — Forbid rule

A Forbid rule MUST pass when no record matches and fail with stable RuleId/code when one does.

## M19-J — RequireCount rule

RequireCount MUST enforce inclusive min/max without requiring unrelated records to match an exact golden trace.

## M19-K — Before rule with correlation

For each correlated target, an earlier correlated prerequisite MUST exist.

A prerequisite for another intent/execution/correlation MUST NOT satisfy the rule.

## M19-L — EventuallyAfter logical-time window

Every trigger MUST find a later correlated target.

When maxLogicalNanoseconds is defined, a target outside the bound MUST fail even when it exists later.

## M19-M — MaxOpen concurrency rule

Open/close correlated instances MUST be tracked in record order.

Exceeding the configured maximum at any record boundary MUST produce a deterministic violation.

## M19-N — Frozen log can be re-evaluated without NCS rerun

Verify one unchanged log with two compatible `.gngp` artifacts targeting the same exact `.gngc`, one permissive and one stricter.

Results may differ while log bytes remain unchanged and no NCS code executes.

## M19-O — Property contract is not a golden trace

Produce two different but valid logs for the same target NCS that both satisfy the same invariant-oriented pattern.

Both MUST pass even though full record sequences are not byte-identical.

## M19-P — Static verifier does not execute NCS

Ganglion.LogVerifier assembly MUST NOT reference LocalHost, Production, Hosting, Runtime, Control, Safety, Hardware, Vendors, or Simulation.

Verification MUST perform no Runtime/session/vendor construction.

## M19-Q — Deterministic findings/report

Same `.gngp` + same log MUST produce findings in identical normalized order and byte-identical JSON report.

## M19-R — Pattern compiler rejects invalid rule contracts

Unknown record type/rule kind, duplicate rule ID, invalid count range, negative time window/maximum, or duplicate/empty correlation key MUST fail with deterministic diagnostics.

## M19-S — End-to-end black-box pilot

1. compile target `.gngc`;
2. separately compile target `.gngp`;
3. run LocalHost with the target `.gngc` and Virtual Vendor, passing no pattern/verifier configuration;
4. stop and freeze immutable log;
5. start LogVerifier separately with only `.gngp` + log.

A conforming run MUST PASS integrity + generic + pattern phases.

A deliberately non-conforming frozen log/run MUST FAIL with stable evidence.

## M19-T — Version/regression gate

AnalysisPatternSourceVersion, AnalysisPatternArtifactSchemaVersion, and LogVerifierContractVersion MUST be 1.

ExecutionLogSchemaVersion and LocalHostContractVersion remain 1.

VendorAdapterContractVersion remains 1 and frozen Ganglion v1.0.0 versions remain unchanged.

M1-M18 regression, CLI deployment smoke, and release-baseline smoke remain green.

## Exit criteria

M19 is complete only when M19-A through M19-T pass, full CI is green, and the NCS execution path remains entirely unaware of analysis patterns/verifier configuration.
