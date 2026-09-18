using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Safety;

namespace Ganglion.LocalHost;

public static class LocalHostContract
{
    public const string Version = "1";
}

public enum LocalHostFaultKind
{
    CheckpointEvidenceReadFailure = 0,
    LogWriteFailure = 1,
    InvalidLocalOperation = 2,
}

public sealed class LocalSessionDefinition
{
    private readonly byte[] artifactBytes;
    private readonly byte[] manifestBytes;

    public LocalSessionDefinition(
        ReadOnlySpan<byte> artifactBytes,
        ReadOnlySpan<byte> manifestBytes,
        OutcomeFeedbackBinding outcomeFeedbackBinding,
        SafetyContextSnapshot? safetyContext,
        int maxTimestampStepsPerRun = 4096)
    {
        if (artifactBytes.IsEmpty)
        {
            throw new ArgumentException(
                "Artifact bytes must be non-empty.",
                nameof(artifactBytes));
        }

        if (manifestBytes.IsEmpty)
        {
            throw new ArgumentException(
                "Manifest bytes must be non-empty.",
                nameof(manifestBytes));
        }

        if (maxTimestampStepsPerRun <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxTimestampStepsPerRun));
        }

        this.artifactBytes =
            artifactBytes.ToArray();
        this.manifestBytes =
            manifestBytes.ToArray();

        OutcomeFeedbackBinding =
            outcomeFeedbackBinding ??
            throw new ArgumentNullException(
                nameof(outcomeFeedbackBinding));

        SafetyContext =
            safetyContext;

        MaxTimestampStepsPerRun =
            maxTimestampStepsPerRun;
    }

    internal ReadOnlySpan<byte> ArtifactBytes =>
        artifactBytes;

    internal ReadOnlySpan<byte> ManifestBytes =>
        manifestBytes;

    internal OutcomeFeedbackBinding OutcomeFeedbackBinding
    {
        get;
    }

    public SafetyContextSnapshot? SafetyContext
    {
        get;
    }

    public int MaxTimestampStepsPerRun
    {
        get;
    }
}
