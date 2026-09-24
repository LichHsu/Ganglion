# M22 Final Acceptance Evidence

**Status:** PASS — M22-A through M22-BJ satisfied  
**Milestone:** M22 Equipment Usability and Operator Pilot  
**Closure date:** 2026-09-23  
**Owning contract:** `docs/M22_ACCEPTANCE.md`  
**Owning design:** `docs/SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md`  
**Final regression:** PR #50 — CI run `35828582078`: 439/439 tests PASS and all standard smoke gates PASS; Cross-run Determinism `35828582138`: PASS; Performance Characterization `35828582093`: PASS

This file is the final evidence index for M22 Sequence 13. It does not create new requirements; it maps the accepted M22 contract to committed implementation/test/document evidence.

## Documentation / scope gate

- **M22-A — PASS.** SDD 29 and M22 Acceptance were committed in documentation PR #27 before implementation PR #28 began.
- **M22-B — PASS.** Sequences 1-12 remained within CLI/tooling/LocalControl/LocalCore/Virtual Vendor/operator UI integration; the final regression preserves Runtime SemanticVersion 0.4, Safety authority, recovery behavior, frozen v1 baseline, artifact compatibility, checkpoint semantics, and ExecutionLog schema v1.
- **M22-C — PASS.** ROADMAP / PROJECT_LIFECYCLE / handoff carried M22 as the sole promoted slice during implementation and Sequence 13 returns the repository to maintenance-by-default with no next milestone promoted.

## CLI completion

- **M22-D — PASS.** `M22CliRoutingTests.M22D_CliCompileRoutesAuthoringV2ToSchema3` and `M22D_CliVerifyAcceptsAuthoringV2`; PR #28 / CI `35708382065`.
- **M22-E — PASS.** `M22E_RoutedV1PreservesLegacyArtifactBytes`; frozen release-baseline smoke remains green.
- **M22-F — PASS.** `M22F_MixedAuthoringVersionsFailWithoutArtifactOutput` and `M22F_UnsupportedLanguageVersionFailsDeterministically`.
- **M22-G — PASS.** CLI routes through compiler-owned `GanglionCompiler.CompileByAuthoringVersion`; no parser/binder/lowering implementation was duplicated in `Ganglion.Cli`.

## Local Operation control

- **M22-H — PASS.** LocalControl v2 M22 Equipment commands are `operation`, `describe`, and `set-observation`; `M22H_V1RequestsRemainSupportedAndCannotInvokeM22OnlyEquipmentCommands` locks v1 compatibility. Final CI `35828582078`.
- **M22-I — PASS.** `M22I_GanglionCtlOperationUsesV2Contract`, `M22AP_OperatorClientSelectionUsesSameLocalCoreOperationContract`, and `M22AU_OperatorAndGanglionCtlProduceEquivalentOperationAdmission`.
- **M22-J — PASS.** `M22I_J_K_V2OperationPersistsBeforeRunAndRemainsSafetyGated` verifies admission through LocalHost -> Production -> lifecycle Control -> M21 SubmitOperation; no IPC/UI ActionIntent construction.
- **M22-K — PASS.** Same test verifies durability before run; `M22K_UnknownOperationFailsBeforeCheckpointOrDispatch` verifies fail-closed rejection.
- **M22-L — PASS.** Sequence 2 acceptance logs OperationInvocation through existing `SemanticInputAccepted`; no new ExecutionLog record type was introduced. PR #29 / CI `35709900021`.

## Equipment Pilot Seed v1

- **M22-M — PASS.** `M22M_CliSeedEmitsDeterministicSeedV1Template`; invalid equipment output is also covered.
- **M22-N — PASS.** `M22N_SeedRejectsUnknownProperties` and `M22N_SeedRejectsUnsupportedValues`.
- **M22-O — PASS.** `M22O_SeedRequiresCanonicalEquipmentSubjectIds`.
- **M22-P — PASS.** `M22P_EquivalentSeedOrderingSerializesIdentically` plus generator equivalence tests.
- **M22-Q — PASS.** `M22Q_InvalidSeedProducesNoGeneratedFiles`.
- **M22-R — PASS.** Seed model remains in tooling (`Ganglion.Cli`) and is not referenced/loaded by Runtime/Hosting/Control/Safety/Production/LogVerifier.
- **M22-S — PASS.** Seed analysis content emits the existing M19 Analysis Source v1 contract; Sequence 8 compiles it using `Ganglion.Analysis` with no second analysis DSL. PR #40 / CI `35810080297`.

