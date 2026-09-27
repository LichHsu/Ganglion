using Ganglion.Analysis;

namespace Ganglion.LogVerifier;

public sealed record DesignExecutionAnalysisRuleReconciliationResult
{
    private DesignExecutionAnalysisRuleReconciliationResult(
        DesignExecutionIdentityReconciliationResult identity,
        IReadOnlyList<DesignExecutionAnalysisRuleEvidence> analysisRuleEvidence)
    {
        Identity = identity;
        AnalysisRuleEvidence = analysisRuleEvidence;
    }

    public bool Success =>
        Identity.Success;

    public DesignExecutionIdentityReconciliationResult Identity { get; }

    public IReadOnlyList<DesignExecutionAnalysisRuleEvidence> AnalysisRuleEvidence { get; }

    internal static DesignExecutionAnalysisRuleReconciliationResult Succeeded(
        DesignExecutionIdentityReconciliationResult identity,
        IEnumerable<DesignExecutionAnalysisRuleEvidence> analysisRuleEvidence)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(analysisRuleEvidence);

        if (!identity.Success)
        {
            throw new InvalidOperationException(
                "Successful AnalysisRule reconciliation requires successful identity reconciliation.");
        }

        var normalized =
            analysisRuleEvidence
                .Select(
                    item =>
                        item ??
                        throw new InvalidOperationException(
                            "AnalysisRule evidence must be non-null."))
                .OrderBy(
                    static item =>
                        item.RuleId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static item =>
                        item.RuleId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "AnalysisRule evidence IDs must be unique.");
        }

        return new DesignExecutionAnalysisRuleReconciliationResult(
            identity,
            normalized);
    }

    internal static DesignExecutionAnalysisRuleReconciliationResult Failed(
        DesignExecutionIdentityReconciliationResult identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        if (identity.Success)
        {
            throw new InvalidOperationException(
                "Failed AnalysisRule reconciliation requires failed identity reconciliation.");
        }

        return new DesignExecutionAnalysisRuleReconciliationResult(
            identity,
            []);
    }
}

public static partial class DesignExecutionReconciler
{
    public static DesignExecutionAnalysisRuleReconciliationResult
        ReconcileAnalysisRules(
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
            return DesignExecutionAnalysisRuleReconciliationResult.Failed(
                preparation.Identity);
        }

        var context =
            preparation.Context ??
            throw new InvalidOperationException(
                "Successful reconciliation preparation requires context.");

        return ReconcileAnalysisRules(
            preparation.Identity,
            context);
    }

    private static DesignExecutionAnalysisRuleReconciliationResult
        ReconcileAnalysisRules(
            DesignExecutionIdentityReconciliationResult identity,
            DesignExecutionReconciliationContext context)
    {

        var patternFindingsByRule =
            context.Verification.Findings
                .Where(
                    static finding =>
                        finding.Category ==
                        VerificationCategory.Pattern)
                .GroupBy(
                    static finding =>
                        finding.RuleId,
                    StringComparer.Ordinal)
                .ToDictionary(
                    static group =>
                        group.Key,
                    static group =>
                        (IReadOnlyList<LogVerificationFinding>)group
                            .OrderBy(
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
                            .ToArray(),
                    StringComparer.Ordinal);

        var patternNotEvaluated =
            context.Verification.PatternStatus ==
            VerificationStatus.NotEvaluated;

        var evidence =
            context.Pattern.Rules
                .Select(
                    rule =>
                    {
                        if (patternNotEvaluated)
                        {
                            return new DesignExecutionAnalysisRuleEvidence(
                                rule.Id,
                                AnalysisRuleVerificationState.NotEvaluated);
                        }

                        patternFindingsByRule.TryGetValue(
                            rule.Id,
                            out var findings);

                        findings ??=
                            [];

                        if (findings.Count == 0)
                        {
                            return new DesignExecutionAnalysisRuleEvidence(
                                rule.Id,
                                AnalysisRuleVerificationState.Pass);
                        }

                        return new DesignExecutionAnalysisRuleEvidence(
                            rule.Id,
                            AnalysisRuleVerificationState.Fail,
                            findings.Select(
                                    static finding =>
                                        new DesignExecutionRuleFindingEvidence(
                                            finding.Code,
                                            finding.RecordSequence,
                                            finding.RelatedRecordSequence,
                                            finding.MessageKey))
                                .ToArray());
                    })
                .ToArray();

        return DesignExecutionAnalysisRuleReconciliationResult.Succeeded(
            identity,
            evidence);
    }
}
