using System.Text.Json.Serialization;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Compiler;
using Ganglion.Equipment;
using Ganglion.Deployment;
using Ganglion.Runtime;

namespace Ganglion.Hosting;

public enum RuntimeSessionState
{
    Active = 0,
    Faulted = 1,
    Stopped = 2,
}

public sealed record ValidatedEquipmentObservationMetadata(
    ObservationId ObservationId,
    SemanticInputBindingId BindingId,
    NeuronId TrueSourceNeuronId,
    NeuronId FalseSourceNeuronId,
    NeuronId UnknownQualitySourceNeuronId);

public sealed class ValidatedEquipmentMetadata
{
    internal ValidatedEquipmentMetadata(
        EquipmentDefinition definition,
        EquipmentDefinitionVersion definitionVersion,
        IEnumerable<ValidatedEquipmentObservationMetadata>
            observations)
    {
        Definition =
            definition ??
            throw new ArgumentNullException(
                nameof(definition));

        DefinitionVersion =
            definitionVersion;

        Observations =
            Array.AsReadOnly(
                observations
                    .OrderBy(
                        static item =>
                            item.ObservationId.Value,
                        StringComparer.Ordinal)
                    .ToArray());
    }

    public EquipmentDefinition Definition
    {
        get;
    }

    public EquipmentDefinitionVersion DefinitionVersion
    {
        get;
    }

    public IReadOnlyList<ValidatedEquipmentObservationMetadata>
        Observations
    {
        get;
    }
}

public sealed class ValidatedRuntimeArtifact
{
    internal ValidatedRuntimeArtifact(
        ArtifactFileDigest artifactFileDigest,
        string artifactVersion,
        int compiledArtifactSchemaVersion,
        NetworkDefinition network,
        IReadOnlyList<ActionBinding> actionBindings,
        EquipmentDefinition? equipmentDefinition,
        EquipmentDefinitionVersion? equipmentDefinitionVersion,
        EquipmentProjection? equipmentProjection,
        IReadOnlyList<ProcedureDefinition>? procedureDefinitions,
        DeploymentManifest? manifest)
    {
        ArtifactFileDigest = artifactFileDigest;
        ArtifactVersion = artifactVersion;
        CompiledArtifactSchemaVersion = compiledArtifactSchemaVersion;
        Network = network ?? throw new ArgumentNullException(nameof(network));
        ActionBindings = Array.AsReadOnly(
            actionBindings?.ToArray()
            ?? throw new ArgumentNullException(nameof(actionBindings)));
        EquipmentDefinition = equipmentDefinition;
        EquipmentDefinitionVersion = equipmentDefinitionVersion;
        EquipmentProjection = equipmentProjection;
        ProcedureDefinitions =
            procedureDefinitions is null
                ? null
                : Array.AsReadOnly(
                    procedureDefinitions
                        .OrderBy(
                            static item => item.Id.Value,
                            StringComparer.Ordinal)
                        .ToArray());

        if (equipmentDefinition is not null &&
            equipmentDefinitionVersion is not null &&
            equipmentProjection is not null)
        {
            EquipmentMetadata =
                new ValidatedEquipmentMetadata(
                    equipmentDefinition,
                    equipmentDefinitionVersion.Value,
                    equipmentProjection.Observations
                        .Select(
                            static item =>
                                new ValidatedEquipmentObservationMetadata(
                                    item.ObservationId,
                                    item.BindingId,
                                    item.TrueSourceNeuronId,
                                    item.FalseSourceNeuronId,
                                    item.UnknownQualitySourceNeuronId)));
        }

        Manifest = manifest;
    }

    public ArtifactFileDigest ArtifactFileDigest { get; }
    public string ArtifactVersion { get; }
    public int CompiledArtifactSchemaVersion { get; }
    public NetworkVersion NetworkVersion => Network.Version;
    public NetworkDefinition Network { get; }
    public IReadOnlyList<ActionBinding> ActionBindings { get; }
    public EquipmentDefinition? EquipmentDefinition { get; }
    public EquipmentDefinitionVersion? EquipmentDefinitionVersion { get; }
    public EquipmentProjection? EquipmentProjection { get; }
    public IReadOnlyList<ProcedureDefinition>? ProcedureDefinitions { get; }
    public ValidatedEquipmentMetadata? EquipmentMetadata { get; }
    public DeploymentManifest? Manifest { get; }
}

public sealed class RuntimeArtifactValidationException
    : InvalidOperationException
{
    public RuntimeArtifactValidationException(
        IReadOnlyList<DeploymentValidationFinding> findings)
        : base(BuildMessage(findings))
    {
        Findings = findings?.ToArray()
            ?? throw new ArgumentNullException(nameof(findings));
    }

    public IReadOnlyList<DeploymentValidationFinding> Findings { get; }

    private static string BuildMessage(
        IReadOnlyList<DeploymentValidationFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        return findings.Count == 0
            ? "Runtime artifact validation failed."
            : "Runtime artifact validation failed: " +
              string.Join(
                  "; ",
                  findings.Select(static finding =>
                      $"{finding.Code}: {finding.Message}"));
    }
}

public sealed record ProcedureInstanceSnapshot(
    ProcedureInstanceId InstanceId,
    ProcedureDefinitionId ProcedureId,
    ProcedureInstanceState State,
    int CurrentStepIndex,
    ConditionId? WaitingConditionId,
    long? WaitDeadlineLogicalNanoseconds,
    OperationInvocationId? LastOperationInvocationId,
    ProcedureResult? Result);

public sealed record ProcedureAdvanceResult(
    ProcedureInstanceSnapshot Instance,
    IReadOnlyList<OperationInvocationAdmission> NewOperationInvocations);

public sealed record OperationInvocationAdmission(
    OperationInvocationId InvocationId,
    OperationId OperationId,
    SemanticInput Input,
    Spike RootSpike);

public sealed record OperationInvocationCorrespondence(
    OperationInvocationId InvocationId,
    OperationId OperationId,
    EquipmentOperationProjection OperationProjection,
    Spike RootSpike,
    IReadOnlyList<Spike> GeneratedActionSpikes,
    IReadOnlyList<ActionIntent> ActionIntents);

public sealed record RuntimeSessionStep(
    RuntimeSessionState State,
    NcsTime CurrentTime,
    bool Advanced,
    IReadOnlyList<Spike> NewGeneratedSpikes,
    IReadOnlyList<ActionIntent> NewActionIntents,
    SemanticFault? Fault);

public sealed record ProcedureRuntimeCheckpoint(
    ProcedureInstanceId[] ActivatedInstanceIds,
    ProcedureInstanceSnapshot? ActiveInstance);

public sealed record RuntimeSessionCheckpoint(
    string RuntimeSessionContractVersion,
    ArtifactFileDigest ArtifactFileDigest,
    string ArtifactVersion,
    NetworkVersion NetworkVersion,
    int ProcessedGeneratedSpikeCount,
    RuntimeSnapshot RuntimeSnapshot,
    [property: JsonIgnore(
        Condition = JsonIgnoreCondition.WhenWritingNull)]
    ProcedureRuntimeCheckpoint? Procedure = null);
