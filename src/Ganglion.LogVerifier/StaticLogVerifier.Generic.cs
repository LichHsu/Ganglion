using Ganglion.Analysis;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public static partial class StaticLogVerifier
{
    private static void EvaluateGeneric(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisPatternArtifact pattern,
        ICollection<LogVerificationFinding> findings)
    {
        if (records.Count == 0 ||
            records[0].RecordType !=
                ExecutionLogRecordType.SessionStarted ||
            records.Count(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.SessionStarted) !=
                1)
        {
            AddGeneric(
                findings,
                "session-start",
                LogVerificationCodes.MissingSessionStart,
                records.FirstOrDefault()?.Sequence,
                null,
                "InvalidSessionStart");
        }

        var activations =
            records
                .Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.ArtifactActivated)
                .ToArray();

        if (activations.Length != 1)
        {
            AddGeneric(
                findings,
                "artifact-activation",
                LogVerificationCodes.InvalidActivation,
                activations.FirstOrDefault()?.Sequence,
                null,
                "ExpectedSingleArtifactActivation");
        }
        else
        {
            var activation =
                activations[0];

            if (!AttributeEquals(
                    activation,
                    "artifactFileDigest",
                    pattern.TargetArtifactFileDigest) ||
                !AttributeEquals(
                    activation,
                    "artifactVersion",
                    pattern.TargetArtifactVersion) ||
                !AttributeEquals(
                    activation,
                    "networkVersion",
                    pattern.TargetNetworkVersion))
            {
                AddGeneric(
                    findings,
                    "target-artifact",
                    LogVerificationCodes.TargetArtifactMismatch,
                    activation.Sequence,
                    null,
                    "TargetArtifactMismatch");
            }
        }

        var embeddedBytes =
            AnalysisPatternArtifactSerializer
                .DecodeEmbeddedArtifact(
                    pattern);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                embeddedBytes);

        var knownBindingIds =
            inspection.Artifact!
                .ActionBindings
                .Select(
                    static binding =>
                        binding.Id.Value)
                .ToHashSet(
                    StringComparer.Ordinal);

        var intents =
            new Dictionary<string, ExecutionLogRecord>(
                StringComparer.Ordinal);

        var selected =
            new Dictionary<string, List<ExecutionLogRecord>>(
                StringComparer.Ordinal);

        var allowed =
            new Dictionary<string, List<ExecutionLogRecord>>(
                StringComparer.Ordinal);

        var executions =
            new Dictionary<string, DispatchIdentity>(
                StringComparer.Ordinal);

        var lastOutcomeStatus =
            new Dictionary<string, ActionOutcomeStatus>(
                StringComparer.Ordinal);

        var outcomeCorrelations =
            new HashSet<string>(
                StringComparer.Ordinal);

        ulong? firstFault =
            null;

        for (var index = 0;
             index < records.Count;
             index++)
        {
            var record =
                records[index];

            if (record.RecordType ==
                ExecutionLogRecordType.FaultRaised)
            {
                firstFault ??=
                    record.Sequence;
            }

            switch (record.RecordType)
            {
                case ExecutionLogRecordType.ActionIntentProduced:
                {
                    var intentId =
                        RequiredAttribute(
                            record,
                            "intentId",
                            findings);

                    var bindingId =
                        RequiredAttribute(
                            record,
                            "bindingId",
                            findings);

                    if (intentId is null ||
                        bindingId is null)
                    {
                        break;
                    }

                    if (!intents.TryAdd(
                            intentId,
                            record))
                    {
                        AddGeneric(
                            findings,
                            "intent-identity",
                            LogVerificationCodes.DuplicateIntent,
                            record.Sequence,
                            intents[intentId].Sequence,
                            "DuplicateIntentId");
                    }

                    if (!knownBindingIds.Contains(
                            bindingId))
                    {
                        AddGeneric(
                            findings,
                            "action-binding",
                            LogVerificationCodes.UnknownActionBinding,
                            record.Sequence,
                            null,
                            "UnknownActionBinding");
                    }

                    break;
                }

                case ExecutionLogRecordType.ArbitrationDecision:
                {
                    var intentId =
                        RequiredAttribute(
                            record,
                            "intentId",
                            findings);

                    if (intentId is null)
                    {
                        break;
                    }

                    if (!intents.ContainsKey(
                            intentId))
                    {
                        AddGeneric(
                            findings,
                            "arbitration-reference",
                            LogVerificationCodes.UnknownIntentReference,
                            record.Sequence,
                            null,
                            "UnknownIntentReference");
                    }

                    if (AttributeEquals(
                            record,
                            "status",
                            "Selected"))
                    {
                        AddByKey(
                            selected,
                            intentId,
                            record);
                    }

                    break;
                }

                case ExecutionLogRecordType.SafetyDecision:
                {
                    var intentId =
                        RequiredAttribute(
                            record,
                            "intentId",
                            findings);

                    if (intentId is null)
                    {
                        break;
                    }

                    if (!intents.ContainsKey(
                            intentId))
                    {
                        AddGeneric(
                            findings,
                            "safety-reference",
                            LogVerificationCodes.UnknownIntentReference,
                            record.Sequence,
                            null,
                            "UnknownIntentReference");
                    }

                    if (AttributeEquals(
                            record,
                            "allowed",
                            "true"))
                    {
                        AddByKey(
                            allowed,
                            intentId,
                            record);
                    }

                    break;
                }

                case ExecutionLogRecordType.ActionDispatched:
                {
                    var intentId =
                        RequiredAttribute(
                            record,
                            "intentId",
                            findings);

                    var executionId =
                        RequiredAttribute(
                            record,
                            "executionId",
                            findings);

                    var correlation =
                        RequiredAttribute(
                            record,
                            "correlationSequence",
                            findings);

                    if (intentId is null ||
                        executionId is null ||
                        correlation is null)
                    {
                        break;
                    }

                    if (!intents.ContainsKey(
                            intentId))
                    {
                        AddGeneric(
                            findings,
                            "dispatch-reference",
                            LogVerificationCodes.UnknownIntentReference,
                            record.Sequence,
                            null,
                            "UnknownIntentReference");
                    }

                    if (!HasPrior(
                            selected,
                            intentId,
                            record.Sequence))
                    {
                        AddGeneric(
                            findings,
                            "dispatch-selection",
                            LogVerificationCodes.DispatchWithoutSelection,
                            record.Sequence,
                            null,
                            "DispatchWithoutSelectedArbitration");
                    }

                    if (!HasPrior(
                            allowed,
                            intentId,
                            record.Sequence))
                    {
                        AddGeneric(
                            findings,
                            "dispatch-safety",
                            LogVerificationCodes.DispatchWithoutSafety,
                            record.Sequence,
                            null,
                            "DispatchWithoutAllowedSafety");
                    }

                    if (firstFault is not null &&
                        record.Sequence >
                            firstFault.Value)
                    {
                        AddGeneric(
                            findings,
                            "dispatch-after-fault",
                            LogVerificationCodes.DispatchAfterFault,
                            record.Sequence,
                            firstFault,
                            "DispatchAfterFault");
                    }

                    var identity =
                        new DispatchIdentity(
                            intentId,
                            correlation,
                            record.Sequence);

                    if (executions.TryGetValue(
                            executionId,
                            out var existing) &&
                        existing != identity)
                    {
                        AddGeneric(
                            findings,
                            "execution-identity",
                            LogVerificationCodes.ConflictingExecutionIdentity,
                            record.Sequence,
                            existing.Sequence,
                            "ConflictingExecutionIdentity");
                    }
                    else
                    {
                        executions[executionId] =
                            identity;
                    }

                    break;
                }

                case ExecutionLogRecordType.ActionOutcomeAccepted:
                {
                    var executionId =
                        RequiredAttribute(
                            record,
                            "executionId",
                            findings);

                    var intentId =
                        RequiredAttribute(
                            record,
                            "intentId",
                            findings);

                    var correlation =
                        RequiredAttribute(
                            record,
                            "correlationSequence",
                            findings);

                    var statusText =
                        RequiredAttribute(
                            record,
                            "status",
                            findings);

                    if (executionId is null ||
                        intentId is null ||
                        correlation is null ||
                        statusText is null)
                    {
                        break;
                    }

                    if (!executions.TryGetValue(
                            executionId,
                            out var dispatch) ||
                        !string.Equals(
                            dispatch.IntentId,
                            intentId,
                            StringComparison.Ordinal) ||
                        !string.Equals(
                            dispatch.Correlation,
                            correlation,
                            StringComparison.Ordinal))
                    {
                        AddGeneric(
                            findings,
                            "outcome-identity",
                            LogVerificationCodes.InvalidOutcomeEvidence,
                            record.Sequence,
                            dispatch?.Sequence,
                            "InvalidOutcomeIdentity");
                        break;
                    }

                    if (!Enum.TryParse<ActionOutcomeStatus>(
                            statusText,
                            ignoreCase: false,
                            out var status))
                    {
                        AddGeneric(
                            findings,
                            "outcome-status",
                            LogVerificationCodes.InvalidLifecycle,
                            record.Sequence,
                            null,
                            "UnknownOutcomeStatus");
                        break;
                    }

                    if (lastOutcomeStatus.TryGetValue(
                            executionId,
                            out var prior) &&
                        !ValidTransition(
                            prior,
                            status))
                    {
                        AddGeneric(
                            findings,
                            "outcome-lifecycle",
                            LogVerificationCodes.InvalidLifecycle,
                            record.Sequence,
                            null,
                            "InvalidOutcomeLifecycle");
                    }

                    lastOutcomeStatus[executionId] =
                        status;
                    outcomeCorrelations.Add(
                        correlation);

                    break;
                }

                case ExecutionLogRecordType.FeedbackInputAccepted:
                {
                    if (record.Attributes.TryGetValue(
                            "correlationSequence",
                            out var correlation) &&
                        !string.IsNullOrEmpty(
                            correlation) &&
                        !outcomeCorrelations.Contains(
                            correlation))
                    {
                        AddGeneric(
                            findings,
                            "feedback-order",
                            LogVerificationCodes.InvalidFeedbackOrder,
                            record.Sequence,
                            null,
                            "FeedbackBeforeOutcome");
                    }

                    break;
                }
            }
        }

        var stopped =
            records
                .Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.SessionStopped)
                .ToArray();

        if (stopped.Length > 1 ||
            stopped.Length == 1 &&
            stopped[0].Sequence !=
                records[^1].Sequence)
        {
            AddGeneric(
                findings,
                "session-stop",
                LogVerificationCodes.InvalidSessionStop,
                stopped.FirstOrDefault()?.Sequence,
                null,
                "InvalidSessionStop");
        }
    }
}
