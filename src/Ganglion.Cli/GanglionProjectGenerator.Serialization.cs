using System.Text;
using System.Text.Json;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Cli;

public static partial class GanglionProjectGenerator
{
    private static string GenerateLocalHostConfiguration(
        ProjectDeploymentSyntax deployment,
        CompiledGanglionArtifact artifact)
    {
        var definition = artifact.EquipmentDefinition!;
        var projection = artifact.EquipmentProjection!;

        var observationProjectionById =
            projection.Observations.ToDictionary(
                static item => item.ObservationId.Value,
                StringComparer.Ordinal);

        var sensoryBindingById =
            artifact.SensoryBindings.ToDictionary(
                static item => item.Id.Value,
                StringComparer.Ordinal);

        var bindings =
            deployment.Observations
                .Select(binding => new
                {
                    CanonicalObservationId =
                        $"{definition.Name}::{binding.ObservationName}",
                    Binding = binding,
                })
                .OrderBy(
                    static item => item.CanonicalObservationId,
                    StringComparer.Ordinal)
                .ThenBy(
                    static item => item.Binding.SignalId,
                    StringComparer.Ordinal)
                .ToArray();

        var safety = deployment.Safety!;
        var context = safety.Context!;
        var local = deployment.Local!;

        return WriteJson(
            writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "schemaVersion",
                    EquipmentProjectGenerator.LocalHostSchemaVersion);
                writer.WriteString(
                    "artifactPath",
                    $"{definition.Name}.gngc");
                writer.WriteString(
                    "manifestPath",
                    $"{definition.Name}.gngm");
                writer.WriteString(
                    "checkpointPath",
                    $"{definition.Name}.checkpoint.json");
                writer.WriteString(
                    "executionLogPath",
                    $"{definition.Name}.gnglog");
                writer.WriteNumber(
                    "connectionGeneration",
                    local.ConnectionGeneration);
                writer.WriteNumber(
                    "initialLogicalTimeNanoseconds",
                    local.InitialLogicalTimeNanoseconds);
                writer.WriteNumber(
                    "maxTimestampStepsPerRun",
                    local.MaxTimestampStepsPerRun);
                writer.WriteString(
                    "controlPipeName",
                    local.ControlPipeName);

                writer.WritePropertyName("signals");
                writer.WriteStartArray();

                foreach (var item in bindings)
                {
                    var observationProjection =
                        observationProjectionById[
                            item.CanonicalObservationId];

                    var sensoryBinding =
                        sensoryBindingById[
                            observationProjection.BindingId.Value];

                    writer.WriteStartObject();
                    writer.WriteString(
                        "signalId",
                        item.Binding.SignalId);
                    writer.WriteString(
                        "bindingId",
                        observationProjection.BindingId.Value);
                    writer.WriteString(
                        "mode",
                        sensoryBinding.Mode.ToString());
                    writer.WriteString(
                        "trueNeuronId",
                        observationProjection.TrueSourceNeuronId.Value);
                    writer.WriteString(
                        "falseNeuronId",
                        observationProjection.FalseSourceNeuronId.Value);
                    writer.WriteString(
                        "unknownNeuronId",
                        observationProjection
                            .UnknownQualitySourceNeuronId
                            .Value);
                    writer.WriteBoolean(
                        "initialValue",
                        item.Binding.InitialValue);
                    writer.WriteString(
                        "initialQuality",
                        item.Binding.InitialQuality);

                    if (item.Binding.InitialCorrelationSequence is
                        { } correlation)
                    {
                        writer.WriteNumber(
                            "initialCorrelationSequence",
                            correlation);
                    }
                    else
                    {
                        writer.WriteNull(
                            "initialCorrelationSequence");
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();

                writer.WritePropertyName("outcomeFeedback");
                writer.WriteStartObject();
                writer.WriteString(
                    "bindingId",
                    $"{definition.Name}::$outcome-feedback");
                writer.WriteNull("acceptedSourceNeuronId");
                writer.WriteNull("startedSourceNeuronId");
                writer.WriteNull("completedSourceNeuronId");
                writer.WriteNull("failedSourceNeuronId");
                writer.WriteNull("cancelledSourceNeuronId");
                writer.WriteEndObject();

                writer.WritePropertyName("safety");
                writer.WriteStartObject();
                writer.WriteString(
                    "policyVersion",
                    safety.PolicyVersion);

                writer.WritePropertyName("requiredTrueFacts");
                writer.WriteStartArray();

                foreach (var fact in safety.RequiredTrueFacts
                             .OrderBy(
                                 static value => value,
                                 StringComparer.Ordinal))
                {
                    writer.WriteStringValue(fact);
                }

                writer.WriteEndArray();
                writer.WriteString(
                    "contextVersion",
                    context.ContextVersion);
                writer.WriteNumber(
                    "observedAtNanoseconds",
                    context.ObservedAtNanoseconds);
                writer.WriteNumber(
                    "validUntilNanoseconds",
                    context.ValidUntilNanoseconds);
                writer.WriteString(
                    "operatingMode",
                    context.OperatingMode);

                writer.WritePropertyName("facts");
                writer.WriteStartObject();

                foreach (var fact in context.Facts
                             .OrderBy(
                                 static pair => pair.Key,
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
        ProjectAnalysisSyntax analysis)
    {
        if (analysis.SourceVersion !=
            GanglionProjectParser.AnalysisSourceVersion)
        {
            Invalid(
                $"Unsupported Analysis Source version '{analysis.SourceVersion}'.");
        }

        if (string.IsNullOrWhiteSpace(analysis.ProfileId))
        {
            Invalid("Analysis profile ID must be non-empty.");
        }

        return WriteJson(
            writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "sourceVersion",
                    analysis.SourceVersion);
                writer.WriteString(
                    "profileId",
                    analysis.ProfileId);
                writer.WritePropertyName("rules");
                writer.WriteStartArray();

                foreach (var rule in analysis.Rules
                             .OrderBy(
                                 static item => item.Id,
                                 StringComparer.Ordinal))
                {
                    WriteAnalysisRule(
                        writer,
                        rule);
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            });
    }

    private static void WriteAnalysisRule(
        Utf8JsonWriter writer,
        ProjectAnalysisRuleSyntax rule)
    {
        writer.WriteStartObject();
        writer.WriteString("id", rule.Id);
        writer.WriteString("kind", rule.Kind);

        WriteMatch(writer, "match", rule.Match);
        WriteMatch(writer, "prerequisite", rule.Prerequisite);
        WriteMatch(writer, "target", rule.Target);
        WriteMatch(writer, "trigger", rule.Trigger);
        WriteMatch(writer, "begin", rule.Begin);
        WriteMatch(writer, "end", rule.End);

        if (rule.CorrelateBy is { } correlateBy)
        {
            writer.WritePropertyName("correlateBy");
            writer.WriteStartArray();

            foreach (var key in correlateBy)
            {
                writer.WriteStringValue(key);
            }

            writer.WriteEndArray();
        }

        if (rule.Minimum is { } minimum)
        {
            writer.WriteNumber("minimum", minimum);
        }

        if (rule.MaximumCount is { } maximumCount)
        {
            writer.WriteNumber(
                "maximumCount",
                maximumCount);
        }

        if (rule.MaxLogicalNanoseconds is
            { } maxLogicalNanoseconds)
        {
            writer.WriteNumber(
                "maxLogicalNanoseconds",
                maxLogicalNanoseconds);
        }

        if (rule.MaximumOpen is { } maximumOpen)
        {
            writer.WriteNumber(
                "maximumOpen",
                maximumOpen);
        }

        writer.WriteEndObject();
    }

    private static void WriteMatch(
        Utf8JsonWriter writer,
        string propertyName,
        ProjectAnalysisMatchSyntax? match)
    {
        if (match is null)
        {
            return;
        }

        writer.WritePropertyName(propertyName);
        writer.WriteStartObject();
        writer.WriteString(
            "recordType",
            match.RecordType);
        writer.WritePropertyName("attributes");
        writer.WriteStartObject();

        foreach (var attribute in match.Attributes
                     .OrderBy(
                         static pair => pair.Key,
                         StringComparer.Ordinal))
        {
            writer.WriteString(
                attribute.Key,
                attribute.Value);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static string WriteJson(
        Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();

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
                   .GetString(stream.ToArray())
               .Replace(
                   "\r\n",
                   "\n",
                   StringComparison.Ordinal) +
               "\n";
    }
}
