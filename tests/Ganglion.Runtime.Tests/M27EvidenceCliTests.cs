using Ganglion.Cli;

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

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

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
                  
                  analysis {
                      forbid "no-faults" event FaultRaised;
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
