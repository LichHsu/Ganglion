namespace Ganglion.LogVerifier;

public static class DesignExecutionEvidenceVersions
{
    public const int ReportContractVersion = 1;
}

public enum DesignExecutionEntityKind
{
    Observation = 0,
}

public enum DesignExecutionEvidenceAvailability
{
    Complete = 0,
    Unavailable = 1,
}

public enum DesignExecutionObservationState
{
    Observed = 0,
    NotObservedInEvidence = 1,
    Undetermined = 2,
}

public enum AnalysisRuleVerificationState
{
    Pass = 0,
    Fail = 1,
    NotEvaluated = 2,
}

public sealed record DesignExecutionVerificationSummary
{
    public DesignExecutionVerificationSummary(
        VerificationStatus integrityStatus,
        VerificationStatus genericStatus,
        VerificationStatus patternStatus)
    {
        if (!Enum.IsDefined(
                integrityStatus) ||
            !Enum.IsDefined(
                genericStatus) ||
            !Enum.IsDefined(
                patternStatus))
        {
            throw new InvalidOperationException(
                "Design-execution verification summary contains an unsupported status.");
        }

        if (integrityStatus !=
            VerificationStatus.Pass)
        {
            throw new InvalidOperationException(
                "Authoritative design-execution evidence requires IntegrityStatus Pass.");
        }

        if (genericStatus ==
            VerificationStatus.NotEvaluated)
        {
            throw new InvalidOperationException(
                "Generic verification must be evaluated when integrity passes.");
        }

        if (genericStatus ==
                VerificationStatus.Pass &&
            patternStatus ==
                VerificationStatus.NotEvaluated)
        {
            throw new InvalidOperationException(
                "Pattern verification must be evaluated when generic verification passes.");
        }

        if (genericStatus ==
                VerificationStatus.Fail &&
            patternStatus !=
                VerificationStatus.NotEvaluated)
        {
            throw new InvalidOperationException(
                "Pattern verification must be NotEvaluated when generic verification fails.");
        }

        IntegrityStatus =
            integrityStatus;
        GenericStatus =
            genericStatus;
        PatternStatus =
            patternStatus;
    }

    public VerificationStatus IntegrityStatus { get; }

    public VerificationStatus GenericStatus { get; }

    public VerificationStatus PatternStatus { get; }
}

public sealed record DesignExecutionEntityEvidence
{
    public DesignExecutionEntityEvidence(
        DesignExecutionEntityKind kind,
        string entityId,
        DesignExecutionEvidenceAvailability evidenceAvailability,
        DesignExecutionObservationState observationState,
        IReadOnlyList<ulong>? recordSequences = null)
    {
        if (!Enum.IsDefined(
                kind) ||
            !Enum.IsDefined(
                evidenceAvailability) ||
            !Enum.IsDefined(
                observationState))
        {
            throw new InvalidOperationException(
                "Design-execution entity evidence contains an unsupported enum value.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(
            entityId);

        var sequences =
            DesignExecutionEvidenceValidation
                .NormalizeSequences(
                    recordSequences);

        DesignExecutionEvidenceValidation
            .ValidateObservationState(
                evidenceAvailability,
                observationState,
                sequences.Count);

        Kind = kind;
        EntityId = entityId;
        EvidenceAvailability =
            evidenceAvailability;
        ObservationState =
            observationState;
        RecordSequences =
            sequences;
    }

    public DesignExecutionEntityKind Kind { get; }

    public string EntityId { get; }

    public DesignExecutionEvidenceAvailability EvidenceAvailability { get; }

    public DesignExecutionObservationState ObservationState { get; }

    public IReadOnlyList<ulong> RecordSequences { get; }
}

public sealed record DesignExecutionIntentEvidence
{
    public DesignExecutionIntentEvidence(
        string intentId,
        ulong producedRecordSequence,
        IReadOnlyList<ulong>? arbitrationRecordSequences = null,
        IReadOnlyList<ulong>? safetyRecordSequences = null,
        IReadOnlyList<ulong>? dispatchRecordSequences = null,
        IReadOnlyList<ulong>? outcomeRecordSequences = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            intentId);

        if (producedRecordSequence == 0)
        {
            throw new InvalidOperationException(
                "Produced record sequence must be positive.");
        }

