namespace Ganglion.Authoring;

public sealed record GanglionProjectSyntax(
    int ProjectFormatVersion,
    string EquipmentAuthoringSource,
    EquipmentSyntax? Equipment,
    ProjectDeploymentSyntax? Deployment,
    ProjectAnalysisSyntax? Analysis,
    IReadOnlyList<AuthoringDiagnostic> Diagnostics);

public sealed record ProjectDeploymentSyntax(
    string VendorAdapterId,
    IReadOnlyList<ProjectObservationBindingSyntax> Observations,
    ProjectSafetySyntax? Safety,
    ProjectLocalHostSyntax? Local,
    SourceSpan Span);

public sealed record ProjectObservationBindingSyntax(
    string ObservationName,
    string SignalId,
    bool InitialValue,
    string InitialQuality,
    ulong? InitialCorrelationSequence,
    SourceSpan Span);

public sealed record ProjectSafetySyntax(
    string PolicyVersion,
    IReadOnlyList<string> RequiredTrueFacts,
    ProjectSafetyContextSyntax? Context,
    SourceSpan Span);

public sealed record ProjectSafetyContextSyntax(
    string ContextVersion,
    long ObservedAtNanoseconds,
    long ValidUntilNanoseconds,
    string OperatingMode,
    IReadOnlyDictionary<string, bool> Facts,
    SourceSpan Span);

public sealed record ProjectLocalHostSyntax(
    ulong ConnectionGeneration,
    long InitialLogicalTimeNanoseconds,
    int MaxTimestampStepsPerRun,
    string ControlPipeName,
    SourceSpan Span);

public sealed record ProjectAnalysisSyntax(
    int SourceVersion,
    string ProfileId,
    IReadOnlyList<ProjectAnalysisRuleSyntax> Rules,
    SourceSpan Span);

public sealed record ProjectAnalysisRuleSyntax(
    string Id,
    string Kind,
    ProjectAnalysisMatchSyntax? Match,
    ProjectAnalysisMatchSyntax? Prerequisite,
    ProjectAnalysisMatchSyntax? Target,
    ProjectAnalysisMatchSyntax? Trigger,
    ProjectAnalysisMatchSyntax? Begin,
    ProjectAnalysisMatchSyntax? End,
    IReadOnlyList<string>? CorrelateBy,
    int? Minimum,
    int? MaximumCount,
    long? MaxLogicalNanoseconds,
    int? MaximumOpen,
    SourceSpan Span);

public sealed record ProjectAnalysisMatchSyntax(
    string RecordType,
    IReadOnlyDictionary<string, string> Attributes,
    SourceSpan Span);
