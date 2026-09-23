using System.Globalization;
using Ganglion.LocalCore;

namespace Ganglion.Operator;

public sealed record OperatorOperationControl(
    int Number,
    string Id,
    string RoleId,
    string IntentType,
    string Resource,
    string Payload,
    int Priority,
    bool Enabled);

public sealed record OperatorSignalControl(
    int Number,
    string ObservationId,
    string RoleId,
    string Semantics,
    bool Enabled);

public sealed record OperatorViewState(
    GanglionLocalReadConnectionState ConnectionState,
    bool IsStale,
    bool ControlsEnabled,
    string ControlBlockReason,
    string DescriptorArtifactVersion,
    GanglionEquipmentDescription? Description,
    IReadOnlyList<OperatorSignalControl> Signals,
    IReadOnlyList<OperatorOperationControl> Operations);

public sealed class OperatorController
{
    private readonly GanglionLocalCore core;
    private readonly OperatorUiDescriptor descriptor;

    private OperatorViewState? current;
    private string? recentExecutionId;

    public OperatorController(
        GanglionLocalCore core,
        OperatorUiDescriptor descriptor)
    {
        this.core =
            core ??
            throw new ArgumentNullException(
                nameof(core));

        this.descriptor =
            descriptor ??
            throw new ArgumentNullException(
                nameof(descriptor));
    }

    public OperatorViewState Current =>
        current ??
        throw new InvalidOperationException(
            "Operator state has not been refreshed.");

    public OperatorViewState Refresh(
        int connectTimeoutMilliseconds = 500)
    {
        var read =
            core.Describe(
                connectTimeoutMilliseconds);

        var blockReason =
            ControlBlockReason(
                read);

        var enabled =
            string.IsNullOrEmpty(
                blockReason);

        current =
            new OperatorViewState(
                read.ConnectionState,
                read.IsStale,
                enabled,
                blockReason,
                descriptor.ArtifactVersion,
                read.Description,
                descriptor.Equipment
                    .Observations
                    .OrderBy(
                        static item =>
                            item.Id,
                        StringComparer.Ordinal)
                    .Select(
                        (item, index) =>
                            new OperatorSignalControl(
                                index + 1,
                                item.Id,
                                item.RoleId,
                                item.Semantics,
                                enabled))
                    .ToArray(),
                descriptor.Equipment
                    .Operations
                    .OrderBy(
                        static item =>
                            item.Id,
                        StringComparer.Ordinal)
                    .Select(
                        (item, index) =>
                            new OperatorOperationControl(
                                index + 1,
                                item.Id,
                                item.RoleId,
                                item.IntentType,
                                item.Resource,
                                item.Payload,
                                item.Priority,
                                enabled))
                    .ToArray());

        return current;
    }

