---
version: alpha
name: Ganglion
colors:
  canvas-light: "#F7F8FA"
  surface-light: "#FFFFFF"
  surface-subtle-light: "#EFF2F5"
  surface-active-light: "#E7ECF2"
  text-primary-light: "#18202A"
  text-secondary-light: "#53606D"
  text-muted-light: "#7B8794"
  border-light: "#DCE2E8"
  accent-light: "#246BFD"
  accent-soft-light: "#E8F0FF"
  canvas-dark: "#111419"
  surface-dark: "#171B21"
  surface-subtle-dark: "#1E242C"
  surface-active-dark: "#262E38"
  text-primary-dark: "#F0F3F6"
  text-secondary-dark: "#B4BEC8"
  text-muted-dark: "#7F8A96"
  border-dark: "#2E3742"
  accent-dark: "#78A8FF"
  accent-soft-dark: "#1A315C"
  state-good: "#2E9B66"
  state-warning: "#C98924"
  state-bad: "#D15353"
  state-unknown: "#7C8795"
  state-stale: "#8A6FB3"
  state-info: "#357CCB"
  state-denied: "#C95050"
typography:
  display:
    fontFamily: "Inter, ui-sans-serif, system-ui, sans-serif"
    fontSize: 28px
    fontWeight: 650
    lineHeight: 1.2
    letterSpacing: -0.02em
  heading:
    fontFamily: "Inter, ui-sans-serif, system-ui, sans-serif"
    fontSize: 18px
    fontWeight: 620
    lineHeight: 1.3
    letterSpacing: -0.01em
  body:
    fontFamily: "Inter, ui-sans-serif, system-ui, sans-serif"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 1.5
  label:
    fontFamily: "Inter, ui-sans-serif, system-ui, sans-serif"
    fontSize: 12px
    fontWeight: 560
    lineHeight: 1.35
  mono:
    fontFamily: "ui-monospace, SFMono-Regular, Menlo, Consolas, monospace"
    fontSize: 13px
    fontWeight: 450
    lineHeight: 1.45
spacing:
  xs: 4px
  sm: 8px
  md: 12px
  lg: 16px
  xl: 24px
  xxl: 32px
  xxxl: 48px
rounded:
  sm: 4px
  md: 8px
  lg: 12px
  full: 9999px
---

# Ganglion Design System

## Overview

Ganglion is a modern engineering workspace for designing, configuring, analyzing, observing, and operating deterministic equipment-control systems.

The visual direction is **quiet, technical, spatial, and modern**. It should feel closer to a contemporary developer tool or scientific instrument than to a traditional HMI, SCADA panel, ERP form, or generic admin dashboard.

The product should communicate three qualities at once:

- **Precision** — relationships, states, and authority boundaries are explicit.
- **Calm** — dense information is presented without visual noise.
- **Directness** — users manipulate meaningful objects and states instead of filling out forms whenever a stronger visual representation exists.

The primary interaction principle is:

> **Visual representation first. Field input only when the value is genuinely free-form.**

Ganglion should favor direct manipulation, object selection, inline editing, compact state controls, semantic diagrams, matrices, timelines, and contextual inspectors over persistent form fields.

The product is read-first and edit-on-demand. Most properties should look like information until the user chooses to edit them.

Do not make Ganglion look like a traditional industrial control panel merely because it controls equipment. Industrial semantics belong in the information model; the presentation should use contemporary web-product craft.

### Product personality

Ganglion should feel:

- focused rather than decorative;
- technical rather than bureaucratic;
- dense rather than crowded;
- expressive rather than form-heavy;
- calm rather than alarmist;
- precise rather than playful;
- modern rather than futuristic.

Subtle visual sophistication is encouraged. Decorative gradients, glassmorphism, neon cyberpunk motifs, heavy shadows, and excessive animation are not.

### Core interaction laws

