---
title: Ganglion NCS Documentation
description: Deterministic neuromorphic control system documentation
---

# Ganglion NCS Documentation / 線上文件

[繁體中文](#繁體中文文件) · [English](#english-documentation) · [GitHub Repository](../README.md)

> This directory is the documentation source of truth and is ready to be used as a GitHub Pages publishing source.  
> 此目錄同時是 repository 內文件來源，也可作為 GitHub Pages 的發布來源。
>
> Current lifecycle: **M0-M27 complete; M28 Product Activation Context active; maintenance-by-default outside M28; deployment/hardware paused**. See [SDD 35](SDD/35_PRODUCT_ACTIVATION_CONTEXT.md) and [M28 Acceptance](M28_ACCEPTANCE.md).

## System overview / 系統總覽

```mermaid
flowchart LR
    Source[Ganglion Authoring Source<br/>.ganglion] --> Compiler[Compiler]
    Compiler --> Artifact[Canonical Artifact<br/>.gngc]
    Artifact --> Deployment[Deployment Validation<br/>.gngm]
    Deployment --> Host[LocalHost / Production Host]
    Vendor[Vendor Adapter / Hardware] --> Host
    Host --> Runtime[Deterministic Runtime]
    Runtime --> Intent[ActionIntent]
    Intent --> Safety[Safety + Control]
    Safety --> Vendor
    Host --> Log[Immutable Execution Log<br/>.gnglog]
    Artifact --> Analysis[Analysis Compiler]
    PatternSource[Analysis Source<br/>.gnga] --> Analysis
    Analysis --> Pattern[Pattern Artifact<br/>.gngp]
    Log --> Verifier[Independent LogVerifier]
    Pattern --> Verifier
```

<a id="繁體中文文件"></a>

## 繁體中文文件

### 快速導覽

| 主題 | 文件 |
| --- | --- |
| 專案定位與快速開始 | [README](../README.md#繁體中文) |
| 系統架構 | [ARCHITECTURE](ARCHITECTURE.md) |
| Owner/Client process-placement 架構 | [PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE](PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md) |
| 架構／流程／狀態圖 | [DIAGRAMS](DIAGRAMS.md) |
| GitHub 文件／發布策略 | [DOCUMENTATION_STRATEGY](DOCUMENTATION_STRATEGY.md) |
| 執行語意 | [EXECUTION_SEMANTICS](EXECUTION_SEMANTICS.md) |
| 安全邊界 | [SAFETY_BOUNDARY](SAFETY_BOUNDARY.md) |
| Domain model | [DOMAIN_MODEL](DOMAIN_MODEL.md) |
| M21 Equipment semantic slice | [SDD 28](SDD/28_EQUIPMENT_SEMANTIC_SLICE.md) · [M21 Acceptance](M21_ACCEPTANCE.md) |
| M22 Equipment usability pilot | [SDD 29](SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md) · [M22 Acceptance](M22_ACCEPTANCE.md) · [Final Evidence](M22_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M23 Equipment Project Document v1 | [SDD 30](SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md) · [M23 Acceptance](M23_ACCEPTANCE.md) · [Final Evidence](M23_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M24 Local Web Engineering Surface | [SDD 31](SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md) · [M24 Acceptance](M24_ACCEPTANCE.md) · [Final Evidence](M24_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M25 Procedure Semantic Slice | [SDD 32](SDD/32_PROCEDURE_SEMANTIC_SLICE.md) · [M25 Acceptance](M25_ACCEPTANCE.md) · [Final Evidence](M25_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M26 Capability Usage Profile | [SDD 33](SDD/33_CAPABILITY_USAGE_PROFILE.md) · [M26 Acceptance](M26_ACCEPTANCE.md) · [Final Evidence](M26_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M27 Design–Execution Evidence Reconciliation | [SDD 34](SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md) · [M27 Acceptance](M27_ACCEPTANCE.md) · [Final Evidence](M27_FINAL_ACCEPTANCE_EVIDENCE.md) · [ADR-033](ADR/ADR-033-design-execution-evidence-reconciliation.md) · [Research](M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md) · [Review](M27_OVERENGINEERING_REVIEW.md) |
| System Design Description | [SDD Index](SDD/README.md) |
| 測試策略 | [TESTING](TESTING.md) |
| Roadmap | [ROADMAP](ROADMAP.md) |
| 專案生命週期 | [PROJECT_LIFECYCLE](PROJECT_LIFECYCLE.md) |
| ADR | [ADR Index](ADR/README.md) |

### 功能層級

```mermaid
flowchart TB
    EQ[Equipment Semantics]
    A[Authoring + Compiler]
    B[Artifact + Deployment Integrity]
    C[Hosting + Runtime]
    D[Control + Safety]
    E[Recovery + Hardware]
    F[Production + Vendor Adapter]
    G[Immutable Log]
    H[Offline Analysis + LogVerifier]

    EQ --> A --> B --> C --> D --> E --> F
    F --> G --> H
```

Ganglion 的文件採 **specification-first** 原則。若文件之間發生衝突，請依照 [Specification Governance](SDD/00_SPECIFICATION_GOVERNANCE.md) 的 precedence 規則處理。

### M19 驗證分離

M19 的核心不是把 verifier 加進 runtime，而是維持執行端與驗證端的黑箱隔離：

```mermaid
flowchart LR
    A[target.gngc] --> B[NCS / LocalHost]
    B --> C[immutable .gnglog]

    A --> D[Ganglion.Analysis]
    E[target.gnga] --> D
    D --> F[self-contained .gngp]

    C --> G[Ganglion.LogVerifier]
    F --> G
    G --> H[Integrity]
    G --> I[Generic Conformance]
    G --> J[Pattern Conformance]
```

<a id="english-documentation"></a>

## English documentation

### Quick navigation

| Topic | Document |
| --- | --- |
| Project overview and quick start | [README](../README.md#english) |
| System architecture | [ARCHITECTURE](ARCHITECTURE.md) |
| Owner/Client process-placement architecture | [PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE](PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md) |
| Architecture / flow / state diagrams | [DIAGRAMS](DIAGRAMS.md) |
| GitHub documentation / publishing strategy | [DOCUMENTATION_STRATEGY](DOCUMENTATION_STRATEGY.md) |
| Execution semantics | [EXECUTION_SEMANTICS](EXECUTION_SEMANTICS.md) |
| Safety boundary | [SAFETY_BOUNDARY](SAFETY_BOUNDARY.md) |
| Domain model | [DOMAIN_MODEL](DOMAIN_MODEL.md) |
| M21 Equipment semantic slice | [SDD 28](SDD/28_EQUIPMENT_SEMANTIC_SLICE.md) · [M21 Acceptance](M21_ACCEPTANCE.md) |
| M22 Equipment usability pilot | [SDD 29](SDD/29_EQUIPMENT_USABILITY_AND_OPERATOR_PILOT.md) · [M22 Acceptance](M22_ACCEPTANCE.md) |
| M23 Equipment Project Document v1 | [SDD 30](SDD/30_EQUIPMENT_PROJECT_DOCUMENT.md) · [M23 Acceptance](M23_ACCEPTANCE.md) |
| M24 Local Web Engineering Surface | [SDD 31](SDD/31_LOCAL_WEB_ENGINEERING_SURFACE.md) · [M24 Acceptance](M24_ACCEPTANCE.md) · [Final Evidence](M24_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M25 Procedure Semantic Slice | [SDD 32](SDD/32_PROCEDURE_SEMANTIC_SLICE.md) · [M25 Acceptance](M25_ACCEPTANCE.md) · [Final Evidence](M25_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M26 Capability Usage Profile | [SDD 33](SDD/33_CAPABILITY_USAGE_PROFILE.md) · [M26 Acceptance](M26_ACCEPTANCE.md) · [Final Evidence](M26_FINAL_ACCEPTANCE_EVIDENCE.md) |
| M27 Design–Execution Evidence Reconciliation | [SDD 34](SDD/34_DESIGN_EXECUTION_EVIDENCE_RECONCILIATION.md) · [M27 Acceptance](M27_ACCEPTANCE.md) · [Final Evidence](M27_FINAL_ACCEPTANCE_EVIDENCE.md) · [ADR-033](ADR/ADR-033-design-execution-evidence-reconciliation.md) · [Research](M27_CANDIDATE_DESIGN_EXECUTION_EVIDENCE.md) · [Review](M27_OVERENGINEERING_REVIEW.md) |
| System Design Description | [SDD Index](SDD/README.md) |
| Testing strategy | [TESTING](TESTING.md) |
| Roadmap | [ROADMAP](ROADMAP.md) |
| Project lifecycle | [PROJECT_LIFECYCLE](PROJECT_LIFECYCLE.md) |
| ADRs | [ADR Index](ADR/README.md) |

Ganglion documentation is **specification-first**. When two documents conflict, follow the precedence rules defined in [Specification Governance](SDD/00_SPECIFICATION_GOVERNANCE.md).

## Documentation publishing model

The recommended documentation model is:

```text
Repository Markdown + Mermaid
          |
          +--> GitHub repository browsing
          |
          +--> GitHub Pages presentation layer
```

The Markdown files remain the source of truth. GitHub Pages should only render and navigate them; it should not become a separate documentation source that can drift from the repository.
