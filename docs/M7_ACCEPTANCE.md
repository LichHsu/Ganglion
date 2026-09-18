# M7 Acceptance Contract

**Status:** Design complete — implementation gate  
**Owner:** `docs/SDD/14_STATIC_VERIFICATION.md`

## M7-A — Reachability closure

Given one external pulse input connected through a deterministic chain, every downstream neuron MUST appear in ReachableNeuronIds and no connected neuron may appear in UnreachableNeuronIds.

## M7-B — Unreachable neuron

A disconnected neuron MUST:

- appear in UnreachableNeuronIds;
- produce exactly one GNG5002 diagnostic;
- remain a Warning in Advisory mode;
- not prevent artifact emission in Advisory mode.

## M7-C — Unreachable action source

An ActionBinding sourced from an unreachable neuron MUST:

- be classified Unreachable;
- produce GNG5003;
- not be misclassified merely because another action targets the same resource.

## M7-D — Potential zero-delay cycle

A two-neuron enabled non-zero-weight zero-delay cycle MUST produce one canonical zero-delay SCC report and GNG5001.

Reversing source declaration/connection order MUST produce byte/record-equivalent report and diagnostic order.

## M7-E — Positive-delay recurrence is not a zero-delay finding

A recurrent cycle containing at least one positive-delay edge MUST NOT be reported as a zero-delay SCC unless a separate all-zero-delay cycle exists.

## M7-F — Strict verification gate

For a network with M7 findings:

- Advisory mode emits an artifact and Warning diagnostics;
- Strict mode returns the same normalized VerificationReport;
- Strict diagnostics use Error severity;
- Strict mode returns Artifact = null.

## M7-G — Clean network

A clean reachable acyclic network MUST have:

- no GNG5xxx diagnostics;
- empty UnreachableNeuronIds;
- empty ZeroDelayCycles;
- all action sources Reachable.

## M7-H — Shared exclusive resource report

Two reachable action bindings targeting the same resource MUST produce one deterministic ResourceContentionGroup containing both binding IDs in ordinal order.

This condition alone MUST NOT produce an error or warning.

## M7-I — Cross-module dependency

A qualified connection crossing modules MUST produce the exact directed module dependency.

Source-unit input order MUST NOT affect the report.

## M7-J — Verification is hash-neutral

For the same compilation under the same compiler version:

- reading VerificationReport repeatedly MUST not mutate it;
- analysis results MUST not alter NetworkVersion;
- VerificationMode MUST not be included in NetworkVersion or ArtifactVersion.

A clean program compiled in Advisory and Strict mode MUST produce identical artifact/network versions.

## M7-K — Culture/order determinism

At least two non-invariant cultures and multiple source-unit orderings MUST produce equivalent verification reports and diagnostics.

## M7-L — Existing runtime regressions

M1-M6 runtime and closed-loop tests MUST remain green.

Runtime SemanticVersion remains exactly 0.4 and snapshot format remains exactly 2.

## Exit criteria

M7 is complete only when M7-A through M7-L pass, full solution CI is green, CompilerVersion is 1.2.0, runtime/artifact schemas are otherwise unchanged, and README/ROADMAP/SDD/ADR are synchronized.
