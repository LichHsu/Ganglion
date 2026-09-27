using System.Globalization;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

public static partial class CanonicalArtifactSerializer
{
    public const int SchemaVersion = 2;
    public const int EquipmentSchemaVersion = 3;
    public const int ProcedureSchemaVersion = 4;

    public static string Serialize(CompiledGanglionArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);

        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            writer.WriteStartObject();
            ValidateSchemaContract(artifact);
            writer.WriteNumber("schemaVersion", artifact.SchemaVersion);
            writer.WriteString("authoringLanguageVersion", artifact.AuthoringLanguageVersion);
            writer.WriteString("compilerVersion", artifact.CompilerVersion);
            writer.WriteString("standardLibraryVersion", artifact.StandardLibraryVersion);
            writer.WriteString("runtimeSemanticVersion", artifact.RuntimeSemanticVersion);
            writer.WriteString("artifactVersion", artifact.ArtifactVersion.Value);
            writer.WriteString("networkVersion", artifact.Network.Version.Value);

            if (artifact.SchemaVersion is
                (EquipmentSchemaVersion or ProcedureSchemaVersion))
            {
                writer.WriteString(
                    "equipmentDefinitionVersion",
                    artifact.EquipmentDefinitionVersion!.Value.Value);
                CanonicalHashing.WriteEquipmentDefinition(
                    writer,
                    artifact.EquipmentDefinition!);
                CanonicalHashing.WriteEquipmentProjection(
                    writer,
                    artifact.EquipmentProjection!);

                if (artifact.SchemaVersion ==
                    ProcedureSchemaVersion)
                {
                    CanonicalHashing.WriteProcedureDefinitions(
                        writer,
                        artifact.ProcedureDefinitions!);
                }
            }

            CanonicalHashing.WriteNetworkContent(
                writer,
                artifact.Network.Neurons,
                artifact.Network.Synapses);
            CanonicalHashing.WriteSensoryBindings(
                writer,
                artifact.SensoryBindings);
            CanonicalHashing.WriteActionBindings(
                writer,
                artifact.ActionBindings);

            writer.WritePropertyName("symbolMap");
            writer.WriteStartArray();

