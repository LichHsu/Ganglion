# ADR-012: Conservative Static Topology Verification

**Status:** Accepted

## Decision

Ganglion compiler verification is conservative and structural.

M7 reports potential zero-delay feedback through SCC analysis, reachability from explicit external roots, unreachable action sources, shared resource groups, and module dependencies.

Potential zero-delay cycles are warnings by default rather than unconditional compiler errors.

A Strict build policy may promote all GNG5xxx verification warnings to errors without changing executable content identity.

## Rationale

Industrial control networks need reviewable topology before deployment, but Ganglion's neuron state, thresholds, inhibition, refractory behavior, and latch semantics make general proof of cycle termination value-dependent.

Rejecting every recurrent zero-delay SCC would prohibit useful neural/control patterns and would confuse a conservative structural finding with a semantic proof.

Keeping analysis deterministic and separate from runtime semantics gives CI/deployment tooling useful evidence without overstating certainty.

## Consequences

- Runtime SemanticVersion remains 0.4.
- CompilerVersion advances to 1.2.0.
- VerificationMode is not hashed.
- VerificationReport is derived metadata.
- Safety authorization remains an independent runtime boundary.
- More advanced formal proofs may be added later as separate, explicitly scoped analyses.
