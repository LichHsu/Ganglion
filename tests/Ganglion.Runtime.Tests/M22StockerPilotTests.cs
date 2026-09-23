using System.Reflection;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22StockerPilotTests : IDisposable
{
    private readonly string root;

    public M22StockerPilotTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-stocker",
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
    public void M22Z_CommittedSeedRepresentsThreeAxisThreeFaceEightByFourStocker()
    {
        var seed =
            LoadCommittedSeed();

        Assert.Equal(
            "Stocker",
            seed.Equipment.Name);

        Assert.Equal(
            [
                "Stocker::XAxis",
                "Stocker::YAxis",
                "Stocker::ZAxis",
            ],
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id is
                            "Stocker::XAxis" or
                            "Stocker::YAxis" or
                            "Stocker::ZAxis")
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        Assert.Equal(
            [
                "Stocker::Face1",
                "Stocker::Face2",
                "Stocker::Face3",
            ],
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id is
                            "Stocker::Face1" or
                            "Stocker::Face2" or
                            "Stocker::Face3")
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        var expectedSlots =
            (
                from face in Enumerable.Range(1, 3)
                from row in Enumerable.Range(1, 8)
                from column in Enumerable.Range(1, 4)
                select
                    $"Stocker::Face{face}_R{row}_C{column}")
            .OrderBy(
                static id => id,
                StringComparer.Ordinal)
            .ToArray();

        var actualSlots =
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id.StartsWith(
                            "Stocker::Face",
                            StringComparison.Ordinal) &&
                        id.Contains(
                            "_R",
                            StringComparison.Ordinal))
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            96,
            actualSlots.Length);
        Assert.Equal(
            expectedSlots,
            actualSlots);

        Assert.Equal(
            [
                "Stocker::MoveX",
                "Stocker::MoveY",
                "Stocker::MoveZ",
            ],
            seed.Equipment.Operations
                .Select(
                    static item => item.Id)
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        var serialized =
            EquipmentPilotSeedSerializer.Serialize(
                seed);

        Assert.DoesNotContain(
            "Procedure",
            serialized,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "\"job\"",
            serialized,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "inventory",
            serialized,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M22AA_GeneratedStockerStartsWithVirtualVendorOnly()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        Assert.Equal(
            "virtual",
            vendor.Descriptor.AdapterId);
        Assert.Equal(
            3,
            vendor.HardwareBindings.Count);

        var safetyKernel =
            Assert.IsAssignableFrom<ISafetyKernel>(
                Invoke(
                    configuration,
                    "CreateSafetyKernel"));

        var safetyContext =
            Assert.IsType<SafetyContextSnapshot>(
                Invoke(
                    configuration,
                    "CreateSafetyContext"));

        var outcomeFeedback =
            Assert.IsType<OutcomeFeedbackBinding>(
                Invoke(
                    configuration,
                    "CreateOutcomeFeedback"));

        var maxSteps =
            (int)GetProperty(
                configuration,
                "MaxTimestampStepsPerRun");

        using var log =
            new AppendOnlyExecutionLogWriter(
                new MemoryLogSink());

        using var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    Encoding.UTF8.GetBytes(
                        GeneratedFile(
                            generated,
                            "Stocker.gngc")),
                    Encoding.UTF8.GetBytes(
                        GeneratedFile(
                            generated,
                            "Stocker.gngm")),
                    outcomeFeedback,
                    safetyContext,
                    maxSteps),
                safetyKernel,
                vendor,
                new FileRecoveryCheckpointStore(
                    Path.Combine(
                        root,
                        "Stocker.checkpoint.json")),
                log);

        var health =
            session.Start();

        Assert.Equal(
            ProductionHostState.Ready,
            health.State);

        var ingress =
            session.ConnectVendor(
                1,
                NcsTime.Zero);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            ingress.Status);
        Assert.Equal(
            3,
            ingress.SemanticInputs.Count);

        session.Stop();
    }

    [Fact]
    public void M22AA_GeneratedStockerConfigUsesCompiledProjectionBindings()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var projection =
            Assert.IsType<Ganglion.Compiler.EquipmentProjection>(
                generated.Artifact.EquipmentProjection);

        using var document =
            JsonDocument.Parse(
                GeneratedFile(
                    generated,
                    "local-host.json"));

        var signals =
            document.RootElement
                .GetProperty(
                    "signals")
                .EnumerateArray()
                .ToArray();

        Assert.Equal(
            3,
            signals.Length);

        foreach (var signal in
                 signals)
        {
            var bindingId =
                signal.GetProperty(
                        "bindingId")
                    .GetString();

            var projected =
                Assert.Single(
                    projection.Observations,
                    item =>
                        item.BindingId.Value ==
                        bindingId);

            Assert.Equal(
                projected.TrueSourceNeuronId.Value,
                signal.GetProperty(
                        "trueNeuronId")
                    .GetString());
            Assert.Equal(
                projected.FalseSourceNeuronId.Value,
                signal.GetProperty(
                        "falseNeuronId")
                    .GetString());
            Assert.Equal(
                projected.UnknownQualitySourceNeuronId.Value,
                signal.GetProperty(
                        "unknownNeuronId")
                    .GetString());
        }
    }

    private static EquipmentPilotSeedDocument LoadCommittedSeed()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M22",
                "Stocker.seed.json");

        return EquipmentPilotSeedSerializer.Deserialize(
            File.ReadAllText(
                path,
                Encoding.UTF8));
    }

    private void WriteGeneratedProject(
        GeneratedEquipmentProject project)
    {
        foreach (var file in
                 project.Files)
        {
            File.WriteAllText(
                Path.Combine(
                    root,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }
    }

    private object LoadLocalHostConfiguration()
    {
        var type =
            typeof(Ganglion.LocalHost.Program)
                .Assembly
                .GetType(
                    "Ganglion.LocalHost.LocalHostFileConfiguration",
                    throwOnError: true)!;

        var load =
            type.GetMethod(
                "Load",
                BindingFlags.Public |
                BindingFlags.Static)
            ?? throw new InvalidOperationException(
                "LocalHostFileConfiguration.Load was not found.");

        return load.Invoke(
                   null,
                   [
                       Path.Combine(
                           root,
                           "local-host.json"),
                   ])
               ?? throw new InvalidOperationException(
                   "LocalHost configuration load returned null.");
    }

    private static object Invoke(
        object target,
        string methodName)
    {
        var method =
            target.GetType()
                .GetMethod(
                    methodName,
                    BindingFlags.Public |
                    BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Method '{methodName}' was not found.");

        return method.Invoke(
                   target,
                   null)
               ?? throw new InvalidOperationException(
                   $"Method '{methodName}' returned null.");
    }

    private static object GetProperty(
        object target,
        string propertyName)
    {
        var property =
            target.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' was not found.");

        return property.GetValue(
                   target)
               ?? throw new InvalidOperationException(
                   $"Property '{propertyName}' returned null.");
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

    private sealed class MemoryLogSink
        : IExecutionLogSink
    {
        public void Append(
            ReadOnlySpan<byte> bytes)
        {
        }

        public void Dispose()
        {
        }
    }
}
