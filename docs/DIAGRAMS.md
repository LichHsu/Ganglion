# Ganglion Diagram Catalog / 圖表總覽

[Documentation Home / 文件首頁](index.md)

This page keeps the main architectural diagrams in text-based Mermaid form so they remain reviewable in Git, render directly on GitHub, and can also be reused by GitHub Pages.

本頁集中保存主要架構圖、流程圖與狀態圖。所有圖表皆使用 Mermaid 文字描述，可直接進行 Git diff / review，也能在 GitHub Markdown 與 GitHub Pages 顯示。

## 1. System architecture / 系統架構

```mermaid
flowchart LR
    EXT[Physical / External World<br/>實體與外部世界]
    VA[Vendor Adapter]
    HW[Hardware Boundary]
    HOST[LocalHost / Production]
    RT[Deterministic Runtime]
    INTENT[ActionIntent]
    CTRL[Control]
    SAFE[Safety Kernel]
    DISPATCH[Recoverable Dispatch]
    LOG[Immutable Execution Log]
    VERIFY[Offline LogVerifier]

    EXT --> VA --> HW --> HOST --> RT
    RT --> INTENT --> CTRL --> SAFE --> DISPATCH --> VA
    HOST --> LOG --> VERIFY
```

## 2. Authoring and deployment pipeline / 編寫與部署流程

```mermaid
flowchart LR
    SRC[.ganglion source]
    PARSER[Authoring Parser]
    COMPILER[Compiler + Static Verification]
    ARTIFACT[canonical .gngc]
    MANIFEST[deterministic .gngm]
    VALIDATE[Deployment Validation]
    ACTIVATE[Validated Activation]

    SRC --> PARSER --> COMPILER --> ARTIFACT
    ARTIFACT --> MANIFEST
    ARTIFACT --> VALIDATE
    MANIFEST --> VALIDATE
    VALIDATE --> ACTIVATE
```

## 3. Runtime control sequence / 執行控制序列

```mermaid
sequenceDiagram
    participant V as Vendor/Hardware
    participant H as LocalHost
    participant R as Runtime
    participant C as Control
    participant S as Safety
    participant D as Dispatcher

    V->>H: hardware frame / snapshot
    H->>R: SemanticInput
    R-->>H: ActionIntent
    H->>C: intent batch
    C->>S: evaluate(intent, context)
    S-->>C: allow / deny
    alt allowed
        C->>D: DispatchOrRecover(intent id)
        D-->>C: execution receipt
        D-->>C: ActionOutcome
        C->>R: feedback as SemanticInput
    else denied
        C-->>H: deterministic denial evidence
    end
```

## 4. Production host lifecycle / Production Host 狀態

```mermaid
stateDiagram-v2
    [*] --> Created
    Created --> Recovering: start with checkpoint
    Created --> Ready: clean start
    Recovering --> Ready: reconciliation complete
    Recovering --> Faulted: invalid / ambiguous evidence
    Ready --> Faulted: semantic / integration / persistence fault
    Ready --> Stopped: graceful stop
    Faulted --> Stopped: stop
    Stopped --> [*]
```

## 5. Restart-safe action lifecycle / Restart-safe 動作生命週期

```mermaid
flowchart TB
    A[ActionIntent]
    B[Safety Allowed]
    C[DispatchOrRecover]
    D{Existing external execution?}
    E[Adopt existing execution]
    F[Dispatch new execution]
    G[Persist recovery checkpoint]
    H[Receive ActionOutcome]
    I[Validate + deduplicate]
    J[Feedback through SemanticInput]

    A --> B --> C --> D
    D -- Yes --> E --> G
    D -- No --> F --> G
    G --> H --> I --> J
```

## 6. Immutable log chain / 不可變執行紀錄鏈

```mermaid
flowchart LR
    R1[Record 1<br/>hash = H(header + payload)]
    R2[Record 2<br/>prev = hash1]
    R3[Record 3<br/>prev = hash2]
    RN[Record N<br/>prev = hash N-1]

    R1 --> R2 --> R3 --> RN
```

The verifier validates canonical encoding, contiguous sequence identity, and hash-chain integrity before semantic or pattern analysis.

Verifier 會先確認 canonical encoding、連續 sequence identity 與 hash chain 完整性，再進入 generic conformance 與 pattern analysis。

## 7. M19 offline verification boundary / M19 離線驗證邊界

```mermaid
flowchart TB
    subgraph ExecutionSide[Execution side / 執行端]
        GNGC[target.gngc]
        NCS[NCS / LocalHost]
        LOG[immutable execution.gnglog]
        GNGC --> NCS --> LOG
    end

    subgraph VerifierSide[Verifier side / 驗證端]
        GNGA[target.gnga]
        ANALYSIS[Ganglion.Analysis]
        GNGP[self-contained target.gngp]
        VERIFIER[Ganglion.LogVerifier]
        RESULT[PASS / FAIL + findings]

        GNGA --> ANALYSIS
        GNGP --> VERIFIER --> RESULT
    end

    GNGC --> ANALYSIS
    ANALYSIS --> GNGP
    LOG --> VERIFIER
```

The execution side does not load, reference, or configure `.gngp`. The verifier starts after execution and does not instantiate the runtime/control/vendor execution path.

執行端不載入、不參考、也不設定 `.gngp`；驗證器只在執行結束後啟動，且不建立 Runtime / Control / Vendor 執行路徑。

## 8. Completed project lifecycle / 完整專案生命週期

```mermaid
flowchart LR
    M0[M0<br/>Specification]
    M1_3[M1-M3<br/>Runtime + Temporal + Recovery]
    M4_8[M4-M8<br/>External + Authoring + Compiler]
    M9_13[M9-M13<br/>Deployment + Control + Recovery]
    M14_16[M14-M16<br/>Production v1.0.0]
    M17[M17<br/>Vendor]
    M18[M18<br/>LocalHost + Log]
    M19[M19<br/>Independent Verification]
    M20[M20<br/>Local Named-Pipe Control]
    M21[M21<br/>Equipment Semantic Slice]
    M22[M22<br/>Equipment Usability Pilot<br/>Specified]
    MM[Maintenance Mode]

    M0 --> M1_3 --> M4_8 --> M9_13 --> M14_16 --> M17 --> M18 --> M19 --> M20 --> M21 --> M22 --> MM
```


## M22 Owner / Client process placement

The reusable model is defined by [Process-Independent Owner / Client Architecture](PROCESS_INDEPENDENT_OWNER_CLIENT_ARCHITECTURE.md).

### Development placement

```mermaid
flowchart LR
    LH[Ganglion.LocalHost.exe<br/>Execution Owner]
    UI[Ganglion.Operator.exe<br/>Client]
    CLI[ganglionctl<br/>Client]
    MON[Future Monitor<br/>Client]
    CORE[Ganglion.LocalCore facade]

    UI --> CORE
    CLI --> CORE
    MON --> CORE
    CORE -->|LocalControl v2 / named pipe| LH
```

The standalone LocalHost keeps execution state alive while UI/CLI/monitor carriers are rebuilt or restarted.

### Compact deployment placement

```mermaid
flowchart LR
    UI[Ganglion.Operator.exe<br/>UI + Execution Owner]
    CLI[ganglionctl<br/>Client]
    MON[Future Monitor<br/>Client]

    CLI -->|Ganglion.LocalCore Client| UI
    MON -->|Ganglion.LocalCore Client| UI
```

The carrier changes, but the authoritative path remains Production -> Control -> Safety -> Vendor boundary.

M22 supports explicit startup Owner/Client selection only. Auto election and live ownership transfer are future architecture work.
