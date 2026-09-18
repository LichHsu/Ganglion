using System.Globalization;
using System.Security.Cryptography;
using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.LocalHost;

public sealed class GanglionLocalSession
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
                    AppendSemanticInput(
                        input,
                        ExecutionLogRecordType.SemanticInputAccepted);
                }

                AppendCheckpointEvidence();
            }
        }

        return results;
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

    private void AppendControlStep(
        LifecycleControlStep step)
    {
        if (step.RuntimeStep.Advanced)
        {
            Append(
                ExecutionLogRecordType.RuntimeTimestampAdvanced,
                step.RuntimeStep.CurrentTime.Nanoseconds,
                Attributes(
                    ("controlState",
                        step.State.ToString())));
        }

        foreach (var spike in
                 step.RuntimeStep.NewGeneratedSpikes)
        {
            Append(
                ExecutionLogRecordType.SpikeEmitted,
                spike.Timestamp.Nanoseconds,
                Attributes(
                    ("spikeSequence",
                        spike.Sequence.ToString(
                            CultureInfo.InvariantCulture)),
                    ("sourceNeuronId",
                        spike.SourceId.Value),
                    ("microstep",
                        spike.Microstep.ToString(
                            CultureInfo.InvariantCulture)),
                    ("strength",
                        spike.Strength.ToString(
                            CultureInfo.InvariantCulture)),
                    ("causeSequence",
                        Optional(
                            spike.CauseSequence)),
                    ("correlationSequence",
                        spike.CorrelationSequence.ToString(
                            CultureInfo.InvariantCulture))));
        }

        foreach (var intent in
                 step.RuntimeStep.NewActionIntents)
        {
            AppendIntent(
                intent);
        }

        foreach (var decision in
                 step.ArbitrationDecisions)
        {
            Append(
                ExecutionLogRecordType.ArbitrationDecision,
                decision.Intent.LogicalTimestamp.Nanoseconds,
                Attributes(
                    ("intentId",
                        decision.Intent.Id.Value),
                    ("status",
                        decision.Status.ToString()),
                    ("reasonCode",
                        decision.ReasonCode)));
        }

        foreach (var decision in
                 step.SafetyDecisions)
        {
            Append(
                ExecutionLogRecordType.SafetyDecision,
                step.CurrentTime.Nanoseconds,
                Attributes(
                    ("decisionId",
                        decision.Id.Value),
                    ("intentId",
                        decision.IntentId.Value),
                    ("allowed",
                        decision.Allowed
                            ? "true"
                            : "false"),
                    ("policyVersion",
                        decision.PolicyVersion.Value),
                    ("contextVersion",
                        decision.ContextVersion ??
                        string.Empty),
                    ("reasons",
                        string.Join(
                            ",",
                            decision.Reasons.Select(
                                static reason =>
                                    reason.FactName is null
                                        ? reason.Code
                                        : $"{reason.Code}:{reason.FactName}")))));
        }

        foreach (var receipt in
                 step.DispatchReceipts)
        {
            Append(
                ExecutionLogRecordType.ActionDispatched,
                step.CurrentTime.Nanoseconds,
                Attributes(
                    ("executionId",
                        receipt.ExecutionId.Value),
                    ("intentId",
                        receipt.IntentId.Value),
                    ("correlationSequence",
                        receipt.CorrelationSequence.ToString(
                            CultureInfo.InvariantCulture))));
        }
    }

    private void AppendIntent(
        ActionIntent intent)
    {
        Append(
            ExecutionLogRecordType.ActionIntentProduced,
            intent.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("intentId",
                    intent.Id.Value),
                ("bindingId",
                    intent.BindingId.Value),
                ("intentType",
                    intent.IntentType),
                ("resourceId",
                    intent.TargetResourceId.Value),
                ("payload",
                    intent.Payload),
                ("sourceSpikeSequence",
                    intent.SourceSpikeSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("correlationSequence",
                    intent.CorrelationSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("networkVersion",
                    intent.NetworkVersion.Value),
                ("priority",
                    intent.Priority.ToString(
                        CultureInfo.InvariantCulture))));
    }

    private void AppendOutcome(
        ActionOutcome outcome)
    {
        Append(
            ExecutionLogRecordType.ActionOutcomeAccepted,
            outcome.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("outcomeId",
                    outcome.Id.Value),
                ("executionId",
                    outcome.ExecutionId.Value),
                ("intentId",
                    outcome.IntentId.Value),
                ("status",
                    outcome.Status.ToString()),
                ("correlationSequence",
                    outcome.CorrelationSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("detail",
                    outcome.Detail ??
                    string.Empty)));
    }

    private void AppendSemanticInput(
        SemanticInput input,
        ExecutionLogRecordType type)
    {
        Append(
            type,
            input.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("bindingId",
                    input.BindingId.Value),
                ("sourceNeuronId",
                    input.SourceNeuronId.Value),
                ("kind",
                    input.Kind.ToString()),
                ("quality",
                    input.Quality.ToString()),
                ("strength",
                    input.Strength.ToString(
                        CultureInfo.InvariantCulture)),
                ("connectionGeneration",
                    input.ConnectionGeneration.ToString(
                        CultureInfo.InvariantCulture)),
                ("correlationSequence",
                    Optional(
                        input.CorrelationSequence))));
    }

    private void AppendCheckpointEvidence()
    {
        byte[]? bytes;

        try
        {
            bytes =
                checkpointStore.TryRead();
        }
        catch
        {
            Append(
                ExecutionLogRecordType.FaultRaised,
                production.Health
                    .CurrentLogicalTime?
                    .Nanoseconds,
                Attributes(
                    ("faultScope",
                        "LocalHost"),
                    ("faultKind",
                        LocalHostFaultKind
                            .CheckpointEvidenceReadFailure
                            .ToString())));

            throw;
        }

        if (bytes is null)
        {
            Append(
                ExecutionLogRecordType.FaultRaised,
                production.Health
                    .CurrentLogicalTime?
                    .Nanoseconds,
                Attributes(
                    ("faultScope",
                        "LocalHost"),
                    ("faultKind",
                        LocalHostFaultKind
                            .CheckpointEvidenceReadFailure
                            .ToString())));

            throw new InvalidOperationException(
                "Production reported success but no recovery checkpoint is readable.");
        }

        var digest =
            "sha256:" +
            Convert.ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();

        Append(
            ExecutionLogRecordType.CheckpointCommitted,
            production.Health
                .CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("digest",
                    digest)));
    }

    private void AppendHostFault()
    {
        if (faultLogged)
        {
            return;
        }

        var health =
            production.Health;

        Append(
            ExecutionLogRecordType.FaultRaised,
            health.CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("faultScope",
                    "ProductionHost"),
                ("hostFaultKind",
                    health.Fault?.Kind.ToString() ??
                    string.Empty),
                ("controlFaultKind",
                    health.Fault?.ControlFault?.Kind.ToString() ??
                    string.Empty),
                ("hardwareFaultKind",
                    health.Fault?.HardwareFault?.Kind.ToString() ??
                    string.Empty)));

        faultLogged = true;
    }

    private ExecutionLogRecord Append(
        ExecutionLogRecordType type,
        long? logicalTimestampNanoseconds,
        IEnumerable<KeyValuePair<string, string>> attributes) =>
        log.Append(
            type,
            logicalTimestampNanoseconds,
            attributes);

    private static IReadOnlyList<KeyValuePair<string, string>>
        Attributes(
            params (string Key, string Value)[] values) =>
        values
            .Select(
                static value =>
                    new KeyValuePair<string, string>(
                        value.Key,
                        value.Value))
            .ToArray();

    private static string Optional(
        ulong? value) =>
        value?.ToString(
            CultureInfo.InvariantCulture) ??
        string.Empty;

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
