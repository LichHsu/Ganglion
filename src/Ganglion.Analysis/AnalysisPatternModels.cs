using Ganglion.LogSchema;

namespace Ganglion.Analysis;

public static class AnalysisPatternVersions
{
    public const int SourceVersion = 1;
    public const int ArtifactSchemaVersion = 1;
}

public enum AnalysisRuleKind
{
    Forbid = 0,
    RequireCount = 1,
    Before = 2,
    EventuallyAfter = 3,
    MaxOpen = 4,
}

public sealed record AnalysisMatch(
    ExecutionLogRecordType RecordType,
    IReadOnlyDictionary<string, string> Attributes);

public sealed record AnalysisRule(
    string Id,
    AnalysisRuleKind Kind,
    AnalysisMatch? Match = null,
    AnalysisMatch? Prerequisite = null,
    AnalysisMatch? Target = null,
    AnalysisMatch? Trigger = null,
    AnalysisMatch? Begin = null,
    AnalysisMatch? End = null,
    IReadOnlyList<string>? CorrelateBy = null,
    int? Minimum = null,
    int? MaximumCount = null,
    long? MaxLogicalNanoseconds = null,
    int? MaximumOpen = null);

public sealed record AnalysisPatternArtifact(
    int SchemaVersion,
    int SourceVersion,
    string ProfileId,
    string TargetArtifactFileDigest,
    string TargetArtifactVersion,
    string TargetNetworkVersion,
    string EmbeddedArtifactEncoding,
    string EmbeddedArtifact,
    IReadOnlyList<AnalysisRule> Rules,
    string PatternArtifactVersion);

public sealed record AnalysisPatternDiagnostic(
    string Code,
    string Message);

public sealed record AnalysisPatternCompilationResult(
    IReadOnlyList<AnalysisPatternDiagnostic> Diagnostics,
    AnalysisPatternArtifact? Artifact)
{
    public bool Success =>
        Artifact is not null &&
        Diagnostics.Count == 0;
}

public static class AnalysisPatternDiagnosticCodes
{
    public const string InvalidSource = "GNG7001";
    public const string InvalidTargetArtifact = "GNG7002";
    public const string InvalidRule = "GNG7003";
}