    public GanglionLocalCoreResult SetObservation(
        int signalNumber,
        bool value,
        string quality = "Good")
    {
        var state =
            Current;

        EnsureControlsEnabled(
            state);

        var signal =
            state.Signals.SingleOrDefault(
                item =>
                    item.Number ==
                    signalNumber)
            ?? throw new ArgumentOutOfRangeException(
                nameof(signalNumber),
                "Unknown operator signal selection.");

        return core.Execute(
            GanglionLocalCoreCommand.SetObservation,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["observationId"] =
                    signal.ObservationId,
                ["value"] =
                    value
                        ? "true"
                        : "false",
                ["logicalTimestampNanoseconds"] =
                    NextLogicalTimestamp(
                        state)
                    .ToString(
                        CultureInfo.InvariantCulture),
                ["quality"] =
                    quality,
            });
    }

    public GanglionLocalCoreResult InvokeOperation(
        int operationNumber)
    {
        var state =
            Current;

        EnsureControlsEnabled(
            state);

        var operation =
            state.Operations.SingleOrDefault(
                item =>
                    item.Number ==
                    operationNumber)
            ?? throw new ArgumentOutOfRangeException(
                nameof(operationNumber),
                "Unknown operator Operation selection.");

        var logicalTimestamp =
            state.Description!
                .Host
                .LogicalTimeNanoseconds ??
            0;

        return core.Execute(
            GanglionLocalCoreCommand.Operation,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["operationId"] =
                    operation.Id,
                ["logicalTimestampNanoseconds"] =
                    logicalTimestamp.ToString(
                        CultureInfo.InvariantCulture),
            });
    }

    public GanglionLocalCoreResult Run()
    {
        EnsureControlsEnabled(
            Current);

        recentExecutionId = null;

        var result =
            core.Run();

        if (result.Success &&
            result.Result.TryGetValue(
                "lastExecutionId",
                out var executionId) &&
            !string.IsNullOrWhiteSpace(
                executionId))
        {
            recentExecutionId =
                executionId;
        }

        return result;
    }

    public GanglionLocalCoreResult CompleteRecentExecution()
    {
        var state =
            Current;

        EnsureControlsEnabled(
            state);

        if (string.IsNullOrWhiteSpace(
                recentExecutionId))
        {
            throw new InvalidOperationException(
                "No dispatched execution is available for outcome completion. Run an allowed Operation first.");
        }

        return core.Execute(
            GanglionLocalCoreCommand.Outcome,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["executionId"] =
                    recentExecutionId,
                ["status"] =
                    "Completed",
                ["logicalTimestampNanoseconds"] =
                    NextLogicalTimestamp(
                        state)
                    .ToString(
                        CultureInfo.InvariantCulture),
            });
    }

    public GanglionLocalCoreResult Reconcile()
    {
        var state =
            Current;

        EnsureCurrentOwnerAvailable(
            state);

        return core.Reconcile();
    }

    private string ControlBlockReason(
        GanglionEquipmentReadModel read)
    {
        if (read.ConnectionState ==
                GanglionLocalReadConnectionState
                    .Disconnected ||
            read.Description is null)
        {
            return "Execution Owner is unavailable.";
        }

        if (read.IsStale ||
            read.ConnectionState ==
                GanglionLocalReadConnectionState
                    .Stale)
        {
            return "Equipment state is stale.";
        }

        var description =
            read.Description;

        if (!description.Available ||
            description.Equipment is null)
        {
            return "Active Equipment description is unavailable.";
        }

        if (!string.Equals(
                descriptor.ArtifactVersion,
                description.ArtifactVersion,
                StringComparison.Ordinal))
        {
            return "operator-ui.json ArtifactVersion does not match the active Execution Owner.";
        }

        if (!string.Equals(
                descriptor.EquipmentDefinitionVersion,
                description.EquipmentDefinitionVersion,
                StringComparison.Ordinal))
        {
            return "operator-ui.json EquipmentDefinitionVersion does not match the active Execution Owner.";
        }

        if (!string.Equals(
                descriptor.Equipment.Name,
                description.Equipment.Name,
                StringComparison.Ordinal))
        {
            return "operator-ui.json Equipment identity does not match the active Execution Owner.";
        }

        if (!string.Equals(
                description.Host.State,
                "Ready",
                StringComparison.Ordinal))
        {
            return $"Execution Owner is not Ready ({description.Host.State}).";
        }

        var liveOperations =
            description.Equipment
                .Operations
                .Select(
                    static item => item.Id)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (descriptor.Equipment.Operations
            .Any(
                operation =>
                    !liveOperations.Contains(
                        operation.Id)))
        {
            return "operator-ui.json Operations do not match the active Equipment description.";
        }

        var liveObservations =
            description.Equipment
                .Observations
                .Select(
                    static item => item.Id)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (descriptor.Equipment.Observations
            .Any(
                observation =>
                    !liveObservations.Contains(
                        observation.Id)))
        {
            return "operator-ui.json Observations do not match the active Equipment description.";
        }

        return string.Empty;
    }

    private static long NextLogicalTimestamp(
        OperatorViewState state)
    {
        var currentLogicalTimestamp =
            state.Description?
                .Host
                .LogicalTimeNanoseconds ??
            0;

        return checked(
            currentLogicalTimestamp + 1);
    }

    private static void EnsureControlsEnabled(
        OperatorViewState state)
    {
        if (!state.ControlsEnabled)
        {
            throw new InvalidOperationException(
                $"Operator controls are disabled: {state.ControlBlockReason}");
        }
    }

    private static void EnsureCurrentOwnerAvailable(
        OperatorViewState state)
    {
        if (state.ConnectionState ==
                GanglionLocalReadConnectionState
                    .Disconnected ||
            state.ConnectionState ==
                GanglionLocalReadConnectionState
                    .Stale ||
            state.IsStale ||
            state.Description is null)
        {
            throw new InvalidOperationException(
                "Reconciliation requires a current Execution Owner connection.");
        }
    }
}
