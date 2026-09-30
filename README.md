# Ganglion NCS

[繁體中文](#繁體中文) · [English](#english) · [Documentation / 文件](docs/index.md)

![CI](https://github.com/LichHsu/Ganglion/actions/workflows/ci.yml/badge.svg)

Ganglion is a deterministic neuromorphic control system for event-driven industrial automation.  
Ganglion 是面向事件驅動工業自動化的確定性神經形態控制系統。

## Architecture at a glance / 架構總覽

```mermaid
flowchart LR
    A[Authoring DSL<br/>控制定義] --> B[Compiler<br/>編譯器]
    B --> C[Canonical Artifact .gngc<br/>標準化部署產物]
    C --> D[Deployment Validation<br/>部署完整性驗證]
    D --> E[Runtime / Hosting<br/>確定性執行]
    H[Vendor / Hardware Input<br/>設備與感測輸入] --> E
    E --> F[ActionIntent<br/>動作意圖]
    F --> G[Safety + Control<br/>安全與控制]
    G --> H
    E --> I[Immutable Execution Log<br/>不可變執行紀錄]
    I --> J[Offline LogVerifier<br/>離線驗證器]
    K[Analysis Pattern .gngp<br/>分析規則] --> J
```

---

<a id="繁體中文"></a>

# 繁體中文

## 專案定位

Ganglion 的執行模型建立在 **spike、neuron、synapse、logical time 與 deterministic temporal scheduling** 之上。

神經運算可以產生 `ActionIntent`，但不能直接操作實體設備。所有實體動作都必須通過獨立、確定性且 fail-closed 的安全邊界，再交由外部執行器或 vendor adapter 處理。

Ganglion 的核心設計目標：

- 相同輸入與相同初始狀態必須得到可重現的執行結果。
- 執行語意不依賴 wall-clock、thread scheduling、random GUID 或不穩定 iteration order。
- 神經運算與硬安全授權分離。
- 部署產物、checkpoint、execution log 與 verifier artifact 具有明確版本與完整性邊界。
- 執行端與 M19 離線驗證器彼此黑箱隔離。

## 生命週期狀態

Ganglion 已完成 **M0–M24** 開發生命週期。

- **M1–M16**：凍結的 Ganglion **v1.0.0 compatibility baseline**。
- **M17**：replaceable vendor adapter + Virtual Vendor。
- **M18**：local executable + immutable execution log。
- **M19**：self-contained analysis pattern + independent offline LogVerifier。
- **M20**：LocalHost process separation + named-pipe local control + `ganglionctl`。
- **M21**：Equipment-first Authoring v2、canonical Equipment semantics、deterministic lowering/projection、schema-3 artifact 與 leaf Operation admission。
- **M22**：deterministic Equipment seed/project generation、LocalCore Owner/Client placement、Virtual Vendor stocker pilot、offline self-analysis、metadata-driven local Operator 與完整 usability/E2E gap closure。
- **M23**：單一 `.ganglion` Equipment Project Document、deployment/analysis 內嵌設定與 deterministic project-build。
- **M24**：loopback-only `Ganglion.WebApi`、multi-page HTML、ProjectSession、typed Project/Build API 與 LocalCore-backed Live surface。

M0–M27 已完成；**M28 Product Activation Context 是目前唯一 active 的 promoted feature milestone**，範圍由 [SDD 35](docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md) 與 [M28 Acceptance](docs/M28_ACCEPTANCE.md) 定義。M28 範圍以外維持 maintenance-by-default；deployment/hardware 工作仍暫停。

詳見 [Project Lifecycle](docs/PROJECT_LIFECYCLE.md)。

## 核心功能

| 領域 | 功能 |
| --- | --- |
| Runtime | Logical time、deterministic scheduler、same-time batching、zero-delay microsteps、snapshot/replay |
| Neural semantics | Accumulator、LeakyAccumulator、Timeout、Latch、temporal circuits |
| Equipment semantics | Canonical Equipment Definition / Role / Observation / Condition / leaf Operation、typed identities、semantic projection |
| Authoring | Ganglion Authoring Language v1 low-level substrate + v2 Equipment-first surface + Project Document v1、deterministic lexer/parser、source diagnostics |
| Compiler | Stable symbolic IDs、canonical `.gngc`、schema-2 legacy + schema-3 Equipment artifacts、content-addressed versions、static verification |
| Deployment | Artifact integrity、SHA-256 identity、`.gngm` manifest、compatibility validation |
| Hosting / Control | Runtime session、ActionIntent projection、arbitration、Safety Kernel、async action lifecycle |
| Recovery | Checkpoint、reconciliation、idempotent dispatch/recover、restart-safe execution lifecycle |
| Hardware | Vendor-neutral hardware boundary、generation/snapshot/sequence ingress |
| Vendors | `IVendorAdapter` abstraction、built-in deterministic Virtual Vendor |
| Production | Headless production host、durability fence、resource limits、graceful stop |
| Observability | Trace、causal explanation、immutable hash-chained execution log |
| Analysis | `.gnga -> .gngp` offline analysis pattern compilation |
| Verification | Independent frozen-log verification：integrity、generic conformance、NCS-specific rules |

## M19 離線驗證模型

```mermaid
flowchart TB
    GNGC[target.gngc]
    NCS[Normal NCS / LocalHost Execution]
    LOG[immutable execution.gnglog]
    GNGA[target.gnga]
    ANALYSIS[Ganglion.Analysis]
    GNGP[target.gngp]
    VERIFIER[Ganglion.LogVerifier]
    RESULT[Integrity + Generic + Pattern<br/>PASS / FAIL]

    GNGC --> NCS
    NCS --> LOG
    GNGC --> ANALYSIS
    GNGA --> ANALYSIS
    ANALYSIS --> GNGP
    LOG --> VERIFIER
    GNGP --> VERIFIER
    VERIFIER --> RESULT
```

執行期間 NCS / LocalHost **不會收到 `.gngp` 或 verifier 設定**。  
LogVerifier 僅在執行完成後讀取 frozen log 與 `.gngp`，也不會啟動 Runtime、Control、Safety、Hardware 或 Vendor 執行路徑。

## 建置與測試

需求：**.NET 10 SDK**

```bash
dotnet test Ganglion.slnx
```

M22 final regression CI（2026-09-23）包含：

- 439 automated tests
- CLI compile smoke
- CLI verify smoke
- deployment manifest smoke
- deployment validation smoke
- v1 release baseline smoke

## CLI 快速開始

編譯 canonical deployment artifact：

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  compile examples/TransferCell.ganglion \
  --strict \
  --output TransferCell.gngc
```

驗證 source：

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  verify examples/TransferCell.ganglion \
  --strict \
  --format json
```

產生與驗證 deployment manifest：

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  manifest TransferCell.gngc \
  --output TransferCell.gngm

dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  validate TransferCell.gngc \
  --manifest TransferCell.gngm \
  --format json
```

建置單一 Equipment Project Document：

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  project-build examples/M23/Stocker.dev.ganglion \
  --output-dir ./out
```

啟動本機 Web Engineering Surface：

```bash
dotnet run --project src/Ganglion.WebApi/Ganglion.WebApi.csproj -- \
  --project examples/M23/Stocker.dev.ganglion
```

預設只監聽 `http://127.0.0.1:5080`。

顯示版本矩陣：

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- version
```

## M19 Analysis / LogVerifier

編譯 verifier-side analysis pattern：

```bash
dotnet run --project src/Ganglion.Analysis/Ganglion.Analysis.csproj -- \
  compile target.gnga \
  --artifact target.gngc \
  --output target.gngp \
  --format json
```

驗證 frozen execution evidence：

```bash
dotnet run --project src/Ganglion.LogVerifier/Ganglion.LogVerifier.csproj -- \
  verify execution.gnglog \
  --pattern target.gngp \
  --format json
```

## 文件入口

建議閱讀順序：

1. [文件首頁](docs/index.md)
2. [系統架構](docs/ARCHITECTURE.md)
3. [圖表總覽](docs/DIAGRAMS.md)
4. [GitHub 文件策略](docs/DOCUMENTATION_STRATEGY.md)
5. [Execution Semantics](docs/EXECUTION_SEMANTICS.md)
6. [Safety Boundary](docs/SAFETY_BOUNDARY.md)
7. [System Design Description](docs/SDD/README.md)
8. [Roadmap](docs/ROADMAP.md)
9. [Project Lifecycle](docs/PROJECT_LIFECYCLE.md)

## v1.0.0 相容性基線

M1–M16 定義 Ganglion v1.0.0：

- CLI: `1.1.0`
- Runtime SemanticVersion: `0.4`
- Snapshot format: `2`
- Compiler: `1.2.0`
- Compiled artifact schema: `2`
- Authoring Language: `1`
- Standard Library: `1`
- Deployment Manifest schema: `1`
- Runtime Session contract: `1`
- Control Session contract: `1`
- Action Lifecycle contract: `1`
- Recovery contract: `1`
- Recovery Checkpoint format: `1`
- Hardware Integration contract: `1`
- Production Host contract: `1`

v1.0.0 不宣稱一般用途作業系統上的 hard real-time guarantee、functional-safety certification，也不內建實際 PLC / robot / drive vendor driver。

---

<a id="english"></a>

# English

## Project purpose

Ganglion is a **deterministic neuromorphic control system for event-driven industrial automation**.

Its execution model is built around **spikes, neurons, synapses, logical time, and deterministic temporal scheduling**.

Neural computation may produce an `ActionIntent`, but it never directly operates physical hardware. Every physical action must cross a separate deterministic, fail-closed safety boundary before it reaches an executor or vendor adapter.

Core design goals:

- Identical inputs and initial state produce reproducible execution behavior.
- Semantic execution does not depend on wall-clock time, thread scheduling, random GUIDs, or unstable iteration order.
- Neural computation and hard safety authorization remain separate.
- Deployment artifacts, checkpoints, execution logs, and verifier artifacts have explicit version and integrity boundaries.
- Runtime execution and M19 offline verification remain mutual black boxes.

## Lifecycle status

Ganglion has completed its **M0-M24** implementation lifecycle.

- **M1-M16**: frozen Ganglion **v1.0.0 compatibility baseline**.
- **M17**: replaceable vendor adapter + Virtual Vendor.
- **M18**: local executable + immutable execution log.
- **M19**: self-contained analysis pattern + independent offline LogVerifier.
- **M20**: LocalHost process separation + named-pipe local control + `ganglionctl`.
- **M21**: Equipment-first Authoring v2, canonical Equipment semantics, deterministic lowering/projection, schema-3 artifacts, and leaf Operation admission.
- **M22**: deterministic Equipment seed/project generation, LocalCore Owner/Client placement, Virtual Vendor stocker pilot, offline self-analysis, metadata-driven local Operator, and closed usability/E2E pilot gaps.
- **M23**: single-file `.ganglion` Equipment Project Document with embedded deployment/analysis configuration and deterministic project build.
- **M24**: loopback-only `Ganglion.WebApi`, multi-page HTML, ProjectSession, typed Project/Build APIs, and a LocalCore-backed Live surface.

M0–M27 are complete. **M28 Product Activation Context is the only currently active promoted feature milestone**, governed by [SDD 35](docs/SDD/35_PRODUCT_ACTIVATION_CONTEXT.md) and [M28 Acceptance](docs/M28_ACCEPTANCE.md). Outside bounded M28 scope, the repository remains maintenance-by-default; deployment/hardware work remains paused.

See [Project Lifecycle](docs/PROJECT_LIFECYCLE.md).

## Core capabilities

| Area | Capability |
| --- | --- |
| Runtime | Logical time, deterministic scheduler, same-time batching, zero-delay microsteps, snapshot/replay |
| Neural semantics | Accumulator, LeakyAccumulator, Timeout, Latch, temporal circuits |
| Equipment semantics | Canonical Equipment Definition / Role / Observation / Condition / leaf Operation, typed identities, semantic projection |
| Authoring | Ganglion Authoring Language v1 low-level substrate + v2 Equipment-first surface + Project Document v1, deterministic lexer/parser, source diagnostics |
| Compiler | Stable symbolic IDs, canonical `.gngc`, schema-2 legacy + schema-3 Equipment artifacts, content-addressed versions, static verification |
| Deployment | Artifact integrity, SHA-256 identity, `.gngm` manifest, compatibility validation |
| Hosting / Control | Runtime session, ActionIntent projection, arbitration, Safety Kernel, asynchronous action lifecycle |
| Recovery | Checkpoint, reconciliation, idempotent dispatch/recover, restart-safe execution lifecycle |
| Hardware | Vendor-neutral hardware boundary, generation/snapshot/sequence ingress |
| Vendors | `IVendorAdapter` abstraction and built-in deterministic Virtual Vendor |
| Production | Headless production host, durability fence, resource limits, graceful stop |
| Observability | Trace, causal explanation, immutable hash-chained execution log |
| Analysis | Offline `.gnga -> .gngp` analysis pattern compilation |
| Verification | Independent frozen-log verification: integrity, generic conformance, NCS-specific rules |

## M19 offline verification model

```mermaid
flowchart TB
    GNGC[target.gngc]
    NCS[Normal NCS / LocalHost Execution]
    LOG[immutable execution.gnglog]
    GNGA[target.gnga]
    ANALYSIS[Ganglion.Analysis]
    GNGP[target.gngp]
    VERIFIER[Ganglion.LogVerifier]
    RESULT[Integrity + Generic + Pattern<br/>PASS / FAIL]

    GNGC --> NCS
    NCS --> LOG
    GNGC --> ANALYSIS
    GNGA --> ANALYSIS
    ANALYSIS --> GNGP
    LOG --> VERIFIER
    GNGP --> VERIFIER
    VERIFIER --> RESULT
```

During execution, the NCS / LocalHost **never receives `.gngp` or verifier configuration**.

LogVerifier runs only after execution and consumes frozen log evidence plus `.gngp`. It does not instantiate Runtime, Control, Safety, Hardware, or Vendor execution components.

## Build and test

Requires **.NET 10 SDK**.

```bash
dotnet test Ganglion.slnx
```

The M22 final regression CI (2026-09-23) includes:

- 439 automated tests
- CLI compile smoke
- CLI verify smoke
- deployment manifest smoke
- deployment validation smoke
- v1 release baseline smoke

## CLI quick start

Compile a canonical deployment artifact:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  compile examples/TransferCell.ganglion \
  --strict \
  --output TransferCell.gngc
```

Verify source:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  verify examples/TransferCell.ganglion \
  --strict \
  --format json
```

Generate and validate a deployment manifest:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  manifest TransferCell.gngc \
  --output TransferCell.gngm

dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  validate TransferCell.gngc \
  --manifest TransferCell.gngm \
  --format json
```

Build a single Equipment Project Document:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- \
  project-build examples/M23/Stocker.dev.ganglion \
  --output-dir ./out
```

Start the local Web Engineering Surface:

```bash
dotnet run --project src/Ganglion.WebApi/Ganglion.WebApi.csproj -- \
  --project examples/M23/Stocker.dev.ganglion
```

It listens only on `http://127.0.0.1:5080` by default.

Show the compatibility matrix:

```bash
dotnet run --project src/Ganglion.Cli/Ganglion.Cli.csproj -- version
```

## M19 Analysis / LogVerifier

Compile a verifier-side analysis pattern:

```bash
dotnet run --project src/Ganglion.Analysis/Ganglion.Analysis.csproj -- \
  compile target.gnga \
  --artifact target.gngc \
  --output target.gngp \
  --format json
```

Verify frozen execution evidence:

```bash
dotnet run --project src/Ganglion.LogVerifier/Ganglion.LogVerifier.csproj -- \
  verify execution.gnglog \
  --pattern target.gngp \
  --format json
```

## Documentation

Recommended reading order:

1. [Documentation home](docs/index.md)
2. [System architecture](docs/ARCHITECTURE.md)
3. [Diagram catalog](docs/DIAGRAMS.md)
4. [GitHub documentation strategy](docs/DOCUMENTATION_STRATEGY.md)
5. [Execution Semantics](docs/EXECUTION_SEMANTICS.md)
6. [Safety Boundary](docs/SAFETY_BOUNDARY.md)
7. [System Design Description](docs/SDD/README.md)
8. [Roadmap](docs/ROADMAP.md)
9. [Project Lifecycle](docs/PROJECT_LIFECYCLE.md)

## v1.0.0 compatibility baseline

M1-M16 define Ganglion v1.0.0:

- CLI: `1.1.0`
- Runtime SemanticVersion: `0.4`
- Snapshot format: `2`
- Compiler: `1.2.0`
- Compiled artifact schema: `2`
- Authoring Language: `1`
- Standard Library: `1`
- Deployment Manifest schema: `1`
- Runtime Session contract: `1`
- Control Session contract: `1`
- Action Lifecycle contract: `1`
- Recovery contract: `1`
- Recovery Checkpoint format: `1`
- Hardware Integration contract: `1`
- Production Host contract: `1`

The v1.0.0 baseline does **not** claim hard real-time guarantees on a general-purpose operating system, functional-safety certification, or bundled PLC / robot / drive vendor drivers.

## Local control process separation (M20)

LocalHost owns the running NCS session and exposes a local named-pipe control endpoint. The build/deployment `ganglion` CLI remains separate and unchanged.

Manual local control uses the thin `ganglionctl` client:

```bash
dotnet run --project src/Ganglion.LocalHost/Ganglion.LocalHost.csproj -- local-host.json

dotnet run --project src/Ganglion.ControlCli/Ganglion.ControlCli.csproj -- status
dotnet run --project src/Ganglion.ControlCli/Ganglion.ControlCli.csproj -- set sensor true 1000000
dotnet run --project src/Ganglion.ControlCli/Ganglion.ControlCli.csproj -- run
dotnet run --project src/Ganglion.ControlCli/Ganglion.ControlCli.csproj -- stop
```

Use `--pipe <name>` on `ganglionctl` when `controlPipeName` in the local-host configuration is not the default `ganglion-local`.

M20 exposes `Ganglion.LocalControl` as the local named-pipe contract. M22 specifies `Ganglion.LocalCore` as the application-facing Owner/Client facade; Operator/CLI/monitor code should use LocalCore rather than construct LocalControl protocol messages directly.