## Deterministic project generation

- **M22-T — PASS.** `M22T_GenerateCommandProducesByteIdenticalProject`.
- **M22-U — PASS.** `M22U_GeneratorEmitsRequiredProjectFiles`.
- **M22-V — PASS.** `M22V_LocalHostBindingsComeFromCompiledProjection`.
- **M22-W — PASS.** `M22W_GeneratedArtifactManifestAndLocalHostConfigLoad`.
- **M22-X — PASS.** `M22X_ToolingConfigurationDoesNotChangeArtifactIdentity`.
- **M22-Y — PASS.** `M22Y_SeedNeverRequiresGeneratedNeuronOrBindingIds`.
- Sequence 5 implementation: PR #33 / CI `35803275909`.

## Stocker pilot

- **M22-Z — PASS.** `M22Z_CommittedSeedRepresentsThreeAxisThreeFaceEightByFourStocker`.
- **M22-AA — PASS.** `M22AA_GeneratedStockerStartsWithVirtualVendorOnly` and `M22AA_GeneratedStockerConfigUsesCompiledProjectionBindings`.
- **M22-AB — PASS.** `M22AB_AC_AllowedStockerObservationConditionAndOperationUseExistingPaths`.
- **M22-AC — PASS.** Allowed path above plus `M22AC_DeniedStockerOperationCannotDispatch`.
- **M22-AD — PASS.** `M22AD_RestartRecoveryPreservesExecutionIdentityWithoutDuplicateDispatch`.
- Sequence 6 implementation: PR #36 / CI `35807125249`.

## Unit / integration / determinism

- **M22-AE — PASS.** Deterministic unit coverage exists across CLI, seed, generator, LocalControl, LocalCore, read model, Operator, and gap closure suites.
- **M22-AF — PASS.** `M22AE_AF_AG_GeneratedStockerOwnerAndClientPlacementsProduceIdenticalEvidence` and `M22AF_AG_ClientReconnectDoesNotChangeGeneratedStockerAuthorityOrEvidence`; logical time only.
- **M22-AG — PASS.** Same placement tests plus `M22AU_RepeatedOperatorPilotProducesIdenticalSemanticAndEvidenceBoundaries` verify byte/identity equivalence.
- **M22-AH — PASS.** Final PR #50 CI run `35828582078`: 439/439 tests, zero failed/skipped, all standard smoke gates PASS.
- Sequence 7 implementation: PR #38 / CI `35808494857`.

## Ganglion self-analysis

- **M22-AI — PASS.** `M22AI_AJ_AK_StockerProducesFrozenLogThenCompilesAndVerifiesOffline` produces ordinary immutable log before verifier participation.
- **M22-AJ — PASS.** Same test compiles generated `.gnga` independently against the exact generated `.gngc`.
- **M22-AK — PASS.** Same test plus `M22AK_StockerAnalysisRulesProduceDeterministicFindingWhenDispatchIsMissing`.
- **M22-AL — PASS.** `M22AL_LocalHostAndExecutionAssembliesRemainBlindToAnalysisArtifacts`.
- Sequence 8 implementation: PR #40 / CI `35810080297`.

## Equipment read model / UI

