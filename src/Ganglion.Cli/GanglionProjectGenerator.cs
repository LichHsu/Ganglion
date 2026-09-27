using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Deployment;

namespace Ganglion.Cli;

public static partial class GanglionProjectGenerator
{
    public static GeneratedEquipmentProject Generate(
        SourceText projectSource)
    {
        ArgumentNullException.ThrowIfNull(projectSource);

        var project = GanglionProjectParser.Parse(projectSource);

        var errors = project.Diagnostics
            .Where(static diagnostic =>
                diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();

        if (errors.Length != 0)
        {
            Invalid(
                "Ganglion Project is invalid: " +
                string.Join(
                    "; ",
                    errors.Select(static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));
        }

        if (project.Equipment is null ||
            string.IsNullOrWhiteSpace(project.EquipmentAuthoringSource))
        {
            Invalid("Ganglion Project requires Equipment authoring content.");
        }

        var equipmentName = project.Equipment!.Name;

        var compilation =
            GanglionCompiler.CompileByAuthoringVersion(
                new GanglionCompilation(
                    [
                        new SourceText(
                            projectSource.Path,
                            project.EquipmentAuthoringSource),
                    ]));

        if (!compilation.Success)
        {
            Invalid(
                "Project Equipment compilation failed: " +
                string.Join(
                    "; ",
                    compilation.Diagnostics.Select(static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));
        }

        var artifact =
            compilation.Artifact ??
            throw new InvalidDataException(
                "Project Equipment compilation succeeded without an artifact.");

        if (artifact.SchemaVersion is not
                (CanonicalArtifactSerializer.EquipmentSchemaVersion or
                 CanonicalArtifactSerializer.ProcedureSchemaVersion) ||
            artifact.EquipmentDefinition is null ||
            artifact.EquipmentDefinitionVersion is null ||
            artifact.EquipmentProjection is null)
        {
            Invalid(
                "Project Equipment did not produce a supported Equipment artifact.");
        }

        var artifactContent =
            CanonicalArtifactSerializer.Serialize(artifact);

        var artifactBytes =
            Encoding.UTF8.GetBytes(artifactContent);

        var inspection =
            DeploymentArtifactInspector.Inspect(artifactBytes);

        if (!inspection.IsValid)
        {
            Invalid(
                "Project Equipment artifact failed deployment validation.");
        }

        var manifestContent =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(inspection));

        var files =
            new List<GeneratedEquipmentProjectFile>
            {
                new($"{equipmentName}.gngc", artifactContent),
                new($"{equipmentName}.gngm", manifestContent),
            };

        if (project.Deployment is { } deployment)
        {
            ValidateDeployment(deployment, artifact);
            files.Add(
                new GeneratedEquipmentProjectFile(
                    "local-host.json",
                    GenerateLocalHostConfiguration(
                        deployment,
                        artifact)));
        }

        if (project.Analysis is { } analysis)
        {
            var analysisSource =
                GenerateAnalysisSource(analysis);

            var patternResult =
                AnalysisPatternCompiler.Compile(
                    Encoding.UTF8.GetBytes(analysisSource),
                    artifactBytes);

            if (!patternResult.Success)
            {
                Invalid(
                    "Project Analysis compilation failed: " +
                    string.Join(
                        "; ",
                        patternResult.Diagnostics.Select(static diagnostic =>
                            $"{diagnostic.Code}: {diagnostic.Message}")));
            }

            var patternArtifact =
                patternResult.Artifact ??
                throw new InvalidDataException(
                    "Project Analysis compilation succeeded without an artifact.");

            files.Add(
                new GeneratedEquipmentProjectFile(
                    $"{equipmentName}.gnga",
                    analysisSource));

            files.Add(
                new GeneratedEquipmentProjectFile(
                    $"{equipmentName}.gngp",
                    AnalysisPatternArtifactSerializer.Serialize(
                        patternArtifact)));
        }

        files.Add(
            new GeneratedEquipmentProjectFile(
                "operator-ui.json",
                EquipmentProjectGenerator.GenerateOperatorUiDescriptor(
                    artifact)));

        return new GeneratedEquipmentProject(
            equipmentName,
            artifact,
            files);
    }

    private static void ValidateDeployment(
        ProjectDeploymentSyntax deployment,
        CompiledGanglionArtifact artifact)
    {
        if (!string.Equals(
                deployment.VendorAdapterId,
                "virtual",
                StringComparison.Ordinal))
        {
            Invalid(
                $"Unsupported M23 vendor adapter '{deployment.VendorAdapterId}'.");
        }

        if (deployment.Safety is null ||
            deployment.Safety.Context is null)
        {
            Invalid(
                "Deployment requires Safety policy and startup context.");
        }

        if (deployment.Local is null)
        {
            Invalid(
                "Deployment requires local composition settings.");
        }

        var definition = artifact.EquipmentDefinition!;

        var knownObservations =
            definition.Observations
                .Select(static observation => observation.Id.Value)
                .ToHashSet(StringComparer.Ordinal);

        var boundObservations =
            new HashSet<string>(StringComparer.Ordinal);

        var signalIds =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (var binding in deployment.Observations)
        {
            var canonicalId =
                $"{definition.Name}::{binding.ObservationName}";

            if (!knownObservations.Contains(canonicalId))
            {
                Invalid(
                    $"Deployment references unknown Observation '{binding.ObservationName}'.");
            }

            if (!boundObservations.Add(canonicalId))
            {
                Invalid(
                    $"Deployment contains duplicate Observation binding '{binding.ObservationName}'.");
            }

            if (string.IsNullOrWhiteSpace(binding.SignalId))
            {
                Invalid("HardwareSignalId must be non-empty.");
            }

            if (!signalIds.Add(binding.SignalId))
            {
                Invalid(
                    $"Deployment contains duplicate HardwareSignalId '{binding.SignalId}'.");
            }
        }

        var missing =
            knownObservations
                .Where(observationId =>
                    !boundObservations.Contains(observationId))
                .OrderBy(static value => value, StringComparer.Ordinal)
                .ToArray();

        if (missing.Length != 0)
        {
            Invalid(
                "Deployment is missing Observation bindings: " +
                string.Join(", ", missing));
        }

        var safety = deployment.Safety!;

        if (string.IsNullOrWhiteSpace(safety.PolicyVersion))
        {
            Invalid("Safety policy version must be non-empty.");
        }

        var requiredFacts =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (var fact in safety.RequiredTrueFacts)
        {
            if (string.IsNullOrWhiteSpace(fact))
            {
                Invalid(
                    "Required Safety fact names must be non-empty.");
            }

            if (!requiredFacts.Add(fact))
            {
                Invalid(
                    $"Duplicate required Safety fact '{fact}'.");
            }
        }

        var context = safety.Context!;

        if (string.IsNullOrWhiteSpace(context.ContextVersion))
        {
            Invalid("Safety context version must be non-empty.");
        }

        if (context.ValidUntilNanoseconds <
            context.ObservedAtNanoseconds)
        {
            Invalid(
                "Safety context valid_until must be greater than or equal to observed_at.");
        }

        if (string.IsNullOrWhiteSpace(context.OperatingMode))
        {
            Invalid("Safety operating mode must be non-empty.");
        }

        foreach (var fact in context.Facts.Keys)
        {
            if (string.IsNullOrWhiteSpace(fact))
            {
                Invalid("Safety fact names must be non-empty.");
            }
        }

        var local = deployment.Local!;

        if (local.ConnectionGeneration == 0)
        {
            Invalid(
                "Local connection generation must be non-zero.");
        }

        if (local.MaxTimestampStepsPerRun <= 0)
        {
            Invalid(
                "Local max_steps must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(local.ControlPipeName))
        {
            Invalid("Local pipe name must be non-empty.");
        }
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private static void Invalid(string message) =>
        throw new InvalidDataException(message);
}
