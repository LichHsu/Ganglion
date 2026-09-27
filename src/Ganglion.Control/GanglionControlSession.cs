using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed class GanglionControlSession
{
    public const string ContractVersion = "1";

    private readonly GanglionRuntimeSession runtimeSession;
    private readonly IActionArbiter arbiter;
    private readonly ISafetyKernel safetyKernel;
    private readonly IActionExecutor executor;
    private readonly OutcomeFeedbackAdapter outcomeFeedbackAdapter;

    private readonly List<ArbitrationDecision> arbitrationHistory = [];
    private readonly List<SafetyDecision> safetyHistory = [];
    private readonly List<ActionOutcome> outcomeHistory = [];
    private readonly List<SemanticInput> feedbackHistory = [];

    private ControlSessionState state =
        ControlSessionState.Active;

    private ControlFault? fault;

    public GanglionControlSession(
        ValidatedRuntimeArtifact artifact,
        ISafetyKernel safetyKernel,
        IActionExecutor executor,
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

        this.executor =
            executor ??
            throw new ArgumentNullException(
                nameof(executor));

        this.outcomeFeedbackAdapter =
            outcomeFeedbackAdapter ??
            throw new ArgumentNullException(
                nameof(outcomeFeedbackAdapter));

        this.arbiter =
            arbiter ??
            new ExclusiveResourceArbiter();
    }

    public ControlSessionState State => state;
    public RuntimeSessionState RuntimeState =>
        runtimeSession.State;
    public NcsTime CurrentTime =>
        runtimeSession.CurrentTime;
    public SemanticFault? RuntimeFault =>
        runtimeSession.Fault;
    public ControlFault? Fault => fault;

    public IReadOnlyList<Spike> GeneratedSpikes =>
        runtimeSession.GeneratedSpikes.ToArray();

    public IReadOnlyList<ArbitrationDecision>
        ArbitrationHistory =>
        arbitrationHistory.ToArray();

    public IReadOnlyList<SafetyDecision>
        SafetyHistory =>
        safetyHistory.ToArray();

    public IReadOnlyList<ActionOutcome>
        OutcomeHistory =>
        outcomeHistory.ToArray();

    public IReadOnlyList<SemanticInput>
        FeedbackHistory =>
        feedbackHistory.ToArray();

    public Spike Submit(
        SemanticInput input)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(input);

        return runtimeSession.Submit(input);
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
        ProcedureInstanceId instanceId)
    {
        EnsureActive();

        return runtimeSession.DescribeProcedure(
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

    public ControlStep RunNextTimestamp(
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
                    ControlFaultKind.RuntimeFault,
                    null,
                    runtimeStep.Fault);

            return EmptyStep(
                runtimeStep,
                runtimeFault);
        }

        return ProcessRuntimeStep(
            runtimeStep,
            safetyContext);
    }

    public ControlRunResult RunUntilQuiescent(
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
            new List<ControlStep>();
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
                    ControlFaultKind.ControlCycleLimitExceeded);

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

        return new ControlRunResult(
            state,
            CurrentTime,
            steps.ToArray(),
            fault);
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

    private ControlStep ProcessRuntimeStep(
        RuntimeSessionStep runtimeStep,
        SafetyContextSnapshot? safetyContext)
    {
        var arbitration =
            new List<ArbitrationDecision>();
        var safety =
            new List<SafetyDecision>();
        var outcomes =
            new List<ActionOutcome>();
        var feedback =
            new List<SemanticInput>();

        var intents =
            runtimeStep.NewActionIntents;

        if (intents.Count == 0)
        {
            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                outcomes,
                feedback);
        }

        IReadOnlyList<ArbitrationDecision>
            decisions;

        try
        {
            decisions =
                arbiter.Arbitrate(
                    intents);

            ValidateArbitration(
                intents,
                decisions);
        }
        catch
        {
            var controlFault =
                SetFault(
                    ControlFaultKind.ArbitrationFailure);

            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                outcomes,
                feedback,
                controlFault);
        }

        arbitration.AddRange(decisions);
        arbitrationHistory.AddRange(decisions);

        foreach (var arbitrationDecision
                 in decisions)
        {
            if (arbitrationDecision.Status !=
                ArbitrationStatus.Selected)
            {
                continue;
            }

            var intent =
                arbitrationDecision.Intent;

            SafetyDecision safetyDecision;

            try
            {
                safetyDecision =
                    safetyKernel.Evaluate(
                        intent,
                        safetyContext);

                ValidateSafetyDecision(
                    intent,
                    safetyDecision);
            }
            catch
            {
                var controlFault =
                    SetFault(
                        ControlFaultKind.SafetyEvaluationFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    outcomes,
                    feedback,
                    controlFault);
            }

            safety.Add(safetyDecision);
            safetyHistory.Add(safetyDecision);

            if (!safetyDecision.Allowed)
            {
                continue;
            }

            IReadOnlyList<ActionOutcome>
                rawOutcomes;

            try
            {
                rawOutcomes =
                    executor.Execute(
                        intent)
                    ?? throw new InvalidOperationException(
                        "Executor returned null.");
            }
            catch
            {
                var controlFault =
                    SetFault(
                        ControlFaultKind.ExecutorFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    outcomes,
                    feedback,
                    controlFault);
            }

            ActionOutcome[] normalized;

            try
            {
                normalized =
                    NormalizeAndValidateOutcomes(
                        intent,
                        rawOutcomes);
            }
            catch
            {
                var controlFault =
                    SetFault(
                        ControlFaultKind.InvalidExecutorOutcome,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    outcomes,
                    feedback,
                    controlFault);
            }

            outcomes.AddRange(normalized);
            outcomeHistory.AddRange(normalized);

            foreach (var outcome
                     in normalized)
            {
                try
                {
                    var encoded =
                        outcomeFeedbackAdapter.Encode(
                            outcome);

                    if (encoded is null)
                    {
                        continue;
                    }

                    Submit(encoded);
                    feedback.Add(encoded);
                    feedbackHistory.Add(encoded);
                }
                catch
                {
                    var controlFault =
                        SetFault(
                            ControlFaultKind.FeedbackFailure,
                            intent.Id);

                    return CreateStep(
                        runtimeStep,
                        arbitration,
                        safety,
                        outcomes,
                        feedback,
                        controlFault);
                }
            }
        }

        return CreateStep(
            runtimeStep,
            arbitration,
            safety,
            outcomes,
            feedback);
    }

    private static void ValidateArbitration(
        IReadOnlyList<ActionIntent> intents,
        IReadOnlyList<ArbitrationDecision>? decisions)
    {
        if (decisions is null ||
            decisions.Count != intents.Count)
        {
            throw new InvalidOperationException(
                "Arbiter did not return exactly one decision per intent.");
        }

        var expected =
            intents.ToDictionary(
                static intent =>
                    intent.Id);

        var seen =
            new HashSet<ActionIntentId>();

        foreach (var decision in decisions)
        {
            if (decision is null ||
                !Enum.IsDefined(
                    typeof(ArbitrationStatus),
                    decision.Status) ||
                !expected.TryGetValue(
                    decision.Intent.Id,
                    out var original) ||
                decision.Intent != original ||
                !seen.Add(
                    decision.Intent.Id))
            {
                throw new InvalidOperationException(
                    "Arbiter returned an invalid decision set.");
            }
        }
    }

    private static void ValidateSafetyDecision(
        ActionIntent intent,
        SafetyDecision? decision)
    {
        if (decision is null ||
            decision.IntentId != intent.Id ||
            string.IsNullOrWhiteSpace(
                decision.Id.Value) ||
            string.IsNullOrWhiteSpace(
                decision.PolicyVersion.Value) ||
            decision.Reasons is null)
        {
            throw new InvalidOperationException(
                "Safety Kernel returned an invalid decision.");
        }
    }

    private ActionOutcome[]
        NormalizeAndValidateOutcomes(
            ActionIntent intent,
            IReadOnlyList<ActionOutcome> outcomes)
    {
        var materialized =
            outcomes.ToArray();

        var ids =
            new HashSet<ActionOutcomeId>();

        foreach (var outcome
                 in materialized)
        {
            if (outcome is null ||
                string.IsNullOrWhiteSpace(
                    outcome.Id.Value) ||
                !Enum.IsDefined(
                    typeof(ActionOutcomeStatus),
                    outcome.Status) ||
                outcome.IntentId !=
                    intent.Id ||
                outcome.CorrelationSequence !=
                    intent.CorrelationSequence ||
                outcome.LogicalTimestamp <=
                    runtimeSession.CurrentTime ||
                !ids.Add(outcome.Id))
            {
                throw new InvalidOperationException(
                    "Executor returned an invalid action outcome.");
            }
        }

        return materialized
            .OrderBy(
                static outcome =>
                    outcome.LogicalTimestamp)
            .ThenBy(
                static outcome =>
                    outcome.Id.Value,
                StringComparer.Ordinal)
            .ToArray();
    }

    private ControlStep EmptyStep(
        RuntimeSessionStep runtimeStep,
        ControlFault? controlFault = null) =>
        CreateStep(
            runtimeStep,
            [],
            [],
            [],
            [],
            controlFault);

    private ControlStep CreateStep(
        RuntimeSessionStep runtimeStep,
        IReadOnlyList<ArbitrationDecision> arbitration,
        IReadOnlyList<SafetyDecision> safety,
        IReadOnlyList<ActionOutcome> outcomes,
        IReadOnlyList<SemanticInput> feedback,
        ControlFault? controlFault = null) =>
        new(
            state,
            CurrentTime,
            runtimeStep,
            arbitration.ToArray(),
            safety.ToArray(),
            outcomes.ToArray(),
            feedback.ToArray(),
            controlFault ?? fault);

    private ControlFault SetFault(
        ControlFaultKind kind,
        ActionIntentId? intentId = null,
        SemanticFault? runtimeFault = null)
    {
        if (fault is not null)
        {
            return fault;
        }

        fault =
            new ControlFault(
                kind,
                CurrentTime,
                intentId,
                runtimeFault);

        state =
            ControlSessionState.Faulted;

        return fault;
    }

    private void EnsureActive()
    {
        if (state !=
            ControlSessionState.Active)
        {
            throw new InvalidOperationException(
                $"Control session is '{state}' and cannot execute this operation.");
        }
    }
}