1. **Read-first, edit-on-demand.** Values are normally shown as content, not input controls.
2. **Semantic over decorative.** Color, shape, iconography, and motion must communicate meaning.
3. **Relationships are first-class.** Equipment relationships should be visible, not hidden inside reference fields.
4. **Unknown is explicit.** Unknown, stale, unavailable, bad-quality, and false are different states.
5. **Running state is separate from edited state.** Editing a Project must never visually imply that a running Equipment changed.
6. **Search beats deep navigation.** Large Equipment should be searchable by object name/type.
7. **Context controls complexity.** Controls appear when an object is selected, hovered, expanded, or otherwise in context.
8. **Density is intentional.** Engineering data may be compact, but alignment, spacing, typography, and grouping must preserve legibility.
9. **Avoid modal dependency.** Prefer inline editing, popovers, side inspectors, or local disclosures.
10. **Do not reproduce DSL concepts as forms when a stronger visual metaphor exists.**

## Colors

Color is semantic, restrained, and secondary to typography, spacing, and shape.

### Surfaces

Use the light or dark theme token family consistently.

- `canvas-*` is the application background.
- `surface-*` is the normal workspace/panel surface.
- `surface-subtle-*` separates regions without boxing every group.
- `surface-active-*` marks selected or active regions.
- `border-*` is low-emphasis structure only.
- `accent-*` is the interaction/selection color.
- `accent-soft-*` is the low-emphasis selected background.

Prefer surface changes and spacing over visible borders. A panel should not receive a border merely because it is a panel.

### Semantic states

State colors have stable meaning across Design, Deployment, Analysis, and Live:

- `state-good` — valid/healthy/accepted/current-positive status.
- `state-warning` — caution that needs attention but is not invalid.
- `state-bad` — invalid/error/bad-quality/failure.
- `state-unknown` — unknown or unresolved evidence.
- `state-stale` — known evidence that is no longer current.
- `state-info` — neutral informational state.
- `state-denied` — explicit Safety denial or rejected authority decision.

**False is not an error.** Ordinary false values use neutral foreground/surface treatment, not `state-bad`.

**Unknown is not false.** Unknown must have distinct text/icon/state treatment.

**Stale is not unknown.** Stale means the system has historical evidence that is no longer current.

Do not use red/green as the only carrier of state. State text, symbol, or shape must remain visible.

### Selection

Selection uses the accent tokens rather than semantic state colors. Selected UI must not look "healthy" or "failed".

## Typography

Typography carries most of the hierarchy.

Use a modern sans-serif system stack. Inter is the preferred visual reference; implementation may use the system fallback when bundling fonts is undesirable.

Use monospace only for:

- canonical IDs;
- signal IDs;
- artifact/version identities;
- timestamps when alignment matters;
- structured payload/source snippets;
- diagnostic codes.

Do not render ordinary labels, object names, or navigation in monospace.

### Hierarchy

- **Display** — Equipment/project title or rare page-level focus.
- **Heading** — section title, object type heading, major panel title.
- **Body** — descriptions, values, general content.
- **Label** — compact metadata, overlines, table headers, badges.
- **Mono** — machine identity and source-oriented values.

Object names should normally be visually stronger than object types.

Example:

```text
XAxisReady
Observation · Level
```

not:

```text
OBSERVATION
XAxisReady
```

Avoid excessive uppercase.

## Layout

Ganglion uses a workspace model rather than a dashboard grid.

### Application shell

Preferred shell:

```text
┌─────────────────────────────────────────────────────────────┐
│ Project / Equipment                             global state │
├───────────────┬─────────────────────────────┬───────────────┤
│ navigation    │ primary workspace           │ inspector     │
│ / collection │ / visualization             │ / context     │
│               │                             │               │
└───────────────┴─────────────────────────────┴───────────────┘
```

Not every page needs all three columns. Hide unnecessary regions instead of leaving empty chrome.

### Density

Default density is compact but not cramped.

- Related label/value pairs use `sm` to `md`.
- Groups use `lg` to `xl`.
- Major regions use `xl` to `xxxl`.
- Rows should generally fit engineering work without oversized consumer-app padding.
- Controls may be compact; touch-target sizing is not the primary desktop constraint, but accessibility must remain usable.

### Grouping

Prefer:

1. proximity;
2. typography;
3. surface tone;
4. divider;
5. border.

Use borders last.

Do not wrap every object, property group, and status in a card.

### Responsive behavior

