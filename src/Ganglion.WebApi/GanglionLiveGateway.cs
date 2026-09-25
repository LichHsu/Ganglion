using System.Globalization;
using Ganglion.LocalCore;

namespace Ganglion.WebApi;

public sealed class GanglionLiveGateway
    : IDisposable
{
    private readonly GanglionLocalCore core;

    public GanglionLiveGateway(
        string pipeName)
    {
        core =
            GanglionLocalCore.OpenClient(
                pipeName);
    }

    public GanglionEquipmentReadModel Describe() =>
        core.Describe();

    public GanglionLocalCoreResult SetObservation(
        LiveObservationRequest request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        return core.Execute(
            GanglionLocalCoreCommand.SetObservation,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["observationId"] =
                    request.ObservationId,
                ["value"] =
                    request.Value
                        ? "true"
                        : "false",
                ["logicalTimestampNanoseconds"] =
                    NextLogicalTimestamp()
                        .ToString(
                            CultureInfo.InvariantCulture),
                ["quality"] =
                    request.Quality,
            });
    }

    public GanglionLocalCoreResult InvokeOperation(
        LiveOperationRequest request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        return core.Execute(
            GanglionLocalCoreCommand.Operation,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["operationId"] =
                    request.OperationId,
                ["logicalTimestampNanoseconds"] =
                    CurrentLogicalTimestamp()
                        .ToString(
                            CultureInfo.InvariantCulture),
            });
    }

    public GanglionLocalCoreResult Run() =>
        core.Run();

    public GanglionLocalCoreResult SubmitOutcome(
        LiveOutcomeRequest request)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        return core.Execute(
            GanglionLocalCoreCommand.Outcome,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["executionId"] =
                    request.ExecutionId,
                ["status"] =
                    request.Status,
                ["logicalTimestampNanoseconds"] =
                    NextLogicalTimestamp()
                        .ToString(
                            CultureInfo.InvariantCulture),
            });
    }

    public GanglionLocalCoreResult Reconcile() =>
        core.Reconcile();

    public void Dispose() =>
        core.Dispose();

    private long CurrentLogicalTimestamp()
    {
        var read =
            core.Describe();

        return read.Description?
                   .Host
                   .LogicalTimeNanoseconds ??
               0;
    }

    private long NextLogicalTimestamp() =>
        checked(
            CurrentLogicalTimestamp() +
            1);
}
