# Static Verification and Topology Analysis — M7

**Status:** Implemented normative design — M7 Complete  
**Runtime SemanticVersion:** remains 0.4  
**Acceptance gate:** `docs/M7_ACCEPTANCE.md`

## 1. Purpose

M7 adds deterministic offline analysis of the compiled neural topology.

The analyzer does not predict whether a machine is safe and does not replace the independent Safety Kernel. Its purpose is to surface structural properties that are difficult to notice in large event-neural graphs before deployment.

M7 must not alter runtime execution semantics.

## 2. Scope

M7 adds compiler-owned deterministic analysis for:

- reachability from external sensory/pulse source neurons;
- unreachable executable neurons;
- actions whose source neuron is unreachable;
- potential zero-delay feedback cycles;
- shared exclusive-resource action groups;
- cross-module dependency edges;
- advisory versus strict verification policy;
- a machine-readable verification report.

## 3. Non-scope

M7 MUST NOT:

- claim an action is safe;
- prove physical interlocks;
- infer hardware collision envelopes;
- reject all recurrent neural topology;
- simulate arbitrary runtime input values during compilation;
- change scheduler ordering or cycle-fault semantics;
- change Runtime SemanticVersion 0.4;
- add live topology mutation or learning.

Static findings are structural facts or conservative warnings, not functional-safety certification.

## 4. Analysis roots

Reachability starts from generated neuron IDs classified by the compiler symbol map as:

```text
ExternalPulseInput
BooleanSourceNeuron
```

All explicit true/false/unknown Boolean source neurons are roots.

No other neuron is implicitly considered externally driven.

## 5. Reachability graph

A synapse participates in semantic reachability when:

```text
Enabled == true
Weight != 0
```

Delay does not affect ordinary reachability.

Starting from all roots, the analyzer computes the transitive closure over participating synapses.

Results contain sorted:

- reachable neuron IDs;
- unreachable neuron IDs.

The result is derived metadata and does not alter NetworkVersion or ArtifactVersion.

## 6. Potential zero-delay feedback

The analyzer builds a second graph containing synapses where:

```text
Enabled == true
Weight != 0
Delay == 0
```

It computes strongly connected components deterministically.

A component is a potential zero-delay cycle when:

- it contains more than one neuron; or
- it contains one neuron with a self-edge.

The analyzer reports the sorted neuron IDs and all participating in-component synapse IDs.

This is conservative. Thresholds, inhibition, latch transition rules, refractory intervals, or finite evidence may cause a particular cycle to terminate. Therefore M7 does not claim every reported SCC will fault at runtime.

Positive-delay cycles are not zero-delay-cycle findings.

## 7. Action reachability

Every ActionBinding is classified as:

```text
Reachable
Unreachable
```

based on whether its source neuron is reachable from an external root.

An unreachable action source produces a verification diagnostic because the action cannot be triggered through the declared external-input topology.

This remains a structural statement; it does not assert whether a reachable action will actually fire for particular values.

## 8. Shared-resource groups

Action bindings are grouped by TargetResourceId.

A group with more than one binding is reported as an exclusive-resource contention group.

This is report data, not an error or warning by itself, because deterministic runtime arbitration is an intentional M4 feature.

The group is useful for deployment review and test generation.

## 9. Module dependency graph

A neural edge whose source and target fully-qualified IDs belong to different modules creates a directed module dependency:

```text
SourceModule -> TargetModule
```

Duplicate dependencies collapse.

Module dependency cycles are reported as graph structure only. They are not errors by themselves.

## 10. Diagnostics

M7 introduces compiler verification diagnostics:

```text
GNG5001 PotentialZeroDelayCycle
GNG5002 UnreachableNeuron
GNG5003 UnreachableActionSource
```

Default severity is Warning.

Diagnostic source locations use deterministic symbol-map lookup where available. If a compiler-generated definition has multiple owning entries, the first entry under existing deterministic symbol-map ordering is used.

Messages list IDs in ordinal order.

## 11. Verification policy

CompilerOptions gains:

```text
VerificationMode.Advisory
VerificationMode.Strict
```

Default is Advisory.

### Advisory

GNG5xxx findings remain Warning and a valid artifact may be emitted.

### Strict

Every GNG5xxx finding is promoted to Error.

If any promoted error exists:

- Artifact is null;
- VerificationReport is still returned;
- diagnostics remain deterministic.

VerificationMode is a build-policy option. It does not enter NetworkVersion or ArtifactVersion.

## 12. Verification report

Conceptual immutable report:

```text
NetworkVerificationReport
  ReachableNeuronIds[]
  UnreachableNeuronIds[]
  ZeroDelayCycles[]
  ActionReachability[]
  ResourceContentionGroups[]
  ModuleDependencies[]
```

All collections are canonical and ordinally sorted.

A report is returned after a valid NetworkDefinition can be constructed, even if Strict mode later blocks artifact emission.

No report is fabricated when parsing/binding/lowering/network validation fails before a valid network exists.

## 13. Determinism

Analysis MUST NOT depend on:

- source-unit discovery order;
- dictionary/hash iteration order;
- DFS/BFS insertion order;
- current culture;
- timezone;
- thread scheduling;
- wall clock;
- random values.

Graph traversal starts from sorted roots and visits sorted adjacency.

Strongly connected components and contained synapses are normalized before report/diagnostic emission.

## 14. Versioning

M7 does not change runtime semantic behavior:

```text
Runtime SemanticVersion = 0.4
SnapshotFormatVersion = 2
CompiledArtifactSchema = 2
AuthoringLanguageVersion = 1
StandardLibraryVersion = 1
```

CompilerVersion advances:

```text
1.1.0 -> 1.2.0
```

Because CompilerVersion participates in ArtifactVersion, recompiling with Compiler 1.2.0 produces a new ArtifactVersion even when NetworkVersion and executable neural content are unchanged.

VerificationReport and VerificationMode themselves are excluded from both content hashes.

## 15. Safety boundary

Static verification never authorizes execution.

A reachable action still follows:

```text
ActionIntent
  -> resource arbitration
  -> Safety Kernel
  -> executor
```

GNG5xxx diagnostics do not replace safety policy or physical safety systems.

## 16. Implementation location

M7 is implemented inside `Ganglion.Compiler`.

No production dependency on Runtime, Safety, Simulation, UI, database, or hardware is added.

Recommended files:

```text
NetworkVerification.cs
NetworkVerifier.cs
```

## 17. Implementation order

```text
1. Report/value contracts
2. Deterministic root extraction
3. Reachability
4. Zero-delay SCC analysis
5. Action reachability
6. Resource grouping
7. Module dependency extraction
8. Diagnostics/source-map mapping
9. Advisory/Strict policy integration
10. M7 acceptance tests
11. Documentation synchronization
```