            foreach (var entry in artifact.SymbolMap
                         .OrderBy(static entry => entry.SourceSymbol, StringComparer.Ordinal)
                         .ThenBy(static entry => entry.GeneratedId, StringComparer.Ordinal)
                         .ThenBy(static entry => entry.Role, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("sourceSymbol", entry.SourceSymbol);
                writer.WriteString("sourceKind", entry.SourceKind.ToString());
                writer.WriteString("sourcePath", entry.SourcePath);
                writer.WriteNumber("sourceStart", entry.SourceSpan.Start);
                writer.WriteNumber("sourceLength", entry.SourceSpan.Length);
                writer.WriteString("generatedKind", entry.GeneratedKind.ToString());
                writer.WriteString("generatedId", entry.GeneratedId);
                writer.WriteString("role", entry.Role);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public static CompiledGanglionArtifact Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var schemaVersion =
            root.GetProperty("schemaVersion").GetInt32();

        if (schemaVersion is not
            (SchemaVersion or EquipmentSchemaVersion or ProcedureSchemaVersion))
        {
            throw new InvalidOperationException(
                "Unsupported compiled artifact schema version.");
        }

        var authoringLanguageVersion = RequiredString(root, "authoringLanguageVersion");
        var compilerVersion = RequiredString(root, "compilerVersion");
        var standardLibraryVersion = RequiredString(root, "standardLibraryVersion");
        var runtimeSemanticVersion = RequiredString(root, "runtimeSemanticVersion");
        var artifactVersion = new ArtifactVersion(RequiredString(root, "artifactVersion"));
        var networkVersion = new NetworkVersion(RequiredString(root, "networkVersion"));

        var neurons = root.GetProperty("neurons")
            .EnumerateArray()
            .Select(ReadNeuron)
            .ToArray();

        var synapses = root.GetProperty("synapses")
            .EnumerateArray()
            .Select(ReadSynapse)
            .ToArray();

        var network = new NetworkDefinition(networkVersion, neurons, synapses);

        var sensoryBindings = root.GetProperty("sensoryBindings")
            .EnumerateArray()
            .Select(ReadSensoryBinding)
            .ToArray();

        var actionBindings = root.GetProperty("actionBindings")
            .EnumerateArray()
            .Select(ReadActionBinding)
            .ToArray();

        var symbolMap = root.GetProperty("symbolMap")
            .EnumerateArray()
            .Select(ReadSymbolMapEntry)
            .ToArray();

        EquipmentDefinition? equipmentDefinition = null;
        EquipmentDefinitionVersion? equipmentDefinitionVersion = null;
        EquipmentProjection? equipmentProjection = null;
        IReadOnlyList<ProcedureDefinition>? procedureDefinitions = null;

        if (schemaVersion is
            (EquipmentSchemaVersion or ProcedureSchemaVersion))
        {
            equipmentDefinition =
                ReadEquipmentDefinition(
                    root.GetProperty("equipmentDefinition"));
            equipmentDefinitionVersion =
                new EquipmentDefinitionVersion(
                    RequiredString(
                        root,
                        "equipmentDefinitionVersion"));
            equipmentProjection =
                ReadEquipmentProjection(
                    root.GetProperty("equipmentProjection"));

            if (schemaVersion ==
                ProcedureSchemaVersion)
            {
                procedureDefinitions =
                    ReadProcedureDefinitions(
                        root.GetProperty(
                            "procedureDefinitions"));
            }

            var computedDefinitionVersion =
                schemaVersion ==
                    ProcedureSchemaVersion
                    ? CanonicalHashing
                        .ComputeProcedureEquipmentDefinitionVersion(
                            equipmentDefinition,
                            procedureDefinitions!)
                    : CanonicalHashing
                        .ComputeEquipmentDefinitionVersion(
                            equipmentDefinition);

            if (computedDefinitionVersion !=
                equipmentDefinitionVersion.Value)
            {
                throw new InvalidOperationException(
                    "Compiled artifact Equipment definition hash does not match its content.");
            }
        }

        var computedNetworkVersion = CanonicalHashing.ComputeNetworkVersion(
            neurons,
            synapses,
            runtimeSemanticVersion);

        if (computedNetworkVersion != networkVersion)
        {
            throw new InvalidOperationException(
                "Compiled artifact network hash does not match its content.");
        }

        var computedArtifactVersion =
            schemaVersion switch
            {
                ProcedureSchemaVersion =>
                    CanonicalHashing
                        .ComputeProcedureEquipmentArtifactVersion(
                            authoringLanguageVersion,
                            compilerVersion,
                            standardLibraryVersion,
                            runtimeSemanticVersion,
                            equipmentDefinitionVersion!.Value,
                            equipmentDefinition!,
                            equipmentProjection!,
                            procedureDefinitions!,
                            network,
                            sensoryBindings,
                            actionBindings),

                EquipmentSchemaVersion =>
                    CanonicalHashing.ComputeEquipmentArtifactVersion(
                        authoringLanguageVersion,
                        compilerVersion,
                        standardLibraryVersion,
                        runtimeSemanticVersion,
                        equipmentDefinitionVersion!.Value,
                        equipmentDefinition!,
                        equipmentProjection!,
                        network,
                        sensoryBindings,
                        actionBindings),

                _ =>
                    CanonicalHashing.ComputeArtifactVersion(
                        authoringLanguageVersion,
                        compilerVersion,
                        standardLibraryVersion,
                        runtimeSemanticVersion,
                        network,
                        sensoryBindings,
                        actionBindings),
            };

        if (computedArtifactVersion != artifactVersion)
        {
            throw new InvalidOperationException(
                "Compiled artifact hash does not match its content.");
        }

        var artifact =
            new CompiledGanglionArtifact(
                authoringLanguageVersion,
                compilerVersion,
                standardLibraryVersion,
                runtimeSemanticVersion,
                artifactVersion,
                network,
                sensoryBindings,
                actionBindings,
                symbolMap,
                schemaVersion,
                equipmentDefinition,
                equipmentDefinitionVersion,
                equipmentProjection,
                procedureDefinitions);

        ValidateSchemaContract(
            artifact);

        return artifact;
    }

    private static NeuronDefinition ReadNeuron(JsonElement element)
    {
        var id = new NeuronId(RequiredString(element, "id"));
        var kind = Enum.Parse<NeuronKind>(RequiredString(element, "kind"), false);
        var threshold = decimal.Parse(
            RequiredString(element, "threshold"),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);
        var refractory = new NcsTime(element.GetProperty("refractoryNs").GetInt64());
        var resetPolicy = Enum.Parse<ResetPolicy>(
            RequiredString(element, "resetPolicy"),
            false);
        var temporalDuration =
            new NcsTime(element.GetProperty("temporalDurationNs").GetInt64());
        var leakAmount = decimal.Parse(
            RequiredString(element, "leakAmount"),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);
        var leakInterval =
            new NcsTime(element.GetProperty("leakIntervalNs").GetInt64());

        return new NeuronDefinition(
            id,
            threshold,
            refractory,
            resetPolicy,
            kind,
            temporalDuration,
            leakAmount,
            leakInterval);
    }

    private static SynapseDefinition ReadSynapse(JsonElement element) =>
        new(
            new SynapseId(RequiredString(element, "id")),
            new NeuronId(RequiredString(element, "source")),
            new NeuronId(RequiredString(element, "target")),
            decimal.Parse(
                RequiredString(element, "weight"),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture),
            new NcsTime(element.GetProperty("delayNs").GetInt64()),
            element.GetProperty("enabled").GetBoolean());

    private static BooleanSensoryBinding ReadSensoryBinding(JsonElement element) =>
        new(
            new SemanticInputBindingId(RequiredString(element, "id")),
            Enum.Parse<SensoryBindingMode>(RequiredString(element, "mode"), false),
            new NeuronId(RequiredString(element, "trueSource")),
            new NeuronId(RequiredString(element, "falseSource")),
            new NeuronId(RequiredString(element, "unknownSource")),
            decimal.Parse(
                RequiredString(element, "strength"),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture));

    private static ActionBinding ReadActionBinding(JsonElement element) =>
        new(
            new ActionBindingId(RequiredString(element, "id")),
            new NeuronId(RequiredString(element, "source")),
            RequiredString(element, "intentType"),
            new ResourceId(RequiredString(element, "resource")),
            RequiredString(element, "payload"),
            element.GetProperty("priority").GetInt32());

    private static SymbolMapEntry ReadSymbolMapEntry(JsonElement element) =>
        new(
            RequiredString(element, "sourceSymbol"),
            Enum.Parse<SourceSymbolKind>(
                RequiredString(element, "sourceKind"),
                false),
            RequiredString(element, "sourcePath"),
            new SourceSpan(
                element.GetProperty("sourceStart").GetInt32(),
                element.GetProperty("sourceLength").GetInt32()),
            Enum.Parse<GeneratedDefinitionKind>(
                RequiredString(element, "generatedKind"),
                false),
            RequiredString(element, "generatedId"),
            RequiredString(element, "role"));

    private static string RequiredString(
        JsonElement element,
        string propertyName) =>
        element.GetProperty(propertyName).GetString()
        ?? throw new InvalidOperationException(
            $"Missing string property '{propertyName}'.");
}
