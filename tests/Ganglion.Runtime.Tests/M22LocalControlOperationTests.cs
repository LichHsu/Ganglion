using System.IO.Pipes;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.LocalControl;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22LocalControlOperationTests
{
    [Fact]
    public void M22BC_BD_BE_BJ_LocalCoreUsesExplicitOwnerClientRoles()
    {
        using var fixture =
            Fixture();

        fixture.Session.Start();

        var pipeName =
            $"ganglion-m22-localcore-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                fixture.Session,
                fixture.Vendor,
                pipeName);

        using var client =
            GanglionLocalCore.OpenClient(
                pipeName);

        Assert.Equal(
            GanglionLocalCoreMode.Owner,
            owner.Mode);
        Assert.Equal(
            GanglionLocalCoreMode.Client,
            client.Mode);

        Assert.Equal(
            ["Owner", "Client"],
            Enum.GetNames<GanglionLocalCoreMode>());

        Assert.Throws<InvalidOperationException>(
            () =>
                GanglionLocalCore.OpenOwner(
                    fixture.Session,
                    fixture.Vendor,
                    pipeName));

        var publicNames =
            typeof(GanglionLocalCore)
                .GetMembers()
                .Select(
                    static member =>
                        member.Name)
                .ToArray();

        Assert.DoesNotContain(
            publicNames,
            static name =>
                name.Contains(
                    "Transfer",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "Failover",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "Auto",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task M22BF_BH_BI_OwnerAndClientPlacementsAreEquivalent()
    {
        using var directFixture =
            Fixture();

        using var clientFixture =
            Fixture();

        directFixture.Session.Start();
        clientFixture.Session.Start();

        var directPipe =
            $"ganglion-m22-direct-{Guid.NewGuid():N}";

        var clientPipe =
            $"ganglion-m22-client-{Guid.NewGuid():N}";

        using var directOwner =
            GanglionLocalCore.OpenOwner(
                directFixture.Session,
                directFixture.Vendor,
                directPipe);

        using var clientOwner =
            GanglionLocalCore.OpenOwner(
                clientFixture.Session,
                clientFixture.Vendor,
                clientPipe);

        var arguments =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["operationId"] =
                    "TransferCell::Move",
                ["logicalTimestampNanoseconds"] =
                    "1",
                ["correlationSequence"] =
                    "91",
            };

        var direct =
            directOwner.Execute(
                GanglionLocalCoreCommand.Operation,
                arguments);

        var serveOperation =
            Task.Run(
                () =>
                    clientOwner.ServeOnce(
                        TestContext.Current.CancellationToken),
                TestContext.Current.CancellationToken);

        using (var firstClient =
               GanglionLocalCore.OpenClient(
                   clientPipe))
        {
            var proxied =
                firstClient.Execute(
                    GanglionLocalCoreCommand.Operation,
                    arguments);

            await serveOperation;

            Assert.True(
                direct.Success);
            Assert.True(
                proxied.Success);

            Assert.Equal(
                direct.Result["operationId"],
                proxied.Result["operationId"]);
            Assert.Equal(
                direct.Result["operationInvocationId"],
                proxied.Result["operationInvocationId"]);
            Assert.Equal(
                direct.Result["rootSpikeSequence"],
                proxied.Result["rootSpikeSequence"]);
        }

        Assert.Equal(
            directFixture.Store.Bytes,
            clientFixture.Store.Bytes);

        var checkpointBeforeReconnect =
            clientFixture.Store.Bytes!.ToArray();

        var serveStatus =
            Task.Run(
                () =>
                    clientOwner.ServeOnce(
                        TestContext.Current.CancellationToken),
                TestContext.Current.CancellationToken);

        using (var reconnected =
               GanglionLocalCore.OpenClient(
                   clientPipe))
        {
            var status =
                reconnected.Status();

            await serveStatus;

            Assert.True(
                status.Success);
            Assert.Equal(
                ProductionHostState.Ready.ToString(),
                status.Result["state"]);
        }

        Assert.Equal(
            checkpointBeforeReconnect,
            clientFixture.Store.Bytes);
    }

    [Fact]
    public void M22H_V1RequestsRemainSupportedAndCannotInvokeM22OnlyEquipmentCommands()
    {
        using var fixture =
            Fixture();

        fixture.Session.Start();

        var handler =
            new LocalControlCommandHandler(
                fixture.Session,
                fixture.Vendor);

        Assert.Equal(
            LocalControlContract.Version2,
            LocalControlContract.CurrentVersion);

        var status =
            handler.Handle(
                Request(
                    LocalControlContract.Version1,
                    "legacy-status",
                    LocalControlCommands.Status));

        Assert.True(
            status.Success);
        Assert.Equal(
            LocalControlContract.Version1,
            status.ContractVersion);

        var checkpointBefore =
            fixture.Store.Bytes!.ToArray();

        var m22OnlyRequests =
            new[]
            {
                Request(
                    LocalControlContract.Version1,
                    "legacy-operation",
                    LocalControlCommands.Operation,
                    ("operationId",
                        "TransferCell::Move"),
                    ("logicalTimestampNanoseconds",
                        "1")),
                Request(
                    LocalControlContract.Version1,
                    "legacy-describe",
                    LocalControlCommands.Describe),
                Request(
                    LocalControlContract.Version1,
                    "legacy-set-observation",
                    LocalControlCommands.SetObservation,
                    ("observationId",
                        "TransferCell::Ready"),
                    ("value",
                        "true"),
                    ("logicalTimestampNanoseconds",
                        "1")),
            };

        foreach (var request in
                 m22OnlyRequests)
        {
            var response =
                handler.Handle(
                    request);

            Assert.False(
                response.Success);
            Assert.Equal(
                LocalControlContract.Version1,
                response.ContractVersion);
            Assert.Contains(
                "requires contract version '2'",
                response.Error,
                StringComparison.Ordinal);
        }

        Assert.Equal(
            checkpointBefore,
            fixture.Store.Bytes);
        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void M22I_J_K_V2OperationPersistsBeforeRunAndRemainsSafetyGated()
    {
        using var fixture =
            Fixture();

        fixture.Session.Start();

        var handler =
            new LocalControlCommandHandler(
                fixture.Session,
                fixture.Vendor);

        var checkpointBefore =
            fixture.Store.Bytes!.ToArray();

        var operation =
            handler.Handle(
                Request(
                    LocalControlContract.Version2,
                    "operation-1",
                    LocalControlCommands.Operation,
                    ("operationId",
                        "TransferCell::Move"),
                    ("logicalTimestampNanoseconds",
                        "1"),
                    ("correlationSequence",
                        "55")));

        Assert.True(
            operation.Success);
        Assert.Equal(
            LocalControlContract.Version2,
            operation.ContractVersion);
        Assert.Equal(
            "TransferCell::Move",
            operation.Result["operationId"]);
        Assert.Equal(
            "1",
            operation.Result["rootSpikeSequence"]);
        Assert.StartsWith(
            "TransferCell::Move@",
            operation.Result["operationInvocationId"],
            StringComparison.Ordinal);

        Assert.False(
            checkpointBefore.SequenceEqual(
                fixture.Store.Bytes!));

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);

        var admissionRecords =
            fixture.Records()
                .Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType
                            .SemanticInputAccepted &&
                        record.Attributes["kind"] ==
                        SemanticInputKind
                            .OperationInvocation
                            .ToString())
                .ToArray();

        var admissionRecord =
            Assert.Single(
                admissionRecords);

        Assert.Equal(
            "55",
            admissionRecord.Attributes[
                "correlationSequence"]);

        Assert.True(
            fixture.Records()
                .Count(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType
                            .CheckpointCommitted) >= 2);

        var run =
            handler.Handle(
                Request(
                    LocalControlContract.Version2,
                    "run-1",
                    LocalControlCommands.Run));

        Assert.True(
            run.Success);

        Assert.Equal(
            1,
            fixture.Vendor.ExternalCreateCount);

        var records =
            fixture.Records();

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SafetyDecision &&
                record.Attributes["allowed"] ==
                    "true");

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.ActionDispatched);
    }

    [Fact]
    public void M22K_UnknownOperationFailsBeforeCheckpointOrDispatch()
    {
        using var fixture =
            Fixture();

        fixture.Session.Start();

        var handler =
            new LocalControlCommandHandler(
                fixture.Session,
                fixture.Vendor);

        var checkpointBefore =
            fixture.Store.Bytes!.ToArray();

        var response =
            handler.Handle(
                Request(
                    LocalControlContract.Version2,
                    "unknown-operation",
                    LocalControlCommands.Operation,
                    ("operationId",
                        "TransferCell::Missing"),
                    ("logicalTimestampNanoseconds",
                        "1")));

        Assert.False(
            response.Success);

        Assert.Equal(
            checkpointBefore,
            fixture.Store.Bytes);

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);

        Assert.Equal(
            ProductionHostState.Ready.ToString(),
            response.Result["state"]);

        Assert.DoesNotContain(
            fixture.Records(),
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType
                        .SemanticInputAccepted &&
                record.Attributes["kind"] ==
                    SemanticInputKind
                        .OperationInvocation
                        .ToString());
    }

    [Fact]
    public async Task M22I_GanglionCtlOperationUsesV2Contract()
    {
        using var fixture =
            Fixture();

        fixture.Session.Start();

        var handler =
            new LocalControlCommandHandler(
                fixture.Session,
                fixture.Vendor);

        var pipeName =
            $"ganglion-m22-operation-{Guid.NewGuid():N}";

        var server =
            new NamedPipeLocalControlServer(
                pipeName);

        var serverTask =
            Task.Run(
                () =>
                    server.ServeOnce(
                        handler.Handle));

        using var stdout =
            new StringWriter();
        using var stderr =
            new StringWriter();

        var exitCode =
            Ganglion.ControlCli.GanglionControlCli.Run(
                [
                    "--pipe",
                    pipeName,
                    "operation",
                    "TransferCell::Move",
                    "1",
                    "77",
                ],
                stdout,
                stderr);

        await serverTask;

        Assert.Equal(
            0,
            exitCode);
        Assert.Equal(
            string.Empty,
            stderr.ToString());

        var response =
            LocalControlJson.DeserializeResponse(
                stdout.ToString().Trim());

        Assert.True(
            response.Success);
        Assert.Equal(
            LocalControlContract.Version2,
            response.ContractVersion);
        Assert.Equal(
            "TransferCell::Move",
            response.Result["operationId"]);
        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    private static LocalControlRequest Request(
        string version,
        string requestId,
        string command,
        params (string Key, string Value)[] arguments) =>
        new(
            version,
            requestId,
            command,
            arguments.ToDictionary(
                static pair =>
                    pair.Key,
                static pair =>
                    pair.Value,
                StringComparer.Ordinal));

    private static FixtureState Fixture()
    {
        var deployment =
            CompileDeployment();

        var vendor =
            new VirtualVendorAdapter(
                []);

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    deployment.ArtifactBytes,
                    deployment.ManifestBytes,
                    new OutcomeFeedbackBinding(
                        new SemanticInputBindingId(
                            "TransferCell::$outcome-feedback")),
                    new SafetyContextSnapshot(
                        "m22-operation-context",
                        NcsTime.Zero,
                        new NcsTime(
                            long.MaxValue),
                        [],
                        "Simulation")),
                new ReferenceSafetyKernel(
                    new SafetyPolicy(
                        new SafetyPolicyVersion(
                            "m22-operation-policy"),
                        [])),
                vendor,
                store,
                writer);

        return new FixtureState(
            vendor,
            store,
            sink,
            session);
    }

    private static DeploymentBytes CompileDeployment()
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "transfer-cell.ganglion",
                            """
                            ganglion 2;
                            equipment TransferCell {
                                role Axis;
                                operation Move on Axis
                                    intent "MoveAxis"
                                    resource "TransferAxis"
                                    payload "Target=Process"
                                    priority 0;
                            }
                            """),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        Assert.True(
            inspection.IsValid);

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector
                        .CreateManifest(
                            inspection)));

        return new DeploymentBytes(
            artifactBytes,
            manifestBytes);
    }

    private static ExecutionLogRecord[] ParseRecords(
        byte[] bytes) =>
        Encoding.UTF8.GetString(
                bytes)
            .Split(
                '\n',
                StringSplitOptions
                    .RemoveEmptyEntries)
            .Select(
                ExecutionLogCanonical
                    .Deserialize)
            .ToArray();

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record FixtureState(
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        GanglionLocalSession Session)
        : IDisposable
    {
        public ExecutionLogRecord[] Records() =>
            ParseRecords(
                Sink.Bytes);

        public void Dispose() =>
            Session.Dispose();
    }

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
            foreach (var item in
                     value)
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
