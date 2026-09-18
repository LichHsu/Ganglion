# Documentation Strategy / 文件策略

[Documentation Home / 文件首頁](index.md)

## Decision / 決策

Ganglion should keep **repository Markdown as the single source of truth** and use GitHub's documentation surfaces as views over that source.

Ganglion 應維持 **repository 內的 Markdown 為唯一文件真實來源**，GitHub 的其他文件功能只作為閱讀與發布介面，不建立第二套會與規格漂移的內容。

Recommended model:

```mermaid
flowchart LR
    SRC[docs/*.md + Mermaid<br/>authoritative source]
    REPO[GitHub Repository View<br/>private/internal reading]
    PAGES[GitHub Pages<br/>public presentation]
    WIKI[GitHub Wiki<br/>optional operational notes]

    SRC --> REPO
    SRC --> PAGES
    SRC -. avoid duplication .-> WIKI
```

## 1. Repository Markdown

**Recommended as the authoritative layer.**

Advantages:

- Versioned with code, tests, SDDs, ADRs, and acceptance contracts.
- Pull request review applies to documentation changes.
- Relative links work naturally while browsing branches.
- GitHub natively renders Mermaid diagrams in Markdown.
- Private repository access rules continue to apply.

This is the correct home for:

- normative specifications;
- architecture;
- feature descriptions;
- SDDs;
- ADRs;
- acceptance contracts;
- roadmap/lifecycle;
- diagram source.

## 2. GitHub Pages

**Recommended as the polished public presentation layer, not as a second documentation source.**

The `docs/` directory already contains an `index.md`, Jekyll configuration, and a layout that renders Mermaid diagrams in the Pages site.

Good uses:

- project overview;
- architecture documentation;
- feature catalog;
- user/developer guides;
- diagrams;
- public design rationale;
- custom-domain documentation later if needed.

### Important visibility rule

A GitHub Pages site can be publicly accessible even when its source repository is private. Do not enable Pages until every document reachable from the published site is approved for public disclosure.

For a private-only documentation experience, use repository Markdown or the repository Wiki instead.

## 3. GitHub Wiki

**Useful, but not recommended as Ganglion's primary specification store.**

A GitHub Wiki supports long-form documentation and Mermaid rendering, but it is maintained as a separate wiki history. That makes it easier for the Wiki and the specification-first repository documents to diverge.

Possible future use:

- operator cookbook;
- troubleshooting notes;
- FAQ;
- field notes that are intentionally non-normative.

Normative runtime, safety, compatibility, and acceptance documentation should stay under `docs/`.

## Diagram policy / 圖表策略

Use Mermaid for diagrams that describe behavior or architecture because the source remains reviewable text.

Recommended diagram types:

| Need | Mermaid type |
| --- | --- |
| System/module architecture | `flowchart` |
| Runtime/control interactions | `sequenceDiagram` |
| Host/lifecycle state | `stateDiagram-v2` |
| Deployment/verification pipeline | `flowchart` |
| Dependency relationships | `flowchart` |
| Lifecycle milestones | `flowchart` |

The maintained diagram catalog is [DIAGRAMS.md](DIAGRAMS.md).

## Publishing phases / 發布階段

### Phase A — Current

- Keep repository private.
- Use `README.md` + `docs/index.md` as browser-readable documentation.
- Render Mermaid directly in GitHub.
- Review documentation through pull requests.

### Phase B — Public documentation

After a disclosure review:

1. enable GitHub Pages;
2. publish from `docs/` or through a GitHub Actions Pages workflow;
3. verify Mermaid, relative links, dark/light rendering, and mobile layout;
4. optionally configure a custom domain;
5. keep all authored content under `docs/` so Pages remains derived output.

### Phase C — Expanded documentation

Only if the documentation set becomes large enough:

- add generated navigation/search;
- split user, integrator, verifier, and maintainer guides;
- add versioned documentation per compatibility baseline;
- keep SDD/ADR/acceptance files traceable to repository revisions.

## Content map / 文件資訊架構

```text
README.md
  |
  +-- docs/index.md                 Documentation home
      |
      +-- ARCHITECTURE.md           Architecture
      +-- DIAGRAMS.md               Visual model catalog
      +-- EXECUTION_SEMANTICS.md    Normative runtime behavior
      +-- SAFETY_BOUNDARY.md        Safety separation
      +-- DOMAIN_MODEL.md           Domain vocabulary
      +-- SDD/                      Detailed system design
      +-- ADR/                      Architecture decisions
      +-- TESTING.md                Verification strategy
      +-- ROADMAP.md                Milestone history
      +-- PROJECT_LIFECYCLE.md      Lifecycle closure
```

## Non-goal

Do not copy normative documents into a Wiki or handcrafted Pages-only HTML. A generated/presentation layer may transform repository content, but it must not become an independently edited source of runtime or safety truth.
