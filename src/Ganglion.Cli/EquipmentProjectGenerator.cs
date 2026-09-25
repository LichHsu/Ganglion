using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Deployment;
using Ganglion.Equipment;

namespace Ganglion.Cli;

public sealed record GeneratedEquipmentProjectFile(
    string FileName,
    string Content);

public sealed record GeneratedEquipmentProject(
    string EquipmentName,
    CompiledGanglionArtifact Artifact,
    IReadOnlyList<GeneratedEquipmentProjectFile> Files);

public static class EquipmentProjectGenerator
{
    public const int LocalHostSchemaVersion = 1;
    public const int OperatorUiSchemaVersion = 1;

    public static GeneratedEquipmentProject Generate(
        EquipmentPilotSeedDocument seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        EquipmentPilotSeedSerializer.Validate(seed);

        var source =
            GenerateAuthoringSource(seed);

        var sourceFileName =
            $"{seed.Equipment.Name}.ganglion";

        var compilation =
            GanglionCompiler.CompileByAuthoringVersion(
                new GanglionCompilation(
                    [
                        new SourceText(
                            sourceFileName,
                            source),
                    ]));

        if (!compilation.Success ||
            compilation.Artifact is not { } artifact)
        {
            var diagnostics =
                string.Join(
                    "; ",
                    compilation.Diagnostics
                        .Select(
                            static item =>
                                $"{item.Code}: {item.Message}"));

            throw new InvalidDataException(
                $"Generated Authoring v2 source did not compile: {diagnostics}");
        }

        if (artifact.SchemaVersion !=
                CanonicalArtifactSerializer
                    .EquipmentSchemaVersion ||
            artifact.EquipmentDefinition is null ||
            artifact.EquipmentDefinitionVersion is null ||
            artifact.EquipmentProjection is null)
        {
            throw new InvalidDataException(
                "Generated project did not produce a schema-3 Equipment artifact.");
        }

        ValidateCompiledEquipment(
            seed,
            artifact);

        var artifactContent =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                artifactContent);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        if (!inspection.IsValid)
        {
            throw new InvalidDataException(
                "Generated Equipment artifact failed deployment validation.");
        }

        var manifest =
            DeploymentArtifactInspector.CreateManifest(
                inspection);

        var manifestContent =
            DeploymentManifestSerializer.Serialize(
                manifest);

        var localHostContent =
            GenerateLocalHostConfiguration(
                seed,
                artifact);

        var analysisContent =
            GenerateAnalysisSource(
                seed.Analysis);

        var operatorUiContent =
            GenerateOperatorUiDescriptor(
                artifact);

        var equipmentName =
            seed.Equipment.Name;

