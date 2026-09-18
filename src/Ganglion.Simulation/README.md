# Ganglion.Simulation

Virtual-time and closed-loop harnesses for the deterministic reference runtime.

M4 adds virtual level sensors, a deterministic virtual action executor, and ClosedLoopSimulation. The closed loop advances one logical timestamp at a time so generated ActionIntent processing, safety decisions, execution outcomes, and feedback inputs are interleaved before later pending runtime events.
