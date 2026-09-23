using System.Reflection;
using System.Text;
using System.Text.Json;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.Deployment;

namespace Ganglion.Runtime.Tests;

public sealed class M22EquipmentProjectGeneratorTests : IDisposable
{
    private readonly string root;

    public M22EquipmentProjectGeneratorTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-generator",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
    }

    public void Dispose()
    {
        if (Directory.Exists(
                root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    [Fact]
    public void M22T_GenerateCommandProducesByteIdenticalProject()
    {
        var seed =
            ValidSeed();

        WriteSeed(
            "first.seed.json",
            seed);
        WriteSeed(
            "second.seed.json",
            Reordered(seed));

        Directory.CreateDirectory(
            Path.Combine(
                root,
                "first"));
        Directory.CreateDirectory(
            Path.Combine(
                root,
                "second"));

        var first =
            Run(
                "generate",
                "first.seed.json",
                "--output-dir",
                "first");

        var second =
            Run(
                "generate",
                "second.seed.json",
                "--output-dir",
                "second");

        Assert.Equal(
            0,
            first.ExitCode);
        Assert.Equal(
            0,
            second.ExitCode);

        foreach (var fileName in
                 RequiredFiles)
        {
            Assert.Equal(
                File.ReadAllBytes(
                    Path.Combine(
                        root,
                        "first",
                        fileName)),
                File.ReadAllBytes(
                    Path.Combine(
                        root,
                        "second",
                        fileName)));
        }
    }

    [Fact]
    public void M22U_GeneratorEmitsRequiredProjectFiles()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                ValidSeed());

        Assert.Equal(
            RequiredFiles,
            generated.Files
                .Select(
                    static item =>
                        item.FileName)
                .ToArray());

        var source =
            GeneratedFile(
                generated,
                "Stocker.ganglion");

        Assert.Contains(
            "ganglion 2;",
            source,
            StringComparison.Ordinal);
        Assert.Contains(
            "equipment Stocker",
            source,
            StringComparison.Ordinal);

        var artifact =
            CanonicalArtifactSerializer.Deserialize(
                GeneratedFile(
                    generated,
                    "Stocker.gngc"));

        Assert.Equal(
            CanonicalArtifactSerializer
                .EquipmentSchemaVersion,
            artifact.SchemaVersion);
        Assert.NotNull(
            artifact.EquipmentDefinition);
        Assert.NotNull(
            artifact.EquipmentProjection);

        using var analysis =
            JsonDocument.Parse(
                GeneratedFile(
                    generated,
                    "Stocker.gnga"));

        Assert.Equal(
            EquipmentPilotSeedSerializer
                .AnalysisSourceVersion,
            analysis.RootElement
                .GetProperty(
                    "sourceVersion")
                .GetInt32());

        using var descriptor =
            JsonDocument.Parse(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        Assert.Equal(
            artifact.ArtifactVersion.Value,
            descriptor.RootElement
                .GetProperty(
                    "artifactVersion")
                .GetString());
    }

    [Fact]
    public void M22V_LocalHostBindingsComeFromCompiledProjection()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                ValidSeed());

        var artifact =
            generated.Artifact;

        Assert.NotNull(
            artifact.EquipmentProjection);

        var projection =
            artifact.EquipmentProjection!;

        using var localHost =
            JsonDocument.Parse(
                GeneratedFile(
                    generated,
                    "local-host.json"));

        var signals =
            localHost.RootElement
                .GetProperty(
                    "signals")
                .EnumerateArray()
                .ToDictionary(
                    static item =>
                        item.GetProperty(
                                "signalId")
                            .GetString()!,
                    StringComparer.Ordinal);

        foreach (var expected in
                 ValidSeed().VirtualSignals)
        {
            var signal =
                signals[expected.SignalId];

            var observation =
                Assert.Single(
                    projection.Observations,
                    item =>
                        item.ObservationId.Value ==
                        expected.ObservationId);

            Assert.Equal(
                observation.BindingId.Value,
                signal.GetProperty(
                        "bindingId")
                    .GetString());
            Assert.Equal(
                observation.TrueSourceNeuronId.Value,
                signal.GetProperty(
                        "trueNeuronId")
                    .GetString());
            Assert.Equal(
                observation.FalseSourceNeuronId.Value,
                signal.GetProperty(
                        "falseNeuronId")
                    .GetString());
            Assert.Equal(
                observation.UnknownQualitySourceNeuronId.Value,
                signal.GetProperty(
                        "unknownNeuronId")
                    .GetString());
        }
    }

    [Fact]
    public void M22W_GeneratedArtifactManifestAndLocalHostConfigLoad()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                ValidSeed());

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                GeneratedFile(
                    generated,
                    "Stocker.gngc"));

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                GeneratedFile(
                    generated,
                    "Stocker.gngm"));

        var validation =
            DeploymentArtifactInspector
                .ValidateWithManifest(
                    artifactBytes,
                    manifestBytes);

        Assert.True(
            validation.IsValid);

        var output =
            Path.Combine(
                root,
                "load");

        Directory.CreateDirectory(
            output);

        foreach (var file in
                 generated.Files)
        {
            System.IO.File.WriteAllText(
                Path.Combine(
                    output,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }

        var localHostType =
            typeof(Ganglion.LocalHost.Program)
                .Assembly
                .GetType(
                    "Ganglion.LocalHost.LocalHostFileConfiguration",
                    throwOnError: true)!;

        var load =
            localHostType.GetMethod(
                "Load",
                BindingFlags.Public |
                BindingFlags.Static);

        Assert.NotNull(
            load);

        var configuration =
            load.Invoke(
                null,
                [
                    Path.Combine(
                        output,
                        "local-host.json"),
                ]);

        Assert.NotNull(
            configuration);
    }

    [Fact]
    public void M22X_ToolingConfigurationDoesNotChangeArtifactIdentity()
    {
        var firstSeed =
            ValidSeed();

        var secondSeed =
            firstSeed with
            {
                LocalHost =
                    firstSeed.LocalHost with
                    {
                        ConnectionGeneration = 99,
                        InitialLogicalTimeNanoseconds = 123,
                        MaxTimestampStepsPerRun = 8192,
                        ControlPipeName =
                            "another-local-pipe",
                    },
                Safety =
                    firstSeed.Safety with
                    {
                        ContextVersion =
                            "different-runtime-context",
                        Facts =
                            new Dictionary<string, bool>(
                                StringComparer.Ordinal)
                            {
                                ["PermitMove"] = false,
                            },
                    },
            };

        var first =
            EquipmentProjectGenerator.Generate(
                firstSeed);

        var second =
            EquipmentProjectGenerator.Generate(
                secondSeed);

        Assert.Equal(
            first.Artifact.ArtifactVersion,
            second.Artifact.ArtifactVersion);
        Assert.Equal(
            first.Artifact.Network.Version,
            second.Artifact.Network.Version);
        Assert.Equal(
            GeneratedFile(
                first,
                "Stocker.ganglion"),
            GeneratedFile(
                second,
                "Stocker.ganglion"));
        Assert.NotEqual(
            GeneratedFile(
                first,
                "local-host.json"),
            GeneratedFile(
                second,
                "local-host.json"));

        using var localHost =
            JsonDocument.Parse(
                GeneratedFile(
                    first,
                    "local-host.json"));

        Assert.Equal(
            "Stocker::$outcome-feedback",
            localHost.RootElement
                .GetProperty(
                    "outcomeFeedback")
                .GetProperty(
                    "bindingId")
                .GetString());
    }

    [Fact]
    public void M22Y_SeedNeverRequiresGeneratedNeuronOrBindingIds()
    {
        var seedJson =
            EquipmentPilotSeedSerializer.Serialize(
                ValidSeed());

        Assert.DoesNotContain(
            "$observation:",
            seedJson,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "trueNeuronId",
            seedJson,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "bindingId",
            seedJson,
            StringComparison.Ordinal);

        var localHost =
            GeneratedFile(
                EquipmentProjectGenerator.Generate(
                    ValidSeed()),
                "local-host.json");

        Assert.Contains(
            "$observation:",
            localHost,
            StringComparison.Ordinal);
        Assert.Contains(
            "trueNeuronId",
            localHost,
            StringComparison.Ordinal);
        Assert.Contains(
            "bindingId",
            localHost,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M22Q_InvalidSeedProducesNoGeneratedFiles()
    {
        var valid =
            EquipmentPilotSeedSerializer.Serialize(
                ValidSeed());

        var invalid =
            valid.Replace(
                "\"roleId\": \"Stocker::XAxis\"",
                "\"roleId\": \"Stocker::MissingAxis\"",
                StringComparison.Ordinal);

        System.IO.File.WriteAllText(
            Path.Combine(
                root,
                "invalid.seed.json"),
            invalid,
            new UTF8Encoding(false));

        var output =
            Path.Combine(
                root,
                "invalid-output");

        Directory.CreateDirectory(
            output);

        var run =
            Run(
                "generate",
                "invalid.seed.json",
                "--output-dir",
                "invalid-output");

        Assert.Equal(
            1,
            run.ExitCode);
        Assert.Empty(
            Directory.EnumerateFiles(
                output));
    }

    private CliRun Run(
        params string[] args)
    {
        using var stdout =
            new StringWriter();
        using var stderr =
            new StringWriter();

        var exitCode =
            GanglionCli.Run(
                args,
                stdout,
                stderr,
                root);

        return new CliRun(
            exitCode,
            stdout.ToString(),
            stderr.ToString());
    }

    private void WriteSeed(
        string fileName,
        EquipmentPilotSeedDocument seed)
    {
        System.IO.File.WriteAllText(
            Path.Combine(
                root,
                fileName),
            EquipmentPilotSeedSerializer.Serialize(
                seed),
            new UTF8Encoding(false));
    }

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;

    private static EquipmentPilotSeedDocument Reordered(
        EquipmentPilotSeedDocument seed) =>
        seed with
        {
            Equipment =
                seed.Equipment with
                {
                    Roles =
                        seed.Equipment.Roles
                            .Reverse()
                            .ToArray(),
                    Observations =
                        seed.Equipment.Observations
                            .Reverse()
                            .ToArray(),
                    Conditions =
                        seed.Equipment.Conditions
                            .Reverse()
                            .ToArray(),
                    Operations =
                        seed.Equipment.Operations
                            .Reverse()
                            .ToArray(),
                },
            VirtualSignals =
                seed.VirtualSignals
                    .Reverse()
                    .ToArray(),
            Safety =
                seed.Safety with
                {
                    RequiredTrueFacts =
                        seed.Safety.RequiredTrueFacts
                            .Reverse()
                            .ToArray(),
                    Facts =
                        seed.Safety.Facts
                            .Reverse()
                            .ToDictionary(
                                static item =>
                                    item.Key,
                                static item =>
                                    item.Value,
                                StringComparer.Ordinal),
                },
        };

    private static EquipmentPilotSeedDocument ValidSeed()
    {
        var template =
            EquipmentPilotSeedSerializer
                .CreateTemplate(
                    "Stocker");

        return template with
        {
            Equipment =
                template.Equipment with
                {
                    Roles =
                    [
                        new EquipmentPilotSeedRole(
                            "Stocker::XAxis"),
                        new EquipmentPilotSeedRole(
                            "Stocker::ZAxis"),
                    ],
                    Observations =
                    [
                        new EquipmentPilotSeedObservation(
                            "Stocker::XReady",
                            "Stocker::XAxis",
                            "level"),
                        new EquipmentPilotSeedObservation(
                            "Stocker::ZReady",
                            "Stocker::ZAxis",
                            "edge"),
                    ],
                    Conditions =
                    [
                        new EquipmentPilotSeedCondition(
                            "Stocker::Ready",
                            "Stocker::XReady"),
                    ],
                    Operations =
                    [
                        new EquipmentPilotSeedOperation(
                            "Stocker::MoveX",
                            "Stocker::XAxis",
                            "MoveAxis",
                            "XAxis",
                            "Target=1",
                            0),
                        new EquipmentPilotSeedOperation(
                            "Stocker::MoveZ",
                            "Stocker::ZAxis",
                            "MoveAxis",
                            "ZAxis",
                            "Target=1",
                            1),
                    ],
                },
            VirtualSignals =
            [
                new EquipmentPilotSeedVirtualSignal(
                    "Stocker::XReady",
                    "x-ready",
                    true,
                    "Good",
                    null),
                new EquipmentPilotSeedVirtualSignal(
                    "Stocker::ZReady",
                    "z-ready",
                    false,
                    "Unknown",
                    7),
            ],
            Safety =
                template.Safety with
                {
                    RequiredTrueFacts =
                    [
                        "PermitMove",
                    ],
                    Facts =
                        new Dictionary<string, bool>(
                            StringComparer.Ordinal)
                        {
                            ["PermitMove"] = true,
                        },
                },
        };
    }

    private static readonly string[] RequiredFiles =
    [
        "Stocker.ganglion",
        "Stocker.gngc",
        "Stocker.gngm",
        "local-host.json",
        "Stocker.gnga",
        "operator-ui.json",
    ];

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