M24 is desktop-first but must remain usable in a narrow browser.

At narrower widths:

- inspector may become a drawer;
- collection/navigation may collapse;
- tables may scroll horizontally;
- relationship views may simplify;
- do not convert the product into a vertical stack of giant cards unless necessary.

### Search

Search is a core navigation primitive.

Search results should identify:

- object name;
- object type;
- parent/context when useful.

Selecting a result should navigate, focus, and select the object in its relevant workspace.

## Visual Grammar

Ganglion uses a small set of visual grammars. Choose the grammar from the semantic relationship of the information, not from the data structure used to store it.

### Collection

Use for "what exists?"

Examples:

- object inventory;
- diagnostics;
- available commands;
- search results.

Preferred forms:

- searchable list;
- compact rows;
- bounded cards only when each item behaves as one semantic object.

### Relationship

Use for "how are these things connected?"

Examples:

- Role ↔ Observation;
- Observation ↔ Condition;
- Role ↔ Operation;
- rule/object dependencies.

A plain line means structural or semantic relationship without progression.

Do not add arrows to every connection.

### Process

Use for "what happens next?"

Examples:

- operation admission;
- Safety authorization;
- dispatch progression;
- analysis processing stages.

Directional arrows mean progression or flow.

### Timeline

Use for "when did it happen?" or "what order did events occur in?"

Examples:

- Requested → Allowed → Dispatched → Completed;
- recent outcomes;
- evidence transitions;
- operation execution history.

Timeline spacing should represent order first. Use proportional temporal spacing only when elapsed time itself matters.

### Matrix

Use for "how do two dimensions map?"

Examples:

- Observation ↔ Signal binding;
- object ↔ environment/configuration mapping;
- rule ↔ semantic subject coverage.

Use matrix/table forms when comparison across rows and columns matters more than spatial relationship.

### Spatial

Use for "where did it happen?"

Examples:

- Stocker face/slot layout;
- axis/region location;
- semantic objects mapped to equipment areas.

Prefer a lightweight 2D semantic equipment twin over a heavy 3D simulation.

Spatial views communicate location and orientation, not photorealism.

### Quantitative

Use for "how much?", "how fast?", "how often?", or "how are numeric values related?"

Preferred chart forms:

- line — ordered/time trend;
- bar — categorical comparison;
- scatter — numeric relationship/correlation;
- histogram/box-style distribution — latency, jitter, interval distribution;
- waterfall — cumulative contribution to a total;
- funnel — stage counts where stage loss is the actual question.

Do not use a quantitative chart when a single value, timeline, relationship graph, or matrix answers the question more directly.

### Trace

Use for "why did this happen?"

Examples:

- Observation → Condition → Safety result;
- stimulus → evidence → threshold → result;
- execution path;
- neural activation path relevant to one outcome.

Trace is intentionally selective.

Do not default to the full neuron network. Show the path that explains the selected state, operation, or outcome.

### Line semantics

Line treatment is information, not decoration.

Use these meanings consistently:

```text
Structural relationship     A ───── B
Progress / runtime flow     A ─────► B
Causal derivation           A ──cause──► B
Temporal progression        ●──────●──────●
```

A relationship may exist without implying temporal order.

An arrow always implies direction.

## Visualization Selection

Choose the visualization by the user's question.

```text
What exists?
→ Collection / list

How are they connected?
→ Relationship graph

What happens next?
→ Process flow

When did it happen?
→ Timeline

Why did this happen?
→ Causal / neural trace

Where did it happen?
→ Spatial equipment view

How do two dimensions map?
→ Matrix

How much / how fast / how often?
→ Quantitative chart
```

When multiple questions exist, split them into coordinated views instead of creating one overloaded "universe graph".

Example:

- Design relationship view answers connection/structure.
- Live spatial view answers location/current state.
- Operation timeline answers progression.
- Diagnostics trace answers cause.

Shared selection may coordinate these views, but each region keeps one dominant question.

## Visual Focus

Every workspace must establish a clear visual reading order.

Use four emphasis levels:

