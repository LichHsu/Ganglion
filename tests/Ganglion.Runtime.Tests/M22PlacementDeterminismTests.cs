using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22PlacementDeterminismTests : IDisposable
{
    private readonly string root;

    public M22PlacementDeterminismTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-placement",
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
    public async Task M22AE_AF_AG_GeneratedStockerOwnerAndClientPlacementsProduceIdenticalEvidence()
    {
        var seed =
            LoadCommittedSeed();

        var directGenerated =
            EquipmentProjectGenerator.Generate(
                seed);

        var clientGenerated =
            EquipmentProjectGenerator.Generate(
                seed);

        Assert.Equal(
            directGenerated.Artifact.ArtifactVersion,
            clientGenerated.Artifact.ArtifactVersion);

        Assert.Equal(
            directGenerated.Artifact.Network.Version,
            clientGenerated.Artifact.Network.Version);

        Assert.Equal(
            directGenerated.Files
                .Select(
                    static file =>
                        (file.FileName, file.Content))
                .ToArray(),
            clientGenerated.Files
                .Select(
                    static file =>
                        (file.FileName, file.Content))
                .ToArray());

        var directFixture =
            CreateFixture(
                "direct",
                directGenerated);

        var clientFixture =
            CreateFixture(
                "client",
                clientGenerated);

        using var directSession =
            directFixture.Session;

        using var clientSession =
            clientFixture.Session;

        Assert.Equal(
            ProductionHostState.Ready,
            directSession.Start().State);

        Assert.Equal(
            ProductionHostState.Ready,
            clientSession.Start().State);

        var directPipe =
            $"ganglion-m22-e2e-owner-{Guid.NewGuid():N}";

        var clientPipe =
            $"ganglion-m22-e2e-client-{Guid.NewGuid():N}";

        using var directOwner =
            GanglionLocalCore.OpenOwner(
                directSession,
                directFixture.Vendor,
                directPipe);

        using var clientOwner =
            GanglionLocalCore.OpenOwner(
                clientSession,
                clientFixture.Vendor,
                clientPipe);

        using var client =
            GanglionLocalCore.OpenClient(
                clientPipe);

        var connectArguments =
            Arguments(
                ("generation", "1"),
                ("logicalTimestampNanoseconds", "0"));

        var directConnect =
            directOwner.Execute(
                GanglionLocalCoreCommand.Connect,
                connectArguments);

        var clientConnect =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Connect,
                connectArguments);

        AssertEquivalentResult(
            directConnect,
            clientConnect,
            "ingressStatus",
            "state",
            "controlState",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        var setArguments =
            Arguments(
                ("signalId", "x-axis-ready"),
                ("value", "false"),
                ("logicalTimestampNanoseconds", "1"),
                ("quality", "Good"));

        var directSet =
            directOwner.Execute(
                GanglionLocalCoreCommand.Set,
                setArguments);

        var clientSet =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Set,
                setArguments);

        AssertEquivalentResult(
            directSet,
            clientSet,
            "drainedFrameCount",
            "state",
            "controlState",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        var operationArguments =
            Arguments(
                ("operationId", "Stocker::MoveX"),
                ("logicalTimestampNanoseconds", "2"),
                ("correlationSequence", "7001"));

        var directOperation =
            directOwner.Execute(
                GanglionLocalCoreCommand.Operation,
                operationArguments);

        var clientOperation =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Operation,
                operationArguments);

        AssertEquivalentResult(
            directOperation,
            clientOperation,
            "operationId",
            "operationInvocationId",
            "rootSpikeSequence",
            "state",
            "controlState",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        var directRun =
            directOwner.Run();

        var clientRun =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Run);

        AssertEquivalentResult(
            directRun,
            clientRun,
            "controlState",
            "stepCount",
            "state",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        Assert.Equal(
            1,
            directFixture.Vendor.ExternalCreateCount);

        Assert.Equal(
            1,
            clientFixture.Vendor.ExternalCreateCount);

        var directReceipt =
            Assert.Single(
                directFixture.Vendor.Executions);

        var clientReceipt =
            Assert.Single(
                clientFixture.Vendor.Executions);

        Assert.Equal(
            directReceipt.ExecutionId,
            clientReceipt.ExecutionId);

        Assert.Equal(
            directReceipt.IntentId,
            clientReceipt.IntentId);

        Assert.Equal(
            directReceipt.CorrelationSequence,
            clientReceipt.CorrelationSequence);

        var outcomeArguments =
            Arguments(
                ("executionId",
                    directReceipt.ExecutionId.Value),
                ("status", "Completed"),
                ("logicalTimestampNanoseconds", "3"));

        var directOutcome =
            directOwner.Execute(
                GanglionLocalCoreCommand.Outcome,
                outcomeArguments);

        var clientOutcome =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Outcome,
                outcomeArguments);

        AssertEquivalentResult(
            directOutcome,
            clientOutcome,
            "outcomeIngressStatus",
            "state",
            "controlState",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        var directFinalRun =
            directOwner.Run();

        var clientFinalRun =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Run);

        AssertEquivalentResult(
            directFinalRun,
            clientFinalRun,
            "controlState",
            "stepCount",
            "state",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        var directStatus =
            directOwner.Status();

        var clientStatus =
            await ExecuteClient(
                clientOwner,
                client,
                GanglionLocalCoreCommand.Status);

        AssertEquivalentResult(
            directStatus,
            clientStatus,
            "state",
            "controlState",
            "hardwareState",
            "logicalTimeNanoseconds",
            "pendingExecutionCount",
            "faultKind",
            "logRootHash");

        Assert.Equal(
            directFixture.Store.Bytes,
            clientFixture.Store.Bytes);

        Assert.Equal(
            directFixture.Sink.Bytes,
            clientFixture.Sink.Bytes);

        Assert.Equal(
            ParseRecords(
                directFixture.Sink.Bytes),
            ParseRecords(
                clientFixture.Sink.Bytes));

        Assert.Equal(
            1,
            directFixture.Vendor.ExternalCreateCount);

        Assert.Equal(
            1,
            clientFixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public async Task M22AF_AG_ClientReconnectDoesNotChangeGeneratedStockerAuthorityOrEvidence()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var fixture =
            CreateFixture(
                "reconnect",
                generated);

        using var session =
            fixture.Session;

        session.Start();

        var pipeName =
            $"ganglion-m22-e2e-reconnect-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipeName);

        var operationArguments =
            Arguments(
                ("operationId", "Stocker::MoveZ"),
                ("logicalTimestampNanoseconds", "1"),
                ("correlationSequence", "8001"));

        string firstInvocationId;
        string firstRootSpikeSequence;

        using (var firstClient =
               GanglionLocalCore.OpenClient(
                   pipeName))
        {
            var first =
                await ExecuteClient(
                    owner,
                    firstClient,
                    GanglionLocalCoreCommand.Operation,
                    operationArguments);

            Assert.True(
                first.Success);

            firstInvocationId =
                first.Result[
                    "operationInvocationId"];

            firstRootSpikeSequence =
                first.Result[
                    "rootSpikeSequence"];
        }

        var checkpointBeforeReconnect =
            fixture.Store.Bytes!.ToArray();

        var logBeforeReconnect =
            fixture.Sink.Bytes.ToArray();

        using (var secondClient =
               GanglionLocalCore.OpenClient(
                   pipeName))
        {
            var status =
                await ExecuteClient(
                    owner,
                    secondClient,
                    GanglionLocalCoreCommand.Status);

            Assert.True(
                status.Success);

            Assert.Equal(
                ProductionHostState.Ready.ToString(),
                status.Result["state"]);
        }

        Assert.Equal(
            checkpointBeforeReconnect,
            fixture.Store.Bytes);

        Assert.Equal(
            logBeforeReconnect,
            fixture.Sink.Bytes);

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);

        Assert.StartsWith(
            "Stocker::MoveZ@",
            firstInvocationId,
            StringComparison.Ordinal);

        Assert.Equal(
            "1",
            firstRootSpikeSequence);
    }

    private PilotFixture CreateFixture(
        string name,
        GeneratedEquipmentProject generated)
    {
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

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        var log =
            new AppendOnlyExecutionLogWriter(
                sink);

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
                store,
                log);

        return new PilotFixture(
            vendor,
            store,
            sink,
            session);
    }

    private static async Task<GanglionLocalCoreResult>
        ExecuteClient(
            GanglionLocalCore owner,
            GanglionLocalCore client,
            GanglionLocalCoreCommand command,
            IReadOnlyDictionary<string, string>? arguments =
                null)
    {
        var serve =
            Task.Run(
                () =>
                    owner.ServeOnce(
                        TestContext.Current
                            .CancellationToken),
                TestContext.Current
                    .CancellationToken);

        var result =
            client.Execute(
                command,
                arguments);

        await serve;

        return result;
    }

    private static void AssertEquivalentResult(
        GanglionLocalCoreResult expected,
        GanglionLocalCoreResult actual,
        params string[] keys)
    {
        Assert.True(
            expected.Success,
            expected.Error);

        Assert.True(
            actual.Success,
            actual.Error);

        Assert.Equal(
            expected.ContractVersion,
            actual.ContractVersion);

        foreach (var key in keys)
        {
            Assert.Equal(
                expected.Result[key],
                actual.Result[key]);
        }
    }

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

    private static ExecutionLogRecord[] ParseRecords(
        byte[] bytes) =>
        Encoding.UTF8
            .GetString(
                bytes)
            .Split(
                '\n',
                StringSplitOptions
                    .RemoveEmptyEntries)
            .Select(
                ExecutionLogCanonical
                    .Deserialize)
            .ToArray();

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

    private sealed record PilotFixture(
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        GanglionLocalSession Session);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes
        {
            get;
            private set;
        }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            Bytes =
                bytes.ToArray();
        }
    }

    private sealed class MemoryLogSink
        : IExecutionLogSink
    {
        private readonly List<byte>
            bytes = [];

        public byte[] Bytes =>
            bytes.ToArray();

        public void Append(
            ReadOnlySpan<byte> value)
        {
            foreach (var item in value)
            {
                bytes.Add(
                    item);
            }
        }

        public void Dispose()
        {
        }
    }
}
