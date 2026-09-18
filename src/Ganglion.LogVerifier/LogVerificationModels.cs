namespace Ganglion.LogVerifier;

public static class LogVerifierContract
{
    public const string Version = "1";
}

public enum VerificationCategory
{
    Integrity = 0,
    Generic = 1,
    Pattern = 2,
}

public enum VerificationStatus
{
    Pass = 0,
    Fail = 1,
    NotEvaluated = 2,
}

public sealed record LogVerificationFinding(
    VerificationCategory Category,
    string RuleId,
    string Code,
    ulong? RecordSequence = null,
    ulong? RelatedRecordSequence = null,
    string MessageKey = "");

public sealed record LogVerificationResult(
    bool IsValid,
    string? LogRootHash,
    string PatternArtifactVersion,
    string TargetArtifactFileDigest,
    VerificationStatus IntegrityStatus,
    VerificationStatus GenericStatus,
    VerificationStatus PatternStatus,
    IReadOnlyList<LogVerificationFinding> Findings);

public static class LogVerificationCodes
{
    public const string InvalidUtf8 = "GNG8001";
    public const string NonCanonicalLog = "GNG8002";
    public const string InvalidHashChain = "GNG8003";
    public const string MissingSessionStart = "GNG8101";
    public const string InvalidActivation = "GNG8102";
    public const string TargetArtifactMismatch = "GNG8103";
    public const string DuplicateIntent = "GNG8104";
    public const string UnknownIntentReference = "GNG8105";
    public const string DispatchWithoutSelection = "GNG8106";
    public const string DispatchWithoutSafety = "GNG8107";
    public const string ConflictingExecutionIdentity = "GNG8108";
    public const string InvalidOutcomeEvidence = "GNG8109";
    public const string InvalidLifecycle = "GNG8110";
    public const string InvalidFeedbackOrder = "GNG8111";
    public const string InvalidSessionStop = "GNG8112";
    public const string DispatchAfterFault = "GNG8113";
    public const string UnknownActionBinding = "GNG8114";
    public const string PatternForbid = "GNG8201";
    public const string PatternCount = "GNG8202";
    public const string PatternBefore = "GNG8203";
    public const string PatternEventually = "GNG8204";
    public const string PatternMaxOpen = "GNG8205";
}
