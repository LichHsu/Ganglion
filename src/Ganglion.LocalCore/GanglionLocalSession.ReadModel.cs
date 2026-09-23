using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;
using Ganglion.LocalCore;
using Ganglion.Safety;

namespace Ganglion.LocalHost;

public sealed partial class GanglionLocalSession
{
    private readonly Dictionary<
        SemanticInputBindingId,
        SemanticInput>
        latestObservationInputs = [];

    private OperationInvocationAdmission?
        recentOperation;

    private ActionOutcome?
        recentOutcome;

    internal GanglionEquipmentDescription
        DescribeEquipment()
    {
        var health =
            production.Health;

        var host =
            new GanglionHostReadStatus(
                health.State.ToString(),
                health.ControlState?.ToString(),
                health.HardwareState?.ToString(),
                health.CurrentLogicalTime?
                    .Nanoseconds,
                health.PendingExecutionCount,
                health.Fault?.Kind.ToString(),
                LogRootHash);

        var safety =
            SafetyStatus(
                definition.SafetyContext);

        var activeArtifact =
            production.ActiveArtifact;

        var equipmentMetadata =
            activeArtifact?.EquipmentMetadata;

        var equipmentDefinition =
            equipmentMetadata?.Definition;

        var equipmentVersion =
            equipmentMetadata?.DefinitionVersion;

        if (equipmentDefinition is null ||
            equipmentMetadata is null ||
            string.IsNullOrWhiteSpace(
                health.ArtifactVersion))
        {
            return new GanglionEquipmentDescription(
                GanglionEquipmentReadModelContract
                    .SchemaVersion,
                false,
                health.ArtifactVersion,
                equipmentVersion?.Value,
                null,
                host,
                safety,
                RecentOperation(),
                RecentOutcome());
        }

        var projectionByObservation =
            equipmentMetadata.Observations
                .ToDictionary(
                    static item =>
                        item.ObservationId.Value,
                    StringComparer.Ordinal);

        var observations =
            equipmentDefinition
                .Observations
                .OrderBy(
                    static item =>
                        item.Id.Value,
                    StringComparer.Ordinal)
                .Select(
                    observation =>
                        Observation(
                            observation,
                            projectionByObservation,
                            health.HardwareState))
                .ToArray();

        var observationById =
            observations
                .ToDictionary(
                    static item =>
                        item.Id,
                    StringComparer.Ordinal);

        var observationDefinitionById =
            equipmentDefinition
                .Observations
                .ToDictionary(
                    static item =>
                        item.Id.Value,
                    StringComparer.Ordinal);

        var conditions =
            equipmentDefinition
                .Conditions
                .OrderBy(
                    static item =>
                        item.Id.Value,
                    StringComparer.Ordinal)
                .Select(
                    condition =>
                        Condition(
                            condition,
                            observationById,
                            observationDefinitionById))
                .ToArray();

        var equipment =
            new GanglionEquipmentReadDefinition(
                equipmentDefinition.Name,
                equipmentDefinition
                    .Roles
                    .OrderBy(
                        static item =>
                            item.Id.Value,
                        StringComparer.Ordinal)
                    .Select(
                        static item =>
                            new GanglionEquipmentRoleReadModel(
                                item.Id.Value))
                    .ToArray(),
                observations,
                conditions,
                equipmentDefinition
                    .Operations
                    .OrderBy(
                        static item =>
                            item.Id.Value,
                        StringComparer.Ordinal)
                    .Select(
                        static item =>
                            new GanglionOperationReadModel(
                                item.Id.Value,
                                item.TargetRoleId.Value,
                                item.IntentType,
                                item.Resource,
                                item.Payload,
                                item.Priority))
                    .ToArray());

        return new GanglionEquipmentDescription(
            GanglionEquipmentReadModelContract
                .SchemaVersion,
            true,
            health.ArtifactVersion,
            equipmentVersion!.Value.Value,
            equipment,
            host,
            safety,
            RecentOperation(),
            RecentOutcome());
    }

    private GanglionObservationReadModel Observation(
        Observation observation,
        IReadOnlyDictionary<
            string,
            ValidatedEquipmentObservationMetadata>
            projectionByObservation,
        Ganglion.Hardware.HardwareConnectionState?
            hardwareState)
    {
        if (!projectionByObservation.TryGetValue(
                observation.Id.Value,
                out var projection) ||
            !latestObservationInputs.TryGetValue(
                projection.BindingId,
                out var input))
        {
            return new GanglionObservationReadModel(
                observation.Id.Value,
                observation.RoleId.Value,
                ReadSemantics(
                    observation.Semantics),
                GanglionEquipmentEvidenceState
                    .Unavailable,
                null,
                null,
                null,
                null,
                null);
        }

        var state =
            observation.Semantics ==
                ObservationSemantics.Edge
                ? GanglionEquipmentEvidenceState
                    .Historical
                : hardwareState ==
                    Ganglion.Hardware
                        .HardwareConnectionState
                        .Ready
                    ? GanglionEquipmentEvidenceState
                        .Current
                    : GanglionEquipmentEvidenceState
                        .Stale;

        var value =
            ObservationValue(
                input,
                projection);

        return new GanglionObservationReadModel(
            observation.Id.Value,
            observation.RoleId.Value,
            ReadSemantics(
                observation.Semantics),
            state,
            value,
            ReadQuality(
                input.Quality),
            input.LogicalTimestamp
                .Nanoseconds,
            input.ConnectionGeneration,
            input.CorrelationSequence);
    }

