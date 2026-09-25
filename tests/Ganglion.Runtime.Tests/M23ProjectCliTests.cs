using Ganglion.Cli;

namespace Ganglion.Runtime.Tests;

public sealed class M23ProjectCliTests
    : IDisposable
{
    private readonly string root;

    public M23ProjectCliTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m23-project-cli",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);
    }

    [Fact]
    public void M23ProjectBuildWritesExpectedEquipmentOnlyOutputs()
    {
        var projectPath =
            Path.Combine(
                root,
                "stocker.dev.ganglion");

        var outputDirectory =
            Path.Combine(
                root,
                "out");

        Directory.CreateDirectory(outputDirectory);

        File.WriteAllText(
            projectPath,
            """
            ganglion project 1;
            equipment Stocker {
                role XAxis;
                observation level XAxisReady on XAxis;
            }
            """);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode =
            GanglionCli.Run(
                [
                    "project-build",
                    projectPath,
                    "--output-dir",
                    outputDirectory,
                ],
                stdout,
                stderr,
                root);

        Assert.Equal(0, exitCode);
        Assert.True(
            File.Exists(
                Path.Combine(
                    outputDirectory,
                    "Stocker.gngc")));
        Assert.True(
            File.Exists(
                Path.Combine(
                    outputDirectory,
                    "Stocker.gngm")));
        Assert.True(
            File.Exists(
                Path.Combine(
                    outputDirectory,
                    "operator-ui.json")));
        Assert.False(
            File.Exists(
                Path.Combine(
                    outputDirectory,
                    "local-host.json")));
    }

    [Fact]
    public void M23InvalidProjectWritesNoPartialOutputs()
    {
        var projectPath =
            Path.Combine(
                root,
                "stocker.test.ganglion");

        var outputDirectory =
            Path.Combine(
                root,
                "invalid-out");

        Directory.CreateDirectory(outputDirectory);

        File.WriteAllText(
            projectPath,
            """
            ganglion project 1;
            equipment Stocker {
                role XAxis;
                observation level XAxisReady on XAxis;
            }
            deployment {
                vendor "virtual";
                observation MissingObservation -> "bad" {
                    initial false;
                    quality Good;
                }
                safety "safety-1" {
                    context "context-1" {
                        observed_at 0;
                        valid_until 1;
                        mode "Simulation";
                    }
                }
                local {
                    connection_generation 1;
                    initial_logical_time 0;
                    max_steps 4096;
                    pipe "ganglion-local";
                }
            }
            """);

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode =
            GanglionCli.Run(
                [
                    "project-build",
                    projectPath,
                    "--output-dir",
                    outputDirectory,
                ],
                stdout,
                stderr,
                root);

        Assert.Equal(1, exitCode);
        Assert.Empty(
            Directory.EnumerateFiles(
                outputDirectory));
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
}
