# Maintenance Validation Track

**Status:** Active maintenance validation  
**Baseline:** M0-M27 complete; maintenance-by-default  
**Product contracts:** completed through M27; future feature changes require a new owning SDD/Acceptance; deployment/hardware remains paused

This track strengthens evidence for the completed Ganglion architecture without adding product features or silently changing Runtime, Equipment, vendor, recovery, deployment, log, or verifier contracts.

## Current CI validation campaign

The Virtual Vendor production validation suite exercises composition boundaries that are broader than the original milestone unit/acceptance cases:

- raw Virtual Vendor sequence-gap injection reaches the production hardware boundary unchanged and faults before external dispatch;
- exact duplicates and stale-generation frames retain their explicit ignore semantics, while conflicting duplicates fail closed;
- a stale-checkpoint crash after Virtual Vendor external creation is recovered with `DispatchOrRecover` adoption and never creates the external action twice;
- a 1,024-frame deterministic soak crosses four connection generations, including disconnected state mutation and authoritative reconnect snapshots;
- two independent extended-soak runs must end with byte-identical recovery checkpoints, identical host health signatures, and identical checkpoint-write counts.

These tests are maintenance evidence only. They do not define new semantic behavior.

## Guardrails

The validation track MUST NOT:

- change Runtime SemanticVersion, snapshot/checkpoint/log schemas, schema-2/schema-3 artifact compatibility, or frozen v1 release compatibility without an owning versioned specification;
- add wall-clock scheduling, background loops, retries, or random identities to semantic execution;
- weaken Safety, recovery, hardware-generation, or independent-verifier boundaries;
- turn Virtual Vendor diagnostics into production-side special cases.

Larger performance runs and real vendor pilots remain separate follow-on work. Performance measurements are operational evidence and MUST NOT participate in semantic decisions.

## Performance characterization

Performance evidence is collected by the independent `tools/Ganglion.Performance` harness and `.github/workflows/performance.yml`.

The baseline covers ReferenceRuntime event processing, Virtual Vendor -> HardwareSensoryGateway frame ingress, canonical hash-chained execution-log append work, recovery-checkpoint serialization, independent offline LogVerifier processing, and M27 design-execution evidence reconciliation. Reports contain throughput and allocation measurements plus environment metadata.

Performance results are observational only:

- they MUST NOT alter logical time, event ordering, retry, safety, recovery, or dispatch decisions;
- no hard real-time claim is inferred from hosted-runner measurements;
- no regression threshold is enforced until enough comparable historical samples exist;
- larger characterization runs stay outside normal CI; only harness-changing pull requests execute the smaller performance smoke.

## Cross-run determinism evidence

The independent `tools/Ganglion.Determinism` harness executes two complete LocalHost + Virtual Vendor runs from the same canonical deployment and explicit input sequence.

The runs MUST produce identical recovery-checkpoint digest/size, immutable execution-log digest/size/root hash, validated hash-chain record count, final host health signature, and external-create count. The dedicated workflow uses a 256-frame smoke only when this harness changes and a 10,000-frame multi-generation scheduled baseline; larger runs may be requested manually.

This evidence does not add runtime inputs or observability callbacks. Comparison happens only after each normal run has produced its own checkpoint and immutable log.

## Vendor adapter conformance

Reusable CI/simulator conformance for future real vendor packages is defined in `docs/VENDOR_ADAPTER_CONFORMANCE.md` and implemented by `VendorAdapterConformanceSuite` in the test project. The suite does not change `IVendorAdapter`; vendor-specific signal driving and side-effect observation are supplied only by a test harness.

Passing the suite is not hardware certification. Real-device support still requires separate hardware-in-the-loop evidence for a named device/firmware/SDK/network configuration.

## Deterministic generative runtime validation

The runtime regression suite includes a seeded test-only generator for valid acyclic accumulator networks and external input sequences.

Each seed is independently reproducible and varies network size, thresholds, refractory durations, positive/negative synapse weights, zero/positive delays, input strengths, timestamps, and source neurons.

For every generated case the suite requires:

- two complete runs from the same generated case to produce byte-identical serialized final RuntimeSnapshot evidence;
- snapshot JSON round-trip plus ReferenceRuntime restore at a deterministic mid-run logical time to produce the same final RuntimeSnapshot bytes as uninterrupted execution;
- both uninterrupted and restored execution to remain unfaulted.

The generator uses an explicitly implemented stable pseudo-random sequence rather than System.Random so seed reproduction does not depend on runtime-specific Random implementation details. Generated topology is deliberately acyclic in this first campaign so expected semantic cycle faults are not mixed with determinism failures.

## Serialized-artifact corruption validation

A bounded corruption suite exercises the existing serialized trust boundaries without introducing a fuzzing framework or changing valid product formats.

