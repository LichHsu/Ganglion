using Ganglion.LocalCore;

namespace Ganglion.Operator;

public static class OperatorConsoleRenderer
{
    public static void Render(
        OperatorViewState state,
        TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(
            state);

        ArgumentNullException.ThrowIfNull(
            writer);

        writer.WriteLine(
            "Ganglion Operator");

        writer.WriteLine(
            $"connection={state.ConnectionState} stale={state.IsStale.ToString().ToLowerInvariant()} controls={(state.ControlsEnabled ? "enabled" : "disabled")}");

        if (!state.ControlsEnabled)
        {
            writer.WriteLine(
                $"controlBlock={state.ControlBlockReason}");
        }

        var description =
            state.Description;

        if (description is null)
        {
            writer.WriteLine(
                "equipment=Unavailable");
            return;
        }

        writer.WriteLine(
            $"descriptorArtifactVersion={state.DescriptorArtifactVersion}");
        writer.WriteLine(
            $"activeArtifactVersion={description.ArtifactVersion ?? "Unavailable"}");

        if (!description.Available ||
            description.Equipment is null)
        {
            writer.WriteLine(
                "equipment=Unavailable");
            RenderHost(
                description.Host,
                writer);
            RenderSafety(
                description.Safety,
                writer);
            return;
        }

        writer.WriteLine(
            $"equipment={description.Equipment.Name} definitionVersion={description.EquipmentDefinitionVersion}");

        RenderHost(
            description.Host,
            writer);

        RenderSafety(
            description.Safety,
            writer);

        writer.WriteLine(
            "roles:");

        foreach (var role in
                 description.Equipment
                     .Roles)
        {
            writer.WriteLine(
                $"  {role.Id}");
        }

        writer.WriteLine(
            "observations:");

        foreach (var observation in
                 description.Equipment
                     .Observations)
        {
            writer.WriteLine(
                $"  {observation.Id} semantics={observation.Semantics} evidence={observation.EvidenceState} value={Value(observation.Value)} quality={observation.Quality?.ToString() ?? "Unavailable"} logical={observation.LogicalTimestampNanoseconds?.ToString() ?? "Unavailable"}");
        }

        writer.WriteLine(
            "conditions:");

        foreach (var condition in
                 description.Equipment
                     .Conditions)
        {
            writer.WriteLine(
                $"  {condition.Id} evidence={condition.EvidenceState} value={Value(condition.Value)} quality={condition.Quality?.ToString() ?? "Unavailable"}");
        }

        writer.WriteLine(
            "signalControls:");

        foreach (var signal in
                 state.Signals)
        {
            writer.WriteLine(
                $"  [s{signal.Number}] {signal.ObservationId} semantics={signal.Semantics} {(signal.Enabled ? "enabled" : "disabled")}");
        }

        writer.WriteLine(
            "operations:");

        foreach (var operation in
                 state.Operations)
        {
            writer.WriteLine(
                $"  [{operation.Number}] {operation.Id} intent={operation.IntentType} resource={operation.Resource} {(operation.Enabled ? "enabled" : "disabled")}");
        }

        if (description.RecentOperation is
            { } recentOperation)
        {
            writer.WriteLine(
                $"recentOperation={recentOperation.OperationId} invocation={recentOperation.OperationInvocationId} logical={recentOperation.LogicalTimestampNanoseconds}");
        }
        else
        {
            writer.WriteLine(
                "recentOperation=Unavailable");
        }

        if (description.RecentOutcome is
            { } recentOutcome)
        {
            writer.WriteLine(
                $"recentOutcome={recentOutcome.Status} execution={recentOutcome.ExecutionId} logical={recentOutcome.LogicalTimestampNanoseconds}");
        }
        else
        {
            writer.WriteLine(
                "recentOutcome=Unavailable");
        }
    }

    private static void RenderHost(
        GanglionHostReadStatus host,
        TextWriter writer) =>
        writer.WriteLine(
            $"host={host.State} control={host.ControlState ?? "Unavailable"} hardware={host.HardwareState ?? "Unavailable"} logical={host.LogicalTimeNanoseconds?.ToString() ?? "Unavailable"} pending={host.PendingExecutionCount} fault={host.FaultKind ?? "None"}");

    private static void RenderSafety(
        GanglionSafetyReadStatus safety,
        TextWriter writer)
    {
        writer.WriteLine(
            $"safetyContext={safety.ContextVersion ?? "Unavailable"} mode={safety.OperatingMode ?? "Unavailable"}");

        writer.WriteLine(
            "safetyFacts:");

        foreach (var fact in
                 safety.Facts
                     .OrderBy(
                         static item =>
                             item.Key,
                         StringComparer.Ordinal))
        {
            writer.WriteLine(
                $"  {fact.Key}={fact.Value.ToString().ToLowerInvariant()}");
        }
    }

    private static string Value(
        bool? value) =>
        value switch
        {
            true => "true",
            false => "false",
            null => "Unknown",
        };
}