- **Primary** — the selected object, active execution, current result, or most important state.
- **Secondary** — evidence directly supporting the primary subject.
- **Context** — nearby objects/relationships needed for orientation.
- **Background** — still-visible information that is not relevant to the current question.

Selection should alter emphasis, not destroy context.

Example:

```text
XAxisReady ─────► ReadyToMove ─────► MoveX
   context          primary            primary

YAxisReady
   background
```

Use contrast, opacity, weight, surface, and line emphasis before adding more labels.

Do not render every node, edge, state, and annotation at equal visual weight.

## Progressive Disclosure

Ganglion uses progressive disclosure to keep dense systems understandable.

Preferred hierarchy:

```text
Overview
   ↓
Explain
   ↓
Inspect
```

### Overview

Show the semantic summary:

```text
Observation ─► Condition ─► Operation
```

### Explain

Expose the evidence or intermediate semantic stages:

```text
Observation
   ↓
Evidence
   ↓
Condition
   ↓
Operation
```

### Inspect

Expose low-level implementation/debug detail only when requested:

- raw IDs;
- neuron path;
- threshold values;
- timestamps;
- payload/source;
- raw records.

Do not make implementation detail the default reading surface.

## Density Modes

Ganglion supports multiple information densities under one shared visual grammar.

### Focus

Use when one semantic object/state is the subject.

Examples:

- selected Observation;
- Safety denial;
- selected Operation;
- one analysis finding.

Characteristics:

- strong hierarchy;
- generous space around the subject;
- minimal secondary information.

### Workspace

Default mode for Design, Analysis, and Trace.

Characteristics:

- multiple semantic objects;
- visible relationships;
- contextual inspector;
- moderate density;
- selected/context/background emphasis.

### Dense

Use when comparison and scanning are primary.

Examples:

- Deployment binding matrix;
- large inventories;
- logs;
- analysis result sets.

Characteristics:

- compact rows;
- strict alignment;
- low decoration;
- search/filter/sort where useful.

Consistency means shared grammar, not identical layouts.

Design, Deployment, Analysis, Live, and Diagnostics may use very different compositions.

## Narrative Information Flow

When presenting a result or problem, prefer:

```text
Result
  ↓
Explanation
  ↓
Raw evidence
```

Examples:

### Diagnostics

```text
MoveX was Safety Denied
        ↓
ReadyToMove ← PermitMotion
        ↓
PermitMotion = false
        ↓
raw Safety/context evidence
```

### Analysis

```text
Rule violated
     ↓
causal/temporal evidence
     ↓
source records
```

### Live

```text
Operation failed
     ↓
lifecycle stage + reason
     ↓
execution identifiers / low-level detail
```

Do not force users to begin with raw logs and reconstruct the result mentally.

## Motion Grammar

Motion communicates change, propagation, or progression.

Good uses:

- a state changed;
- selection moved;
- an inspector opened/closed;
- a new relationship appeared;
- an execution advanced to another lifecycle stage;
- a stimulus or causal path is being highlighted.

Motion must be subtle, short, and interruptible.

Do not use motion merely to decorate idle state.

Avoid:

- perpetual pulsing;
- bouncing controls;
- decorative fly-ins;
- animated backgrounds;
- excessive hover movement;
- independent animations competing for attention.

Use one consistent transition vocabulary throughout the product.

Prefer opacity, position, and restrained emphasis transitions over theatrical effects.


## Elevation & Depth

Ganglion is primarily flat.

Use elevation only for temporary surfaces:

- popovers;
- command/search palette;
- menus;
- floating inspectors;
- drag previews;
- modal confirmation when unavoidable.

Persistent workspace panels should use surface contrast, spacing, and dividers rather than shadow.

Shadows must be soft and low contrast.

Avoid nested shadowed cards.

## Shapes

Shape communicates interaction and state subtly.

- `sm` — compact fields, badges, segmented controls.
- `md` — buttons, popovers, list selection, standard panels.
- `lg` — major temporary floating surfaces.
- `full` — status dots, pills, compact chips only.

Do not make every rectangle highly rounded.

Relationship nodes may use moderate rounding but should preserve a technical, structured feel.

## Components

### Object List

Use for Roles, Observations, Conditions, Operations, rules, and other searchable object collections.