The campaign covers canonical compiled artifacts (`.gngc`), deployment manifests (`.gngm`), recovery checkpoints, immutable execution logs (`.gnglog`), and compiled analysis patterns (`.gngp`).

Fixed mutations include truncation, trailing garbage/non-canonical line termination, invalid UTF-8, structural/version corruption, pattern-hash corruption, and retained-hash log record removal where applicable.

The maintenance invariant is deterministic fail-closed behavior: the same corrupted bytes must repeatedly produce the same validation findings, verifier report, or exception type/message. Valid baseline bytes are first accepted before their corrupted variants are exercised.

This campaign is intentionally bounded. It is not an unbounded fuzzer and does not define new accepted input syntax.

## v1 compatibility golden signatures

A compact golden-signature gate protects representative canonical bytes from the frozen M1-M16 Ganglion v1.0.0 baseline without storing a large binary fixture corpus.

One fixed source file identity and DSL program exercises schema-2 compilation with sensory/action bindings and leaky-neuron semantics. The test records SHA-256 signatures for exactly four outputs:

- canonical compiled artifact bytes (`.gngc`);
- canonical deployment manifest bytes (`.gngm`);
- the final serialized RuntimeSnapshot after fixed semantic inputs;
- the serialized lifecycle recovery checkpoint wrapping that runtime checkpoint.

A signature change is not automatically a defect, but it is never an incidental maintenance change: it requires explicit review against the frozen compatibility/versioning contracts before the expected signature is updated.

Post-v1 M18/M19 execution-log and analysis-pattern formats are intentionally excluded from this v1 golden gate and remain covered by their own validation suites.

## Bounded crash/recovery campaign

Production-host restart validation includes a bounded set of explicit crash windows rather than a general state-machine framework.

The campaign exercises:

- restart after an accepted hardware snapshot has persisted semantic input but before runtime execution;
- checkpoint persistence failure after a terminal external outcome is already durable at the recoverable dispatcher;
- repeated restart while an execution remains pending behind the reconciliation barrier;
- restart after a Safety denial to prove recovery cannot replay the denied intent into an external dispatch.

The invariants are that external execution creation never exceeds one for a deterministic intent, externally durable terminal evidence can close a stale checkpoint after restart, repeated pending reconciliation is byte-stable and side-effect free, and Safety-denied work remains non-dispatching across restart.

The campaign reuses the existing ProductionHost test fixtures and reference recoverable dispatcher. It introduces no generic crash framework, scheduler, production hook, schema, or runtime behavior.

## Bounded deterministic chaos validation

The final planned pure-software validation campaign mixes existing Virtual Vendor and ProductionHost behaviors under fixed, replayable seeds.

Each 128-step case includes guaranteed coverage of accepted incremental frames, exact duplicates, stale-generation frames, disconnect/reconnect with disconnected state mutation, and full ProductionHost restart/reconciliation. Remaining operations are selected by a small explicit stable pseudo-random sequence so the same seed remains reproducible across runtime versions.

Two independent runs for each seed must produce identical final health evidence, checkpoint-write counts, operation counts, logical position, and byte-identical recovery checkpoints. The high-threshold validation network intentionally produces no external actions, so any non-zero external-create count is a regression.

This closes the currently planned validation-expansion sequence. Future maintenance should add tests in response to concrete defects, specification changes, or demonstrated coverage gaps rather than introduce broader generative/chaos frameworks by default.

## Local named-pipe control validation

M20 separates operator clients from LocalHost process ownership through a local-only named-pipe contract.

Validation requires:

- the BCL-only `Ganglion.LocalControl` assembly to remain independent of Ganglion execution assemblies;
- the separate `ganglionctl` executable to depend on LocalControl but not LocalHost;
- canonical request/response JSON to round-trip byte-identically;
- malformed/unsupported requests to fail before invoking a Ganglion operation;
- each named-pipe connection to carry exactly one request and one response;
- set/run commands to continue through the existing Virtual Vendor -> Hardware -> Production -> Safety path;
- connect/disconnect to preserve hardware generation semantics;
- outcome/reconciliation to preserve existing execution identity and recovery behavior;
- request IDs and transport metadata to remain absent from checkpoints and immutable execution-log facts.

The control transport is operational only. It does not add logical time, scheduling, retry, remote access, or new action-dispatch semantics.



## M21 Equipment semantic compatibility

M21 maintenance must preserve the separation between canonical Equipment semantics and the existing executable substrate.

Validation requires:

- Authoring v1/schema-2 legacy artifacts to remain supported without fabricated Equipment metadata;
- Authoring v2/schema-3 Equipment artifacts to preserve canonical EquipmentDefinitionVersion, EquipmentProjection, NetworkVersion, and ArtifactVersion determinism;
- leaf Operation admission to continue through SemanticInput -> RuntimeInputGateway -> ReferenceRuntime;
- OperationInvocationId to remain derived from OperationId + admitted root Spike.Sequence rather than CorrelationSequence;
- Runtime SemanticVersion to remain 0.4 unless a future owning specification explicitly changes execution semantics;
- Operation-produced ActionIntent to continue through existing Control/Safety/recovery boundaries;
- generated execution identities to remain traceable back to canonical Equipment subjects through explicit projection rather than generated-name inference.

