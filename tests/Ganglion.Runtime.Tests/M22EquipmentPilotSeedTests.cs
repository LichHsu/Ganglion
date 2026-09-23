using System.Text;
using System.Text.Json;
using Ganglion.Cli;

namespace Ganglion.Runtime.Tests;

public sealed class M22EquipmentPilotSeedTests : IDisposable
{
    private readonly string root;

    public M22EquipmentPilotSeedTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-seed",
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
    public void M22M_CliSeedEmitsDeterministicSeedV1Template()
    {
        var first =
            Run(
                "seed",
                "--equipment",
                "Stocker",
                "--output",
                "first.seed.json");

        var second =
            Run(
                "seed",
                "--equipment",
                "Stocker",
                "--output",
                "second.seed.json");

        Assert.Equal(
            0,
            first.ExitCode);
        Assert.Equal(
            0,
            second.ExitCode);

        var firstBytes =
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "first.seed.json"));
        var secondBytes =
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "second.seed.json"));

        Assert.Equal(
            firstBytes,
            secondBytes);

        var seed =
            EquipmentPilotSeedSerializer.Deserialize(
                Encoding.UTF8.GetString(
                    firstBytes));

        Assert.Equal(
            EquipmentPilotSeedSerializer.SchemaVersion,
            seed.SchemaVersion);
        Assert.Equal(
            "Stocker",
            seed.Equipment.Name);
        Assert.Empty(
            seed.Equipment.Roles);
        Assert.Empty(
            seed.Equipment.Observations);
        Assert.Empty(
            seed.Equipment.Conditions);
        Assert.Empty(
            seed.Equipment.Operations);
        Assert.Empty(
            seed.VirtualSignals);
        Assert.Equal(
            "stocker-safety-1",
            seed.Safety.PolicyVersion);
        Assert.Equal(
            "stocker-context-1",
            seed.Safety.ContextVersion);
        Assert.Equal(
            "Simulation",
            seed.Safety.OperatingMode);
        Assert.Equal(
            1UL,
            seed.LocalHost.ConnectionGeneration);
        Assert.Equal(
            4096,
            seed.LocalHost.MaxTimestampStepsPerRun);
        Assert.Equal(
            "ganglion-local",
            seed.LocalHost.ControlPipeName);
        Assert.Equal(
            EquipmentPilotSeedSerializer.AnalysisSourceVersion,
            seed.Analysis.SourceVersion);
        Assert.Equal(
            "Stocker.acceptance",
            seed.Analysis.ProfileId);
        Assert.Empty(
            seed.Analysis.Rules);
    }

    [Fact]
    public void M22N_SeedRejectsUnknownProperties()
    {
        var json =
            EquipmentPilotSeedSerializer.Serialize(
                EquipmentPilotSeedSerializer
                    .CreateTemplate(
                        "Stocker"));

        var invalid =
            json.Replace(
                "\"schemaVersion\": 1,",
                "\"schemaVersion\": 1,\n  \"unexpected\": true,",
                StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(
            () =>
                EquipmentPilotSeedSerializer
                    .Deserialize(
                        invalid));
    }

    [Fact]
    public void M22N_SeedRejectsUnsupportedValues()
    {
        var seed =
            ValidSeed() with
            {
                LocalHost =
                    ValidSeed().LocalHost with
                    {
                        ConnectionGeneration = 0,
                    },
            };

        Assert.Throws<InvalidDataException>(
            () =>
                EquipmentPilotSeedSerializer
                    .Serialize(
                        seed));
    }

    [Fact]
    public void M22O_SeedRequiresCanonicalEquipmentSubjectIds()
    {
        var seed =
            ValidSeed();

        seed =
            seed with
            {
                Equipment =
                    seed.Equipment with
                    {
                        Roles =
                        [
                            new EquipmentPilotSeedRole(
                                "Axis"),
                        ],
                    },
            };

        Assert.Throws<InvalidDataException>(
            () =>
                EquipmentPilotSeedSerializer
                    .Serialize(
                        seed));
    }

    [Fact]
    public void M22P_EquivalentSeedOrderingSerializesIdentically()
    {
        var first =
            ValidSeed();

        var second =
            first with
            {
                Equipment =
                    first.Equipment with
                    {
                        Roles =
                            first.Equipment.Roles
                                .Reverse()
                                .ToArray(),
                        Observations =
                            first.Equipment.Observations
                                .Reverse()
                                .ToArray(),
                        Operations =
                            first.Equipment.Operations
                                .Reverse()
                                .ToArray(),
                    },
                VirtualSignals =
                    first.VirtualSignals
                        .Reverse()
                        .ToArray(),
                Safety =
                    first.Safety with
                    {
                        RequiredTrueFacts =
                            first.Safety.RequiredTrueFacts
                                .Reverse()
                                .ToArray(),
                        Facts =
                            first.Safety.Facts
                                .Reverse()
                                .ToDictionary(
                                    static item =>
                                        item.Key,
                                    static item =>
                                        item.Value,
                                    StringComparer.Ordinal),
                    },
            };

        Assert.Equal(
            EquipmentPilotSeedSerializer.Serialize(
                first),
            EquipmentPilotSeedSerializer.Serialize(
                second));
    }

    [Fact]
    public void M22M_InvalidEquipmentNameDoesNotCreateOutput()
    {
        var run =
            Run(
                "seed",
                "--equipment",
                "Invalid Name",
                "--output",
                "invalid.seed.json");

        Assert.Equal(
            2,
            run.ExitCode);
        Assert.False(
            File.Exists(
                Path.Combine(
                    root,
                    "invalid.seed.json")));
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
                            "Stocker::ZAxis"),
                        new EquipmentPilotSeedRole(
                            "Stocker::XAxis"),
                    ],
                    Observations =
                    [
                        new EquipmentPilotSeedObservation(
                            "Stocker::ZReady",
                            "Stocker::ZAxis",
                            "level"),
                        new EquipmentPilotSeedObservation(
                            "Stocker::XReady",
                            "Stocker::XAxis",
                            "level"),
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
                            "Stocker::MoveZ",
                            "Stocker::ZAxis",
                            "MoveAxis",
                            "ZAxis",
                            "Target=1",
                            0),
                        new EquipmentPilotSeedOperation(
                            "Stocker::MoveX",
                            "Stocker::XAxis",
                            "MoveAxis",
                            "XAxis",
                            "Target=1",
                            0),
                    ],
                },
            VirtualSignals =
            [
                new EquipmentPilotSeedVirtualSignal(
                    "Stocker::ZReady",
                    "z-ready",
                    true,
                    "Good",
                    null),
                new EquipmentPilotSeedVirtualSignal(
                    "Stocker::XReady",
                    "x-ready",
                    true,
                    "Good",
                    null),
            ],
            Safety =
                template.Safety with
                {
                    RequiredTrueFacts =
                    [
                        "DoorClosed",
                        "ServoReady",
                    ],
                    Facts =
                        new Dictionary<string, bool>(
                            StringComparer.Ordinal)
                        {
                            ["ServoReady"] = true,
                            ["DoorClosed"] = true,
                        },
                },
            Analysis =
                template.Analysis with
                {
                    Rules =
                        Array.Empty<JsonElement>(),
                },
        };
    }

    private sealed record CliRun(
        int ExitCode,
        string Stdout,
        string Stderr);
}
