using System.Globalization;
using System.Text;
using Ganglion.Analysis;
using Ganglion.Core;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

public static partial class StaticLogVerifier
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
