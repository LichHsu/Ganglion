# M21 Acceptance — Equipment Semantic Slice

**Status:** Complete — M21-A through M21-AP accepted
**Owning design:** `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`

M21 is accepted only when all items below pass.

### Current implementation evidence

Implementation sequences 1-10 are complete:

- `Ganglion.Equipment` exists as a BCL-only project;
- typed Equipment Definition/Role/Observation/Condition/Operation/OperationInvocation identities exist;
- immutable Equipment subject/relation contracts exist;
- `OperationInvocationId.FromRootSpike` deterministically encodes `OperationId + root Spike.Sequence`;
- contract tests cover M21-A, M21-B, M21-E, M21-F, and the identity portion of M21-T;
- Authoring Language v2 parses the bounded Equipment-first Role/Observation/Condition/leaf Operation syntax while v1 remains compatible;
- Compiler 1.2.0 rejects v2 deterministically until Equipment compilation is implemented;
- v2 semantic binding validates duplicate subjects and unknown Role/Observation references;
- canonical Equipment subjects/relations are deterministically ordered;
- `EquipmentDefinitionVersion` is SHA-256 over canonical semantic content and ignores source path/whitespace/declaration order;
- Operation intent/resource/payload/priority are included in canonical semantics;
- `EquipmentProjection` now explicitly maps Role ownership, Observation ingress/evidence, Condition evidence, and Operation invocation/action bindings;
- Observation lowers to existing `BooleanSensoryBinding` three-way evidence without adding Runtime semantics;
- direct Condition reuses the Observation true/false/unknown evidence projection instead of creating hidden mutable state;
- leaf Operation lowers through invocation ingress -> zero-delay action source -> existing `ActionBinding`, preserving root-spike causality;
- declaration-order variants produce identical NetworkVersion and EquipmentProjection;
- Equipment-bearing `.gngc` artifacts use schema 3 and include EquipmentDefinition, EquipmentDefinitionVersion, and EquipmentProjection;
- schema 3 canonical serialize/deserialize is byte-identical and validates EquipmentDefinitionVersion plus ArtifactVersion;
- schema 2 remains the v1 compatibility format and never fabricates Equipment metadata;
- v1 canonical bytes/release baseline remain unchanged;
- Equipment semantic changes change ArtifactVersion while Runtime SemanticVersion remains `0.4`;
- Deployment compatibility now accepts schema 2/v1 and schema 3/v2 according to the artifact schema contract;
- deployment manifests record the artifact's actual compiled schema version instead of assuming schema 2;
- `ValidatedRuntimeArtifact` exposes defensive read-only EquipmentDefinition, EquipmentDefinitionVersion, and EquipmentProjection metadata for schema 3;
- schema 2 validated artifacts expose no fabricated Equipment metadata;
- `Ganglion.Runtime` remains free of any `Ganglion.Equipment` dependency;
- `SemanticInputKind.OperationInvocation` distinguishes admitted Operation requests while preserving the existing SemanticInput ingress contract;
- `GanglionRuntimeSession.SubmitOperation` validates the compiled Operation projection before Runtime mutation, builds the projected SemanticInput, submits through the existing RuntimeInputGateway path, and returns the admitted Runtime root Spike;
- `OperationInvocationAdmission` returns the deterministic `OperationInvocationId`, exact SemanticInput, and root Spike without adding a new persisted invocation store;
- `OperationInvocationId` is derived only from `OperationId + root Spike.Sequence`; caller `CorrelationSequence` remains contextual only;
- repeated invocations receive distinct identities, while equivalent replay/checkpoint restore reproduces the same next invocation identity;
- unknown Operations and schema-2 artifacts fail before Runtime mutation;
- Hosting exposes read-only `OperationInvocationCorrespondence` diagnostics without adding a second history store;
- `ExplainOperationInvocation` reconstructs Operation -> root Spike -> generated action Spike -> ActionIntent from validated projection plus retained Runtime causality;
- `ExplainActionIntent` deterministically maps an ActionIntent back to one owning Operation invocation and rejects missing/ambiguous roots instead of guessing;
- `GetOperationProjection` exposes the executable identities implementing a canonical Operation;
- shared `CorrelationSequence` values across distinct Operations do not affect causal attribution;
- correspondence reconstructs after checkpoint restore from existing snapshot/causal evidence;
- TransferCell-equivalent v2 Equipment source compiles and activates as schema 3 without hand-authored neuron/synapse topology;
- `GanglionControlSession.SubmitOperation` forwards Operation admission into its existing RuntimeSession so the vertical slice does not bypass Control;
- the representative Move Operation produces the expected ActionIntent and traverses existing arbitration + fresh Safety evaluation;
- Safety allow invokes the executor and records the ActionOutcome; Safety deny produces no executor invocation/outcome;
- equivalent runs reproduce OperationInvocationId, root Spike sequence, ActionIntentId, SafetyDecisionId, and ActionOutcome identity;
- generated execution identities can be mapped back to canonical Operation, Observation, and direct Condition subjects through read-only projection diagnostics;
- PR #25 CI run `35692930151` passed the representative vertical slice gate;
- final identity/regression gates explicitly verify M21-Z, M21-O, and M21-AP;
- final PR #25 CI run `35695603063` passed 387/387 tests plus all CLI/deployment smoke checks and the frozen v1.0.0 release-baseline smoke.

