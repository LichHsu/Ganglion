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

public sealed record RuntimeSessionCheckpoint(
    string RuntimeSessionContractVersion,
    ArtifactFileDigest ArtifactFileDigest,
    string ArtifactVersion,
    NetworkVersion NetworkVersion,
    int ProcessedGeneratedSpikeCount,
    RuntimeSnapshot RuntimeSnapshot);