        IntentId = intentId;
        ProducedRecordSequence =
            producedRecordSequence;
        ArbitrationRecordSequences =
            DesignExecutionEvidenceValidation
                .NormalizeSequences(
                    arbitrationRecordSequences);
        SafetyRecordSequences =
            DesignExecutionEvidenceValidation
                .NormalizeSequences(
                    safetyRecordSequences);
        DispatchRecordSequences =
            DesignExecutionEvidenceValidation
                .NormalizeSequences(
                    dispatchRecordSequences);
        OutcomeRecordSequences =
            DesignExecutionEvidenceValidation
                .NormalizeSequences(
                    outcomeRecordSequences);
    }

    public string IntentId { get; }

    public ulong ProducedRecordSequence { get; }

    public IReadOnlyList<ulong> ArbitrationRecordSequences { get; }

    public IReadOnlyList<ulong> SafetyRecordSequences { get; }

    public IReadOnlyList<ulong> DispatchRecordSequences { get; }

    public IReadOnlyList<ulong> OutcomeRecordSequences { get; }
}

public sealed record DesignExecutionOperationEvidence
{
    public DesignExecutionOperationEvidence(
        string operationId,
        DesignExecutionEvidenceAvailability evidenceAvailability,
        DesignExecutionObservationState observationState,
        IReadOnlyList<DesignExecutionIntentEvidence>? intentEvidence = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            operationId);

        if (!Enum.IsDefined(
                evidenceAvailability) ||
            !Enum.IsDefined(
                observationState))
        {
            throw new InvalidOperationException(
                "Operation evidence contains an unsupported enum value.");
        }

        var intents =
            (intentEvidence ?? [])
                .Select(
                    intent =>
                        intent ??
                        throw new InvalidOperationException(
                            "Operation intent evidence must be non-null."))
                .OrderBy(
                    static intent =>
                        intent.IntentId,
                    StringComparer.Ordinal)
                .ThenBy(
                    static intent =>
                        intent.ProducedRecordSequence)
                .ToArray();

        if (intents
                .Select(
                    static intent =>
                        (
                            intent.IntentId,
                            intent.ProducedRecordSequence))
                .Distinct()
                .Count() !=
            intents.Length)
        {
            throw new InvalidOperationException(
                "Operation intent evidence must be unique by IntentId and produced record sequence.");
        }

        DesignExecutionEvidenceValidation
            .ValidateObservationState(
                evidenceAvailability,
                observationState,
                intents.Length);

        OperationId = operationId;
        EvidenceAvailability =
            evidenceAvailability;
        ObservationState =
            observationState;
        IntentEvidence =
            intents;
    }

    public string OperationId { get; }

    public DesignExecutionEvidenceAvailability EvidenceAvailability { get; }

    public DesignExecutionObservationState ObservationState { get; }

    public IReadOnlyList<DesignExecutionIntentEvidence> IntentEvidence { get; }
}

public sealed record DesignExecutionRuleFindingEvidence
{
    public DesignExecutionRuleFindingEvidence(
        string code,
        ulong? recordSequence,
        ulong? relatedRecordSequence,
        string messageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            code);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            messageKey);

        if (recordSequence == 0 ||
            relatedRecordSequence == 0)
        {
            throw new InvalidOperationException(
                "Finding record sequences must be positive when present.");
        }

        Code = code;
        RecordSequence =
            recordSequence;
        RelatedRecordSequence =
            relatedRecordSequence;
        MessageKey =
            messageKey;
    }

    public string Code { get; }

    public ulong? RecordSequence { get; }

    public ulong? RelatedRecordSequence { get; }

    public string MessageKey { get; }
}

public sealed record DesignExecutionAnalysisRuleEvidence
{
    public DesignExecutionAnalysisRuleEvidence(
        string ruleId,
        AnalysisRuleVerificationState verificationState,
        IReadOnlyList<DesignExecutionRuleFindingEvidence>? findings = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            ruleId);

        if (!Enum.IsDefined(
                verificationState))
        {
            throw new InvalidOperationException(
                "Analysis rule evidence contains an unsupported verification state.");
        }

        var normalizedFindings =
            (findings ?? [])
                .Select(
                    finding =>
                        finding ??
                        throw new InvalidOperationException(
                            "Analysis rule finding evidence must be non-null."))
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
                .ToArray();