These results close M21. All M21-A through M21-AP acceptance items are satisfied; no M21 stop condition was triggered.

### Final acceptance audit — 2026-09-22

| Acceptance | Evidence |
| --- | --- |
| M21-A–D | Equipment dependency contract tests, Runtime dependency audit, Runtime SemanticVersion 0.4, single existing Runtime/Control/Safety execution path |
| M21-E–H | `EquipmentSemanticContractTests`, canonical semantic binding/hash tests |
| M21-I–L | Authoring v2 parser tests, deterministic compiler validation/lowering tests |
| M21-M–O | explicit `EquipmentProjection`, generated-identity reverse mapping, final path/comment/whitespace/order regression gate |
| M21-P–R | schema-3 canonical round-trip/integrity tests, schema-2 compatibility tests, artifact/version tests |
| M21-S–W | `EquipmentOperationAdmissionTests` including replay/checkpoint identity reproduction |
| M21-X–Z | live correspondence tests plus explicit OperationInvocation/ActionIntent/ActionExecution identity-distinction gate |
| M21-AA–AD | TransferCell Safety allow/deny acceptance plus unchanged M13/M16 recovery/checkpoint regression suite |
| M21-AE–AG | existing SemanticInput/Hardware quality authority tests, including M14 Unknown/Bad-quality explicit-evidence coverage |
| M21-AH–AJ | scope/dependency audit: no Procedure/Job/Alarm/Studio/Explorer/hardware expansion and no ExecutionLog schema reinterpretation |
| M21-AK–AM | `EquipmentVerticalSliceTests` |
| M21-AN–AP | CI `35695603063`: 387/387 tests, all CLI/deployment smoke checks, frozen v1.0.0 release baseline, explicit cross-run Equipment byte/identity determinism |

## Architecture boundary

- **M21-A** — `Ganglion.Equipment` exists as the canonical high-level Equipment semantic contract project and owns no Runtime, Safety, Hardware, Production, IPC, UI, or persistence behavior.
- **M21-B** — `Ganglion.Runtime` has no project/reference dependency on `Ganglion.Equipment`.
- **M21-C** — existing `Ganglion.Runtime.ReferenceRuntime` scheduler/neuron/spike semantics remain unchanged and Runtime SemanticVersion remains `0.4`.
- **M21-D** — no second Equipment/Procedure execution engine exists; all control behavior still executes through existing Network / Runtime / Control / Safety.

## Canonical Equipment semantics

- **M21-E** — canonical immutable identities exist for Equipment Definition, Role, Observation, Condition, Operation, and OperationInvocation.
- **M21-F** — canonical Equipment relations are explicit metadata and are not reconstructed from source path or generated topology.
- **M21-G** — identical Equipment semantics compiled from cosmetic/source-order variants produce identical EquipmentDefinitionVersion and canonical semantic projection.
- **M21-H** — a semantic Equipment change changes EquipmentDefinitionVersion.

## Authoring and lowering

- **M21-I** — one Authoring Language v2 Equipment source expresses Role, Observation, direct Condition, and leaf Operation without explicit neuron/synapse declarations for those Equipment concepts.
- **M21-J** — identical v2 input semantics lower deterministically to byte-identical canonical Equipment-bearing artifact bytes.
- **M21-K** — lowering uses only existing Network/SensoryBinding/ActionBinding/Circuit/Runtime semantics; no Runtime special case is introduced.
- **M21-L** — unsupported or ambiguous Equipment semantics fail compilation deterministically instead of being approximated.

## Projection

