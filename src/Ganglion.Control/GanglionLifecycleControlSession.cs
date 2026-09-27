using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed partial class GanglionLifecycleControlSession
{
    public const string ContractVersion = "1";
    public const string RecoveryContractVersion = "1";

    private readonly GanglionRuntimeSession runtimeSession;
    private readonly IActionArbiter arbiter;
    private readonly ISafetyKernel safetyKernel;
    private readonly IActionDispatcher dispatcher;
    private readonly IRecoverableActionDispatcher? recoverableDispatcher;
    private readonly OutcomeFeedbackAdapter outcomeFeedbackAdapter;
    private readonly bool replaySafeDispatch;

    private readonly Dictionary<ActionExecutionId, ExecutionEntry> executions = [];
    private readonly Dictionary<ActionOutcomeId, ActionOutcome> outcomesById = [];

    private readonly List<ArbitrationDecision> arbitrationHistory = [];
    private readonly List<SafetyDecision> safetyHistory = [];
    private readonly List<ActionDispatchReceipt> dispatchHistory = [];
    private readonly List<ActionOutcome> outcomeHistory = [];
    private readonly List<SemanticInput> feedbackHistory = [];

    private ControlSessionState state =
        ControlSessionState.Active;

    private LifecycleControlFault? fault;

    public GanglionLifecycleControlSession(
        ValidatedRuntimeArtifact artifact,
        ISafetyKernel safetyKernel,
        IActionDispatcher dispatcher,
        OutcomeFeedbackAdapter outcomeFeedbackAdapter,
        IActionArbiter? arbiter = null)
    {
        ArgumentNullException.ThrowIfNull(artifact);

        runtimeSession =
            new GanglionRuntimeSession(
                artifact);

        this.safetyKernel =
            safetyKernel ??
            throw new ArgumentNullException(
                nameof(safetyKernel));

        this.dispatcher =
            dispatcher ??
            throw new ArgumentNullException(
                nameof(dispatcher));

        recoverableDispatcher =
            dispatcher as IRecoverableActionDispatcher;

        this.outcomeFeedbackAdapter =
            outcomeFeedbackAdapter ??
            throw new ArgumentNullException(
                nameof(outcomeFeedbackAdapter));

        this.arbiter =
            arbiter ??
            new ExclusiveResourceArbiter();

        replaySafeDispatch = false;
    }

    private GanglionLifecycleControlSession(
        GanglionRuntimeSession runtimeSession,
        ISafetyKernel safetyKernel,
        IRecoverableActionDispatcher recoverableDispatcher,
        OutcomeFeedbackAdapter outcomeFeedbackAdapter,
        IActionArbiter? arbiter)
    {
        this.runtimeSession =
            runtimeSession ??
            throw new ArgumentNullException(
                nameof(runtimeSession));

        this.safetyKernel =
            safetyKernel ??
            throw new ArgumentNullException(
                nameof(safetyKernel));

        this.recoverableDispatcher =
            recoverableDispatcher ??
            throw new ArgumentNullException(
                nameof(recoverableDispatcher));

        dispatcher =
            recoverableDispatcher;

        this.outcomeFeedbackAdapter =
            outcomeFeedbackAdapter ??
            throw new ArgumentNullException(
                nameof(outcomeFeedbackAdapter));

        this.arbiter =
            arbiter ??
            new ExclusiveResourceArbiter();

        replaySafeDispatch = true;
        state = ControlSessionState.Reconciling;
    }

    public ControlSessionState State => state;
    public RuntimeSessionState RuntimeState =>
        runtimeSession.State;
    public NcsTime CurrentTime =>
        runtimeSession.CurrentTime;
    public SemanticFault? RuntimeFault =>
        runtimeSession.Fault;
    public LifecycleControlFault? Fault =>
        fault;

    public IReadOnlyList<Spike> GeneratedSpikes =>
        runtimeSession.GeneratedSpikes.ToArray();

    public IReadOnlyList<ArbitrationDecision>
        ArbitrationHistory =>
        arbitrationHistory.ToArray();

    public IReadOnlyList<SafetyDecision>
        SafetyHistory =>
        safetyHistory.ToArray();

    public IReadOnlyList<ActionDispatchReceipt>
        DispatchHistory =>
        dispatchHistory.ToArray();

    public IReadOnlyList<ActionOutcome>
        OutcomeHistory =>
        outcomeHistory.ToArray();

    public IReadOnlyList<SemanticInput>
        FeedbackHistory =>
        feedbackHistory.ToArray();

    public IReadOnlyList<ActionExecutionEntrySnapshot>
        ExecutionLedger =>
        executions.Values
            .OrderBy(
                static item =>
                    item.ExecutionId.Value,
                StringComparer.Ordinal)
            .Select(
                static item =>
                    item.Snapshot())
            .ToArray();

    public static GanglionLifecycleControlSession
        RestoreForReconciliation(
            ValidatedRuntimeArtifact artifact,
            ActionLifecycleRecoveryCheckpoint checkpoint,
            ISafetyKernel safetyKernel,
            IRecoverableActionDispatcher recoverableDispatcher,
            OutcomeFeedbackAdapter outcomeFeedbackAdapter,
            IActionArbiter? arbiter = null)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        ArgumentNullException.ThrowIfNull(checkpoint);

        if (!string.Equals(
                checkpoint.RecoveryContractVersion,
                RecoveryContractVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Recovery contract version does not match.");
        }

        var restoredRuntime =
            GanglionRuntimeSession.Restore(
                artifact,
                checkpoint.RuntimeSessionCheckpoint);

        var session =
            new GanglionLifecycleControlSession(
                restoredRuntime,
                safetyKernel,
                recoverableDispatcher,
                outcomeFeedbackAdapter,
                arbiter);

        session.RestoreLedger(
            checkpoint,
            artifact.NetworkVersion);

        return session;
    }

    public ActionLifecycleRecoveryCheckpoint
        CreateRecoveryCheckpoint()
    {
        EnsureCheckpointable();

        return new ActionLifecycleRecoveryCheckpoint(
            RecoveryContractVersion,
            runtimeSession.CreateCheckpoint(),
            ExecutionLedger.ToArray(),
            outcomeHistory.ToArray());
    }

    public Spike Submit(
        SemanticInput input)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(input);

        return runtimeSession.Submit(
            input);
    }

    public ProcedureInstanceSnapshot StartProcedure(
        ProcedureDefinitionId procedureId,
        ulong activationSequence)
    {
        EnsureActive();

        return runtimeSession.StartProcedure(
            procedureId,
            activationSequence);
    }

    public ProcedureInstanceSnapshot DescribeProcedure(
        ProcedureInstanceId instanceId) =>
        runtimeSession.DescribeProcedure(
            instanceId);

    public ProcedureAdvanceResult AdvanceProcedure(
        ProcedureInstanceId instanceId,
        NcsTime logicalTimestamp,
        IReadOnlyDictionary<
            ConditionId,
            ProcedureConditionState>? conditionStates = null,
        ulong? correlationSequence = null)
    {
        EnsureActive();

        return runtimeSession.AdvanceProcedure(
            instanceId,
            logicalTimestamp,
            conditionStates,
            correlationSequence);
    }

    public OperationInvocationAdmission SubmitOperation(
        OperationId operationId,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null)
    {
        EnsureActive();

        return runtimeSession.SubmitOperation(
            operationId,
            logicalTimestamp,
            correlationSequence);
    }

    public bool TryGetNextScheduledTime(
        out NcsTime timestamp)
    {
        EnsureActive();

        return runtimeSession.TryGetNextScheduledTime(
            out timestamp);
    }

    public LifecycleControlStep RunNextTimestamp(
        SafetyContextSnapshot? safetyContext)
    {
        EnsureActive();

        var runtimeStep =
            runtimeSession.RunNextTimestamp();

        if (runtimeStep.State ==
            RuntimeSessionState.Faulted)
        {
            var runtimeFault =
                SetFault(
                    LifecycleControlFaultKind.RuntimeFault,
                    runtimeFault:
                        runtimeStep.Fault);

            return CreateStep(
                runtimeStep,
                [],
                [],
                [],
                runtimeFault);
        }

        return ProcessRuntimeStep(
            runtimeStep,
            safetyContext);
    }

    public LifecycleControlRunResult
        RunUntilQuiescent(
            SafetyContextSnapshot? safetyContext,
            int maxTimestampSteps = 4096)
    {
        EnsureActive();

        if (maxTimestampSteps <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxTimestampSteps),
                "Maximum timestamp steps must be positive.");
        }

        var steps =
            new List<LifecycleControlStep>();
        var advancedCount = 0;

        while (state ==
               ControlSessionState.Active)
        {
            if (!runtimeSession.TryGetNextScheduledTime(
                    out _))
            {
                break;
            }

            if (advancedCount >=
                maxTimestampSteps)
            {
                SetFault(
                    LifecycleControlFaultKind.ControlCycleLimitExceeded);

                break;
            }

            var step =
                RunNextTimestamp(
                    safetyContext);

            steps.Add(step);

            if (step.RuntimeStep.Advanced)
            {
                advancedCount++;
            }
        }

        return new LifecycleControlRunResult(
            state,
            CurrentTime,
            steps.ToArray(),
            fault);
    }

    public ActionOutcomeIngressResult SubmitOutcome(
        ActionOutcome outcome)
    {
        EnsureOutcomeIngressAllowed();
        ArgumentNullException.ThrowIfNull(outcome);

        return SubmitOutcomeCore(
            outcome,
            autoCompleteReconciliation: true);
    }

    public ActionLifecycleReconciliationResult
        Reconcile()
    {
        EnsureReconciling();

        var queried =
            new List<ActionExecutionId>();
        var accepted =
            new List<ActionOutcome>();
        var feedback =
            new List<SemanticInput>();

        var pending =
            executions.Values
                .Where(
                    static item =>
                        !item.Terminal)
                .OrderBy(
                    static item =>
                        item.ExecutionId.Value,
                    StringComparer.Ordinal)
                .ToArray();

        if (pending.Length == 0)
        {
            state =
                ControlSessionState.Active;

            return new ActionLifecycleReconciliationResult(
                ActionLifecycleReconciliationStatus.Completed,
                [],
                [],
                [],
                null);
        }

        foreach (var entry in pending)
        {
            queried.Add(
                entry.ExecutionId);

            ActionExecutionReconciliationResult result;

            try
            {
                result =
                    recoverableDispatcher!.Reconcile(
                        new ActionExecutionReconciliationRequest(
                            entry.ExecutionId,
                            entry.Intent,
                            entry.LastStatus,
                            entry.LastOutcomeTimestamp))
                    ?? throw new InvalidOperationException(
                        "Reconciler returned null.");
            }
            catch
            {
                var reconcileFault =
                    SetFault(
                        LifecycleControlFaultKind.ReconciliationFailure,
                        entry.Intent.Id,
                        entry.ExecutionId);

                return ReconciliationFaulted(
                    queried,
                    accepted,
                    feedback,
                    reconcileFault);
            }

            if (!ValidateReconciliationResult(
                    entry,
                    result))
            {
                var evidenceFault =
                    SetFault(
                        LifecycleControlFaultKind.InvalidReconciliationEvidence,
                        entry.Intent.Id,
                        entry.ExecutionId);

                return ReconciliationFaulted(
                    queried,
                    accepted,
                    feedback,
                    evidenceFault);
            }

            if (result.Disposition ==
                ActionExecutionReconciliationDisposition.Missing)
            {
                var missingFault =
                    SetFault(
                        LifecycleControlFaultKind.ExecutionMissingDuringReconciliation,
                        entry.Intent.Id,
                        entry.ExecutionId);

                return ReconciliationFaulted(
                    queried,
                    accepted,
                    feedback,
                    missingFault);
            }

            if (result.Disposition ==
                ActionExecutionReconciliationDisposition.Ambiguous)
            {
                var ambiguousFault =
                    SetFault(
                        LifecycleControlFaultKind.ExecutionAmbiguousDuringReconciliation,
                        entry.Intent.Id,
                        entry.ExecutionId);

                return ReconciliationFaulted(
                    queried,
                    accepted,
                    feedback,
                    ambiguousFault);
            }

            foreach (var outcome in result.Outcomes
                         .OrderBy(
                             static item =>
                                 item.LogicalTimestamp)
                         .ThenBy(
                             static item =>
                                 item.Id.Value,
                             StringComparer.Ordinal))
            {
                var ingress =
                    SubmitOutcomeCore(
                        outcome,
                        autoCompleteReconciliation:
                            false);

                if (ingress.Status ==
                    ActionOutcomeIngressStatus.Accepted)
                {
                    accepted.Add(outcome);

                    if (ingress.FeedbackInput is not null)
                    {
                        feedback.Add(
                            ingress.FeedbackInput);
                    }
                }

                if (state ==
                    ControlSessionState.Faulted)
                {
                    return ReconciliationFaulted(
                        queried,
                        accepted,
                        feedback,
                        fault!);
                }
            }
        }

        var completed =
            executions.Values.All(
                static item =>
                    item.Terminal);

        if (completed)
        {
            state =
                ControlSessionState.Active;
        }

        return new ActionLifecycleReconciliationResult(
            completed
                ? ActionLifecycleReconciliationStatus.Completed
                : ActionLifecycleReconciliationStatus.Pending,
            queried.ToArray(),
            accepted.ToArray(),
            feedback.ToArray(),
            null);
    }

    public void Stop()
    {
        if (state ==
            ControlSessionState.Faulted)
        {
            return;
        }

        if (state ==
            ControlSessionState.Stopped)
        {
            return;
        }

        runtimeSession.Stop();
        state =
            ControlSessionState.Stopped;
    }
}
