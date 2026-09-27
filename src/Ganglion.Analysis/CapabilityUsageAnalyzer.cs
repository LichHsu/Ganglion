using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Analysis;

public sealed record CapabilityUsageAnalysisResult(
    IReadOnlyList<AuthoringDiagnostic> Diagnostics,
    CapabilityUsageReport? Report)
{
    public bool Success =>
        Report is not null &&
        Diagnostics.All(
            static diagnostic =>
                diagnostic.Severity !=
                DiagnosticSeverity.Error);
}

public static partial class CapabilityUsageAnalyzer
{
    public static CapabilityUsageAnalysisResult AnalyzeAuthoringV1(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(
            compilation);

        var compiled =
            GanglionCompiler.Compile(
                compilation);

        if (!compiled.Success ||
            compiled.Artifact is null)
        {
            return new CapabilityUsageAnalysisResult(
                compiled.Diagnostics,
                null);
        }

        var parsedUnits =
            compilation.Sources
                .Select(
                    source =>
                        new ParsedAuthoringUnit(
                            source,
                            GanglionParser.Parse(
                                source)))
                .OrderBy(
                    static item =>
                        item.Syntax.Module!.Name,
                    StringComparer.Ordinal)
                .ToArray();

        if (parsedUnits.Any(
                static item =>
                    item.Syntax.LanguageVersion != 1 ||
                    item.Syntax.Module is null ||
                    item.Syntax.Diagnostics.Any(
                        static diagnostic =>
                            diagnostic.Severity ==
                            DiagnosticSeverity.Error)))
        {
            throw new InvalidOperationException(
                "Successful Authoring v1 compilation produced inconsistent parsed syntax.");
        }

        var occurrences =
            new Dictionary<string, List<string>>(
                StringComparer.Ordinal);

        foreach (var definition in
                 CapabilityCatalogV1.Current
                     .Capabilities
                     .Where(
                         static definition =>
                             definition
                                 .ApplicableInputKinds
                                 .Contains(
                                     CapabilityInputKind.AuthoringV1)))
        {
            occurrences.Add(
                definition.Id,
                []);
        }

        foreach (var unit in parsedUnits)
        {
            var module =
                unit.Syntax.Module!;

            foreach (var declaration in
                     module.Declarations)
            {
                var capabilityId =
                    declaration switch
                    {
                        PulseInputDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringPulseInput,

                        BooleanInputDeclarationSyntax boolean =>
                            boolean.Mode ==
                            BooleanInputModeSyntax.Edge
                                ? CapabilityIds
                                    .AuthoringBooleanInputEdge
                                : CapabilityIds
                                    .AuthoringBooleanInputLevel,

                        AccumulatorNeuronDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringNeuronAccumulator,

                        LeakyAccumulatorNeuronDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringNeuronLeakyAccumulator,

                        ConnectDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringConnection,

                        TimeoutDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringCircuitTimeout,

                        WatchdogDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringCircuitWatchdog,

                        DebounceDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringCircuitDebounce,

                        LatchDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringCircuitLatch,

                        SequenceDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringCircuitSequence,

                        ActionDeclarationSyntax =>
                            CapabilityIds
                                .AuthoringAction,

                        _ =>
                            throw new InvalidOperationException(
                                $"Unsupported Authoring v1 declaration type '{declaration.GetType().Name}'."),
                    };

                occurrences[capabilityId].Add(
                    $"{module.Name}::{declaration.Name}");
            }
        }

        var assessments =
            CapabilityCatalogV1.Current
                .Capabilities
                .Select(
                    definition =>
                    {
                        if (!definition
                                .ApplicableInputKinds
                                .Contains(
                                    CapabilityInputKind.AuthoringV1))
                        {
                            return new CapabilityAssessment(
                                definition.Id,
                                CapabilityApplicability
                                    .NotApplicable,
                                CapabilityEvidenceAvailability
                                    .Unavailable,
                                CapabilityUsageState
                                    .Undetermined,
                                0);
                        }

                        var evidence =
                            occurrences[
                                definition.Id];

                        return new CapabilityAssessment(
                            definition.Id,
                            CapabilityApplicability
                                .Applicable,
                            CapabilityEvidenceAvailability
                                .Complete,
                            evidence.Count == 0
                                ? CapabilityUsageState
                                    .NotUsed
                                : CapabilityUsageState
                                    .Used,
                            evidence.Count,
                            evidence.Count == 0
                                ? null
                                : evidence);
                    })
                .ToArray();

        var artifact =
            compiled.Artifact;

        var verification =
            compiled.VerificationReport ??
            throw new InvalidOperationException(
                "Successful Authoring v1 compilation must provide the existing M7 NetworkVerificationReport.");

        var syntaxUnits =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Syntax)
                .ToArray();

        var report =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.AuthoringV1,
                artifact.ArtifactVersion.Value,
                artifact.Network.Version.Value,
                equipmentDefinitionVersion: null,
                assessments,
                BuildAuthoringEntities(
                    syntaxUnits,
                    artifact,
                    verification),
                BuildModuleDependencyRelationships(
                    verification),
                BuildAuthoringStructuralMetrics(
                    syntaxUnits,
                    artifact,
                    verification));

        return new CapabilityUsageAnalysisResult(
            compiled.Diagnostics,
            report);
    }

    private sealed record ParsedAuthoringUnit(
        SourceText Source,
        CompilationUnitSyntax Syntax);
}
