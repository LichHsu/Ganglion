# Ganglion System Design Description

**Baseline:** SDD v1.0  
**Status:** Ganglion v1.0.0 system baseline for M1-M16  
**Audience:** maintainers, reviewers, and AI coding agents

This directory is the system-level design map. It does not duplicate the normative execution and safety rules already defined elsewhere; it tells contributors where each rule lives, which document owns each concern, and which design boundaries future milestones must preserve.

## Reading order

1. `00_SPECIFICATION_GOVERNANCE.md`
2. `01_SYSTEM_SCOPE.md`
3. `02_SYSTEM_ARCHITECTURE.md`
4. `03_EXECUTION_MODEL.md`
5. `04_DOMAIN_AND_DATA_MODEL.md`
6. `05_SAFETY_MODEL.md`
7. `06_STATE_RECOVERY_AND_OBSERVABILITY.md`
8. `07_EXTERNAL_BOUNDARIES.md`
9. `08_AUTHORING_AND_COMPILATION.md`
10. `09_VERSIONING_AND_COMPATIBILITY.md`
11. `10_VERIFICATION_AND_ACCEPTANCE.md`
12. `11_PROJECT_STRUCTURE.md`
13. `12_DEVELOPMENT_WORKFLOW.md`
14. `13_ADVANCED_NEURAL_SEMANTICS.md`
15. `14_STATIC_VERIFICATION.md`
16. `15_BUILD_AND_DEPLOYMENT_TOOLING.md`
17. `16_DEPLOYMENT_INTEGRITY_AND_COMPATIBILITY.md`
18. `17_RUNTIME_SESSION_AND_LOCAL_ACTIVATION.md`
19. `18_SAFETY_GATED_CONTROL_COMPOSITION.md`
20. `19_ASYNCHRONOUS_ACTION_LIFECYCLE.md`
21. `20_EXECUTION_RECONCILIATION_AND_RESTART_RECOVERY.md`
22. `21_HARDWARE_INTEGRATION_BOUNDARY.md`
23. `22_PRODUCTION_HOST_KERNEL.md`
24. `23_PRODUCTION_HARDENING_AND_V1_RELEASE.md`
25. `24_PLUGGABLE_VENDOR_AND_VIRTUAL_VENDOR.md`
26. `25_LOCAL_EXECUTABLE_AND_IMMUTABLE_LOG.md`
27. `26_INDEPENDENT_ANALYSIS_PATTERN_AND_STATIC_LOG_VERIFICATION.md`
28. `27_LOCAL_NAMED_PIPE_CONTROL.md`
29. `28_EQUIPMENT_SEMANTIC_SLICE.md`
30. `29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md`
31. `30_EQUIPMENT_PROJECT_DOCUMENT.md`
32. `31_LOCAL_WEB_ENGINEERING_SURFACE.md`
33. `32_PROCEDURE_SEMANTIC_SLICE.md`
34. `33_CAPABILITY_USAGE_PROFILE.md`
35. `34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`

## Canonical normative documents

The following existing documents remain canonical and are referenced by the SDD instead of being copied:

- `../EXECUTION_SEMANTICS.md` — runtime semantics.
- `../SAFETY_BOUNDARY.md` — neural/safety separation.
- `../DOMAIN_MODEL.md` — semantic vocabulary and conceptual contracts.
- `../TESTING.md` — verification strategy.
- `../ROADMAP.md` — milestone order and status.

## Baseline rule

M1-M16 are as-built and define the Ganglion v1.0.0 baseline. M17-M27 are completed post-v1 extensions; no later feature milestone is currently promoted.

M21 adds the Equipment semantic layer above the existing Runtime substrate. Runtime SemanticVersion 0.4, Safety authority, and the existing Control/recovery chain remain unchanged.

M22-M27 are complete. M25 is owned by `32_PROCEDURE_SEMANTIC_SLICE.md`, `../M25_ACCEPTANCE.md`, and `../M25_FINAL_ACCEPTANCE_EVIDENCE.md`. M26 Capability Usage Profile is owned by `33_CAPABILITY_USAGE_PROFILE.md`, `../M26_ACCEPTANCE.md`, and `../M26_FINAL_ACCEPTANCE_EVIDENCE.md`. M27 Design–Execution Evidence Reconciliation is complete under `34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md`, `../M27_ACCEPTANCE.md`, and `../M27_FINAL_ACCEPTANCE_EVIDENCE.md`; Runtime SemanticVersion 0.4, ExecutionLog schema 1, and existing Safety/recovery authority remain unchanged.