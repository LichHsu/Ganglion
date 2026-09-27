using Ganglion.Analysis;

namespace Ganglion.LogVerifier;

public sealed record DesignExecutionEvidenceReconciliationResult
{
    private DesignExecutionEvidenceReconciliationResult(
        DesignExecutionIdentityReconciliationResult identity,
        DesignExecutionEvidenceReport? report)
    {
        Identity = identity;
        Report = report;
    }

    public bool Success =>
        Report is not null;

    public DesignExecutionIdentityReconciliationResult Identity { get; }

    public DesignExecutionEvidenceReport? Report { get; }

    internal static DesignExecutionEvidenceReconciliationResult Failed(
        DesignExecutionIdentityReconciliationResult identity) =>
        new(identity, null);

    internal static DesignExecutionEvidenceReconciliationResult Succeeded(
        DesignExecutionIdentityReconciliationResult identity,
        DesignExecutionEvidenceReport report) =>
        new(identity, report);
}

public static partial class DesignExecutionReconciler
{
    public static DesignExecutionEvidenceReconciliationResult ReconcileReport(
        CapabilityUsageReport capabilityReport,
        ReadOnlySpan<byte> logBytes,
        ReadOnlySpan<byte> patternBytes)
    {
        var observations =
            ReconcileObservations(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!observations.Success)
        {
            return DesignExecutionEvidenceReconciliationResult.Failed(
                observations.Identity);
        }

        var operations =
            ReconcileOperations(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!operations.Success)
        {
            return DesignExecutionEvidenceReconciliationResult.Failed(
                operations.Identity);
        }

        var rules =
            ReconcileAnalysisRules(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!rules.Success)
        {
            return DesignExecutionEvidenceReconciliationResult.Failed(
                rules.Identity);
        }

        var identity =
            observations.Identity;

        var report =
            DesignExecutionEvidenceReport.Create(
                identity.ArtifactFileDigest!,
                identity.ArtifactVersion!,
                identity.NetworkVersion!,
                identity.LogRootHash!,
                new DesignExecutionVerificationSummary(
                    identity.Verification.IntegrityStatus,
                    identity.Verification.GenericStatus,
                    identity.Verification.PatternStatus),
                observations.EntityEvidence,
                operations.OperationEvidence,
                rules.AnalysisRuleEvidence);

        return DesignExecutionEvidenceReconciliationResult.Succeeded(
            identity,
            report);
    }
}
