using System.Text;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

internal static class CanonicalExecutionLogPipeline
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    internal static CanonicalExecutionLogEvidence Read(
        ReadOnlySpan<byte> logBytes)
    {
        var findings =
            new List<LogVerificationFinding>();

        var records =
            ParseCanonicalRecords(
                logBytes,
                findings);

        if (findings.Count != 0)
        {
            return new CanonicalExecutionLogEvidence(
                records,
                VerificationStatus.Fail,
                findings.ToArray());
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

            return new CanonicalExecutionLogEvidence(
                records,
                VerificationStatus.Fail,
                findings.ToArray());
        }

        return new CanonicalExecutionLogEvidence(
            records,
            VerificationStatus.Pass,
            []);
    }

    private static ExecutionLogRecord[] ParseCanonicalRecords(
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
}

internal sealed record CanonicalExecutionLogEvidence(
    IReadOnlyList<ExecutionLogRecord> Records,
    VerificationStatus IntegrityStatus,
    IReadOnlyList<LogVerificationFinding> Findings)
{
    internal string? LogRootHash =>
        Records.Count == 0
            ? null
            : Records[^1].RecordHash;
}
