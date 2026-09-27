# Ganglion.Analysis

Offline read-only Ganglion engineering analysis.

Current responsibilities:

- M19 analysis-pattern validation/compilation and canonical `.gngp` artifact format;
- M26 planned Capability Catalog / Capability Usage Profile analysis under `docs/SDD/33_CAPABILITY_USAGE_PROFILE.md`.

M19 consumes human-authored `.gnga` source plus one exact canonical target `.gngc` and emits a self-contained `.gngp`. The `.gngp` embeds the target `.gngc` bytes and identity for later static verification.

M26 analyzes validated existing `.ganglion` source/project models and compiler/M7 evidence to produce deterministic advisory capability/structural reports. It does not execute the model, mutate source/project state, or participate in control.

Nothing in this project participates in NCS execution or gains Runtime, Safety, Hardware, Production, or LocalCore authority.