An item may include:

- object name;
- type icon;
- compact semantic metadata;
- state indicator;
- contextual trailing action.

Default row is read-only. Selection changes the workspace/inspector.

Do not expose multiple persistent edit controls in every row.

### Object Picker

Use for references to existing Ganglion objects.

Examples:

- Observation → Role;
- Condition → Observation;
- Deployment binding → Observation.

The picker is searchable and object-aware.

Display selected references as named objects/chips rather than editable raw IDs when possible.

Never use a free-form text field for a reference when the target set is known.

### Contextual Inspector

Use for detailed properties of the selected object.

Inspector values are read-first.

Example:

```text
XAxisReady
Observation

Semantics
Level

Role
XAxis

Used by
XAxisReadyCondition
```

Clicking a value may switch that line into:

- inline text edit;
- object picker;
- segmented control;
- toggle;
- popover choice.

The inspector must not resemble a permanently enabled CRUD form.

### Inline Edit

Use for free-form values such as:

- names;
- intent;
- resource;
- payload;
- signal ID;
- pipe name;
- profile ID.

Normal state looks like text. Enter editing on click, keyboard activation, or explicit edit action.

Confirm/cancel behavior must be obvious.

### Segmented Choice

Use for small closed sets.

Examples:

```text
[ Level ] [ Edge ]
```

Do not use a select menu for two or three stable visible choices.

### Boolean State Control

Editable boolean configuration should use a compact direct state control rather than a text/select field.

Do not color ordinary false as an error.

Live boolean state and editable startup/configuration boolean must look different enough that users cannot confuse observation with configuration.

### State Badge

Use for compact secondary state such as:

- Good;
- Unknown;
- Bad;
- Current;
- Historical;
- Stale;
- Unavailable;
- Connected;
- Disconnected.

Badges must include text or a recognizable symbol. Do not use color-only dots for critical distinctions.

### Observation State

Observation visualization combines three distinct concepts:

1. value;
2. quality;
3. evidence freshness/state.

Example:

```text
XAxis Ready

TRUE
Good · Current
```

Unknown:

```text
ZAxis Ready

?
Unknown · Stale
```

Never collapse these three axes into a single color.

### Condition State

Condition is primarily a derived semantic state.

Use a strong readable value with compact provenance/evidence context.

Avoid rendering Conditions as editable switches.

### Safety State

Runtime Safety is authoritative read state and should be visually distinct from editable startup Safety configuration.

A denied state must name the denial rather than only turning red.

Example:

```text
Motion Safety
Denied

PermitMotion is false
```

### Operation Card

Operation is an actionable semantic object.

Preferred compact representation:

```text
MoveX
XAxis → MoveAxis

Resource  XAxis
Payload   PilotMove

                         Execute
```

Use semantic metadata, not a stack of labeled inputs.

### Operation Lifecycle

Represent execution progression visually:

```text
Requested ── Allowed ── Dispatched ── Completed
    ●            ●            ●             ●
```

Denied path:

```text
Requested ── Safety Denied
    ●               ●
```

Do not make users reconstruct lifecycle from independent text fields.

### Binding Matrix

Deployment observation bindings are naturally tabular/matrix data.

Preferred structure:

```text
Observation    Signal         Initial   Quality
XAxisReady     x-axis-ready   On        Good
YAxisReady     y-axis-ready   On        Good
ZAxisReady     z-axis-ready   Off       Unknown
```

Cells are read-first and edit inline or via popover.

Use search/filter when row count is high.

### Safety Configuration

Required facts should appear as a compact set/list of semantic facts.

Startup context values are configuration and may use toggles.

Do not visually merge startup configuration with runtime Safety state.

### Relationship View

Use a lightweight auto-layout relationship visualization for Equipment semantics.

Core relationships include:

```text
Role
 └─ Observation
      └─ Condition

Role
 └─ Operation
```

The initial relationship view is not a free-form node editor.

Selecting a node selects the same object everywhere else.

Edges communicate actual Ganglion semantic relationships, not decoration.

### Analysis Rule Block

Analysis rule kind determines visualization.

Examples:

**Forbid**

