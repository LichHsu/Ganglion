using System.Reflection;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22EquipmentReadModelTests
    : IDisposable
{
    private readonly string root;

    public M22EquipmentReadModelTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-read-model",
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
    public void M22AM_AR_OwnerDescribeProjectsCanonicalEquipmentAndAcceptedEvidence()
    {
        var fixture =
            CreateFixture(
                "owner");

        using var session =
            fixture.Session;

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        var pipe =
            $"ganglion-m22-read-owner-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipe);

        var initial =
            owner.Describe();

        Assert.Equal(
            GanglionLocalReadConnectionState.Owner,
            initial.ConnectionState);

        Assert.False(
            initial.IsStale);

        var initialDescription =
            Assert.IsType<GanglionEquipmentDescription>(
                initial.Description);

        Assert.True(
            initialDescription.Available);

        Assert.Equal(
            fixture.Generated.Artifact
                .ArtifactVersion.Value,
            initialDescription.ArtifactVersion);

        Assert.Equal(
            fixture.Generated.Artifact
                .EquipmentDefinitionVersion!
                .Value.Value,
            initialDescription
                .EquipmentDefinitionVersion);

        var equipment =
            Assert.IsType<GanglionEquipmentReadDefinition>(
                initialDescription.Equipment);

        Assert.Equal(
            "Stocker",
            equipment.Name);

        Assert.Equal(
            102,
            equipment.Roles.Count);

        Assert.Equal(
            3,
            equipment.Observations.Count);

        Assert.Equal(
            3,
            equipment.Conditions.Count);

        Assert.Equal(
            3,
            equipment.Operations.Count);

        var xInitial =
            Observation(
                equipment,
                "Stocker::XAxisReady");

        Assert.Equal(
            GanglionEquipmentEvidenceState.Unavailable,
            xInitial.EvidenceState);

        Assert.Null(
            xInitial.Value);

        var connect =
            owner.Execute(
                GanglionLocalCoreCommand.Connect,
                Arguments(
                    ("generation", "1"),
                    ("logicalTimestampNanoseconds", "0")));

        Assert.True(
            connect.Success,
            connect.Error);

        var connected =
            owner.Describe();

        var connectedEquipment =
            connected.Description!.Equipment!;

        var xConnected =
            Observation(
                connectedEquipment,
                "Stocker::XAxisReady");

        Assert.Equal(
            GanglionEquipmentEvidenceState.Current,
            xConnected.EvidenceState);

        Assert.True(
            xConnected.Value);

        Assert.Equal(
            GanglionReadObservationQuality.Good,
            xConnected.Quality);

        var xCondition =
            Condition(
                connectedEquipment,
                "Stocker::XAxisReadyCondition");

        Assert.Equal(
            GanglionEquipmentEvidenceState.Current,
            xCondition.EvidenceState);

        Assert.True(
            xCondition.Value);

        var setFalse =
            owner.Execute(
                GanglionLocalCoreCommand.Set,
                Arguments(
                    ("signalId", "x-axis-ready"),
                    ("value", "false"),
                    ("logicalTimestampNanoseconds", "1"),
                    ("quality", "Good")));

        Assert.True(
            setFalse.Success,
            setFalse.Error);

        var falseDescription =
            owner.Describe()
                .Description!;

        Assert.False(
            Observation(
                    falseDescription.Equipment!,
                    "Stocker::XAxisReady")
                .Value);

        var operation =
            owner.Execute(
                GanglionLocalCoreCommand.Operation,
                Arguments(
                    ("operationId", "Stocker::MoveX"),
                    ("logicalTimestampNanoseconds", "2"),
                    ("correlationSequence", "9201")));

        Assert.True(
            operation.Success,
            operation.Error);

        var admitted =
            owner.Describe()
                .Description!;

        Assert.Equal(
            "Stocker::MoveX",
            admitted.RecentOperation!
                .OperationId);

        Assert.Equal(
            "9201",
            admitted.RecentOperation
                .CorrelationSequence?
                .ToString());

        var run =
            owner.Run();

        Assert.True(
            run.Success,
            run.Error);

        var receipt =
            Assert.Single(
                fixture.Vendor.Executions);

        var outcome =
            owner.Execute(
                GanglionLocalCoreCommand.Outcome,
                Arguments(
                    ("executionId", receipt.ExecutionId.Value),
                    ("status", "Completed"),
                    ("logicalTimestampNanoseconds", "3")));

        Assert.True(
            outcome.Success,
            outcome.Error);

        var completed =
            owner.Describe()
                .Description!;

        Assert.Equal(
            "Completed",
            completed.RecentOutcome!
                .Status);

        var setUnknown =
            owner.Execute(
                GanglionLocalCoreCommand.Set,
                Arguments(
                    ("signalId", "x-axis-ready"),
                    ("value", "true"),
                    ("logicalTimestampNanoseconds", "4"),
                    ("quality", "Unknown")));

        Assert.True(
            setUnknown.Success,
            setUnknown.Error);

        var unknownEquipment =
            owner.Describe()
                .Description!
                .Equipment!;

        var xUnknown =
            Observation(
                unknownEquipment,
                "Stocker::XAxisReady");

        Assert.Equal(
            GanglionEquipmentEvidenceState.Current,
            xUnknown.EvidenceState);

        Assert.Null(
            xUnknown.Value);

        Assert.Equal(
            GanglionReadObservationQuality.Unknown,
            xUnknown.Quality);

        var conditionUnknown =
            Condition(
                unknownEquipment,
                "Stocker::XAxisReadyCondition");

        Assert.Null(
            conditionUnknown.Value);

        Assert.Equal(
            GanglionReadObservationQuality.Unknown,
            conditionUnknown.Quality);

        var disconnect =
            owner.Disconnect();

        Assert.True(
            disconnect.Success,
            disconnect.Error);

        var staleEquipment =
            owner.Describe()
                .Description!
                .Equipment!;

        Assert.Equal(
            GanglionEquipmentEvidenceState.Stale,
            Observation(
                    staleEquipment,
                    "Stocker::XAxisReady")
                .EvidenceState);

        Assert.Equal(
            GanglionEquipmentEvidenceState.Stale,
            Condition(
                    staleEquipment,
                    "Stocker::XAxisReadyCondition")
                .EvidenceState);
    }

    [Fact]
    public async Task M22AN_BH_ClientDescribeExposesFreshStaleAndDisconnectedStatesExplicitly()
    {
        var fixture =
            CreateFixture(
                "client");

        using var session =
            fixture.Session;

        session.Start();

        var pipe =
            $"ganglion-m22-read-client-{Guid.NewGuid():N}";

        var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipe);

        using var client =
            GanglionLocalCore.OpenClient(
                pipe);

        var ownerDescription =
            owner.Describe()
                .Description!;

        var serve =
            Task.Run(
                () =>
                    owner.ServeOnce(
                        TestContext.Current
                            .CancellationToken),
                TestContext.Current
                    .CancellationToken);

        var fresh =
            client.Describe(
                1000);

        await serve;

        Assert.Equal(
            GanglionLocalReadConnectionState.Connected,
            fresh.ConnectionState);

        Assert.False(
            fresh.IsStale);

        Assert.Equal(
            ownerDescription.ArtifactVersion,
            fresh.Description!.ArtifactVersion);

        Assert.Equal(
            ownerDescription
                .EquipmentDefinitionVersion,
            fresh.Description
                .EquipmentDefinitionVersion);

        Assert.Equal(
            ownerDescription.Equipment!.Name,
            fresh.Description.Equipment!.Name);

        Assert.Equal(
            ownerDescription.Equipment
                .Operations
                .Select(
                    static item => item.Id)
                .ToArray(),
            fresh.Description.Equipment
                .Operations
                .Select(
                    static item => item.Id)
                .ToArray());

        owner.Dispose();

        var stale =
            client.Describe(
                50);

        Assert.Equal(
            GanglionLocalReadConnectionState.Stale,
            stale.ConnectionState);

        Assert.True(
            stale.IsStale);

        Assert.Equal(
            fresh.Description.ArtifactVersion,
            stale.Description!.ArtifactVersion);

        Assert.Equal(
            fresh.Description.Equipment.Name,
            stale.Description.Equipment!.Name);

        using var disconnected =
            GanglionLocalCore.OpenClient(
                $"ganglion-m22-read-missing-{Guid.NewGuid():N}");

        var unavailable =
            disconnected.Describe(
                50);

        Assert.Equal(
            GanglionLocalReadConnectionState.Disconnected,
            unavailable.ConnectionState);

        Assert.False(
            unavailable.IsStale);

        Assert.Null(
            unavailable.Description);
    }

    [Fact]
    public void M22AM_DescribeWirePayloadIsCanonicalReadOnlyAndContainsNoGeneratedIds()
    {
        var fixture =
            CreateFixture(
                "wire");

        using var session =
            fixture.Session;

        session.Start();

        var pipe =
            $"ganglion-m22-read-wire-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipe);

        var first =
            owner.Execute(
                GanglionLocalCoreCommand.Describe);

        var second =
            owner.Execute(
                GanglionLocalCoreCommand.Describe);

        Assert.True(
            first.Success,
            first.Error);

        Assert.Equal(
            1,
            first.Result.Count);

        Assert.Equal(
            first.Result["description"],
            second.Result["description"]);

        var json =
            first.Result["description"];

        Assert.DoesNotContain(
            "NeuronId",
            json,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "neuronId",
            json,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "bindingId",
            json,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "$observation:",
            json,
            StringComparison.Ordinal);

        using var document =
            JsonDocument.Parse(
                json);

        Assert.Equal(
            GanglionEquipmentReadModelContract.SchemaVersion,
            document.RootElement
                .GetProperty(
                    "schemaVersion")
                .GetInt32());

        Assert.Equal(
            "Stocker",
            document.RootElement
                .GetProperty(
                    "equipment")
                .GetProperty(
                    "name")
                .GetString());

        var invalid =
            owner.Execute(
                GanglionLocalCoreCommand.Describe,
                Arguments(
                    ("unexpected", "value")));

        Assert.False(
            invalid.Success);
    }

    [Fact]
    public void M22AM_DescribeBeforeActivationIsExplicitlyUnavailable()
    {
        var fixture =
            CreateFixture(
                "unavailable");

        using var session =
            fixture.Session;

        var pipe =
            $"ganglion-m22-read-unavailable-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipe);

        var read =
            owner.Describe();

        Assert.Equal(
            GanglionLocalReadConnectionState.Owner,
            read.ConnectionState);

        var description =
            Assert.IsType<GanglionEquipmentDescription>(
                read.Description);

        Assert.False(
            description.Available);

        Assert.Null(
            description.ArtifactVersion);

        Assert.Null(
            description.EquipmentDefinitionVersion);

        Assert.Null(
            description.Equipment);

        Assert.Equal(
            ProductionHostState.Created.ToString(),
            description.Host.State);
    }

    private Fixture CreateFixture(
        string name)
    {
        var seed =
            LoadCommittedSeed();

        var generated =
            EquipmentProjectGenerator.Generate(
                seed);

        var directory =
            Path.Combine(
                root,
                name);

        Directory.CreateDirectory(
            directory);

        foreach (var file in
                 generated.Files)
        {
            File.WriteAllText(
                Path.Combine(
                    directory,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }

        var configuration =
            LoadLocalHostConfiguration(
                directory);

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var log =
            new AppendOnlyExecutionLogWriter(
                new MemoryLogSink());

        var session =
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
                    Assert.IsType<OutcomeFeedbackBinding>(
                        Invoke(
                            configuration,
                            "CreateOutcomeFeedback")),
                    Assert.IsType<SafetyContextSnapshot>(
                        Invoke(
                            configuration,
                            "CreateSafetyContext")),
                    (int)GetProperty(
                        configuration,
                        "MaxTimestampStepsPerRun")),
                Assert.IsAssignableFrom<ISafetyKernel>(
                    Invoke(
                        configuration,
                        "CreateSafetyKernel")),
                vendor,
                new MemoryCheckpointStore(),
                log);

        return new Fixture(
            generated,
            vendor,
            session);
    }

    private static GanglionObservationReadModel Observation(
        GanglionEquipmentReadDefinition equipment,
        string id) =>
        Assert.Single(
            equipment.Observations,
            item =>
                item.Id ==
                id);

    private static GanglionConditionReadModel Condition(
        GanglionEquipmentReadDefinition equipment,
        string id) =>
        Assert.Single(
            equipment.Conditions,
            item =>
                item.Id ==
                id);

    private static IReadOnlyDictionary<string, string>
        Arguments(
            params (string Key, string Value)[] values) =>
        new SortedDictionary<string, string>(
            values.ToDictionary(
                static item =>
                    item.Key,
                static item =>
                    item.Value,
                StringComparer.Ordinal),
            StringComparer.Ordinal);

    private static EquipmentPilotSeedDocument LoadCommittedSeed()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M22",
                "Stocker.seed.json");

        return EquipmentPilotSeedSerializer
            .Deserialize(
                File.ReadAllText(
                    path,
                    Encoding.UTF8));
    }

    private static object LoadLocalHostConfiguration(
        string directory)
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
                           directory,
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

    private sealed record Fixture(
        GeneratedEquipmentProject Generated,
        VirtualVendorAdapter Vendor,
        GanglionLocalSession Session);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        private byte[]? bytes;

        public byte[]? TryRead() =>
            bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> value)
        {
            bytes =
                value.ToArray();
        }
    }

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
