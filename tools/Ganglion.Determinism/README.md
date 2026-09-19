# Ganglion.Determinism

Cross-run determinism evidence harness for maintenance validation.

Two independent LocalHost + Virtual Vendor runs execute the same canonical deployment and the same explicit input/reconnect sequence. The harness fails unless both runs produce identical evidence.

Compared evidence:

- exact recovery-checkpoint digest and byte length;
- exact immutable execution-log digest and byte length;
- immutable log root hash;
- validated hash-chain record count;
- final ProductionHost health signature;
- external action create count.

The dedicated `Cross-run Determinism` workflow uses a small PR smoke scale and a larger weekly/manual scale. The workflow is evidence-only: it does not define new runtime semantics or hard real-time behavior.