- **M22-AM — PASS.** Generator/read-model/descriptor tests: `M22AM_AR_OwnerDescribeProjectsCanonicalEquipmentAndAcceptedEvidence`, `M22AM_DescribeWirePayloadIsCanonicalReadOnlyAndContainsNoGeneratedIds`, and descriptor parser coverage.
- **M22-AN — PASS.** `M22AN_AO_OperatorRequiresExactArtifactAndReferencesOnlyLocalCore` and `M22AN_BH_ClientDescribeExposesFreshStaleAndDisconnectedStatesExplicitly`.
- **M22-AO — PASS.** Operator assembly reference assertion proves direct application dependency is `Ganglion.LocalCore`, not Runtime/Hosting/Control/Safety/Hardware/Production.
- **M22-AP — PASS.** `M22AP_OperatorClientSelectionUsesSameLocalCoreOperationContract` and M22-AU command-equivalence coverage.
- **M22-AQ — PASS.** `M22AQ_AR_SafetyDenialAndUnknownStaleEvidenceRemainVisibleWithoutBypass` plus `M22Gap003_SafetyDenialIsExplicitOperatorResultWithoutDispatch`.
- **M22-AR — PASS.** Owner/Client read-model and Operator tests explicitly cover Unknown/Unavailable/Historical/Stale/Disconnected.
- **M22-AS — PASS.** Operator remains local terminal UI over LocalCore/local named pipe; no remote management transport added.
- **M22-AT — PASS.** `M22AS_AT_OperatorExecutableSupportsClientAndCompactOwnerWithoutRawIds`; Sequence 12 adds canonical signal/outcome/reconcile controls without typed raw generated IDs.
- Sequences 9-10: PR #42 / CI `35813554860`; PR #44 / CI `35819839966`.

## UI validation / gap discovery

- **M22-AU — PASS.** `M22OperatorValidationTests` validates UI/CLI equivalence, metadata rendering, deterministic repeated pilot evidence, and unavailable-state handling without wall-clock assertions.
- **M22-AV — PASS.** `docs/M22_MANUAL_PILOT_CHECKLIST.md` records the executed software-only pilot and Sequence 12 revalidation.
- **M22-AW — PASS.** `docs/M22_PILOT_GAP_REPORT.md` classifies every discovered gap before response: one U, three I.
- **M22-AX — PASS.** No S-class gap was found; the stop rule remained explicit and no semantic implementation was performed.
- **M22-AY — PASS.** No H-class gap was promoted; hardware/deployment scope remains paused.
- Sequences 11-12: PR #46 / CI `35820886746`; PR #48 / CI `35824978892`.

## Scope exclusions

- **M22-AZ — PASS.** No Procedure/Job/Alarm/Studio/Explorer engine/state was added. The bounded local Operator is presentation/control over existing leaf Equipment semantics only.
- **M22-BA — PASS.** Pilot uses the existing deterministic Virtual Vendor; no real vendor/HIL, target optimization, remote deployment/management, or Runtime-native Equipment interpreter was added.
- **M22-BB — PASS.** Runtime SemanticVersion remains `0.4`; release-baseline smoke passes; legacy schema-2, M21 schema-3, snapshot/checkpoint, and ExecutionLog schema v1 compatibility remain green in the full regression suite.

## Owner / Client placement

- **M22-BC — PASS.** `Ganglion.LocalCore` is the single application-facing placement facade; `M22BC_BD_BE_BJ_LocalCoreUsesExplicitOwnerClientRoles`.
- **M22-BD — PASS.** Explicit Owner hosts the existing execution path and local server; no second execution engine.
- **M22-BE — PASS.** Explicit Client is a proxy/facade with no writable local execution state.
- **M22-BF — PASS.** `M22BF_BH_BI_OwnerAndClientPlacementsAreEquivalent` and generated Stocker placement determinism tests.
- **M22-BG — PASS.** `ganglionctl` references/uses `Ganglion.LocalCore` Client mode; command-equivalence tests cover its Operation path.
- **M22-BH — PASS.** Client restart/reconnect and Fresh/Stale/Disconnected read-model tests preserve authoritative state.
- **M22-BI — PASS.** Placement determinism tests prove pipe/process/startup metadata does not alter checkpoint/log/semantic identities.
- **M22-BJ — PASS.** `GanglionLocalCoreMode` exposes exactly Owner/Client; tests assert no Auto/Transfer/Failover application surface.
- Sequence 3 implementation: PR #30, CI `35724956306`; Cross-run Determinism `35724956288`; Performance Characterization `35724956300`.

## Final disposition

M22-A through M22-BJ are PASS.

M22 closes without:

- a Runtime semantic-version change;
- a Safety-authority change;
- a recovery-authority change;
- a new artifact/checkpoint/log schema;
- a real-hardware/HIL claim;
- an automatically promoted M23.

Repository posture after closure is maintenance-by-default. Any future promoted milestone requires its own owning SDD and acceptance contract.
