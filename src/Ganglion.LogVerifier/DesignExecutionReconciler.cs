using Ganglion.Analysis;

namespace Ganglion.LogVerifier;

public enum DesignExecutionIdentityFailureKind
{
    InvalidPatternArtifact = 0,
    IntegrityFailure = 1,
    CapabilityProfileNotProject = 2,
    CapabilityProfileTargetMismatch = 3,
    LogTargetIdentityMismatch = 4,
}

public sealed record DesignExecutionIdentityReconciliationResult
{
    private DesignExecutionIdentityReconciliationResult(
        bool success,
        DesignExecutionIdentityFailureKind? failureKind,
        string? artifactFileDigest,
        string? artifactVersion,
        string? networkVersion,
        string? logRootHash,
        LogVerificationResult verification)
    {
        Success = success;
        FailureKind = failureKind;
        ArtifactFileDigest = artifactFileDigest;
        ArtifactVersion = artifactVersion;
        NetworkVersion = networkVersion;
        LogRootHash = logRootHash;
        Verification = verification;
    }

    public bool Success { get; }

    public DesignExecutionIdentityFailureKind? FailureKind { get; }

    public string? ArtifactFileDigest { get; }

    public string? ArtifactVersion { get; }

    public string? NetworkVersion { get; }

    public string? LogRootHash { get; }

    public LogVerificationResult Verification { get; }

    internal static DesignExecutionIdentityReconciliationResult Succeeded(
        AnalysisPatternArtifact pattern,
        CanonicalExecutionLogEvidence log,
        LogVerificationResult verification)
    {
        ArgumentNullException.ThrowIfNull(
            pattern);
        ArgumentNullException.ThrowIfNull(
            log);
        ArgumentNullException.ThrowIfNull(
            verification);

        if (log.IntegrityStatus !=
                VerificationStatus.Pass ||
            string.IsNullOrWhiteSpace(
                log.LogRootHash))
        {
            throw new InvalidOperationException(
                "Successful identity reconciliation requires canonical immutable log evidence.");
        }

        return new DesignExecutionIdentityReconciliationResult(
            true,
            null,
            pattern.TargetArtifactFileDigest,
            pattern.TargetArtifactVersion,
            pattern.TargetNetworkVersion,
            log.LogRootHash,
            verification);
    }

    internal static DesignExecutionIdentityReconciliationResult Failed(
        DesignExecutionIdentityFailureKind failureKind,
        LogVerificationResult verification)
    {
        if (!Enum.IsDefined(
                failureKind))
        {
            throw new InvalidOperationException(
                "Unsupported design-execution identity failure kind.");
        }

        ArgumentNullException.ThrowIfNull(
            verification);

        return new DesignExecutionIdentityReconciliationResult(
            false,
            failureKind,
            null,
            null,
            null,
            null,
            verification);
    }
}

public static class DesignExecutionReconciler
{
    public static DesignExecutionIdentityReconciliationResult ReconcileIdentity(
        CapabilityUsageReport capabilityReport,
        ReadOnlySpan<byte> logBytes,
        ReadOnlySpan<byte> patternBytes)
    {
        ArgumentNullException.ThrowIfNull(
            capabilityReport);

        AnalysisPatternArtifact pattern;

        try
        {
            pattern =
                AnalysisPatternArtifactSerializer.Load(
                    patternBytes);
        }
        catch
        {
            return DesignExecutionIdentityReconciliationResult.Failed(
                DesignExecutionIdentityFailureKind.InvalidPatternArtifact,
                StaticLogVerifier.Verify(
                    logBytes,
                    patternBytes));
        }

        var log =
            CanonicalExecutionLogPipeline.Read(
                logBytes);

        var verification =
            StaticLogVerifier.Verify(
                pattern,
                log);

        if (log.IntegrityStatus !=
            VerificationStatus.Pass)
        {
            return DesignExecutionIdentityReconciliationResult.Failed(
                DesignExecutionIdentityFailureKind.IntegrityFailure,
                verification);
        }

        if (capabilityReport.InputKind !=
            CapabilityInputKind.ProjectV1)
        {
            return DesignExecutionIdentityReconciliationResult.Failed(
                DesignExecutionIdentityFailureKind.CapabilityProfileNotProject,
                verification);
        }

        if (!string.Equals(
                capabilityReport.ArtifactVersion,
                pattern.TargetArtifactVersion,
                StringComparison.Ordinal) ||
            !string.Equals(
                capabilityReport.NetworkVersion,
                pattern.TargetNetworkVersion,
                StringComparison.Ordinal))
        {
            return DesignExecutionIdentityReconciliationResult.Failed(
                DesignExecutionIdentityFailureKind.CapabilityProfileTargetMismatch,
                verification);
        }

        var targetIdentity =
            TargetArtifactIdentityValidator.Inspect(
                log.Records,
                pattern);

        if (targetIdentity.Status !=
            TargetArtifactIdentityStatus.Match)
        {
            return DesignExecutionIdentityReconciliationResult.Failed(
                DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
                verification);
        }

        return DesignExecutionIdentityReconciliationResult.Succeeded(
            pattern,
            log,
            verification);
    }
}
