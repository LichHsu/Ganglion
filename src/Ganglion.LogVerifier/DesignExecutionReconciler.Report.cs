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
        var preparation =
            Prepare(
                capabilityReport,
                logBytes,
                patternBytes);

        if (!preparation.Identity.Success)
        {
            return DesignExecutionEvidenceReconciliationResult.Failed(
                preparation.Identity);
        }

        var context =
            preparation.Context ??
            throw new InvalidOperationException(
                "Successful reconciliation preparation requires context.");

        var identity =
            preparation.Identity;

        var observations =
            ReconcileObservations(
                identity,
                context);

        var operations =
            ReconcileOperations(
                identity,
                context);

        var rules =
            ReconcileAnalysisRules(
                identity,
                context);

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
