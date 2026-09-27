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

public static partial class DesignExecutionReconciler
{
    public static DesignExecutionIdentityReconciliationResult ReconcileIdentity(
        CapabilityUsageReport capabilityReport,
        ReadOnlySpan<byte> logBytes,
        ReadOnlySpan<byte> patternBytes) =>
        Prepare(
            capabilityReport,
            logBytes,
            patternBytes)
        .Identity;

    private static DesignExecutionReconciliationPreparation Prepare(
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
            return DesignExecutionReconciliationPreparation.Failed(
                DesignExecutionIdentityReconciliationResult.Failed(
                    DesignExecutionIdentityFailureKind.InvalidPatternArtifact,
                    StaticLogVerifier.Verify(
                        logBytes,
                        patternBytes)));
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
            return DesignExecutionReconciliationPreparation.Failed(
                DesignExecutionIdentityReconciliationResult.Failed(
                    DesignExecutionIdentityFailureKind.IntegrityFailure,
                    verification));
        }

        if (capabilityReport.InputKind !=
            CapabilityInputKind.ProjectV1)
        {
            return DesignExecutionReconciliationPreparation.Failed(
                DesignExecutionIdentityReconciliationResult.Failed(
                    DesignExecutionIdentityFailureKind.CapabilityProfileNotProject,
                    verification));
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
            return DesignExecutionReconciliationPreparation.Failed(
                DesignExecutionIdentityReconciliationResult.Failed(
                    DesignExecutionIdentityFailureKind.CapabilityProfileTargetMismatch,
                    verification));
        }

        var targetIdentity =
            TargetArtifactIdentityValidator.Inspect(
                log.Records,
                pattern);

        if (targetIdentity.Status !=
            TargetArtifactIdentityStatus.Match)
        {
            return DesignExecutionReconciliationPreparation.Failed(
                DesignExecutionIdentityReconciliationResult.Failed(
                    DesignExecutionIdentityFailureKind.LogTargetIdentityMismatch,
                    verification));
        }

        var identity =
            DesignExecutionIdentityReconciliationResult.Succeeded(
                pattern,
                log,
                verification);

        return DesignExecutionReconciliationPreparation.Succeeded(
            identity,
            new DesignExecutionReconciliationContext(
                capabilityReport,
                pattern,
                log,
                verification));
    }
}

internal sealed record DesignExecutionReconciliationContext(
    CapabilityUsageReport CapabilityReport,
    AnalysisPatternArtifact Pattern,
    CanonicalExecutionLogEvidence Log,
    LogVerificationResult Verification);

internal sealed record DesignExecutionReconciliationPreparation(
    DesignExecutionIdentityReconciliationResult Identity,
    DesignExecutionReconciliationContext? Context)
{
    internal static DesignExecutionReconciliationPreparation Succeeded(
        DesignExecutionIdentityReconciliationResult identity,
        DesignExecutionReconciliationContext context) =>
        new(
            identity,
            context);

    internal static DesignExecutionReconciliationPreparation Failed(
        DesignExecutionIdentityReconciliationResult identity) =>
        new(
            identity,
            null);
}
