using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Cli;

public static partial class GanglionCli
{
    private static int RunCapabilitiesCommand(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseCapabilitiesArguments(
                args);

        var sources =
            DiscoverSources(
                parsed.Inputs,
                workingDirectory);

        if (sources.Count == 0)
        {
            throw new UsageException(
                "No .ganglion source files were discovered.");
        }

        var sourceTexts =
            sources
                .Select(
                    path =>
                        new SourceText(
                            ToDisplayPath(
                                workingDirectory,
                                path),
                            ReadStrictUtf8(
                                path)))
                .ToArray();

        var projectCandidates =
            sourceTexts
                .Select(
                    source =>
                        new ProjectCandidate(
                            source,
                            GanglionProjectParser.Parse(
                                source)))
                .Where(
                    static item =>
                        IsProjectCandidate(
                            item.Syntax))
                .ToArray();

        if (projectCandidates.Length > 0)
        {
            if (projectCandidates.Length != 1 ||
                sourceTexts.Length != 1)
            {
                throw new UsageException(
                    "A Ganglion Project Document is self-contained and cannot be mixed with standalone source files.");
            }

            return RunProjectCapabilities(
                projectCandidates[0],
                parsed.Format,
                stdout);
        }

        return RunStandaloneCapabilities(
            sourceTexts,
            parsed.Format,
            stdout);
    }

    private static int RunStandaloneCapabilities(
        IReadOnlyList<SourceText> sourceTexts,
        ConsoleFormat format,
        TextWriter stdout)
    {
        var compilation =
            new GanglionCompilation(
                sourceTexts);

        var authority =
            GanglionCompiler
                .CompileByAuthoringVersion(
                    compilation);

        if (!authority.Success ||
            authority.Artifact is null)
        {
            WriteCapabilityFailure(
                stdout,
                format,
                authority);
            return 1;
        }

        CapabilityUsageAnalysisResult analysis;

        if (string.Equals(
                authority.Artifact
                    .AuthoringLanguageVersion,
                GanglionCompiler
                    .AuthoringLanguageVersion,
                StringComparison.Ordinal))
        {
            analysis =
                CapabilityUsageAnalyzer
                    .AnalyzeAuthoringV1(
                        compilation);
        }
        else if (string.Equals(
                     authority.Artifact
                         .AuthoringLanguageVersion,
                     GanglionCompiler
                         .EquipmentAuthoringLanguageVersion,
                     StringComparison.Ordinal))
        {
            analysis =
                CapabilityUsageAnalyzer
                    .AnalyzeEquipmentV2(
                        compilation);
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported successful authoring language version '{authority.Artifact.AuthoringLanguageVersion}'.");
        }

        if (!analysis.Success ||
            analysis.Report is null)
        {
            WriteCapabilityFailure(
                stdout,
                format,
                new CompilationResult(
                    analysis.Diagnostics,
                    null));
            return 1;
        }

        WriteCapabilityReport(
            stdout,
            format,
            analysis.Report);

        return 0;
    }

    private static int RunProjectCapabilities(
        ProjectCandidate candidate,
        ConsoleFormat format,
        TextWriter stdout)
    {
        var generated =
            GanglionProjectGenerator.Generate(
                candidate.Source);

        AnalysisPatternArtifact? pattern =
            null;

        if (candidate.Syntax.Analysis is not null)
        {
            var patternFile =
                generated.Files.Single(
                    static file =>
                        file.FileName.EndsWith(
                            ".gngp",
                            StringComparison.Ordinal));

            pattern =
                AnalysisPatternArtifactSerializer
                    .Load(
                        StrictUtf8.GetBytes(
                            patternFile.Content));
        }

        var analysis =
            CapabilityUsageAnalyzer
                .AnalyzeValidatedProjectV1(
                    new ValidatedProjectCapabilityInput(
                        candidate.Syntax,
                        generated.Artifact,
                        pattern));

        if (!analysis.Success ||
            analysis.Report is null)
        {
            WriteCapabilityFailure(
                stdout,
                format,
                new CompilationResult(
                    analysis.Diagnostics,
                    null));
            return 1;
        }

        WriteCapabilityReport(
            stdout,
            format,
            analysis.Report);

        return 0;
    }

    private static CapabilitiesArguments
        ParseCapabilitiesArguments(
            string[] args)
    {
        var inputs =
            new List<string>();

        var format =
            ConsoleFormat.Text;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument =
                args[index];

            switch (argument)
            {
                case "--format":
                    var formatText =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);

                    format =
                        formatText switch
                        {
                            "text" =>
                                ConsoleFormat.Text,
                            "json" =>
                                ConsoleFormat.Json,
                            _ =>
                                throw new UsageException(
                                    "--format must be 'text' or 'json'."),
                        };
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown capabilities option '{argument}'.");
                    }

                    inputs.Add(
                        argument);
                    break;
            }
        }

        if (inputs.Count == 0)
        {
            throw new UsageException(
                "capabilities requires at least one input file or directory.");
        }

        return new CapabilitiesArguments(
            inputs,
            format);
    }

    private static bool IsProjectCandidate(
        GanglionProjectSyntax syntax) =>
        syntax.ProjectFormatVersion != 0 ||
        syntax.Equipment is not null ||
        !string.IsNullOrEmpty(
            syntax.EquipmentAuthoringSource);

    private static void WriteCapabilityReport(
        TextWriter stdout,
        ConsoleFormat format,
        CapabilityUsageReport report)
    {
        if (format ==
            ConsoleFormat.Json)
        {
            stdout.WriteLine(
                CapabilityUsageReportSerializer
                    .Serialize(
                        report));
            return;
        }

        stdout.Write(
            CapabilityUsageReportSerializer
                .SerializeText(
                    report));
    }

    private static void WriteCapabilityFailure(
        TextWriter stdout,
        ConsoleFormat format,
        CompilationResult result)
    {
        var json =
            ToolReportSerializer.Serialize(
                result,
                VerificationMode.Advisory);

        if (format ==
            ConsoleFormat.Json)
        {
            stdout.WriteLine(
                json);
            return;
        }

        stdout.WriteLine(
            ToolReportSerializer.FormatText(
                result,
                VerificationMode.Advisory));
    }

    private sealed record CapabilitiesArguments(
        IReadOnlyList<string> Inputs,
        ConsoleFormat Format);

    private sealed record ProjectCandidate(
        SourceText Source,
        GanglionProjectSyntax Syntax);
}
