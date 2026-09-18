# Ganglion.Analysis

Offline M19 analysis-pattern compiler and canonical artifact format.

The compiler consumes human-authored .gnga source plus one exact canonical target .gngc and emits a self-contained .gngp. The .gngp embeds the target .gngc bytes and identity for later static verification. Nothing in this project participates in NCS execution.
