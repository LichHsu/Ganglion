namespace Ganglion.Authoring;

public enum BooleanInputModeSyntax
{
    Edge = 0,
    Level = 1,
}

public readonly record struct SymbolReferenceSyntax(
    string? ModuleName,
    string Name,
    SourceSpan Span)
{
    public string DisplayName =>
        ModuleName is null ? Name : $"{ModuleName}::{Name}";
}

public abstract record DeclarationSyntax(string Name, SourceSpan Span);

public sealed record PulseInputDeclarationSyntax(
    string Name,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record BooleanInputDeclarationSyntax(
    string Name,
    BooleanInputModeSyntax Mode,
    string TrueTargetName,
    string FalseTargetName,
    string UnknownTargetName,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record AccumulatorNeuronDeclarationSyntax(
    string Name,
    string ThresholdText,
    string? RefractoryDurationText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record LeakyAccumulatorNeuronDeclarationSyntax(
    string Name,
    string ThresholdText,
    string LeakAmountText,
    string LeakIntervalText,
    string? RefractoryDurationText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record ConnectDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    SymbolReferenceSyntax Target,
    string WeightText,
    string DelayText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record TimeoutDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    string DurationText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record WatchdogDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    string TimeoutText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record DebounceDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    string QuietText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record LatchDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax SetSource,
    SymbolReferenceSyntax ResetSource,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record SequenceDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    string DelayText,
    IReadOnlyList<string> Steps,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record ActionDeclarationSyntax(
    string Name,
    SymbolReferenceSyntax Source,
    string IntentType,
    string Resource,
    string Payload,
    string? PriorityText,
    SourceSpan Span)
    : DeclarationSyntax(Name, Span);

public sealed record ModuleSyntax(
    string Name,
    IReadOnlyList<DeclarationSyntax> Declarations,
    SourceSpan Span);

public enum EquipmentObservationModeSyntax
{
    Edge = 0,
    Level = 1,
}

public abstract record EquipmentDeclarationSyntax(
    string Name,
    SourceSpan Span);

public sealed record EquipmentRoleDeclarationSyntax(
    string Name,
    SourceSpan Span)
    : EquipmentDeclarationSyntax(Name, Span);

public sealed record EquipmentObservationDeclarationSyntax(
    string Name,
    EquipmentObservationModeSyntax Mode,
    string RoleName,
    SourceSpan Span)
    : EquipmentDeclarationSyntax(Name, Span);

public sealed record EquipmentConditionDeclarationSyntax(
    string Name,
    string ObservationName,
    SourceSpan Span)
    : EquipmentDeclarationSyntax(Name, Span);

public sealed record EquipmentOperationDeclarationSyntax(
    string Name,
    string RoleName,
    string IntentType,
    string Resource,
    string Payload,
    string? PriorityText,
    SourceSpan Span)
    : EquipmentDeclarationSyntax(Name, Span);


public abstract record ProcedureStepSyntax(
    SourceSpan Span);

public sealed record ProcedureInvokeStepSyntax(
    string OperationName,
    SourceSpan Span)
    : ProcedureStepSyntax(Span);

public sealed record ProcedureAwaitStepSyntax(
    string ConditionName,
    SourceSpan Span)
    : ProcedureStepSyntax(Span);

public sealed record ProcedureAwaitWithinStepSyntax(
    string MaxLogicalNanosecondsText,
    string ConditionName,
    SourceSpan Span)
    : ProcedureStepSyntax(Span);

public sealed record ProcedureCompleteStepSyntax(
    SourceSpan Span)
    : ProcedureStepSyntax(Span);

public sealed record ProcedureFailStepSyntax(
    string Reason,
    SourceSpan Span)
    : ProcedureStepSyntax(Span);

public sealed record EquipmentProcedureDeclarationSyntax(
    string Name,
    IReadOnlyList<ProcedureStepSyntax> Steps,
    SourceSpan Span)
    : EquipmentDeclarationSyntax(Name, Span);

public sealed record EquipmentSyntax(
    string Name,
    IReadOnlyList<EquipmentDeclarationSyntax> Declarations,
    SourceSpan Span);

public sealed record CompilationUnitSyntax(
    int LanguageVersion,
    ModuleSyntax? Module,
    EquipmentSyntax? Equipment,
    IReadOnlyList<AuthoringDiagnostic> Diagnostics);
