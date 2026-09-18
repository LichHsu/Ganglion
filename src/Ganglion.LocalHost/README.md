# Ganglion.LocalHost

Manually operated local executable/session for post-v1 development.

It composes one IVendorAdapter with Ganglion.Production, writes an append-only hash-chained execution log, and supports explicit local commands and graceful Ctrl+C/quit shutdown. It is not a Windows Service/systemd host, remote API, deployment agent, plugin loader, or static verifier.
