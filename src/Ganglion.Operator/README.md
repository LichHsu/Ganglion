# Ganglion.Operator

M22 local metadata-driven operator surface.

The executable reads generated `operator-ui.json` for presentation metadata and uses only `Ganglion.LocalCore` for live Equipment description and control. It does not construct LocalControl frames or reference Runtime/Hosting/Control/Safety/Hardware/Production projects directly.

## Client placement

Run `Ganglion.LocalHost` as the Execution Owner, then start:

~~~bash
dotnet run --project src/Ganglion.Operator/Ganglion.Operator.csproj -- \
  <generated-dir>/operator-ui.json \
  --mode Client \
  --pipe ganglion-local
~~~

## Compact Owner placement

The same operator can carry the Execution Owner locally:

~~~bash
dotnet run --project src/Ganglion.Operator/Ganglion.Operator.csproj -- \
  <generated-dir>/operator-ui.json \
  --mode Owner \
  --owner-config <generated-dir>/local-host.json
~~~

Owner mode resolves generated artifact/manifest/checkpoint/log paths relative to the supplied `local-host.json`.

## Controls

The M22 pilot uses a BCL-only terminal UI.

- Roles, Observations, Conditions, and leaf Operations are rendered from the generated descriptor plus active LocalCore read model;
- numbered entries select leaf Operations without typing canonical IDs;
- `s<number>=true|false` changes the corresponding canonical Observation through LocalCore's Virtual Vendor pilot control without exposing hardware/binding/neuron IDs;
- `r` runs the admitted deterministic control work and reports existing SafetyDecision evidence; denied work is shown as `result=safety-denied`;
- `o` completes the most recently dispatched execution through the existing LocalCore outcome command without asking for an ActionExecutionId;
- `c` invokes the existing reconciliation command while recovering;
- `q` exits the operator;
- mutating controls are disabled when the active ArtifactVersion/EquipmentDefinitionVersion does not match `operator-ui.json`, when the Owner is unavailable/not Ready, or when Client state is stale;
- Observation/Condition Unknown, Unavailable, Historical, and Stale evidence is rendered explicitly;
- Safety context/facts and recent Operation/outcome evidence are read-only presentation.

The UI descriptor remains a derived presentation surface. The active LocalCore Owner remains execution authority.
