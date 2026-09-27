using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Recovery;
using Ganglion.Safety;

namespace Ganglion.Production;

public sealed class GanglionProductionHost
{
    private readonly ProductionHostDefinition definition;
    private readonly ISafetyKernel safetyKernel;
    private readonly IRecoverableActionDispatcher dispatcher;
    private readonly IRecoveryCheckpointStore checkpointStore;
    private readonly IActionArbiter? arbiter;
    private readonly ProductionHostLimits limits;

    private ValidatedRuntimeArtifact? artifact;
    private HardwareSensoryGateway? hardwareGateway;
    private GanglionLifecycleControlSession? controlSession;

    private ProductionHostState state =
        ProductionHostState.Created;

    private ProductionHostFault? fault;

    public GanglionProductionHost(
        ProductionHostDefinition definition,
        ISafetyKernel safetyKernel,
        IRecoverableActionDispatcher dispatcher,
        IRecoveryCheckpointStore checkpointStore,
        IActionArbiter? arbiter = null,
        ProductionHostLimits? limits = null)
    {
        this.definition =
            definition ??
            throw new ArgumentNullException(
                nameof(definition));

        this.safetyKernel =
            safetyKernel ??
            throw new ArgumentNullException(
                nameof(safetyKernel));

        this.dispatcher =
            dispatcher ??
            throw new ArgumentNullException(
                nameof(dispatcher));

        this.checkpointStore =
            checkpointStore ??
            throw new ArgumentNullException(
                nameof(checkpointStore));

        this.arbiter =
            arbiter;

        this.limits =
            limits ??
            new ProductionHostLimits();
    }

    public ProductionHostState State =>
        state;

    public ProductionHostFault? Fault =>
        fault;

    public ProductionHostHealth Health =>
        new(
            ProductionHostContract.Version,
            state,
            artifact?.ArtifactFileDigest.Value,
            artifact?.ArtifactVersion,
            artifact?.NetworkVersion,
            controlSession?.State,
            hardwareGateway?.State,
            controlSession?.CurrentTime,
            controlSession?.ExecutionLedger.Count(
                static entry =>
                    !entry.Terminal) ?? 0,
            fault);

    public ValidatedRuntimeArtifact? ActiveArtifact =>
        artifact;

    public ProductionHostHealth Start()
    {
        RequireState(
            ProductionHostState.Created);

        if (!ValidateActivationLimits())
        {
            return Health;
        }

        try
        {
            artifact =
                RuntimeArtifactLoader.Load(
                    definition.ArtifactBytes,
                    definition.ManifestBytes);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.ActivationFailure);

            return Health;
        }

        try
        {
            hardwareGateway =
                new HardwareSensoryGateway(
                    definition.HardwareBindings);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.ActivationFailure);

