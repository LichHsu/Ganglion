using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Recovery;
using Ganglion.Runtime;

namespace Ganglion.Runtime.Tests;

public sealed class HardwareIntegrationTests
{
    [Fact]
    public void M14A_StartupLevelSnapshotProducesReconciliationInput()
    {
        var gateway =
            Gateway(
                LevelBinding(
                    "Door",
                    "Door"));

        gateway.BeginConnection(1);

        var result =
            gateway.ApplySnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    Value(
                        "Door",
                        true,
                        ObservationQuality.Good,
                        77)));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);
        Assert.Equal(
            HardwareConnectionState.Ready,
            gateway.State);

        var input =
            Assert.Single(
                result.SemanticInputs);

        Assert.Equal(
            SemanticInputKind.Reconciliation,
            input.Kind);
        Assert.Equal(
            new NeuronId("Door.True"),
            input.SourceNeuronId);
        Assert.Equal(
            1UL,
            input.ConnectionGeneration);
        Assert.Equal(
            77UL,
            input.CorrelationSequence);
    }

    [Fact]
    public void M14B_SnapshotOutputOrderIsCanonical()
    {
        var bindings = new[]
        {
            LevelBinding("B", "B"),
            LevelBinding("A", "A"),
        };

        var left =
            Gateway(bindings);
        var right =
            Gateway(bindings);

        left.BeginConnection(1);
        right.BeginConnection(1);

        var leftResult =
            left.ApplySnapshot(
                Snapshot(
                    1,
                    5,
                    NcsTime.FromMilliseconds(1),
                    Value(
                        "B",
                        true,
                        ObservationQuality.Good),
                    Value(
                        "A",
                        false,
                        ObservationQuality.Good)));

        var rightResult =
            right.ApplySnapshot(
                Snapshot(
                    1,
                    5,
                    NcsTime.FromMilliseconds(1),
                    Value(
                        "A",
                        false,
                        ObservationQuality.Good),
                    Value(
                        "B",
                        true,
                        ObservationQuality.Good)));

        Assert.Equal(
            InputsSignature(leftResult),
            InputsSignature(rightResult));

        Assert.Equal(
            [
                "A",
                "B",
            ],
            leftResult.SemanticInputs
                .Select(
                    static input =>
                        input.BindingId.Value)
                .ToArray());
    }

    [Fact]
    public void M14C_IncrementalFramePreservesGenerationTimeAndCorrelation()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        var result =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    11,
                    NcsTime.FromMilliseconds(5),
                    "Sensor",
                    false,
                    ObservationQuality.Good,
                    123));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);

        var input =
            Assert.Single(
                result.SemanticInputs);

        Assert.Equal(
            SemanticInputKind.Observation,
            input.Kind);
        Assert.Equal(
            1UL,
            input.ConnectionGeneration);
        Assert.Equal(
            NcsTime.FromMilliseconds(5),
            input.LogicalTimestamp);
        Assert.Equal(
            123UL,
            input.CorrelationSequence);
        Assert.Equal(
            new NeuronId("Sensor.False"),
            input.SourceNeuronId);
    }

    [Fact]
    public void M14D_IncrementalBeforeSnapshotFaults()
    {
        var gateway =
            Gateway(
                LevelBinding(
                    "Sensor",
                    "Sensor"));

        gateway.BeginConnection(1);

        var result =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    1,
                    NcsTime.Zero,
                    "Sensor",
                    true,
                    ObservationQuality.Good));

        Assert.Equal(
            HardwareIngressStatus.Faulted,
            result.Status);
        Assert.Equal(
            HardwareGatewayFaultKind.SnapshotRequired,
            result.Fault!.Kind);
        Assert.Equal(
            HardwareConnectionState.Faulted,
            gateway.State);
    }

    [Fact]
    public void M14E_ReconnectSnapshotReconstructsMissedLevelChange()
    {
        var gateway =
            Gateway(
                LevelBinding(
                    "Door",
                    "Door"));

        gateway.BeginConnection(1);

        var first =
            gateway.ApplySnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    Value(
                        "Door",
                        false,
                        ObservationQuality.Good)));

        Assert.Equal(
            new NeuronId("Door.False"),
            Assert.Single(
                first.SemanticInputs)
                .SourceNeuronId);

        gateway.Disconnect();
        gateway.BeginConnection(2);

        var second =
            gateway.ApplySnapshot(
                Snapshot(
                    2,
                    100,
                    NcsTime.FromMilliseconds(20),
                    Value(
                        "Door",
                        true,
                        ObservationQuality.Good)));

        var reconciled =
            Assert.Single(
                second.SemanticInputs);

        Assert.Equal(
            new NeuronId("Door.True"),
            reconciled.SourceNeuronId);
        Assert.Equal(
            2UL,
            reconciled.ConnectionGeneration);
        Assert.Equal(
            SemanticInputKind.Reconciliation,
            reconciled.Kind);
    }

    [Fact]
    public void M14F_StaleGenerationIsIgnored()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        gateway.Disconnect();
        gateway.BeginConnection(2);
        gateway.ApplySnapshot(
            Snapshot(
                2,
                20,
                NcsTime.FromMilliseconds(10),
                Value(
                    "Sensor",
                    true,
                    ObservationQuality.Good)));

        var stale =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    21,
                    NcsTime.FromMilliseconds(11),
                    "Sensor",
                    false,
                    ObservationQuality.Good));

        Assert.Equal(
            HardwareIngressStatus.StaleIgnored,
            stale.Status);
        Assert.Empty(
            stale.SemanticInputs);
        Assert.Equal(
            HardwareConnectionState.Ready,
            gateway.State);
        Assert.Equal(
            20UL,
            gateway.LastAcceptedSequence);
    }

    [Fact]
    public void M14G_ExactDuplicateIncrementalIsIdempotent()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        var frame =
            Incremental(
                1,
                11,
                NcsTime.FromMilliseconds(1),
                "Sensor",
                true,
                ObservationQuality.Good,
                9);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            gateway.AcceptIncremental(
                frame).Status);

        var duplicate =
            gateway.AcceptIncremental(
                frame);

        Assert.Equal(
            HardwareIngressStatus.DuplicateIgnored,
            duplicate.Status);
        Assert.Empty(
            duplicate.SemanticInputs);
        Assert.Equal(
            HardwareConnectionState.Ready,
            gateway.State);
    }

    [Fact]
    public void M14H_ConflictingDuplicateFrameFaults()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        gateway.AcceptIncremental(
            Incremental(
                1,
                11,
                NcsTime.FromMilliseconds(1),
                "Sensor",
                true,
                ObservationQuality.Good));

        var conflict =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    11,
                    NcsTime.FromMilliseconds(1),
                    "Sensor",
                    false,
                    ObservationQuality.Good));

        Assert.Equal(
            HardwareGatewayFaultKind.ConflictingDuplicateFrame,
            conflict.Fault!.Kind);
        Assert.Equal(
            HardwareConnectionState.Faulted,
            gateway.State);
    }

    [Fact]
    public void M14I_SequenceGapFaults()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        var gap =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    12,
                    NcsTime.FromMilliseconds(1),
                    "Sensor",
                    true,
                    ObservationQuality.Good));

        Assert.Equal(
            HardwareIngressStatus.Faulted,
            gap.Status);
        Assert.Equal(
            HardwareGatewayFaultKind.SequenceGap,
            gap.Fault!.Kind);
        Assert.Empty(
            gap.SemanticInputs);
    }

    [Fact]
    public void M14J_UnknownSignalFaults()
    {
        var gateway =
            ReadyGateway(
                "Sensor");

        var result =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    11,
                    NcsTime.FromMilliseconds(1),
                    "Unknown",
                    true,
                    ObservationQuality.Good));

        Assert.Equal(
            HardwareGatewayFaultKind.UnknownSignal,
            result.Fault!.Kind);
        Assert.Equal(
            HardwareConnectionState.Faulted,
            gateway.State);
    }

    [Fact]
    public void M14K_IncompleteOrDuplicateSnapshotFaults()
    {
        var incomplete =
            Gateway(
                LevelBinding(
                    "A",
                    "A"),
                LevelBinding(
                    "B",
                    "B"));

        incomplete.BeginConnection(1);

        var missing =
            incomplete.ApplySnapshot(
                Snapshot(
                    1,
                    1,
                    NcsTime.Zero,
                    Value(
                        "A",
                        true,
                        ObservationQuality.Good)));

        Assert.Equal(
            HardwareGatewayFaultKind.IncompleteSnapshot,
            missing.Fault!.Kind);

        var duplicate =
            Gateway(
                LevelBinding(
                    "A",
                    "A"));

        duplicate.BeginConnection(1);

        var repeated =
            duplicate.ApplySnapshot(
                Snapshot(
                    1,
                    1,
                    NcsTime.Zero,
                    Value(
                        "A",
                        true,
                        ObservationQuality.Good),
                    Value(
                        "A",
                        true,
                        ObservationQuality.Good)));

        Assert.Equal(
            HardwareGatewayFaultKind.DuplicateSnapshotSignal,
            repeated.Fault!.Kind);
    }

    [Theory]
    [InlineData(ObservationQuality.Unknown)]
    [InlineData(ObservationQuality.Bad)]
    public void M14L_UnknownAndBadQualityRemainExplicit(
        ObservationQuality quality)
    {
        var gateway =
            Gateway(
                LevelBinding(
                    "Sensor",
                    "Sensor"));

        gateway.BeginConnection(1);

        var result =
            gateway.ApplySnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    Value(
                        "Sensor",
                        true,
                        quality)));

        var input =
            Assert.Single(
                result.SemanticInputs);

        Assert.Equal(
            new NeuronId(
                "Sensor.Unknown"),
            input.SourceNeuronId);
        Assert.Equal(
            quality,
            input.Quality);
    }

    [Fact]
    public void M14M_EdgeSnapshotDoesNotInventOccurrence()
    {
        var gateway =
            Gateway(
                EdgeBinding(
                    "Button",
                    "Button"));

        gateway.BeginConnection(1);

        var snapshot =
            gateway.ApplySnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    Value(
                        "Button",
                        true,
                        ObservationQuality.Good)));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            snapshot.Status);
        Assert.Empty(
            snapshot.SemanticInputs);
        Assert.Equal(
            HardwareConnectionState.Ready,
            gateway.State);

        var incremental =
            gateway.AcceptIncremental(
                Incremental(
                    1,
                    11,
                    NcsTime.FromMilliseconds(1),
                    "Button",
                    true,
                    ObservationQuality.Good));

        var input =
            Assert.Single(
                incremental.SemanticInputs);

        Assert.Equal(
            SemanticInputKind.Observation,
            input.Kind);
        Assert.Equal(
            new NeuronId(
                "Button.True"),
            input.SourceNeuronId);
    }

    [Fact]
    public void M14N_ReferenceDispatcherFreshCreateIsDeterministic()
    {
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var intent =
            Intent("fresh");

        var receipt =
            dispatcher.Dispatch(
                intent);

        Assert.False(
            string.IsNullOrWhiteSpace(
                receipt.ExecutionId.Value));
        Assert.Equal(
            intent.Id,
            receipt.IntentId);
        Assert.Equal(
            intent.CorrelationSequence,
            receipt.CorrelationSequence);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
        Assert.Single(
            dispatcher.Executions);
    }

    [Fact]
    public void M14O_DispatchOrRecoverIsIdempotentByIntentId()
    {
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var intent =
            Intent("recoverable");

        var first =
            dispatcher.DispatchOrRecover(
                intent);
        var second =
            dispatcher.DispatchOrRecover(
                intent);

        Assert.Equal(
            ActionDispatchResolutionKind.Created,
            first.Kind);
        Assert.Equal(
            ActionDispatchResolutionKind.Existing,
            second.Kind);
        Assert.Equal(
            first.Receipt,
            second.Receipt);
        Assert.Equal(
            1,
            dispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M14P_ReconciliationReturnsNormalizedRecordedEvidence()
    {
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var intent =
            Intent("reconcile");

        var receipt =
            dispatcher.Dispatch(
                intent);

        var later =
            Outcome(
                receipt,
                "z",
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(5));

        var earlier =
            Outcome(
                receipt,
                "a",
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        dispatcher.RecordOutcome(
            later);
        dispatcher.RecordOutcome(
            earlier);

        var result =
            dispatcher.Reconcile(
                new ActionExecutionReconciliationRequest(
                    receipt.ExecutionId,
                    intent,
                    null,
                    null));

        Assert.Equal(
            ActionExecutionReconciliationDisposition.Confirmed,
            result.Disposition);

        Assert.Equal(
            [
                earlier.Id,
                later.Id,
            ],
            result.Outcomes
                .Select(
                    static outcome =>
                        outcome.Id)
                .ToArray());
    }

    [Fact]
    public void M14Q_ReferenceDispatcherDeduplicatesOutcomeEvidence()
    {
        var dispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        var intent =
            Intent("outcome-dedupe");

        var receipt =
            dispatcher.Dispatch(
                intent);

        var outcome =
            Outcome(
                receipt,
                "accepted",
                ActionOutcomeStatus.Accepted,
                NcsTime.FromMilliseconds(1));

        Assert.Equal(
            HardwareOutcomeRecordStatus.Accepted,
            dispatcher.RecordOutcome(
                outcome));

        Assert.Equal(
            HardwareOutcomeRecordStatus.DuplicateIgnored,
            dispatcher.RecordOutcome(
                outcome));

        Assert.Throws<InvalidOperationException>(
            () => dispatcher.RecordOutcome(
                outcome with
                {
                    Detail = "different",
                }));
    }

    [Fact]
    public void M14R_HardwareAssemblyHasNoControlRuntimeOrSafetyDependency()
    {
        var references =
            typeof(HardwareSensoryGateway)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Runtime",
                     "Ganglion.Hosting",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Simulation",
                     "Ganglion.Compiler",
                     "Ganglion.Authoring",
                     "Ganglion.Cli",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }
    }

    [Fact]
    public void M14S_HardwareReferenceBehaviorIsDeterministic()
    {
        var left =
            ReadyGateway(
                "Sensor");
        var right =
            ReadyGateway(
                "Sensor");

        var frame =
            Incremental(
                1,
                11,
                NcsTime.FromMilliseconds(1),
                "Sensor",
                true,
                ObservationQuality.Good,
                51);

        Assert.Equal(
            InputsSignature(
                left.AcceptIncremental(
                    frame)),
            InputsSignature(
                right.AcceptIncremental(
                    frame)));

        var intent =
            Intent("stable");

        var leftDispatcher =
            new ReferenceRecoverableHardwareDispatcher();
        var rightDispatcher =
            new ReferenceRecoverableHardwareDispatcher();

        Assert.Equal(
            leftDispatcher.DispatchOrRecover(
                intent),
            rightDispatcher.DispatchOrRecover(
                intent));

        Assert.Equal(
            leftDispatcher.ExternalCreateCount,
            rightDispatcher.ExternalCreateCount);
    }

    [Fact]
    public void M14T_VersionAndRegressionGate()
    {
        Assert.Equal(
            "1",
            HardwareIntegrationContract.Version);
        Assert.Equal(
            "1",
            GanglionLifecycleControlSession.RecoveryContractVersion);
        Assert.Equal(
            1,
            ActionLifecycleRecoveryCheckpointJson.FormatVersion);
        Assert.Equal(
            "1",
            GanglionLifecycleControlSession.ContractVersion);
        Assert.Equal(
            "1",
            GanglionRuntimeSession.ContractVersion);
        Assert.Equal(
            "0.4",
            ReferenceRuntime.SemanticVersion);
    }

    [Fact]
    public void InvalidGenerationRequiresNewerEpoch()
    {
        var gateway =
            Gateway(
                LevelBinding(
                    "Sensor",
                    "Sensor"));

        gateway.BeginConnection(1);
        gateway.ApplySnapshot(
            Snapshot(
                1,
                10,
                NcsTime.Zero,
                Value(
                    "Sensor",
                    true,
                    ObservationQuality.Good)));

        gateway.Disconnect();
        gateway.BeginConnection(1);

        Assert.Equal(
            HardwareConnectionState.Faulted,
            gateway.State);
        Assert.Equal(
            HardwareGatewayFaultKind.InvalidConnectionGeneration,
            gateway.Fault!.Kind);

        gateway.BeginConnection(2);

        Assert.Equal(
            HardwareConnectionState.Synchronizing,
            gateway.State);
        Assert.Null(
            gateway.Fault);
    }

    private static HardwareSensoryGateway ReadyGateway(
        string signal)
    {
        var gateway =
            Gateway(
                LevelBinding(
                    signal,
                    signal));

        gateway.BeginConnection(1);

        var result =
            gateway.ApplySnapshot(
                Snapshot(
                    1,
                    10,
                    NcsTime.Zero,
                    Value(
                        signal,
                        false,
                        ObservationQuality.Good)));

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);

        return gateway;
    }

    private static HardwareSensoryGateway Gateway(
        params HardwareBooleanChannelBinding[] bindings) =>
        new(bindings);

    private static HardwareBooleanChannelBinding LevelBinding(
        string signal,
        string semanticPrefix) =>
        Binding(
            signal,
            semanticPrefix,
            SensoryBindingMode.LevelWithReconciliation);

    private static HardwareBooleanChannelBinding EdgeBinding(
        string signal,
        string semanticPrefix) =>
        Binding(
            signal,
            semanticPrefix,
            SensoryBindingMode.EdgeOnly);

    private static HardwareBooleanChannelBinding Binding(
        string signal,
        string semanticPrefix,
        SensoryBindingMode mode) =>
        new(
            new HardwareSignalId(
                signal),
            new BooleanSensoryBinding(
                new SemanticInputBindingId(
                    signal),
                mode,
                new NeuronId(
                    $"{semanticPrefix}.True"),
                new NeuronId(
                    $"{semanticPrefix}.False"),
                new NeuronId(
                    $"{semanticPrefix}.Unknown")));

    private static HardwareBooleanSnapshotFrame Snapshot(
        ulong generation,
        ulong sequence,
        NcsTime timestamp,
        params HardwareBooleanSnapshotValue[] values) =>
        new(
            generation,
            sequence,
            timestamp,
            values);

    private static HardwareBooleanSnapshotValue Value(
        string signal,
        bool value,
        ObservationQuality quality,
        ulong? correlation = null) =>
        new(
            new HardwareSignalId(
                signal),
            value,
            quality,
            correlation);

    private static HardwareBooleanIncrementalFrame Incremental(
        ulong generation,
        ulong sequence,
        NcsTime timestamp,
        string signal,
        bool value,
        ObservationQuality quality,
        ulong? correlation = null) =>
        new(
            generation,
            sequence,
            timestamp,
            new HardwareSignalId(
                signal),
            value,
            quality,
            correlation);

    private static string InputsSignature(
        HardwareIngressResult result) =>
        string.Join(
            "\n",
            result.SemanticInputs.Select(
                static input =>
                    $"{input.BindingId.Value}|{input.SourceNeuronId.Value}|{input.LogicalTimestamp.Nanoseconds}|{input.Kind}|{input.Quality}|{input.ConnectionGeneration}|{input.CorrelationSequence}"));

    private static ActionIntent Intent(
        string suffix) =>
        new(
            new ActionIntentId(
                $"intent:{suffix}"),
            new ActionBindingId(
                $"binding:{suffix}"),
            "Move",
            new ResourceId(
                "Axis"),
            "Target=1",
            NcsTime.Zero,
            1,
            42,
            new NetworkVersion(
                "hardware-tests"),
            0);

    private static ActionOutcome Outcome(
        ActionDispatchReceipt receipt,
        string suffix,
        ActionOutcomeStatus status,
        NcsTime timestamp) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{suffix}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);
}
