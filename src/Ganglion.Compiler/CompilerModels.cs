using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

public static class CompilerDiagnosticCodes
{
    public const string DuplicateSymbol = "GNG2001";
    public const string UnknownSymbol = "GNG2002";
    public const string InvalidQualifiedReference = "GNG2003";
    public const string InvalidThreshold = "GNG3001";
    public const string InvalidDuration = "GNG3002";
    public const string InvalidWeight = "GNG3003";
    public const string SequenceHasNoSteps = "GNG3004";
    public const string InvalidActionDefinition = "GNG3005";
    public const string InvalidBooleanInputDefinition = "GNG3006";
    public const string InvalidLeakDefinition = "GNG3007";
    public const string NetworkValidationFailed = "GNG4001";
    public const string UnsupportedRuntimeSemanticVersion = "GNG4002";
    public const string UnsupportedStandardLibraryVersion = "GNG4003";
    public const string PotentialZeroDelayCycle = "GNG5001";
    public const string UnreachableNeuron = "GNG5002";
    public const string UnreachableActionSource = "GNG5003";
    public const string DuplicateEquipmentDefinition = "GNG6001";
    public const string DuplicateEquipmentSubject = "GNG6002";
    public const string UnknownEquipmentRole = "GNG6003";
    public const string UnknownEquipmentObservation = "GNG6004";
    public const string InvalidEquipmentOperation = "GNG6005";
    public const string DuplicateProcedureDefinition = "GNG6006";
    public const string UnknownProcedureOperation = "GNG6007";
    public const string UnknownProcedureCondition = "GNG6008";
    public const string InvalidProcedureDefinition = "GNG6009";
}

public enum VerificationMode
{
    Advisory = 0,
    Strict = 1,
}

public sealed record CompilerOptions(
    string RuntimeSemanticVersion = "0.4",
    string StandardLibraryVersion = "1",
    VerificationMode VerificationMode = VerificationMode.Advisory);

public sealed class GanglionCompilation
{
    public GanglionCompilation(
        IEnumerable<SourceText> sources,
        CompilerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(sources);
        Sources = sources.ToArray();
        Options = options ?? new CompilerOptions();
    }

    public IReadOnlyList<SourceText> Sources { get; }
    public CompilerOptions Options { get; }
}

public sealed record EquipmentRoleProjection(
    EquipmentRoleId RoleId,
    IReadOnlyList<EquipmentSubjectRef> OwnedSubjects);

public sealed record EquipmentObservationProjection(
    ObservationId ObservationId,
    SemanticInputBindingId BindingId,
    NeuronId TrueSourceNeuronId,
    NeuronId FalseSourceNeuronId,
    NeuronId UnknownQualitySourceNeuronId);

public sealed record EquipmentConditionProjection(
    ConditionId ConditionId,
    ObservationId SourceObservationId,
    NeuronId PositiveEvidenceNeuronId,
    NeuronId NegativeEvidenceNeuronId,
    NeuronId UnknownEvidenceNeuronId);

public sealed record EquipmentOperationProjection(
    OperationId OperationId,
    SemanticInputBindingId InvocationBindingId,
    NeuronId InvocationSourceNeuronId,
    NeuronId ActionSourceNeuronId,
    IReadOnlyList<ActionBindingId> ActionBindingIds);

public sealed record ProcedureStepProjection(
    int StepIndex,
    ProcedureStepKind Kind,
    OperationId? OperationId = null,
    SemanticInputBindingId? OperationInvocationBindingId = null,
    ConditionId? ConditionId = null,
    NeuronId? PositiveEvidenceNeuronId = null,
    NeuronId? NegativeEvidenceNeuronId = null,
    NeuronId? UnknownEvidenceNeuronId = null,
    long? MaxLogicalNanoseconds = null);

public sealed record ProcedureProjection(
    ProcedureDefinitionId ProcedureId,
    IReadOnlyList<ProcedureStepProjection> Steps);

public sealed record EquipmentProjection(
    IReadOnlyList<EquipmentRoleProjection> Roles,
    IReadOnlyList<EquipmentObservationProjection> Observations,
    IReadOnlyList<EquipmentConditionProjection> Conditions,
    IReadOnlyList<EquipmentOperationProjection> Operations,
    IReadOnlyList<ProcedureProjection>? Procedures = null);

public sealed record EquipmentExecutableCompilationResult(
    IReadOnlyList<AuthoringDiagnostic> Diagnostics,
    EquipmentDefinition? Definition,
    EquipmentDefinitionVersion? DefinitionVersion,
    NetworkDefinition? Network,
    IReadOnlyList<BooleanSensoryBinding> SensoryBindings,
    IReadOnlyList<ActionBinding> ActionBindings,
    EquipmentProjection? Projection,
    IReadOnlyList<ProcedureDefinition>? Procedures = null)
{
    public bool Success =>
        Definition is not null &&
        DefinitionVersion is not null &&
        Network is not null &&
        Projection is not null &&
        Diagnostics.All(static diagnostic =>
            diagnostic.Severity != DiagnosticSeverity.Error);
}

public readonly record struct ArtifactVersion(string Value)
{
    public override string ToString() => Value;
}

public enum SourceSymbolKind
{
    ExternalPulseInput = 0,
    BooleanInput = 1,
    BooleanSourceNeuron = 2,
    AccumulatorNeuron = 3,
    Connection = 4,
    TemporalCircuitOutput = 5,
    LatchOutput = 6,
    Sequence = 7,
    SequenceStep = 8,
    Action = 9,
    LeakyAccumulatorNeuron = 10,
}

public enum GeneratedDefinitionKind
{
    Neuron = 0,
    Synapse = 1,
    SensoryBinding = 2,
    ActionBinding = 3,
}

public sealed record SymbolMapEntry(
    string SourceSymbol,
    SourceSymbolKind SourceKind,
    string SourcePath,
    SourceSpan SourceSpan,
    GeneratedDefinitionKind GeneratedKind,
    string GeneratedId,
    string Role);

public sealed record CompiledGanglionArtifact(
    string AuthoringLanguageVersion,
    string CompilerVersion,
    string StandardLibraryVersion,
    string RuntimeSemanticVersion,
    ArtifactVersion ArtifactVersion,
    NetworkDefinition Network,
    IReadOnlyList<BooleanSensoryBinding> SensoryBindings,
    IReadOnlyList<ActionBinding> ActionBindings,
    IReadOnlyList<SymbolMapEntry> SymbolMap,
    int SchemaVersion = 2,
    EquipmentDefinition? EquipmentDefinition = null,
    EquipmentDefinitionVersion? EquipmentDefinitionVersion = null,
    EquipmentProjection? EquipmentProjection = null,
    IReadOnlyList<ProcedureDefinition>? ProcedureDefinitions = null);

public sealed record CompilationResult(
    IReadOnlyList<AuthoringDiagnostic> Diagnostics,
    CompiledGanglionArtifact? Artifact,
    NetworkVerificationReport? VerificationReport = null,
    NetworkVersion? NetworkVersion = null)
{
    public bool Success =>
        Artifact is not null &&
        Diagnostics.All(static diagnostic =>
            diagnostic.Severity != DiagnosticSeverity.Error);
}