    private static GanglionConditionReadModel Condition(
        Condition condition,
        IReadOnlyDictionary<
            string,
            GanglionObservationReadModel>
            observationById,
        IReadOnlyDictionary<
            string,
            Observation>
            observationDefinitionById)
    {
        if (!observationById.TryGetValue(
                condition.SourceObservationId.Value,
                out var observation) ||
            !observationDefinitionById.TryGetValue(
                condition.SourceObservationId.Value,
                out var sourceDefinition) ||
            sourceDefinition.Semantics !=
                ObservationSemantics.Level)
        {
            return new GanglionConditionReadModel(
                condition.Id.Value,
                condition.SourceObservationId.Value,
                GanglionEquipmentEvidenceState
                    .Unavailable,
                null,
                null);
        }

        return new GanglionConditionReadModel(
            condition.Id.Value,
            condition.SourceObservationId.Value,
            observation.EvidenceState,
            observation.Value,
            observation.Quality);
    }

    private static bool? ObservationValue(
        SemanticInput input,
        ValidatedEquipmentObservationMetadata
            projection)
    {
        if (input.Quality !=
            ObservationQuality.Good)
        {
            return null;
        }

        if (input.SourceNeuronId ==
            projection.TrueSourceNeuronId)
        {
            return true;
        }

        if (input.SourceNeuronId ==
            projection.FalseSourceNeuronId)
        {
            return false;
        }

        return null;
    }

    private static GanglionReadObservationSemantics
        ReadSemantics(
            ObservationSemantics semantics) =>
        semantics switch
        {
            ObservationSemantics.Edge =>
                GanglionReadObservationSemantics
                    .Edge,
            ObservationSemantics.Level =>
                GanglionReadObservationSemantics
                    .Level,
            _ => throw new ArgumentOutOfRangeException(
                nameof(semantics)),
        };

    private static GanglionReadObservationQuality
        ReadQuality(
            ObservationQuality quality) =>
        quality switch
        {
            ObservationQuality.Good =>
                GanglionReadObservationQuality
                    .Good,
            ObservationQuality.Unknown =>
                GanglionReadObservationQuality
                    .Unknown,
            ObservationQuality.Bad =>
                GanglionReadObservationQuality
                    .Bad,
            _ => throw new ArgumentOutOfRangeException(
                nameof(quality)),
        };

    private static GanglionSafetyReadStatus SafetyStatus(
        SafetyContextSnapshot? context)
    {
        if (context is null)
        {
            return new GanglionSafetyReadStatus(
                null,
                null,
                null,
                null,
                new SortedDictionary<string, bool>(
                    StringComparer.Ordinal));
        }

        var facts =
            new SortedDictionary<string, bool>(
                StringComparer.Ordinal);

        foreach (var fact in
                 context.Facts)
        {
            facts.Add(
                fact.Name,
                fact.Value);
        }

        return new GanglionSafetyReadStatus(
            context.ContextVersion,
            context.ObservedAt.Nanoseconds,
            context.ValidUntil.Nanoseconds,
            context.OperatingMode,
            facts);
    }

    private GanglionRecentOperationReadModel?
        RecentOperation()
    {
        if (recentOperation is null)
        {
            return null;
        }

        return new GanglionRecentOperationReadModel(
            recentOperation.OperationId.Value,
            recentOperation.InvocationId.Value,
            recentOperation.Input
                .LogicalTimestamp
                .Nanoseconds,
            recentOperation.Input
                .CorrelationSequence);
    }

    private GanglionRecentOutcomeReadModel?
        RecentOutcome()
    {
        if (recentOutcome is null)
        {
            return null;
        }

        return new GanglionRecentOutcomeReadModel(
            recentOutcome.ExecutionId.Value,
            recentOutcome.IntentId.Value,
            recentOutcome.Status.ToString(),
            recentOutcome.LogicalTimestamp
                .Nanoseconds,
            recentOutcome.CorrelationSequence);
    }

    internal SemanticInputBindingId
        ResolveObservationBindingId(
            ObservationId observationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            observationId.Value);

        var metadata =
            production.ActiveArtifact?
                .EquipmentMetadata
            ?? throw new InvalidOperationException(
                "No active Equipment metadata is available.");

        var observation =
            metadata.Observations.SingleOrDefault(
                item =>
                    item.ObservationId ==
                    observationId)
            ?? throw new ArgumentException(
                $"Unknown Equipment observation '{observationId.Value}'.",
                nameof(observationId));

        return observation.BindingId;
    }

    private void TrackObservationEvidence(
        SemanticInput input)
    {
        if (input.Kind is not
            (SemanticInputKind.Observation or
             SemanticInputKind.Reconciliation))
        {
            return;
        }

        latestObservationInputs[
            input.BindingId] =
            input;
    }
}
