# Ganglion.Simulation

Virtual-time harness for the deterministic reference runtime.

The harness never reads wall-clock time. Tests and examples explicitly inject semantic inputs and advance logical time with `AdvanceTo`, `AdvanceBy`, or `RunUntilIdle`.