        return new GeneratedEquipmentProject(
            equipmentName,
            artifact,
            [
                new GeneratedEquipmentProjectFile(
                    sourceFileName,
                    source),
                new GeneratedEquipmentProjectFile(
                    $"{equipmentName}.gngc",
                    artifactContent),
                new GeneratedEquipmentProjectFile(
                    $"{equipmentName}.gngm",
                    manifestContent),
                new GeneratedEquipmentProjectFile(
                    "local-host.json",
                    localHostContent),
                new GeneratedEquipmentProjectFile(
                    $"{equipmentName}.gnga",
                    analysisContent),
                new GeneratedEquipmentProjectFile(
                    "operator-ui.json",
                    operatorUiContent),
            ]);
    }

    private static string GenerateAuthoringSource(
        EquipmentPilotSeedDocument seed)
    {
        var equipment =
            seed.Equipment;

        var builder =
            new StringBuilder();

        builder.AppendLine(
            "ganglion 2;");
        builder.Append(
            "equipment ");
        builder.Append(
            equipment.Name);
        builder.AppendLine(
            " {");

        foreach (var role in
                 equipment.Roles
                     .OrderBy(
                         static item =>
                             item.Id,
                         StringComparer.Ordinal))
        {
            builder.Append(
                "    role ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    role.Id));
            builder.AppendLine(
                ";");
        }

        foreach (var observation in
                 equipment.Observations
                     .OrderBy(
                         static item =>
                             item.Id,
                         StringComparer.Ordinal))
        {
            builder.Append(
                "    observation ");
            builder.Append(
                observation.Mode);
            builder.Append(' ');
            builder.Append(
                LocalId(
                    equipment.Name,
                    observation.Id));
            builder.Append(
                " on ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    observation.RoleId));
            builder.AppendLine(
                ";");
        }

        foreach (var condition in
                 equipment.Conditions
                     .OrderBy(
                         static item =>
                             item.Id,
                         StringComparer.Ordinal))
        {
            builder.Append(
                "    condition ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    condition.Id));
            builder.Append(
                " from ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    condition.SourceObservationId));
            builder.AppendLine(
                ";");
        }

        foreach (var operation in
                 equipment.Operations
                     .OrderBy(
                         static item =>
                             item.Id,
                         StringComparer.Ordinal))
        {
            builder.Append(
                "    operation ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    operation.Id));
            builder.Append(
                " on ");
            builder.Append(
                LocalId(
                    equipment.Name,
                    operation.RoleId));
            builder.AppendLine();
            builder.Append(
                "        intent ");
            builder.Append(
                JsonSerializer.Serialize(
                    operation.IntentType));
            builder.AppendLine();
            builder.Append(
                "        resource ");
            builder.Append(
                JsonSerializer.Serialize(
                    operation.Resource));
            builder.AppendLine();
            builder.Append(
                "        payload ");
            builder.Append(
                JsonSerializer.Serialize(
                    operation.Payload));
            builder.AppendLine();
            builder.Append(
                "        priority ");
            builder.Append(
                operation.Priority.ToString(
                    System.Globalization
                        .CultureInfo.InvariantCulture));
            builder.AppendLine(
                ";");
        }

        builder.AppendLine(
            "}");

        return builder
            .ToString()
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal);
    }

    private static void ValidateCompiledEquipment(
        EquipmentPilotSeedDocument seed,
        CompiledGanglionArtifact artifact)
    {
        var definition =
            artifact.EquipmentDefinition!;

        if (!string.Equals(
                definition.Name,
                seed.Equipment.Name,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Compiled Equipment name does not match the seed.");
        }

        RequireSameIds(
            seed.Equipment.Roles
                .Select(
                    static item => item.Id),
            definition.Roles
                .Select(
                    static item => item.Id.Value),
            "roles");

        RequireSameIds(
            seed.Equipment.Observations
                .Select(
                    static item => item.Id),
            definition.Observations
                .Select(
                    static item => item.Id.Value),
            "observations");

        RequireSameIds(
            seed.Equipment.Conditions
                .Select(
                    static item => item.Id),
            definition.Conditions
                .Select(
                    static item => item.Id.Value),
            "conditions");

        RequireSameIds(
            seed.Equipment.Operations
                .Select(
                    static item => item.Id),
            definition.Operations
                .Select(
                    static item => item.Id.Value),
            "operations");
    }

    private static void RequireSameIds(
        IEnumerable<string> expected,
        IEnumerable<string> actual,
        string subjectKind)
    {
        var expectedIds =
            expected
                .OrderBy(
                    static item => item,
                    StringComparer.Ordinal)
                .ToArray();

        var actualIds =
            actual
                .OrderBy(
                    static item => item,
                    StringComparer.Ordinal)
                .ToArray();

        if (!expectedIds.SequenceEqual(
                actualIds,
                StringComparer.Ordinal))
        {
            throw new InvalidDataException(
                $"Compiled Equipment {subjectKind} do not match the seed.");
        }
    }

    private static string GenerateLocalHostConfiguration(
        EquipmentPilotSeedDocument seed,
        CompiledGanglionArtifact artifact)
    {
        var projection =
            artifact.EquipmentProjection!;

        var observationProjectionById =
            projection.Observations
                .ToDictionary(
                    static item =>
                        item.ObservationId.Value,
                    StringComparer.Ordinal);

        var sensoryBindingById =
            artifact.SensoryBindings
                .ToDictionary(
                    static item =>
                        item.Id.Value,
                    StringComparer.Ordinal);

        return WriteJson(
            writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "schemaVersion",
                    LocalHostSchemaVersion);
                writer.WriteString(
                    "artifactPath",
                    $"{seed.Equipment.Name}.gngc");
                writer.WriteString(
                    "manifestPath",
                    $"{seed.Equipment.Name}.gngm");
                writer.WriteString(
                    "checkpointPath",
                    $"{seed.Equipment.Name}.checkpoint.json");
                writer.WriteString(
                    "executionLogPath",
                    $"{seed.Equipment.Name}.gnglog");
                writer.WriteNumber(
                    "connectionGeneration",
                    seed.LocalHost
                        .ConnectionGeneration);
                writer.WriteNumber(
                    "initialLogicalTimeNanoseconds",
                    seed.LocalHost
                        .InitialLogicalTimeNanoseconds);
                writer.WriteNumber(
                    "maxTimestampStepsPerRun",
                    seed.LocalHost
                        .MaxTimestampStepsPerRun);
                writer.WriteString(
                    "controlPipeName",
                    seed.LocalHost
                        .ControlPipeName);

                writer.WritePropertyName(
                    "signals");
                writer.WriteStartArray();

                foreach (var signal in
                         seed.VirtualSignals
                             .OrderBy(
                                 static item =>
                                     item.ObservationId,
                                 StringComparer.Ordinal)
                             .ThenBy(
                                 static item =>
                                     item.SignalId,
                                 StringComparer.Ordinal))
                {
                    if (!observationProjectionById
                            .TryGetValue(
                                signal.ObservationId,
                                out var observationProjection))
                    {
                        throw new InvalidDataException(
                            $"Virtual signal observation '{signal.ObservationId}' is absent from compiled EquipmentProjection.");
                    }

                    if (!sensoryBindingById
                            .TryGetValue(
                                observationProjection
                                    .BindingId
                                    .Value,
                                out var sensoryBinding))
                    {
                        throw new InvalidDataException(
                            $"Compiled sensory binding '{observationProjection.BindingId.Value}' is absent from the artifact.");
                    }

                    writer.WriteStartObject();
                    writer.WriteString(
                        "signalId",
                        signal.SignalId);
                    writer.WriteString(
                        "bindingId",
                        observationProjection
                            .BindingId
                            .Value);
                    writer.WriteString(
                        "mode",
                        sensoryBinding
                            .Mode
                            .ToString());
                    writer.WriteString(
                        "trueNeuronId",
                        observationProjection
                            .TrueSourceNeuronId
                            .Value);
                    writer.WriteString(
                        "falseNeuronId",
                        observationProjection
                            .FalseSourceNeuronId
                            .Value);
                    writer.WriteString(
                        "unknownNeuronId",
                        observationProjection
                            .UnknownQualitySourceNeuronId
                            .Value);
                    writer.WriteBoolean(
                        "initialValue",
                        signal.InitialValue);
                    writer.WriteString(
                        "initialQuality",
                        signal.InitialQuality);

                    if (signal.InitialCorrelationSequence
                        is { } correlationSequence)
                    {
                        writer.WriteNumber(
                            "initialCorrelationSequence",
                            correlationSequence);
                    }
                    else
                    {
                        writer.WriteNull(
                            "initialCorrelationSequence");
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();

                writer.WritePropertyName(
                    "outcomeFeedback");
                writer.WriteStartObject();
                writer.WriteString(
                    "bindingId",
                    $"{seed.Equipment.Name}::$outcome-feedback");
                writer.WriteNull(
                    "acceptedSourceNeuronId");
                writer.WriteNull(
                    "startedSourceNeuronId");
                writer.WriteNull(
                    "completedSourceNeuronId");
                writer.WriteNull(
                    "failedSourceNeuronId");
                writer.WriteNull(
                    "cancelledSourceNeuronId");
                writer.WriteEndObject();

                writer.WritePropertyName(
                    "safety");
                writer.WriteStartObject();
                writer.WriteString(
                    "policyVersion",
                    seed.Safety.PolicyVersion);

                writer.WritePropertyName(
                    "requiredTrueFacts");
                writer.WriteStartArray();

                foreach (var fact in
                         seed.Safety
                             .RequiredTrueFacts
                             .OrderBy(
                                 static item => item,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStringValue(
                        fact);
                }

                writer.WriteEndArray();
                writer.WriteString(
                    "contextVersion",
                    seed.Safety.ContextVersion);
                writer.WriteNumber(
                    "observedAtNanoseconds",
                    seed.Safety
                        .ObservedAtNanoseconds);
                writer.WriteNumber(
                    "validUntilNanoseconds",
                    seed.Safety
                        .ValidUntilNanoseconds);
                writer.WriteString(
                    "operatingMode",
                    seed.Safety.OperatingMode);

                writer.WritePropertyName(
                    "facts");
                writer.WriteStartObject();

                foreach (var fact in
                         seed.Safety.Facts
                             .OrderBy(
                                 static item =>
                                     item.Key,
                                 StringComparer.Ordinal))
                {
                    writer.WriteBoolean(
                        fact.Key,
                        fact.Value);
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
                writer.WriteEndObject();
            });
    }

    private static string GenerateAnalysisSource(
        EquipmentPilotSeedAnalysis analysis) =>
        WriteJson(
            writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "sourceVersion",
                    analysis.SourceVersion);
                writer.WriteString(
                    "profileId",
                    analysis.ProfileId);
                writer.WritePropertyName(
                    "rules");
                writer.WriteStartArray();

                foreach (var rule in
                         analysis.Rules)
                {
                    WriteCanonicalJsonElement(
                        writer,
                        rule);
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            });

    internal static string GenerateOperatorUiDescriptor(
        CompiledGanglionArtifact artifact)
    {
        var definition =
            artifact.EquipmentDefinition!;

        return WriteJson(
            writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "schemaVersion",
                    OperatorUiSchemaVersion);
                writer.WriteString(
                    "artifactVersion",
                    artifact.ArtifactVersion.Value);
                writer.WriteString(
                    "equipmentDefinitionVersion",
                    artifact
                        .EquipmentDefinitionVersion!
                        .Value
                        .Value);

                writer.WritePropertyName(
                    "equipment");
                writer.WriteStartObject();
                writer.WriteString(
                    "name",
                    definition.Name);

                writer.WritePropertyName(
                    "roles");
                writer.WriteStartArray();

                foreach (var role in
                         definition.Roles
                             .OrderBy(
                                 static item =>
                                     item.Id.Value,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "id",
                        role.Id.Value);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();

                writer.WritePropertyName(
                    "observations");
                writer.WriteStartArray();

                foreach (var observation in
                         definition.Observations
                             .OrderBy(
                                 static item =>
                                     item.Id.Value,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "id",
                        observation.Id.Value);
                    writer.WriteString(
                        "roleId",
                        observation.RoleId.Value);
                    writer.WriteString(
                        "semantics",
                        observation.Semantics.ToString());
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();

                writer.WritePropertyName(
                    "conditions");
                writer.WriteStartArray();

                foreach (var condition in
                         definition.Conditions
                             .OrderBy(
                                 static item =>
                                     item.Id.Value,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "id",
                        condition.Id.Value);
                    writer.WriteString(
                        "sourceObservationId",
                        condition
                            .SourceObservationId
                            .Value);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();

                writer.WritePropertyName(
                    "operations");
                writer.WriteStartArray();

                foreach (var operation in
                         definition.Operations
                             .OrderBy(
                                 static item =>
                                     item.Id.Value,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "id",
                        operation.Id.Value);
                    writer.WriteString(
                        "roleId",
                        operation.TargetRoleId.Value);
                    writer.WriteString(
                        "intentType",
                        operation.IntentType);
                    writer.WriteString(
                        "resource",
                        operation.Resource);
                    writer.WriteString(
                        "payload",
                        operation.Payload);
                    writer.WriteNumber(
                        "priority",
                        operation.Priority);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
                writer.WriteEndObject();
            });
    }

    private static void WriteCanonicalJsonElement(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (var property in
                         element
                             .EnumerateObject()
                             .OrderBy(
                                 static item =>
                                     item.Name,
                                 StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);
                    WriteCanonicalJsonElement(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (var item in
                         element.EnumerateArray())
                {
                    WriteCanonicalJsonElement(
                        writer,
                        item);
                }

                writer.WriteEndArray();
                break;

            case JsonValueKind.String:
                writer.WriteStringValue(
                    element.GetString());
                break;

            case JsonValueKind.Number:
                element.WriteTo(writer);
                break;

            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;

            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;

            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;

            default:
                throw new InvalidDataException(
                    "Unsupported JSON value in analysis rule.");
        }
    }

    private static string WriteJson(
        Action<Utf8JsonWriter> write)
    {
        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = true,
                       SkipValidation = false,
                   }))
        {
            write(writer);
            writer.Flush();
        }

        return Encoding.UTF8
                   .GetString(
                       stream.ToArray())
               .Replace(
                   "\r\n",
                   "\n",
                   StringComparison.Ordinal) +
               "\n";
    }

    private static string LocalId(
        string equipmentName,
        string canonicalId)
    {
        var prefix =
            equipmentName + "::";

        if (!canonicalId.StartsWith(
                prefix,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"Equipment subject ID '{canonicalId}' is not canonical for '{equipmentName}'.");
        }

        return canonicalId[
            prefix.Length..];
    }
}