        switch (verificationState)
        {
            case AnalysisRuleVerificationState.Pass:
            case AnalysisRuleVerificationState.NotEvaluated:
                if (normalizedFindings.Length != 0)
                {
                    throw new InvalidOperationException(
                        "Pass and NotEvaluated analysis rule evidence cannot carry failure findings.");
                }

                break;

            case AnalysisRuleVerificationState.Fail:
                if (normalizedFindings.Length == 0)
                {
                    throw new InvalidOperationException(
                        "Fail analysis rule evidence requires at least one existing M19 finding.");
                }

                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported analysis rule verification state.");
        }

        RuleId = ruleId;
        VerificationState =
            verificationState;
        Findings =
            normalizedFindings;
    }

    public string RuleId { get; }

    public AnalysisRuleVerificationState VerificationState { get; }

    public IReadOnlyList<DesignExecutionRuleFindingEvidence> Findings { get; }
}

public sealed class DesignExecutionEvidenceReport
{
    private DesignExecutionEvidenceReport(
        int reportContractVersion,
        string artifactFileDigest,
        string artifactVersion,
        string networkVersion,
        string logRootHash,
        DesignExecutionVerificationSummary verification,
        IReadOnlyList<DesignExecutionEntityEvidence> entityEvidence,
        IReadOnlyList<DesignExecutionOperationEvidence> operationEvidence,
        IReadOnlyList<DesignExecutionAnalysisRuleEvidence> analysisRuleEvidence)
    {
        ReportContractVersion =
            reportContractVersion;
        ArtifactFileDigest =
            artifactFileDigest;
        ArtifactVersion =
            artifactVersion;
        NetworkVersion =
            networkVersion;
        LogRootHash =
            logRootHash;
        Verification =
            verification;
        EntityEvidence =
            entityEvidence;
        OperationEvidence =
            operationEvidence;
        AnalysisRuleEvidence =
            analysisRuleEvidence;
    }

    public int ReportContractVersion { get; }

    public string ArtifactFileDigest { get; }

    public string ArtifactVersion { get; }

    public string NetworkVersion { get; }

    public string LogRootHash { get; }

    public DesignExecutionVerificationSummary Verification { get; }

    public IReadOnlyList<DesignExecutionEntityEvidence> EntityEvidence { get; }

    public IReadOnlyList<DesignExecutionOperationEvidence> OperationEvidence { get; }

    public IReadOnlyList<DesignExecutionAnalysisRuleEvidence> AnalysisRuleEvidence { get; }