These checks preserve M21 contracts; they do not authorize Procedure, Job, Alarm, Studio, Explorer, hardware-target optimization, or other post-M21 feature work.


## M23 single-file Project validation

M23 adds a tooling/authoring validation track for `ganglion project 1;` without changing Runtime SemanticVersion 0.4.

Validation requires:

- Project parsing to remain deterministic and separate from legacy Authoring v1/v2 routing;
- the Project Equipment section to preserve canonical EquipmentDefinitionVersion and NetworkVersion for equivalent Authoring v2 semantics;
- Project deployment bindings to resolve generated binding/neuron identities only from the compiled EquipmentProjection;
- Project analysis to compile through the existing M19 Analysis Source v1 / AnalysisPatternCompiler path;
- invalid Project input to fail before any generated file is written;
- repeated build of identical Project bytes/toolchain to produce byte-identical outputs;
- the committed Stocker Project to execute through the existing Virtual Vendor, Safety, LocalSession, and restart/reconciliation paths;
- M22 Seed to remain compatibility/test tooling rather than Project authority.

Cross-run determinism and performance characterization remain observational regression evidence; M23 does not change their runtime workloads or thresholds.


## M24 local web engineering validation

M24 adds a loopback-only engineering application surface above the completed M23 Project Document and M22 LocalCore contracts.

Validation requires:

- `Ganglion.WebApi` to bind only to loopback and expose no M24 LAN/WAN mode;
- static multi-page HTML/CSS/vanilla-JavaScript assets with no Node/npm build dependency;
- browser code to consume typed JSON only and never parse or serialize `.ganglion`;
- canonical Project serialization to remain deterministic and accepted by the existing M23 parser/builder;
- one server-owned ProjectSession with monotonic revision, explicit Dirty/Valid/BuildState, stale-write rejection, and atomic Save/Save As;
- coordinated working drafts to expose cross-section/compiler errors as diagnostics while Save/Build remain blocked until full M23 validation passes;
- M24 Build to reuse the existing `GanglionProjectGenerator` entirely in memory and never activate/deploy generated outputs;
- Live read/commands to pass only through `Ganglion.LocalCore` Client mode, with no direct LocalControl framing or Owner election;
- disconnected/stale/unknown/bad evidence states to remain explicit at the web boundary;
- mutating HTTP APIs to require JSON plus the current Project revision;
- Runtime SemanticVersion 0.4 and all existing Safety/recovery/checkpoint/log contracts to remain unchanged.

The existing cross-run determinism and performance workloads remain unchanged. Their M24 PR runs are regression evidence that the new application/presentation layer did not alter the execution substrate.

## M25 Procedure recovery closure validation

M25 completion extends the existing recovery evidence without defining a second recovery mechanism.

Validation requires:

- Procedure runtime checkpoints to preserve activated Procedure occurrence identity, current step, logical wait deadline, last OperationInvocationId, state, and terminal result;
- restore to validate Procedure checkpoint state against the exact active artifact before reconciliation can complete;
- recovery ambiguity to retain the restored Procedure step unchanged, enter fail-stop lifecycle state, and reject further Procedure progression;
- malformed or internally inconsistent Procedure checkpoint state to be rejected before reconciliation or external dispatch;
- a crash after Procedure Operation admission and external dispatch but before a newer durable receipt to replay the same deterministic ActionIntentId through DispatchOrRecover and never create a second external execution;
- checkpoints without Procedure state to retain frozen v1 recovery bytes and version compatibility;
- Runtime SemanticVersion 0.4, RecoveryContractVersion 1, RecoveryCheckpointFormatVersion 1, RuntimeSessionContractVersion 1, and immutable execution-log schema to remain unchanged.

Cross-run determinism and performance characterization remain observational regression gates. M25 adds no workload-dependent semantic behavior.

## M26 closure validation

M26 Capability Usage Profile closure reuses the existing independent Cross-run Determinism and Performance Characterization gates as preservation evidence for the unchanged execution stack.

The M26 profile itself is offline/read-only analysis. Its canonical report determinism is covered by M26 tests across path, comments, culture, source ordering, CLI discovery, and ProjectSession revisions. The dedicated determinism harness continues to validate LocalHost + Virtual Vendor execution evidence independently, while the performance harness remains observational and does not influence capability state, Runtime semantics, Safety, recovery, dispatch, or acceptance scoring.

The final M26 acceptance pull request intentionally includes this maintenance-validation update so both dedicated workflows execute against the final functional change set.
