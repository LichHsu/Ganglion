using Ganglion.Analysis;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public sealed record DesignExecutionObservationReconciliationResult
{
    private DesignExecutionObservationReconciliationResult(
        DesignExecutionIdentityReconciliationResult identity,
        IReadOnlyList<DesignExecutionEntityEvidence> entityEvidence)
    {
        Identity = identity;
        EntityEvidence = entityEvidence;
    }

    public bool Success =>
        Identity.Success;

    public DesignExecutionIdentityReconciliationResult Identity { get; }

    public IReadOnlyList<DesignExecutionEntityEvidence> EntityEvidence { get; }

    internal static DesignExecutionObservationReconciliationResult Succeeded(
        DesignExecutionIdentityReconciliationResult identity,
        IEnumerable<DesignExecutionEntityEvidence> entityEvidence)
    {
        ArgumentNullException.ThrowIfNull(
            identity);
        ArgumentNullException.ThrowIfNull(
            entityEvidence);

        if (!identity.Success)
        {
            throw new InvalidOperationException(
                "Successful Observation reconciliation requires successful identity reconciliation.");
        }

        var normalized =
            entityEvidence
                .Select(
                    item =>
                        item ??
                        throw new InvalidOperationException(
                            "Observation evidence must be non-null."))
                .OrderBy(
                    static item =>
                        item.Kind)
                .ThenBy(
                    static item =>
                        item.EntityId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized.Any(
                static item =>
                    item.Kind !=
                    DesignExecutionEntityKind.Observation))
        {
            throw new InvalidOperationException(
                "Observation reconciliation may contain only Observation evidence.");
        }

        if (normalized
                .Select(
                    static item =>
                        item.EntityId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Observation evidence IDs must be unique.");
        }

        return new DesignExecutionObservationReconciliationResult(
            identity,
            normalized);
    }

    internal static DesignExecutionObservationReconciliationResult Failed(
        DesignExecutionIdentityReconciliationResult identity)
    {
        ArgumentNullException.ThrowIfNull(
            identity);

        if (identity.Success)
        {
            throw new InvalidOperationException(
                "Failed Observation reconciliation requires failed identity reconciliation.");
        }

        return new DesignExecutionObservationReconciliationResult(
            identity,
            []);
    }
}

public static partial class DesignExecutionReconciler
{
    public static DesignExecutionObservationReconciliationResult
        ReconcileObservations(
            CapabilityUsageReport capabilityReport,
            ReadOnlySpan<byte> logBytes,
            ReadOnlySpan<byte> patternBytes)
    {
        var preparation =
            Prepare(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!preparation.Identity.Success)
        {
            return DesignExecutionObservationReconciliationResult.Failed(
                preparation.Identity);
        }

        var context =
            preparation.Context ??
            throw new InvalidOperationException(
                "Successful reconciliation preparation requires context.");

        var embeddedBytes =
            AnalysisPatternArtifactSerializer
                .DecodeEmbeddedArtifact(
                    context.Pattern);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                embeddedBytes);

        if (!inspection.IsValid ||
            inspection.Artifact?.EquipmentProjection is not
                { } projection)
        {
            throw new InvalidOperationException(
                "M27 Project target must contain a valid canonical Equipment projection.");
        }

        var sequencesByBinding =
            context.Log.Records
                .Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.SemanticInputAccepted)
                .Select(
                    static record =>
                    {
                        var hasBinding =
                            record.Attributes.TryGetValue(
                                "bindingId",
                                out var bindingId) &&
                            !string.IsNullOrEmpty(
                                bindingId);

                        return new
                        {
                            Record = record,
                            HasBinding = hasBinding,
                            BindingId = bindingId,
                        };
                    })
                .Where(
                    static item =>
                        item.HasBinding)
                .GroupBy(
                    static item =>
                        item.BindingId!,
                    StringComparer.Ordinal)
                .ToDictionary(
                    static group =>
                        group.Key,
                    static group =>
                        (IReadOnlyList<ulong>)group
                            .Select(
                                static item =>
                                    item.Record.Sequence)
                            .Distinct()
                            .OrderBy(
                                static sequence =>
                                    sequence)
                            .ToArray(),
                    StringComparer.Ordinal);

        var evidence =
            projection.Observations
                .Select(
                    observation =>
                    {
                        sequencesByBinding.TryGetValue(
                            observation.BindingId.Value,
                            out var sequences);

                        sequences ??=
                            [];

                        return new DesignExecutionEntityEvidence(
                            DesignExecutionEntityKind.Observation,
                            observation.ObservationId.Value,
                            DesignExecutionEvidenceAvailability.Complete,
                            sequences.Count == 0
                                ? DesignExecutionObservationState
                                    .NotObservedInEvidence
                                : DesignExecutionObservationState
                                    .Observed,
                            sequences);
                    })
                .ToArray();

        return DesignExecutionObservationReconciliationResult.Succeeded(
            preparation.Identity,
            evidence);
    }
}
