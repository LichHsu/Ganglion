using System.Globalization;
using System.Security.Cryptography;
using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Equipment;
using Ganglion.Hosting;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.LocalHost;

public sealed partial class GanglionLocalSession
    : IDisposable
{
    private readonly IVendorAdapter vendor;
    private readonly IRecoveryCheckpointStore checkpointStore;
    private readonly AppendOnlyExecutionLogWriter log;
    private readonly LocalSessionDefinition definition;
    private readonly GanglionProductionHost production;

    private bool started;
    private bool stopped;
    private bool faultLogged;
    private bool vendorConnected;

    public GanglionLocalSession(
        LocalSessionDefinition definition,
        ISafetyKernel safetyKernel,
        IVendorAdapter vendor,
        IRecoveryCheckpointStore checkpointStore,
        AppendOnlyExecutionLogWriter log,
        IActionArbiter? arbiter = null,
        ProductionHostLimits? limits = null)
    {
        this.definition =
            definition ??
            throw new ArgumentNullException(
                nameof(definition));

        this.vendor =
            vendor ??
            throw new ArgumentNullException(
                nameof(vendor));

        this.checkpointStore =
            checkpointStore ??
            throw new ArgumentNullException(
                nameof(checkpointStore));

        this.log =
            log ??
            throw new ArgumentNullException(
                nameof(log));

        ArgumentNullException.ThrowIfNull(
            safetyKernel);

        production =
            new GanglionProductionHost(
                new ProductionHostDefinition(
                    definition.ArtifactBytes,
                    definition.ManifestBytes,
                    vendor.HardwareBindings,
                    definition.OutcomeFeedbackBinding),
                safetyKernel,
                vendor,
                checkpointStore,
                arbiter,
                limits);
    }

    public ProductionHostHealth Health =>
        production.Health;

    public string LogRootHash =>
        log.RootHash;

    public bool IsStopped =>
        stopped;

    public ProductionHostHealth Start()
    {
        EnsureNotStopped();

        if (started)
        {
            throw new InvalidOperationException(
                "Local session is already started.");
        }

        Append(
            ExecutionLogRecordType.SessionStarted,
            null,
            Attributes(
                ("vendorAdapterId",
                    vendor.Descriptor.AdapterId),
                ("vendorContractVersion",
                    vendor.Descriptor.ContractVersion),
                ("localHostContractVersion",
                    LocalHostContract.Version)));

        started = true;

        var health =
            production.Start();

        if (health.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return health;
        }

        Append(
            ExecutionLogRecordType.ArtifactActivated,
            health.CurrentLogicalTime?.Nanoseconds,
            Attributes(
                ("artifactFileDigest",
                    health.ArtifactFileDigest ??
                    string.Empty),
                ("artifactVersion",
                    health.ArtifactVersion ??
                    string.Empty),
                ("networkVersion",
                    health.NetworkVersion?.Value ??
                    string.Empty),
                ("hostState",
                    health.State.ToString())));

        AppendCheckpointEvidence();

        return health;
    }

    public HardwareIngressResult ConnectVendor(
        ulong generation,
        NcsTime logicalTimestamp)
    {
        EnsureStartedAndOpen();

        var snapshot =
            vendor.Connect(
                new VendorConnectionRequest(
                    generation,
                    logicalTimestamp));

        production.BeginHardwareConnection(
            generation);

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return new HardwareIngressResult(
                HardwareIngressStatus.Faulted,
                [],
                production.Fault?.HardwareFault);
        }

        var result =
            production.ApplyHardwareSnapshot(
                snapshot);

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return result;
        }

        vendorConnected = true;

        Append(
            ExecutionLogRecordType.VendorConnected,
            logicalTimestamp.Nanoseconds,
            Attributes(
                ("adapterId",
                    vendor.Descriptor.AdapterId),
                ("connectionGeneration",
                    generation.ToString(
                        CultureInfo.InvariantCulture))));

        Append(
            ExecutionLogRecordType.HardwareSnapshotAccepted,
            snapshot.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("connectionGeneration",
                    snapshot.ConnectionGeneration.ToString(
                        CultureInfo.InvariantCulture)),
                ("sequence",
                    snapshot.Sequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("ingressStatus",
                    result.Status.ToString()),
                ("valueCount",
                    snapshot.Values.Count.ToString(
                        CultureInfo.InvariantCulture))));

        foreach (var input in
                 result.SemanticInputs)
        {
            TrackObservationEvidence(
                input);

            AppendSemanticInput(
                input,
                ExecutionLogRecordType.SemanticInputAccepted);
        }

        AppendCheckpointEvidence();

        return result;
    }

    public IReadOnlyList<HardwareIngressResult>
        DrainVendorFrames()
    {
        EnsureStartedAndOpen();

        var results =
            new List<HardwareIngressResult>();

        while (vendor.TryReceiveIncremental(
                   out var frame))
        {
            var result =
                production.AcceptHardwareIncremental(
                    frame);

            results.Add(
                result);

            if (result.Status ==
                    HardwareIngressStatus.Faulted ||
                production.State ==
                    ProductionHostState.Faulted)
            {
                AppendHostFault();
                break;
            }

            Append(
                ExecutionLogRecordType.HardwareFrameAccepted,
                frame.LogicalTimestamp.Nanoseconds,
                Attributes(
                    ("connectionGeneration",
                        frame.ConnectionGeneration.ToString(
                            CultureInfo.InvariantCulture)),
                    ("sequence",
                        frame.Sequence.ToString(
                            CultureInfo.InvariantCulture)),
                    ("signalId",
                        frame.SignalId.Value),
                    ("quality",
                        frame.Quality.ToString()),
                    ("ingressStatus",
                        result.Status.ToString()),
                    ("value",
                        frame.Value
                            ? "true"
                            : "false"),
                    ("correlationSequence",
                        Optional(
                            frame.CorrelationSequence))));

            if (result.Status ==
                HardwareIngressStatus.Accepted)
            {
                foreach (var input in
                         result.SemanticInputs)
                {
                    TrackObservationEvidence(
                        input);

                    AppendSemanticInput(
                        input,
                        ExecutionLogRecordType.SemanticInputAccepted);
                }

                AppendCheckpointEvidence();
            }
        }

        return results;
    }

    public OperationInvocationAdmission SubmitOperation(
        OperationId operationId,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null)
    {
        EnsureStartedAndOpen();

        OperationInvocationAdmission admission;

        try
        {
            admission =
                production.SubmitOperation(
                    operationId,
                    logicalTimestamp,
                    correlationSequence);
        }
        catch
        {
            if (production.State ==
                ProductionHostState.Faulted)
            {
                AppendHostFault();
            }

            throw;
        }

        recentOperation =
            admission;

        AppendSemanticInput(
            admission.Input,
            ExecutionLogRecordType.SemanticInputAccepted);

        AppendCheckpointEvidence();

        return admission;
    }

    public LifecycleControlRunResult
        RunUntilQuiescent()
    {
        EnsureStartedAndOpen();

        LifecycleControlRunResult result;

        try
        {
            result =
                production.RunUntilQuiescent(
                    definition.SafetyContext,
                    definition.MaxTimestampStepsPerRun);
        }
        catch
        {
            AppendHostFault();
            throw;
        }

        foreach (var step in
                 result.Steps)
        {
            AppendControlStep(
                step);
        }

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return result;
        }

        AppendCheckpointEvidence();

        return result;
    }

    public ActionOutcomeIngressResult SubmitOutcome(
        ActionOutcome outcome)
    {
        EnsureStartedAndOpen();

        ActionOutcomeIngressResult result;

        try
        {
            result =
                production.SubmitOutcome(
                    outcome);
        }
        catch
        {
            AppendHostFault();
            throw;
        }

        if (result.Status ==
            ActionOutcomeIngressStatus.Accepted)
        {
            recentOutcome =
                outcome;

            AppendOutcome(
                outcome);

            if (result.FeedbackInput is not null)
            {
                AppendSemanticInput(
                    result.FeedbackInput,
                    ExecutionLogRecordType.FeedbackInputAccepted);
            }
        }

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return result;
        }

        AppendCheckpointEvidence();

        return result;
    }

    public ActionLifecycleReconciliationResult Reconcile()
    {
        EnsureStartedAndOpen();

        ActionLifecycleReconciliationResult result;

        try
        {
            result =
                production.Reconcile();
        }
        catch
        {
            AppendHostFault();
            throw;
        }

        foreach (var outcome in
                 result.AcceptedOutcomes)
        {
            recentOutcome =
                outcome;

            AppendOutcome(
                outcome);
        }

        foreach (var feedback in
                 result.FeedbackInputs)
        {
            AppendSemanticInput(
                feedback,
                ExecutionLogRecordType.FeedbackInputAccepted);
        }

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();
            return result;
        }

        Append(
            ExecutionLogRecordType.ReconciliationCompleted,
            production.Health
                .CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("status",
                    result.Status.ToString()),
                ("queriedExecutionCount",
                    result.QueriedExecutionIds.Count.ToString(
                        CultureInfo.InvariantCulture)),
                ("acceptedOutcomeCount",
                    result.AcceptedOutcomes.Count.ToString(
                        CultureInfo.InvariantCulture))));

        AppendCheckpointEvidence();

        return result;
    }

    public void DisconnectVendor()
    {
        EnsureStartedAndOpen();

        if (!vendorConnected)
        {
            return;
        }

        if (production.State ==
            ProductionHostState.Ready)
        {
            production.DisconnectHardware();
        }

        vendor.Disconnect();
        vendorConnected = false;

        Append(
            ExecutionLogRecordType.VendorDisconnected,
            production.Health
                .CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("adapterId",
                    vendor.Descriptor.AdapterId)));
    }

    public void Stop()
    {
        if (stopped)
        {
            return;
        }

        if (!started)
        {
            throw new InvalidOperationException(
                "Local session has not been started.");
        }

        production.Stop();

        if (production.State ==
            ProductionHostState.Faulted)
        {
            AppendHostFault();

            if (vendorConnected)
            {
                vendor.Disconnect();
                vendorConnected = false;
            }

            log.Close();
            stopped = true;
            return;
        }

        AppendCheckpointEvidence();

        if (vendorConnected)
        {
            vendor.Disconnect();
            vendorConnected = false;

            Append(
                ExecutionLogRecordType.VendorDisconnected,
                production.Health
                    .CurrentLogicalTime?
                    .Nanoseconds,
                Attributes(
                    ("adapterId",
                        vendor.Descriptor.AdapterId)));
        }

        Append(
            ExecutionLogRecordType.SessionStopped,
            production.Health
                .CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("hostState",
                    production.State.ToString())));

        log.Close();
        stopped = true;
    }

    public void Dispose()
    {
        if (!stopped &&
            started)
        {
            Stop();
            return;
        }

        if (!log.IsClosed)
        {
            log.Close();
        }
    }

    private void EnsureStartedAndOpen()
    {
        EnsureNotStopped();

        if (!started)
        {
            throw new InvalidOperationException(
                "Local session has not been started.");
        }
    }

    private void EnsureNotStopped()
    {
        if (stopped)
        {
            throw new InvalidOperationException(
                "Local session is stopped.");
        }
    }
}