    public static DesignExecutionEvidenceReport Create(
        string artifactFileDigest,
        string artifactVersion,
        string networkVersion,
        string logRootHash,
        DesignExecutionVerificationSummary verification,
        IEnumerable<DesignExecutionEntityEvidence>? entityEvidence = null,
        IEnumerable<DesignExecutionOperationEvidence>? operationEvidence = null,
        IEnumerable<DesignExecutionAnalysisRuleEvidence>? analysisRuleEvidence = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            artifactFileDigest);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            artifactVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            networkVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            logRootHash);
        ArgumentNullException.ThrowIfNull(
            verification);

        var entities =
            NormalizeEntities(
                entityEvidence ?? []);

        var operations =
            NormalizeOperations(
                operationEvidence ?? []);

        var rules =
            NormalizeRules(
                analysisRuleEvidence ?? []);

        ValidateRuleStates(
            verification,
            rules);

        return new DesignExecutionEvidenceReport(
            DesignExecutionEvidenceVersions
                .ReportContractVersion,
            artifactFileDigest,
            artifactVersion,
            networkVersion,
            logRootHash,
            verification,
            entities,
            operations,
            rules);
    }

    private static DesignExecutionEntityEvidence[] NormalizeEntities(
        IEnumerable<DesignExecutionEntityEvidence> entities)
    {
        var normalized =
            entities
                .Select(
                    entity =>
                        entity ??
                        throw new InvalidOperationException(
                            "Design-execution entity evidence must be non-null."))
                .OrderBy(
                    static entity =>
                        entity.Kind)
                .ThenBy(
                    static entity =>
                        entity.EntityId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static entity =>
                        (
                            entity.Kind,
                            entity.EntityId))
                .Distinct()
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Design-execution entity evidence identities must be unique by kind and ID.");
        }

        return normalized;
    }

    private static DesignExecutionOperationEvidence[] NormalizeOperations(
        IEnumerable<DesignExecutionOperationEvidence> operations)
    {
        var normalized =
            operations
                .Select(
                    operation =>
                        operation ??
                        throw new InvalidOperationException(
                            "Operation evidence must be non-null."))
                .OrderBy(
                    static operation =>
                        operation.OperationId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static operation =>
                        operation.OperationId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Operation evidence IDs must be unique.");
        }

        return normalized;
    }

    private static DesignExecutionAnalysisRuleEvidence[] NormalizeRules(
        IEnumerable<DesignExecutionAnalysisRuleEvidence> rules)
    {
        var normalized =
            rules
                .Select(
                    rule =>
                        rule ??
                        throw new InvalidOperationException(
                            "Analysis rule evidence must be non-null."))
                .OrderBy(
                    static rule =>
                        rule.RuleId,
                    StringComparer.Ordinal)
                .ToArray();

        if (normalized
                .Select(
                    static rule =>
                        rule.RuleId)
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            normalized.Length)
        {
            throw new InvalidOperationException(
                "Analysis rule evidence IDs must be unique.");
        }

        return normalized;
    }

    private static void ValidateRuleStates(
        DesignExecutionVerificationSummary verification,
        IReadOnlyList<DesignExecutionAnalysisRuleEvidence> rules)
    {
        if (verification.PatternStatus ==
            VerificationStatus.NotEvaluated)
        {
            if (rules.Any(
                    static rule =>
                        rule.VerificationState !=
                        AnalysisRuleVerificationState.NotEvaluated))
            {
                throw new InvalidOperationException(
                    "Pattern NotEvaluated requires every AnalysisRule evidence state to be NotEvaluated.");
            }

            return;
        }

        if (rules.Any(
                static rule =>
                    rule.VerificationState ==
                    AnalysisRuleVerificationState.NotEvaluated))
        {
            throw new InvalidOperationException(
                "Evaluated pattern verification cannot contain NotEvaluated AnalysisRule evidence.");
        }

        if (verification.PatternStatus ==
                VerificationStatus.Pass &&
            rules.Any(
                static rule =>
                    rule.VerificationState !=
                    AnalysisRuleVerificationState.Pass))
        {
            throw new InvalidOperationException(
                "Pattern Pass requires every AnalysisRule evidence state to be Pass.");
        }

        if (verification.PatternStatus ==
                VerificationStatus.Fail &&
            !rules.Any(
                static rule =>
                    rule.VerificationState ==
                    AnalysisRuleVerificationState.Fail))
        {
            throw new InvalidOperationException(
                "Pattern Fail requires at least one failed AnalysisRule evidence item.");
        }
    }
}

internal static class DesignExecutionEvidenceValidation
{
    internal static IReadOnlyList<ulong> NormalizeSequences(
        IReadOnlyList<ulong>? sequences)
    {
        var normalized =
            (sequences ?? [])
                .Select(
                    sequence =>
                        sequence == 0
                            ? throw new InvalidOperationException(
                                "Record sequences must be positive.")
                            : sequence)
                .Distinct()
                .OrderBy(
                    static sequence =>
                        sequence)
                .ToArray();

        return normalized;
    }

    internal static void ValidateObservationState(
        DesignExecutionEvidenceAvailability availability,
        DesignExecutionObservationState state,
        int directEvidenceCount)
    {
        switch (availability)
        {
            case DesignExecutionEvidenceAvailability.Complete:
                if (state ==
                    DesignExecutionObservationState.Undetermined)
                {
                    throw new InvalidOperationException(
                        "Complete evidence must resolve to Observed or NotObservedInEvidence.");
                }

                if (state ==
                        DesignExecutionObservationState.Observed &&
                    directEvidenceCount == 0)
                {
                    throw new InvalidOperationException(
                        "Observed requires at least one direct evidence record.");
                }

                if (state ==
                        DesignExecutionObservationState.NotObservedInEvidence &&
                    directEvidenceCount != 0)
                {
                    throw new InvalidOperationException(
                        "NotObservedInEvidence requires zero direct evidence records.");
                }

                break;

            case DesignExecutionEvidenceAvailability.Unavailable:
                if (state !=
                        DesignExecutionObservationState.Undetermined ||
                    directEvidenceCount != 0)
                {
                    throw new InvalidOperationException(
                        "Unavailable evidence requires Undetermined state with no direct evidence records.");
                }

                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported design-execution evidence availability.");
        }
    }
}