- **M21-M** — the artifact contains explicit Equipment semantic projection from Observation to sensory ingress, Condition to its supported executable/evidence projection, and Operation to invocation ingress plus ActionBinding.
- **M21-N** — generated execution evidence can be mapped back to the owning canonical Equipment subject without guessing from generated names/topology.
- **M21-O** — changing only source file path/span/comments/whitespace does not change EquipmentDefinitionVersion, NetworkVersion, or ArtifactVersion unless executable/semantic content changes.

## Artifact/version compatibility

- **M21-P** — Equipment-bearing artifacts use a new compiled artifact schema and pass canonical parse/serialize byte-identity validation.
- **M21-Q** — existing schema-2 legacy artifact handling is deterministic and remains supported according to the M21 migration rule; legacy artifacts expose no fabricated Equipment model.
- **M21-R** — Equipment semantic/projection changes affect ArtifactVersion as specified while Runtime SemanticVersion remains unchanged.

## Operation admission identity

- **M21-S** — invoking a known leaf Operation enters through the existing SemanticInput -> RuntimeInputGateway -> ReferenceRuntime path and never constructs/dispatches ActionIntent directly.
- **M21-T** — one accepted Operation request returns/records an OperationInvocationId derived deterministically from `OperationId + admitted root Spike.Sequence`.
- **M21-U** — `CorrelationSequence` is not used as OperationInvocationId and changing caller correlation context does not redefine the semantic invocation occurrence.
- **M21-V** — repeated invocations of the same Operation produce distinct deterministic OperationInvocationIds within one execution.
- **M21-W** — deterministic replay of the same admitted execution history reproduces the same OperationInvocation identities.

## Causal identity chain

- **M21-X** — for the representative leaf Operation, the system can deterministically establish `OperationInvocation -> root Spike -> generated Spike -> ActionIntent` using explicit projection plus retained causal evidence.
- **M21-Y** — ambiguous multiple-root attribution for an M21 leaf Operation is rejected/unsupported rather than assigned by proximity, correlation token, or generated name.
- **M21-Z** — existing ActionIntentId and ActionExecutionId remain distinct identities from OperationInvocationId.

## Safety/control/recovery

- **M21-AA** — every Operation-produced ActionIntent still traverses arbitration and a fresh Safety evaluation before dispatch.
- **M21-AB** — Safety denial produces no dispatch exactly as in existing control contracts.
- **M21-AC** — existing restart-safe dispatch/reconciliation behavior remains intact; M21 does not introduce implicit retry.
- **M21-AD** — snapshot/replay and existing recovery checkpoints remain byte/semantic compatible unless the owning SDD is explicitly revised before implementation.

## Observation/evidence boundary

- **M21-AE** — Observation enters through existing adapter/SemanticInput authority; M21 does not create a generic mutable Equipment.State authority.
- **M21-AF** — Unknown/Bad observation evidence is not silently converted to satisfied physical truth.
- **M21-AG** — ActionOutcome/Observation evidence is not promoted to E3 physical truth without an existing authoritative evidence contract.

## Deferred-scope audit

- **M21-AH** — no Procedure engine, Job/ProductParameterSet runtime state, Alarm engine, Studio/UI, Model Explorer, formal/AI attestation, or target-specific performance optimization is introduced.
- **M21-AI** — no real hardware/vendor dependency is added.
- **M21-AJ** — immutable execution-log schema v1 is not silently reinterpreted as complete RFC-001/RFC-006 evidence.

## Representative vertical slice

- **M21-AK** — a TransferCell-equivalent Equipment example compiles from v2 Equipment semantics to the existing executable substrate.
- **M21-AL** — one leaf Operation invocation in that example produces the expected ActionIntent, passes/denies through existing Safety as configured, and preserves deterministic identity across repeated equivalent runs.
- **M21-AM** — source-level diagnostic output can identify the Equipment Operation/Observation/Condition associated with relevant generated execution identities.

## Regression gate

- **M21-AN** — full M1-M20 regression suite remains green.
- **M21-AO** — frozen Ganglion v1.0.0 release matrix remains a historical compatibility baseline and is not rewritten to claim M21 formats were part of v1.0.0.
- **M21-AP** — cross-run determinism tests include the new Equipment semantic/artifact/invocation identities and are byte/identity stable.

## Exit criteria

M21 is complete only when M21-A through M21-AP pass and the implementation remains within `docs/SDD/28_EQUIPMENT_SEMANTIC_SLICE.md`.

Any discovered need for Procedure execution, Runtime-native Equipment semantics, CorrelationSequence overloading, Safety-boundary change, or unplanned checkpoint/log schema change blocks M21 until the specification is revised.