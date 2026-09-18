using System.Globalization;
using System.Text;
using Ganglion.Analysis;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public static class StaticLogVerifier
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static LogVerificationResult Verify(
        ReadOnlySpan<byte> logBytes,
        ReadOnlySpan<byte> patternBytes)
    {
        AnalysisPatternArtifact pattern;

        try
        {
            pattern =
                AnalysisPatternArtifactSerializer.Load(
                    patternBytes);
        }
        catch
        {
            return Failure(
                string.Empty,
                string.Empty,
                VerificationCategory.Integrity,
                "pattern",
                LogVerificationCodes.NonCanonicalLog,
                null,
                null,
                "InvalidPatternArtifact");
        }

        var findings =
            new List<LogVerificationFinding>();

        var records =
            ParseLog(
                logBytes,
                findings);

        if (findings.Count != 0)
        {
            return Build(
                pattern,
                records,
                findings,
                VerificationStatus.Fail,
                VerificationStatus.NotEvaluated,
                VerificationStatus.NotEvaluated);
        }

        var chain =
            ExecutionLogCanonical.ValidateChain(
                records);

        if (!chain.IsValid)
        {
            findings.Add(
                new LogVerificationFinding(
                    VerificationCategory.Integrity,
                    "hash-chain",
                    LogVerificationCodes.InvalidHashChain,
                    chain.FailedSequence,
                    null,
                    "InvalidHashChain"));

            return Build(
                pattern,
                records,
                findings,
                VerificationStatus.Fail,
                VerificationStatus.NotEvaluated,
                VerificationStatus.NotEvaluated);
        }

        EvaluateGeneric(
            records,
            pattern,
            findings);

        var genericStatus =
            findings.Any(
                static finding =>
                    finding.Category ==
                    VerificationCategory.Generic)
                ? VerificationStatus.Fail
                : VerificationStatus.Pass;

        if (genericStatus ==
            VerificationStatus.Pass)
        {
            EvaluatePatterns(
                records,
                pattern,
                findings);
        }

        var patternStatus =
            genericStatus !=
                VerificationStatus.Pass
                ? VerificationStatus.NotEvaluated
                : findings.Any(
                    static finding =>
                        finding.Category ==
                        VerificationCategory.Pattern)
                    ? VerificationStatus.Fail
                    : VerificationStatus.Pass;

        return Build(
            pattern,
            records,
            findings,
            VerificationStatus.Pass,
            genericStatus,
            patternStatus);
    }

    private static ExecutionLogRecord[] ParseLog(
        ReadOnlySpan<byte> logBytes,
        ICollection<LogVerificationFinding> findings)
    {
        string text;

        try
        {
            text =
                StrictUtf8.GetString(
                    logBytes);
        }
        catch (DecoderFallbackException)
        {
            findings.Add(
                new LogVerificationFinding(
                    VerificationCategory.Integrity,
                    "utf8",
                    LogVerificationCodes.InvalidUtf8,
                    null,
                    null,
                    "InvalidUtf8"));

            return [];
        }

        if (text.Length == 0 ||
            !text.EndsWith(
                "\n",
                StringComparison.Ordinal) ||
            text.Contains(
                "\r",
                StringComparison.Ordinal))
        {
            findings.Add(
                new LogVerificationFinding(
                    VerificationCategory.Integrity,
                    "canonical-lines",
                    LogVerificationCodes.NonCanonicalLog,
                    null,
                    null,
                    "InvalidLineTermination"));

            return [];
        }

        var lines =
            text.Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries);

        var records =
            new List<ExecutionLogRecord>(
                lines.Length);

        for (var index = 0;
             index < lines.Length;
             index++)
        {
            try
            {
                var record =
                    ExecutionLogCanonical.Deserialize(
                        lines[index]);

                var canonical =
                    ExecutionLogCanonical.Serialize(
                        record);

                if (!string.Equals(
                        canonical,
                        lines[index],
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException();
                }

                records.Add(
                    record);
            }
            catch
            {
                findings.Add(
                    new LogVerificationFinding(
                        VerificationCategory.Integrity,
                        "canonical-lines",
                        LogVerificationCodes.NonCanonicalLog,
                        checked(
                            (ulong)index + 1),
                        null,
                        "InvalidCanonicalRecord"));

                return [];
            }
        }

        return records.ToArray();
    }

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
                            dispatch.Sequence == 0
                                ? null
                                : dispatch.Sequence,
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

    private static void EvaluatePatterns(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisPatternArtifact pattern,
        ICollection<LogVerificationFinding> findings)
    {
        foreach (var rule in
                 pattern.Rules
                     .OrderBy(
                         static rule =>
                             rule.Id,
                         StringComparer.Ordinal))
        {
            switch (rule.Kind)
            {
                case AnalysisRuleKind.Forbid:
                    EvaluateForbid(
                        records,
                        rule,
                        findings);
                    break;

                case AnalysisRuleKind.RequireCount:
                    EvaluateCount(
                        records,
                        rule,
                        findings);
                    break;

                case AnalysisRuleKind.Before:
                    EvaluateBefore(
                        records,
                        rule,
                        findings);
                    break;

                case AnalysisRuleKind.EventuallyAfter:
                    EvaluateEventually(
                        records,
                        rule,
                        findings);
                    break;

                case AnalysisRuleKind.MaxOpen:
                    EvaluateMaxOpen(
                        records,
                        rule,
                        findings);
                    break;
            }
        }
    }

    private static void EvaluateForbid(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisRule rule,
        ICollection<LogVerificationFinding> findings)
    {
        var violating =
            records.FirstOrDefault(
                record =>
                    Matches(
                        record,
                        rule.Match!));

        if (violating is not null)
        {
            AddPattern(
                findings,
                rule.Id,
                LogVerificationCodes.PatternForbid,
                violating.Sequence,
                null,
                "ForbiddenRecordObserved");
        }
    }

    private static void EvaluateCount(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisRule rule,
        ICollection<LogVerificationFinding> findings)
    {
        var count =
            records.Count(
                record =>
                    Matches(
                        record,
                        rule.Match!));

        if (count <
                rule.Minimum!.Value ||
            rule.MaximumCount is not null &&
            count >
                rule.MaximumCount.Value)
        {
            AddPattern(
                findings,
                rule.Id,
                LogVerificationCodes.PatternCount,
                null,
                null,
                "CountOutsideRange");
        }
    }

    private static void EvaluateBefore(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisRule rule,
        ICollection<LogVerificationFinding> findings)
    {
        foreach (var target in
                 records.Where(
                     record =>
                         Matches(
                             record,
                             rule.Target!)))
        {
            var prerequisite =
                records
                    .TakeWhile(
                        record =>
                            record.Sequence <
                            target.Sequence)
                    .LastOrDefault(
                        record =>
                            Matches(
                                record,
                                rule.Prerequisite!) &&
                            Correlates(
                                record,
                                target,
                                rule.CorrelateBy));

            if (prerequisite is null)
            {
                AddPattern(
                    findings,
                    rule.Id,
                    LogVerificationCodes.PatternBefore,
                    target.Sequence,
                    null,
                    "MissingPriorPrerequisite");
            }
        }
    }

    private static void EvaluateEventually(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisRule rule,
        ICollection<LogVerificationFinding> findings)
    {
        foreach (var trigger in
                 records.Where(
                     record =>
                         Matches(
                             record,
                             rule.Trigger!)))
        {
            var target =
                records
                    .SkipWhile(
                        record =>
                            record.Sequence <=
                            trigger.Sequence)
                    .FirstOrDefault(
                        record =>
                            Matches(
                                record,
                                rule.Target!) &&
                            Correlates(
                                trigger,
                                record,
                                rule.CorrelateBy) &&
                            WithinWindow(
                                trigger,
                                record,
                                rule.MaxLogicalNanoseconds));

            if (target is null)
            {
                AddPattern(
                    findings,
                    rule.Id,
                    LogVerificationCodes.PatternEventually,
                    trigger.Sequence,
                    null,
                    "MissingEventuallyTarget");
            }
        }
    }

    private static void EvaluateMaxOpen(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisRule rule,
        ICollection<LogVerificationFinding> findings)
    {
        var open =
            new Dictionary<string, int>(
                StringComparer.Ordinal);

        var total =
            0;

        foreach (var record in records)
        {
            if (Matches(
                    record,
                    rule.Begin!))
            {
                var key =
                    CorrelationKey(
                        record,
                        rule.CorrelateBy);

                if (key is null)
                {
                    AddPattern(
                        findings,
                        rule.Id,
                        LogVerificationCodes.PatternMaxOpen,
                        record.Sequence,
                        null,
                        "MissingCorrelationAttribute");
                    return;
                }

                open.TryGetValue(
                    key,
                    out var current);

                open[key] =
                    checked(
                        current + 1);

                total =
                    checked(
                        total + 1);

                if (total >
                    rule.MaximumOpen!.Value)
                {
                    AddPattern(
                        findings,
                        rule.Id,
                        LogVerificationCodes.PatternMaxOpen,
                        record.Sequence,
                        null,
                        "MaximumOpenExceeded");
                    return;
                }
            }

            if (Matches(
                    record,
                    rule.End!))
            {
                var key =
                    CorrelationKey(
                        record,
                        rule.CorrelateBy);

                if (key is not null &&
                    open.TryGetValue(
                        key,
                        out var count) &&
                    count > 0)
                {
                    open[key] =
                        count - 1;
                    total--;
                }
            }
        }
    }

    private static bool Matches(
        ExecutionLogRecord record,
        AnalysisMatch match)
    {
        if (record.RecordType !=
            match.RecordType)
        {
            return false;
        }

        foreach (var pair in
                 match.Attributes)
        {
            if (!record.Attributes.TryGetValue(
                    pair.Key,
                    out var value) ||
                !string.Equals(
                    value,
                    pair.Value,
                    StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Correlates(
        ExecutionLogRecord left,
        ExecutionLogRecord right,
        IReadOnlyList<string>? keys)
    {
        if (keys is null ||
            keys.Count == 0)
        {
            return true;
        }

        foreach (var key in keys)
        {
            if (!left.Attributes.TryGetValue(
                    key,
                    out var leftValue) ||
                !right.Attributes.TryGetValue(
                    key,
                    out var rightValue) ||
                !string.Equals(
                    leftValue,
                    rightValue,
                    StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string? CorrelationKey(
        ExecutionLogRecord record,
        IReadOnlyList<string>? keys)
    {
        if (keys is null ||
            keys.Count == 0)
        {
            return string.Empty;
        }

        var values =
            new List<string>();

        foreach (var key in keys)
        {
            if (!record.Attributes.TryGetValue(
                    key,
                    out var value))
            {
                return null;
            }

            values.Add(
                key + "=" + value);
        }

        return string.Join(
            "\u001f",
            values);
    }

    private static bool WithinWindow(
        ExecutionLogRecord trigger,
        ExecutionLogRecord target,
        long? maximum)
    {
        if (maximum is null)
        {
            return true;
        }

        if (trigger.LogicalTimestampNanoseconds is not
                { } triggerTime ||
            target.LogicalTimestampNanoseconds is not
                { } targetTime)
        {
            return false;
        }

        var delta =
            targetTime - triggerTime;

        return delta >= 0 &&
            delta <= maximum.Value;
    }

    private static bool ValidTransition(
        ActionOutcomeStatus prior,
        ActionOutcomeStatus next)
    {
        if (prior == next)
        {
            return false;
        }

        return prior switch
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

            _ =>
                false,
        };
    }

    private static string? RequiredAttribute(
        ExecutionLogRecord record,
        string name,
        ICollection<LogVerificationFinding> findings)
    {
        if (record.Attributes.TryGetValue(
                name,
                out var value) &&
            !string.IsNullOrEmpty(
                value))
        {
            return value;
        }

        AddGeneric(
            findings,
            "required-attribute",
            LogVerificationCodes.InvalidActivation,
            record.Sequence,
            null,
            "MissingRequiredAttribute");

        return null;
    }

    private static bool AttributeEquals(
        ExecutionLogRecord record,
        string name,
        string expected) =>
        record.Attributes.TryGetValue(
            name,
            out var value) &&
        string.Equals(
            value,
            expected,
            StringComparison.Ordinal);

    private static void AddByKey(
        IDictionary<string, List<ExecutionLogRecord>>
            dictionary,
        string key,
        ExecutionLogRecord record)
    {
        if (!dictionary.TryGetValue(
                key,
                out var values))
        {
            values = [];
            dictionary.Add(
                key,
                values);
        }

        values.Add(
            record);
    }

    private static bool HasPrior(
        IReadOnlyDictionary<string,
            List<ExecutionLogRecord>> dictionary,
        string key,
        ulong beforeSequence) =>
        dictionary.TryGetValue(
            key,
            out var values) &&
        values.Any(
            record =>
                record.Sequence <
                beforeSequence);

    private static void AddGeneric(
        ICollection<LogVerificationFinding> findings,
        string ruleId,
        string code,
        ulong? recordSequence,
        ulong? relatedRecordSequence,
        string messageKey) =>
        findings.Add(
            new LogVerificationFinding(
                VerificationCategory.Generic,
                ruleId,
                code,
                recordSequence,
                relatedRecordSequence,
                messageKey));

    private static void AddPattern(
        ICollection<LogVerificationFinding> findings,
        string ruleId,
        string code,
        ulong? recordSequence,
        ulong? relatedRecordSequence,
        string messageKey) =>
        findings.Add(
            new LogVerificationFinding(
                VerificationCategory.Pattern,
                ruleId,
                code,
                recordSequence,
                relatedRecordSequence,
                messageKey));

    private static LogVerificationResult Build(
        AnalysisPatternArtifact pattern,
        IReadOnlyList<ExecutionLogRecord> records,
        IEnumerable<LogVerificationFinding> findings,
        VerificationStatus integrity,
        VerificationStatus generic,
        VerificationStatus patternStatus)
    {
        var normalized =
            findings
                .OrderBy(
                    static finding =>
                        finding.Category)
                .ThenBy(
                    static finding =>
                        finding.RuleId,
                    StringComparer.Ordinal)
                .ThenBy(
                    static finding =>
                        finding.Code,
                    StringComparer.Ordinal)
                .ThenBy(
                    static finding =>
                        finding.RecordSequence ??
                        ulong.MaxValue)
                .ThenBy(
                    static finding =>
                        finding.RelatedRecordSequence ??
                        ulong.MaxValue)
                .ThenBy(
                    static finding =>
                        finding.MessageKey,
                    StringComparer.Ordinal)
                .ToArray();

        return new LogVerificationResult(
            integrity ==
                VerificationStatus.Pass &&
            generic ==
                VerificationStatus.Pass &&
            patternStatus ==
                VerificationStatus.Pass,
            records.Count == 0
                ? null
                : records[^1].RecordHash,
            pattern.PatternArtifactVersion,
            pattern.TargetArtifactFileDigest,
            integrity,
            generic,
            patternStatus,
            normalized);
    }

    private static LogVerificationResult Failure(
        string patternVersion,
        string targetDigest,
        VerificationCategory category,
        string ruleId,
        string code,
        ulong? recordSequence,
        ulong? relatedRecordSequence,
        string messageKey) =>
        new(
            false,
            null,
            patternVersion,
            targetDigest,
            VerificationStatus.Fail,
            VerificationStatus.NotEvaluated,
            VerificationStatus.NotEvaluated,
            [
                new LogVerificationFinding(
                    category,
                    ruleId,
                    code,
                    recordSequence,
                    relatedRecordSequence,
                    messageKey),
            ]);

    private sealed record DispatchIdentity(
        string IntentId,
        string Correlation,
        ulong Sequence);
}
