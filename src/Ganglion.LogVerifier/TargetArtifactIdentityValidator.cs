using Ganglion.Analysis;
using Ganglion.LogSchema;

namespace Ganglion.LogVerifier;

internal enum TargetArtifactIdentityStatus
{
    Match = 0,
    InvalidActivationCount = 1,
    Mismatch = 2,
}

internal sealed record TargetArtifactIdentityEvidence(
    TargetArtifactIdentityStatus Status,
    ulong? ActivationSequence);

internal static class TargetArtifactIdentityValidator
{
    internal static TargetArtifactIdentityEvidence Inspect(
        IReadOnlyList<ExecutionLogRecord> records,
        AnalysisPatternArtifact pattern)
    {
        ArgumentNullException.ThrowIfNull(
            records);
        ArgumentNullException.ThrowIfNull(
            pattern);

        var activations =
            records
                .Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.ArtifactActivated)
                .ToArray();

        if (activations.Length != 1)
        {
            return new TargetArtifactIdentityEvidence(
                TargetArtifactIdentityStatus.InvalidActivationCount,
                activations.FirstOrDefault()?.Sequence);
        }

        var activation =
            activations[0];

        var matches =
            AttributeEquals(
                activation,
                "artifactFileDigest",
                pattern.TargetArtifactFileDigest) &&
            AttributeEquals(
                activation,
                "artifactVersion",
                pattern.TargetArtifactVersion) &&
            AttributeEquals(
                activation,
                "networkVersion",
                pattern.TargetNetworkVersion);

        return new TargetArtifactIdentityEvidence(
            matches
                ? TargetArtifactIdentityStatus.Match
                : TargetArtifactIdentityStatus.Mismatch,
            activation.Sequence);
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
}
