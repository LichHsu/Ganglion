using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.LogVerifier;

namespace Ganglion.Cli;

public static partial class GanglionCli
{
    private static int RunEvidenceCommand(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseEvidenceArguments(args);

        var projectPath =
            ResolveInputPath(
                workingDirectory,
                parsed.ProjectPath,
                ".ganglion",
                "project");

        var source =
            new SourceText(
                ToDisplayPath(
                    workingDirectory,
                    projectPath),
                ReadStrictUtf8(
                    projectPath));

        var syntax =
            GanglionProjectParser.Parse(
                source);

        if (!IsProjectCandidate(syntax))
        {
            throw new UsageException(
                "evidence requires exactly one Ganglion Project Document.");
        }

        if (syntax.Analysis is null)
        {
            throw new InvalidDataException(
                "Ganglion Project requires Analysis v1 for evidence reconciliation.");
        }

        var generated =
            GanglionProjectGenerator.Generate(
                source);

        var patternFile =
            generated.Files.Single(
                static file =>
                    file.FileName.EndsWith(
                        ".gngp",
                        StringComparison.Ordinal));

        var patternBytes =
            StrictUtf8.GetBytes(
                patternFile.Content);

        var pattern =
            AnalysisPatternArtifactSerializer.Load(
                patternBytes);

        var analysis =
            CapabilityUsageAnalyzer.AnalyzeValidatedProjectV1(
                new ValidatedProjectCapabilityInput(
                    syntax,
                    generated.Artifact,
                    pattern));

        if (!analysis.Success ||
            analysis.Report is null)
        {
            throw new InvalidDataException(
                "Project capability analysis failed.");
        }

        var logPath =
            ResolveInputPath(
                workingDirectory,
                parsed.LogPath,
                ".gnglog",
                "log");

        var reconciliation =
            DesignExecutionReconciler.ReconcileReport(
                analysis.Report,
                File.ReadAllBytes(logPath),
                patternBytes);

        if (!reconciliation.Success ||
            reconciliation.Report is null)
        {
            throw new InvalidDataException(
                $"Evidence reconciliation failed: {reconciliation.Identity.FailureKind}.");
        }

        if (parsed.Format ==
            ConsoleFormat.Json)
        {
            stdout.WriteLine(
                DesignExecutionEvidenceReportSerializer.Serialize(
                    reconciliation.Report));
        }
        else
        {
            stdout.Write(
                DesignExecutionEvidenceReportSerializer.SerializeText(
                    reconciliation.Report));
        }

        return 0;
    }

    private static EvidenceArguments ParseEvidenceArguments(
        string[] args)
    {
        string? projectPath = null;
        string? logPath = null;
        var format = ConsoleFormat.Text;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument = args[index];

            switch (argument)
            {
                case "--log":
                    logPath =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);
                    break;

                case "--format":
                    var formatText =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);

                    format =
                        formatText switch
                        {
                            "text" => ConsoleFormat.Text,
                            "json" => ConsoleFormat.Json,
                            _ => throw new UsageException(
                                "--format must be 'text' or 'json'."),
                        };
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown evidence option '{argument}'.");
                    }

                    if (projectPath is not null)
                    {
                        throw new UsageException(
                            "evidence accepts exactly one Project Document.");
                    }

                    projectPath = argument;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(projectPath))
        {
            throw new UsageException(
                "evidence requires <project.ganglion>.");
        }

        if (string.IsNullOrWhiteSpace(logPath))
        {
            throw new UsageException(
                "evidence requires --log <execution.gnglog>.");
        }

        return new EvidenceArguments(
            projectPath,
            logPath,
            format);
    }

    private sealed record EvidenceArguments(
        string ProjectPath,
        string LogPath,
        ConsoleFormat Format);
}
