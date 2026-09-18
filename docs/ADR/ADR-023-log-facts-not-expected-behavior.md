# ADR-023: Execution Logging Records Facts, Never Expected Behavior

**Status:** Accepted

## Decision

The local executable writes an append-only, hash-chained execution log containing observed execution facts.

It does not contain NCS-specific expected behavior, verifier rules, PASS/FAIL assertions, or analysis patterns.

Static conformance is a separate post-execution concern owned by M19.

## Rationale

If the running process knows the expected verification result or participates in the verifier, the acceptance mechanism risks becoming another scenario-specific integration test.

Separating fact production from offline verification allows the same frozen evidence to be re-evaluated later with different compatible analysis-pattern versions.

## Consequences

- Ganglion.LogSchema is independent from Runtime/Control/Production and future verifier code.
- the local process logs only evidence already returned by executed contracts;
- records are canonical, sequence-numbered, and hash chained;
- M19 can independently verify integrity before applying generic and NCS-specific rules;
- historical logs can be re-audited with stricter future patterns without rerunning the machine.
