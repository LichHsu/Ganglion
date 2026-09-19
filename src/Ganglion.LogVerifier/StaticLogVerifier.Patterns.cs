using Ganglion.Analysis;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public static partial class StaticLogVerifier
{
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
}
