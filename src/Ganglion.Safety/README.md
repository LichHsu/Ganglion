# Ganglion.Safety

Deterministic M4 authorization boundary between ActionIntent and execution.

The reference kernel evaluates immutable action intent plus immutable safety context against an explicit policy. Missing, future-dated, stale, absent, or false required context is denied with stable reason codes. This project is not a functional-safety certification claim.