```text
FaultRaised
    ⛔
 Forbidden
```

**RequireCount**

```text
ActionDispatched
       │
    Count 1…1
```

**Before**

```text
A ─────────► B
    before
```

**EventuallyAfter**

```text
Trigger ── within T ──► Target
```

**MaxOpen**

```text
Begin ───────────── End
        open ≤ N
```

Do not expose rule internals as a generic form unless the visual rule requires an advanced editor.

### Timeline

Use timelines for:

- operation lifecycle;
- recent outcomes;
- evidence transitions;
- log/analysis sequence when temporal order is relevant.

Time is not inherently a chart. Use a timeline only when sequence matters.

### Command / Search Palette

A global command/search palette is preferred for large projects.

It can search semantic objects and expose contextual commands.

Keyboard-first access should be possible.

### Tables

Use tables for comparable high-density data.

Good uses:

- deployment bindings;
- large object inventories;
- analysis result sets;
- immutable log/event browsing.

Avoid tables for unrelated properties of one object.

### Cards

Cards are for bounded semantic objects or summaries, not universal layout.

Use a card when the group acts as one object.

Do not put every section in a card.

### Buttons

Primary buttons are rare.

Use primary emphasis for the single most relevant action in context.

Destructive or safety-relevant actions require explicit semantics; do not rely on generic red styling alone.

Toolbar actions should usually be compact and low-emphasis.

### Diagnostics

Diagnostics should appear where they matter:

- global Project validity in shell/status;
- inline next to the affected object/property when known;
- expandable diagnostic detail when needed.

Do not reserve a permanent large red alert region for a valid project.

### Empty States

Empty states should explain what object is missing and offer the most direct action.

Avoid marketing-style illustration for engineering empty states.

## Do's and Don'ts

### Do

- Make object identity and relationships visible.
- Prefer semantic visualizations over labeled fields.
- Use inline editing and contextual inspectors.
- Use segmented controls for small closed sets.
- Use object pickers for references.
- Use matrices/tables for comparable high-density data.
- Show value, quality, and evidence as distinct concepts.
- Treat unknown/stale/unavailable as explicit states.
- Separate Project state, Build state, and Live state.
- Preserve high information density with disciplined alignment and spacing.
- Use search as a primary navigation tool for large Equipment.
- Keep interaction latency and motion restrained.
- Support both light and dark surfaces without changing semantic meaning.
- Keep visual vocabulary consistent across Design, Deployment, Analysis, and Live.
- Prefer CSS custom properties derived from DESIGN.md tokens instead of local hard-coded colors/spacing.

### Don't

- Do not build pages as stacks of labeled text fields.
- Do not use a select menu when a compact visible choice is clearer.
- Do not use free-text input for references to known objects.
- Do not put every group in a bordered or shadowed card.
- Do not use red for ordinary false.
- Do not render unknown, stale, unavailable, or bad quality as false.
- Do not use color as the only state signal.
- Do not imitate a legacy SCADA/HMI aesthetic by default.
- Do not imitate a generic Bootstrap/Material admin dashboard.
- Do not introduce gradients, glass effects, neon effects, or exaggerated shadows as a default visual language.
- Do not hide meaningful relationships behind IDs when named objects can be shown.
- Do not let editable Project configuration look identical to authoritative Live state.
- Do not let a dirty/outdated Project visually imply that the running Equipment changed.
- Do not use modal dialogs for routine editing.
- Do not use monospace typography for ordinary UI chrome.
- Do not add a visual component solely because a design system library contains it.

### Design review test

Before accepting a new Ganglion UI, ask:

1. Can any visible input field become a direct visual control, object picker, inline edit, matrix cell, or relationship interaction?
2. Is the user seeing Ganglion semantic objects rather than storage/schema structure?
3. Are Project, Build, and Live authority boundaries visually clear?
4. Are unknown, stale, unavailable, false, denied, and bad-quality distinguishable without relying only on color?
5. Does spacing/typography provide enough hierarchy before adding borders/cards?
6. Does the page remain useful with a large Equipment?
7. Could search/navigation reach the object faster than a deeper tree?
8. Does the interaction feel like a modern engineering workspace rather than a form application?