            return Health;
        }

        byte[]? checkpointBytes;

        try
        {
            checkpointBytes =
                checkpointStore.TryRead();
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.CheckpointReadFailure);

            return Health;
        }

        if (checkpointBytes is not null &&
            checkpointBytes.Length >
                limits.MaxRecoveryCheckpointBytes)
        {
            SetFault(
                ProductionHostFaultKind.ResourceLimitExceeded);

            return Health;
        }

        if (checkpointBytes is null)
        {
            controlSession =
                new GanglionLifecycleControlSession(
                    artifact,
                    safetyKernel,
                    dispatcher,
                    new OutcomeFeedbackAdapter(
                        definition.OutcomeFeedbackBinding),
                    arbiter);

            if (!PersistCheckpoint())
            {
                return Health;
            }

            state =
                ProductionHostState.Ready;

            return Health;
        }

        ActionLifecycleRecoveryCheckpoint checkpoint;

        try
        {
            checkpoint =
                ActionLifecycleRecoveryCheckpointJson.Deserialize(
                    checkpointBytes);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.CheckpointDeserializeFailure);

            return Health;
        }

        try
        {
            controlSession =
                GanglionLifecycleControlSession
                    .RestoreForReconciliation(
                        artifact,
                        checkpoint,
                        safetyKernel,
                        dispatcher,
                        new OutcomeFeedbackAdapter(
                            definition.OutcomeFeedbackBinding),
                        arbiter);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.RecoveryFailure);

            return Health;
        }

        state =
            ProductionHostState.Recovering;

        return Health;
    }

    public ActionLifecycleReconciliationResult
        Reconcile()
    {
        RequireState(
            ProductionHostState.Recovering);

        ActionLifecycleReconciliationResult result;

        try
        {
            result =
                controlSession!.Reconcile();
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.RecoveryFailure);

            return new ActionLifecycleReconciliationResult(
                ActionLifecycleReconciliationStatus.Faulted,
                [],
                [],
                [],
                controlSession?.Fault);
        }

        if (result.Status ==
                ActionLifecycleReconciliationStatus.Faulted ||
            controlSession!.State ==
                ControlSessionState.Faulted)
        {
            SetFault(
                ProductionHostFaultKind.RecoveryFailure,
                controlSession.Fault);

            return result;
        }

        if (!PersistCheckpoint())
        {
            return result with
            {
                Status =
                    ActionLifecycleReconciliationStatus.Faulted,
                Fault =
                    controlSession.Fault,
            };
        }

        state =
            controlSession.State ==
                ControlSessionState.Active
                ? ProductionHostState.Ready
                : ProductionHostState.Recovering;

        return result;
    }

    public void BeginHardwareConnection(
        ulong generation)
    {
        RequireState(
            ProductionHostState.Ready);

        hardwareGateway!.BeginConnection(
            generation);

        if (hardwareGateway.State ==
            HardwareConnectionState.Faulted)
        {
            SetFault(
                ProductionHostFaultKind.HardwareFault,
                hardwareFault:
                    hardwareGateway.Fault);
        }
    }

    public void DisconnectHardware()
    {
        RequireState(
            ProductionHostState.Ready);

        hardwareGateway!.Disconnect();
    }

    public HardwareIngressResult ApplyHardwareSnapshot(
        HardwareBooleanSnapshotFrame frame)
    {
        RequireState(
            ProductionHostState.Ready);

        var result =
            hardwareGateway!.ApplySnapshot(
                frame);

        return CompleteHardwareIngress(
            result);
    }

    public HardwareIngressResult AcceptHardwareIncremental(
        HardwareBooleanIncrementalFrame frame)
    {
        RequireState(
            ProductionHostState.Ready);

        var result =
            hardwareGateway!.AcceptIncremental(
                frame);

        return CompleteHardwareIngress(
            result);
    }

    public ProcedureInstanceSnapshot StartProcedure(
        ProcedureDefinitionId procedureId,
        ulong activationSequence)
    {
        RequireState(
            ProductionHostState.Ready);

        var snapshot =
            controlSession!.StartProcedure(
                procedureId,
                activationSequence);

        if (!PersistCheckpoint())
        {
            throw new InvalidOperationException(
                "Production checkpoint persistence failed.");
        }

        return snapshot;
    }

    public ProcedureInstanceSnapshot DescribeProcedure(
        ProcedureInstanceId instanceId)
    {
        RequireState(
            ProductionHostState.Ready);

        return controlSession!.DescribeProcedure(
            instanceId);
    }

    public ProcedureAdvanceResult AdvanceProcedure(
        ProcedureInstanceId instanceId,
        NcsTime logicalTimestamp,
        IReadOnlyDictionary<
            ConditionId,
            ProcedureConditionState>? conditionStates = null,
        ulong? correlationSequence = null)
    {
        RequireState(
            ProductionHostState.Ready);

        var result =
            controlSession!.AdvanceProcedure(
                instanceId,
                logicalTimestamp,
                conditionStates,
                correlationSequence);

        if (!PersistCheckpoint())
        {
            throw new InvalidOperationException(
                "Production checkpoint persistence failed.");
        }

        return result;
    }

    public OperationInvocationAdmission SubmitOperation(
        OperationId operationId,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null)
    {
        RequireState(
            ProductionHostState.Ready);

        var admission =
            controlSession!.SubmitOperation(
                operationId,
                logicalTimestamp,
                correlationSequence);

        if (!PersistCheckpoint())
        {
            throw new InvalidOperationException(
                "Production checkpoint persistence failed.");
        }

        return admission;
    }

    public LifecycleControlRunResult RunUntilQuiescent(
        SafetyContextSnapshot? safetyContext,
        int maxTimestampSteps = 4096)
    {
        RequireState(
            ProductionHostState.Ready);

        if (maxTimestampSteps <= 0 ||
            maxTimestampSteps >
                limits.MaxTimestampStepsPerRun)
        {
            SetFault(
                ProductionHostFaultKind.ResourceLimitExceeded);

            throw new InvalidOperationException(
                "Requested timestamp-step limit exceeds the production host limit.");
        }

        LifecycleControlRunResult result;

        try
        {
            result =
                controlSession!.RunUntilQuiescent(
                    safetyContext,
                    maxTimestampSteps);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.ControlFault,
                controlSession?.Fault);

            return new LifecycleControlRunResult(
                ControlSessionState.Faulted,
                controlSession?.CurrentTime ??
                    NcsTime.Zero,
                [],
                controlSession?.Fault);
        }

        if (controlSession.State ==
            ControlSessionState.Faulted)
        {
            SetFault(
                ProductionHostFaultKind.ControlFault,
                controlSession.Fault);

            return result;
        }

        if (!PersistCheckpoint())
        {
            throw new InvalidOperationException(
                "Production checkpoint persistence failed.");
        }

        state =
            controlSession.State ==
                ControlSessionState.Reconciling
                ? ProductionHostState.Recovering
                : ProductionHostState.Ready;

        return result;
    }

    public ActionOutcomeIngressResult SubmitOutcome(
        ActionOutcome outcome)
    {
        RequireState(
            ProductionHostState.Ready,
            ProductionHostState.Recovering);

        ActionOutcomeIngressResult result;

        try
        {
            result =
                controlSession!.SubmitOutcome(
                    outcome);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.ControlFault,
                controlSession?.Fault);

            return new ActionOutcomeIngressResult(
                ActionOutcomeIngressStatus.Faulted,
                outcome.ExecutionId,
                outcome,
                null,
                controlSession?.Fault);
        }

        if (result.Status ==
                ActionOutcomeIngressStatus.Faulted ||
            controlSession.State ==
                ControlSessionState.Faulted)
        {
            SetFault(
                ProductionHostFaultKind.ControlFault,
                controlSession.Fault);

            return result;
        }

        if (!PersistCheckpoint())
        {
            throw new InvalidOperationException(
                "Production checkpoint persistence failed.");
        }

        state =
            controlSession.State ==
                ControlSessionState.Active
                ? ProductionHostState.Ready
                : ProductionHostState.Recovering;

        return result;
    }

    public void Stop()
    {
        if (state ==
            ProductionHostState.Stopped)
        {
            return;
        }

        if (state ==
            ProductionHostState.Faulted)
        {
            return;
        }

        if (state ==
            ProductionHostState.Created)
        {
            state =
                ProductionHostState.Stopped;

            return;
        }

        if (!PersistCheckpoint())
        {
            return;
        }

        controlSession!.Stop();
        hardwareGateway?.Disconnect();

        state =
            ProductionHostState.Stopped;
    }

    private HardwareIngressResult CompleteHardwareIngress(
        HardwareIngressResult result)
    {
        if (result.Status ==
                HardwareIngressStatus.Faulted ||
            hardwareGateway!.State ==
                HardwareConnectionState.Faulted)
        {
            SetFault(
                ProductionHostFaultKind.HardwareFault,
                hardwareFault:
                    result.Fault ??
                    hardwareGateway!.Fault);

            return result;
        }

        if (result.Status ==
            HardwareIngressStatus.Accepted)
        {
            try
            {
                foreach (var input in
                         result.SemanticInputs)
                {
                    controlSession!.Submit(
                        input);
                }
            }
            catch
            {
                SetFault(
                    ProductionHostFaultKind.ControlFault,
                    controlSession?.Fault);

                return result;
            }

            if (!PersistCheckpoint())
            {
                throw new InvalidOperationException(
                    "Production checkpoint persistence failed.");
            }
        }

        return result;
    }

    private bool PersistCheckpoint()
    {
        if (controlSession is null)
        {
            return true;
        }

        byte[] bytes;

        try
        {
            var checkpoint =
                controlSession.CreateRecoveryCheckpoint();

            bytes =
                ActionLifecycleRecoveryCheckpointJson
                    .SerializeUtf8(
                        checkpoint);
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.CheckpointWriteFailure,
                controlSession.Fault);

            return false;
        }

        if (bytes.Length >
            limits.MaxRecoveryCheckpointBytes)
        {
            SetFault(
                ProductionHostFaultKind.ResourceLimitExceeded,
                controlSession.Fault);

            return false;
        }

        try
        {
            checkpointStore.WriteAtomic(
                bytes);

            return true;
        }
        catch
        {
            SetFault(
                ProductionHostFaultKind.CheckpointWriteFailure,
                controlSession.Fault);

            return false;
        }
    }

    private bool ValidateActivationLimits()
    {
        if (definition.ArtifactBytes.Length >
                limits.MaxArtifactBytes ||
            definition.ManifestBytes.Length >
                limits.MaxManifestBytes ||
            definition.HardwareBindings.Count >
                limits.MaxHardwareBindings)
        {
            SetFault(
                ProductionHostFaultKind.ResourceLimitExceeded);

            return false;
        }

        return true;
    }

    private void RequireState(
        params ProductionHostState[] allowed)
    {
        if (allowed.Contains(state))
        {
            return;
        }

        SetFault(
            ProductionHostFaultKind.InvalidHostOperation);

        throw new InvalidOperationException(
            $"Production host is '{state}' and cannot execute this operation.");
    }

    private void SetFault(
        ProductionHostFaultKind kind,
        LifecycleControlFault? controlFault = null,
        HardwareGatewayFault? hardwareFault = null)
    {
        fault ??=
            new ProductionHostFault(
                kind,
                controlFault,
                hardwareFault);

        state =
            ProductionHostState.Faulted;
    }
}
