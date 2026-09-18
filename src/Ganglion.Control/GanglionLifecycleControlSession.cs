using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hosting;
using Ganglion.Safety;

namespace Ganglion.Control;

public sealed class GanglionLifecycleControlSession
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

    private LifecycleControlStep ProcessRuntimeStep(
        RuntimeSessionStep runtimeStep,
        SafetyContextSnapshot? safetyContext)
    {
        var arbitration =
            new List<ArbitrationDecision>();
        var safety =
            new List<SafetyDecision>();
        var receipts =
            new List<ActionDispatchReceipt>();

        var intents =
            runtimeStep.NewActionIntents;

        if (intents.Count == 0)
        {
            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                receipts);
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
            var arbitrationFault =
                SetFault(
                    LifecycleControlFaultKind.ArbitrationFailure);

            return CreateStep(
                runtimeStep,
                arbitration,
                safety,
                receipts,
                arbitrationFault);
        }

        arbitration.AddRange(decisions);
        arbitrationHistory.AddRange(
            decisions);

        var existingRecovered =
            false;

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
                var safetyFault =
                    SetFault(
                        LifecycleControlFaultKind.SafetyEvaluationFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    safetyFault);
            }

            safety.Add(
                safetyDecision);
            safetyHistory.Add(
                safetyDecision);

            if (!safetyDecision.Allowed)
            {
                continue;
            }

            ActionDispatchReceipt receipt;

            try
            {
                if (replaySafeDispatch)
                {
                    var resolution =
                        recoverableDispatcher!.DispatchOrRecover(
                            intent)
                        ?? throw new InvalidOperationException(
                            "Recoverable dispatcher returned null.");

                    if (!Enum.IsDefined(
                            typeof(ActionDispatchResolutionKind),
                            resolution.Kind) ||
                        resolution.Receipt is null)
                    {
                        throw new InvalidOperationException(
                            "Recoverable dispatcher returned an invalid resolution.");
                    }

                    receipt =
                        resolution.Receipt;

                    if (resolution.Kind ==
                        ActionDispatchResolutionKind.Existing)
                    {
                        existingRecovered = true;
                    }
                }
                else
                {
                    receipt =
                        dispatcher.Dispatch(
                            intent)
                        ?? throw new InvalidOperationException(
                            "Dispatcher returned null.");
                }
            }
            catch
            {
                var dispatchFault =
                    SetFault(
                        LifecycleControlFaultKind.DispatchFailure,
                        intent.Id);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    dispatchFault);
            }

            if (!ValidateDispatchReceipt(
                    intent,
                    receipt))
            {
                var receiptFault =
                    SetFault(
                        LifecycleControlFaultKind.InvalidDispatchReceipt,
                        intent.Id,
                        receipt.ExecutionId);

                return CreateStep(
                    runtimeStep,
                    arbitration,
                    safety,
                    receipts,
                    receiptFault);
            }

            var entry =
                new ExecutionEntry(
                    receipt.ExecutionId,
                    intent);

            executions.Add(
                receipt.ExecutionId,
                entry);
            dispatchHistory.Add(
                receipt);
            receipts.Add(
                receipt);
        }

        if (existingRecovered &&
            state ==
            ControlSessionState.Active)
        {
            state =
                ControlSessionState.Reconciling;
        }

        return CreateStep(
            runtimeStep,
            arbitration,
            safety,
            receipts);
    }

    private ActionOutcomeIngressResult SubmitOutcomeCore(
        ActionOutcome outcome,
        bool autoCompleteReconciliation)
    {
        if (outcomesById.TryGetValue(
                outcome.Id,
                out var existing))
        {
            if (existing == outcome)
            {
                if (autoCompleteReconciliation)
                {
                    TryCompleteReconciliation();
                }

                return new ActionOutcomeIngressResult(
                    ActionOutcomeIngressStatus.DuplicateIgnored,
                    outcome.ExecutionId,
                    outcome,
                    null,
                    null);
            }

            var duplicateFault =
                SetFault(
                    LifecycleControlFaultKind.ConflictingDuplicateOutcome,
                    executionId:
                        outcome.ExecutionId);

            return FaultedIngress(
                outcome,
                duplicateFault);
        }

        if (!executions.TryGetValue(
                outcome.ExecutionId,
                out var entry))
        {
            var unknownFault =
                SetFault(
                    LifecycleControlFaultKind.UnknownExecution,
                    executionId:
                        outcome.ExecutionId);

            return FaultedIngress(
                outcome,
                unknownFault);
        }

        if (!ValidateOutcome(
                entry,
                outcome))
        {
            var invalidFault =
                SetFault(
                    LifecycleControlFaultKind.InvalidActionOutcome,
                    entry.Intent.Id,
                    entry.ExecutionId);

            return FaultedIngress(
                outcome,
                invalidFault);
        }

        outcomesById.Add(
            outcome.Id,
            outcome);
        outcomeHistory.Add(
            outcome);
        entry.Accept(outcome);

        SemanticInput? feedback = null;

        try
        {
            feedback =
                outcomeFeedbackAdapter.Encode(
                    outcome);

            if (feedback is not null)
            {
                runtimeSession.Submit(
                    feedback);

                feedbackHistory.Add(
                    feedback);
            }
        }
        catch
        {
            var feedbackFault =
                SetFault(
                    LifecycleControlFaultKind.FeedbackFailure,
                    entry.Intent.Id,
                    entry.ExecutionId);

            return new ActionOutcomeIngressResult(
                ActionOutcomeIngressStatus.Faulted,
                outcome.ExecutionId,
                outcome,
                null,
                feedbackFault);
        }

        if (autoCompleteReconciliation)
        {
            TryCompleteReconciliation();
        }

        return new ActionOutcomeIngressResult(
            ActionOutcomeIngressStatus.Accepted,
            outcome.ExecutionId,
            outcome,
            feedback,
            null);
    }

    private void RestoreLedger(
        ActionLifecycleRecoveryCheckpoint checkpoint,
        NetworkVersion networkVersion)
    {
        if (checkpoint.ExecutionLedger is null ||
            checkpoint.AcceptedOutcomes is null)
        {
            throw new InvalidOperationException(
                "Recovery checkpoint contains null collections.");
        }

        var snapshots =
            new Dictionary<ActionExecutionId,
                ActionExecutionEntrySnapshot>();

        foreach (var snapshot in
                 checkpoint.ExecutionLedger)
        {
            if (snapshot is null ||
                string.IsNullOrWhiteSpace(
                    snapshot.ExecutionId.Value) ||
                string.IsNullOrWhiteSpace(
                    snapshot.Intent.Id.Value) ||
                snapshot.Intent.NetworkVersion !=
                    networkVersion ||
                !snapshots.TryAdd(
                    snapshot.ExecutionId,
                    snapshot))
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint contains an invalid execution ledger entry.");
            }

            executions.Add(
                snapshot.ExecutionId,
                new ExecutionEntry(
                    snapshot.ExecutionId,
                    snapshot.Intent));
        }

        foreach (var outcome in
                 checkpoint.AcceptedOutcomes)
        {
            if (outcome is null ||
                string.IsNullOrWhiteSpace(
                    outcome.Id.Value) ||
                !outcomesById.TryAdd(
                    outcome.Id,
                    outcome) ||
                !executions.TryGetValue(
                    outcome.ExecutionId,
                    out var entry) ||
                !ValidateHistoricalOutcome(
                    entry,
                    outcome))
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint contains invalid accepted-outcome history.");
            }

            outcomeHistory.Add(
                outcome);
            entry.Accept(outcome);
        }

        foreach (var pair in snapshots)
        {
            var reconstructed =
                executions[pair.Key];
            var snapshot =
                pair.Value;

            if (reconstructed.LastStatus !=
                    snapshot.LastStatus ||
                reconstructed.LastOutcomeTimestamp !=
                    snapshot.LastOutcomeTimestamp ||
                reconstructed.Terminal !=
                    snapshot.Terminal)
            {
                throw new InvalidOperationException(
                    "Recovery checkpoint execution ledger does not match accepted-outcome history.");
            }
        }

        foreach (var entry in executions.Values
                     .OrderBy(
                         static item =>
                             item.ExecutionId.Value,
                         StringComparer.Ordinal))
        {
            dispatchHistory.Add(
                new ActionDispatchReceipt(
                    entry.ExecutionId,
                    entry.Intent.Id,
                    entry.Intent.CorrelationSequence));
        }
    }

    private bool ValidateDispatchReceipt(
        ActionIntent intent,
        ActionDispatchReceipt receipt) =>
        !string.IsNullOrWhiteSpace(
            receipt.ExecutionId.Value) &&
        receipt.IntentId ==
            intent.Id &&
        receipt.CorrelationSequence ==
            intent.CorrelationSequence &&
        !executions.ContainsKey(
            receipt.ExecutionId);

    private bool ValidateOutcome(
        ExecutionEntry entry,
        ActionOutcome outcome)
    {
        if (!ValidateOutcomeIdentity(
                entry,
                outcome) ||
            outcome.LogicalTimestamp <=
                runtimeSession.CurrentTime)
        {
            return false;
        }

        if (entry.LastOutcomeTimestamp is { } previous &&
            outcome.LogicalTimestamp < previous)
        {
            return false;
        }

        return IsLegalTransition(
            entry.LastStatus,
            outcome.Status);
    }

    private static bool ValidateHistoricalOutcome(
        ExecutionEntry entry,
        ActionOutcome outcome)
    {
        if (!ValidateOutcomeIdentity(
                entry,
                outcome))
        {
            return false;
        }

        if (entry.LastOutcomeTimestamp is { } previous &&
            outcome.LogicalTimestamp < previous)
        {
            return false;
        }

        return IsLegalTransition(
            entry.LastStatus,
            outcome.Status);
    }

    private static bool ValidateOutcomeIdentity(
        ExecutionEntry entry,
        ActionOutcome outcome) =>
        !string.IsNullOrWhiteSpace(
            outcome.Id.Value) &&
        Enum.IsDefined(
            typeof(ActionOutcomeStatus),
            outcome.Status) &&
        outcome.IntentId ==
            entry.Intent.Id &&
        outcome.CorrelationSequence ==
            entry.Intent.CorrelationSequence;

    private static bool IsLegalTransition(
        ActionOutcomeStatus? previous,
        ActionOutcomeStatus next)
    {
        if (previous is null)
        {
            return true;
        }

        return previous.Value switch
        {
            ActionOutcomeStatus.Accepted =>
                next is
                    ActionOutcomeStatus.Started or
                    ActionOutcomeStatus.Completed or
                    ActionOutcomeStatus.Failed or
                    ActionOutcomeStatus.Cancelled,

            ActionOutcomeStatus.Started =>
                next is
                    ActionOutcomeStatus.Completed or
                    ActionOutcomeStatus.Failed or
                    ActionOutcomeStatus.Cancelled,

            ActionOutcomeStatus.Completed or
            ActionOutcomeStatus.Failed or
            ActionOutcomeStatus.Cancelled =>
                false,

            _ => false,
        };
    }

    private static bool ValidateReconciliationResult(
        ExecutionEntry entry,
        ActionExecutionReconciliationResult result)
    {
        if (result.ExecutionId !=
                entry.ExecutionId ||
            !Enum.IsDefined(
                typeof(ActionExecutionReconciliationDisposition),
                result.Disposition) ||
            result.Outcomes is null)
        {
            return false;
        }

        if (result.Disposition !=
                ActionExecutionReconciliationDisposition.Confirmed &&
            result.Outcomes.Count != 0)
        {
            return false;
        }

        return result.Outcomes.All(
            outcome =>
                outcome is not null &&
                outcome.ExecutionId ==
                    entry.ExecutionId);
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

    private LifecycleControlStep CreateStep(
        RuntimeSessionStep runtimeStep,
        IReadOnlyList<ArbitrationDecision> arbitration,
        IReadOnlyList<SafetyDecision> safety,
        IReadOnlyList<ActionDispatchReceipt> receipts,
        LifecycleControlFault? stepFault = null) =>
        new(
            state,
            CurrentTime,
            runtimeStep,
            arbitration.ToArray(),
            safety.ToArray(),
            receipts.ToArray(),
            stepFault ?? fault);

    private ActionOutcomeIngressResult FaultedIngress(
        ActionOutcome outcome,
        LifecycleControlFault ingressFault) =>
        new(
            ActionOutcomeIngressStatus.Faulted,
            outcome.ExecutionId,
            outcome,
            null,
            ingressFault);

    private ActionLifecycleReconciliationResult
        ReconciliationFaulted(
            IReadOnlyList<ActionExecutionId> queried,
            IReadOnlyList<ActionOutcome> accepted,
            IReadOnlyList<SemanticInput> feedback,
            LifecycleControlFault reconcileFault) =>
        new(
            ActionLifecycleReconciliationStatus.Faulted,
            queried.ToArray(),
            accepted.ToArray(),
            feedback.ToArray(),
            reconcileFault);

    private void TryCompleteReconciliation()
    {
        if (state !=
            ControlSessionState.Reconciling)
        {
            return;
        }

        if (executions.Values.All(
                static item =>
                    item.Terminal))
        {
            state =
                ControlSessionState.Active;
        }
    }

    private LifecycleControlFault SetFault(
        LifecycleControlFaultKind kind,
        ActionIntentId? intentId = null,
        ActionExecutionId? executionId = null,
        SemanticFault? runtimeFault = null)
    {
        if (fault is not null)
        {
            return fault;
        }

        fault =
            new LifecycleControlFault(
                kind,
                CurrentTime,
                intentId,
                executionId,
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
                $"Lifecycle control session is '{state}' and cannot execute this operation.");
        }
    }

    private void EnsureCheckpointable()
    {
        if (state is not
            (ControlSessionState.Active or
             ControlSessionState.Reconciling))
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot create a recovery checkpoint.");
        }
    }

    private void EnsureReconciling()
    {
        if (state !=
                ControlSessionState.Reconciling ||
            recoverableDispatcher is null)
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot reconcile.");
        }
    }

    private void EnsureOutcomeIngressAllowed()
    {
        if (state is not
            (ControlSessionState.Active or
             ControlSessionState.Reconciling))
        {
            throw new InvalidOperationException(
                $"Lifecycle control session is '{state}' and cannot accept outcome evidence.");
        }
    }

    private sealed class ExecutionEntry(
        ActionExecutionId executionId,
        ActionIntent intent)
    {
        public ActionExecutionId ExecutionId { get; } =
            executionId;

        public ActionIntent Intent { get; } =
            intent;

        public ActionOutcomeStatus? LastStatus
        {
            get;
            private set;
        }

        public NcsTime? LastOutcomeTimestamp
        {
            get;
            private set;
        }

        public bool Terminal =>
            LastStatus is
                ActionOutcomeStatus.Completed or
                ActionOutcomeStatus.Failed or
                ActionOutcomeStatus.Cancelled;

        public void Accept(
            ActionOutcome outcome)
        {
            LastStatus =
                outcome.Status;
            LastOutcomeTimestamp =
                outcome.LogicalTimestamp;
        }

        public ActionExecutionEntrySnapshot Snapshot() =>
            new(
                ExecutionId,
                Intent,
                LastStatus,
                LastOutcomeTimestamp,
                Terminal);
    }
}
