using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.LogSchema;

namespace Ganglion.Runtime.Tests;

public sealed class M27EvidenceCliTests
    : IDisposable
{
    private readonly string root;

    public M27EvidenceCliTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m27-evidence-cli",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);
    }

    [Fact]
    public void M27EvidenceRequiresLog()
    {
        var projectPath =
            WriteProject(
                includeAnalysis: true);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode =
            GanglionCli.Run(
                [
                    "evidence",
                    projectPath,
                ],
                stdout,
                stderr,
                root);

        Assert.Equal(2, exitCode);
        Assert.Contains(
            "evidence requires --log <execution.gnglog>.",
            stderr.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void M27EvidenceRequiresProjectAnalysis()
    {
        var projectPath =
            WriteProject(
                includeAnalysis: false);

        var logPath =
            Path.Combine(
                root,
                "execution.gnglog");

        File.WriteAllBytes(
            logPath,
            []);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode =
            GanglionCli.Run(
                [
                    "evidence",
                    projectPath,
                    "--log",
                    logPath,
                ],
                stdout,
                stderr,
                root);

        Assert.Equal(1, exitCode);
        Assert.Contains(
            "requires Analysis v1",
            stderr.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void M27EvidenceRejectsUnsupportedFormat()
    {
        var projectPath =
            WriteProject(
                includeAnalysis: true);

        var logPath =
            Path.Combine(
                root,
                "execution.gnglog");

        File.WriteAllBytes(
            logPath,
            []);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode =
            GanglionCli.Run(
                [
                    "evidence",
                    projectPath,
                    "--log",
                    logPath,
                    "--format",
                    "xml",
                ],
                stdout,
                stderr,
                root);

        Assert.Equal(2, exitCode);
        Assert.Contains(
            "--format must be 'text' or 'json'.",
            stderr.ToString(),
            StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("text")]
    [InlineData("json")]
    public void M27EvidenceProducesSuccessfulCanonicalOutput(
        string format)
    {
        var projectPath = WriteProject(includeAnalysis: true);
        var logPath = WriteMatchingLog(projectPath);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = GanglionCli.Run(
            [
                "evidence",
                projectPath,
                "--log",
                logPath,
                "--format",
                format,
            ],
            stdout,
            stderr,
            root);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        var output = stdout.ToString();
        if (format == "json")
        {
            Assert.Contains(
                "\"reportContractVersion\":1",
                output,
                StringComparison.Ordinal);
            Assert.Contains(
                "\"entityEvidence\"",
                output,
                StringComparison.Ordinal);
        }
        else
        {
            Assert.StartsWith(
                "Design Execution Evidence Report v1",
                output,
                StringComparison.Ordinal);
            Assert.Contains(
                "Observations",
                output,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void M27EvidenceGenericFailureStillReturnsSuccess()
    {
        var projectPath = WriteProject(includeAnalysis: true);
        var logPath = WriteMatchingLog(
            projectPath,
            new LogSpec(
                ExecutionLogRecordType.ActionIntentProduced,
                10,
                [
                    new("intentId", "unknown-intent"),
                    new("bindingId", "unknown-binding"),
                ]));

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = GanglionCli.Run(
            [
                "evidence",
                projectPath,
                "--log",
                logPath,
                "--format",
                "json",
            ],
            stdout,
            stderr,
            root);

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());
        Assert.Contains(
            "\"genericStatus\":\"Fail\"",
            stdout.ToString(),
            StringComparison.Ordinal);
        Assert.Contains(
            "\"patternStatus\":\"NotEvaluated\"",
            stdout.ToString(),
            StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }


    private string WriteMatchingLog(
        string projectPath,
        params LogSpec[] middle)
    {
        var source = new SourceText(
            Path.GetFileName(projectPath),
            File.ReadAllText(projectPath));
        var generated = GanglionProjectGenerator.Generate(source);
        var patternFile = Assert.Single(
            generated.Files,
            static file =>
                file.FileName.EndsWith(
                    ".gngp",
                    StringComparison.Ordinal));
        var pattern = AnalysisPatternArtifactSerializer.Deserialize(
            patternFile.Content);

        var specs = new List<LogSpec>
        {
            new(
                ExecutionLogRecordType.SessionStarted,
                null,
                [new("profile", "m27-cli")]),
            new(
                ExecutionLogRecordType.ArtifactActivated,
                0,
                [
                    new("artifactFileDigest", pattern.TargetArtifactFileDigest),
                    new("artifactVersion", pattern.TargetArtifactVersion),
                    new("networkVersion", pattern.TargetNetworkVersion),
                ]),
        };

        specs.AddRange(middle);
        specs.Add(
            new LogSpec(
                ExecutionLogRecordType.SessionStopped,
                100,
                []));

        var builder = new StringBuilder();
        var previous = ExecutionLogSchema.ZeroHash;
        ulong sequence = 1;

        foreach (var spec in specs)
        {
            var record = ExecutionLogCanonical.Create(
                sequence,
                spec.RecordType,
                spec.LogicalTimestamp,
                spec.Attributes,
                previous);
            builder.Append(ExecutionLogCanonical.Serialize(record));
            builder.Append('\n');
            previous = record.RecordHash;
            sequence++;
        }

        var logPath = Path.Combine(root, "execution.gnglog");
        File.WriteAllBytes(
            logPath,
            Encoding.UTF8.GetBytes(builder.ToString()));
        return logPath;
    }

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>> Attributes);

    private string WriteProject(
        bool includeAnalysis)
    {
        var path =
            Path.Combine(
                root,
                "stocker.ganglion");

        var analysis =
            includeAnalysis
                ? """
                  
                  analysis 1 "Stocker.acceptance" {
                      rule "no-faults" Forbid {
                          match FaultRaised {
                          }
                      }
                  }
                  """
                : string.Empty;

        File.WriteAllText(
            path,
            $$"""
            ganglion project 1;
            equipment Stocker {
                role XAxis;
                observation level XAxisReady on XAxis;
            }
            {{analysis}}
            """);

        return path;
    }
}
