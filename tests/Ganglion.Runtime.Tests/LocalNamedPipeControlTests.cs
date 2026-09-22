using System.IO.Pipes;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalControl;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class LocalNamedPipeControlTests
{
    [Fact]
    public void M20A_D_ContractsAndDependenciesStaySeparated()
    {
        Assert.Equal("1", LocalControlContract.Version1);
        Assert.Equal("2", LocalControlContract.Version2);
        Assert.Equal("1", LocalControlContract.Version);
        Assert.Equal(
            LocalControlContract.Version2,
            LocalControlContract.CurrentVersion);
        Assert.Equal("1.1.0", Ganglion.Cli.GanglionCli.ToolVersion);

        var localControlReferences = typeof(LocalControlContract)
            .Assembly
            .GetReferencedAssemblies()
            .Select(static item => item.Name)
            .Where(static name =>
                name is not null &&
                name.StartsWith("Ganglion.", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(localControlReferences);

        var controlCliReferences = typeof(Ganglion.ControlCli.Program)
            .Assembly
            .GetReferencedAssemblies()
            .Select(static item => item.Name)
            .ToArray();

        Assert.Contains("Ganglion.LocalCore", controlCliReferences);
        Assert.DoesNotContain("Ganglion.LocalControl", controlCliReferences);
        Assert.DoesNotContain("Ganglion.LocalHost", controlCliReferences);
    }

    [Fact]
    public void M20E_F_CanonicalRequestAndResponseRoundTrip()
    {
        var request = new LocalControlRequest(
            LocalControlContract.Version1,
            "request-1",
            LocalControlCommands.Set,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["z"] = "2",
                ["a"] = "1",
            });

        var requestJson = LocalControlJson.SerializeRequest(request);

        Assert.Equal(
            requestJson,
            LocalControlJson.SerializeRequest(
                LocalControlJson.DeserializeRequest(requestJson)));

        Assert.True(
            requestJson.IndexOf("\"a\":\"1\"", StringComparison.Ordinal) <
            requestJson.IndexOf("\"z\":\"2\"", StringComparison.Ordinal));

        var response = new LocalControlResponse(
            LocalControlContract.Version1,
            "request-1",
            true,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["state"] = "Ready",
                ["a"] = "1",
            },
            null);

        var responseJson = LocalControlJson.SerializeResponse(response);

        Assert.Equal(
            responseJson,
            LocalControlJson.SerializeResponse(
                LocalControlJson.DeserializeResponse(responseJson)));
    }

    [Fact]
    public async Task M20G_MalformedFrameNeverInvokesHandler()
    {
        var pipeName = TestPipeName();
        var server = new NamedPipeLocalControlServer(pipeName);
        var invoked = 0;

        var serverTask = Task.Run(
            () => server.ServeOnce(
                request =>
                {
                    invoked++;
                    return new LocalControlResponse(
                        LocalControlContract.Version,
                        request.RequestId,
                        true,
                        new Dictionary<string, string>(),
                        null);
                }));

        using var pipe = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut);

        pipe.Connect(5000);

        using var writer = new StreamWriter(
            pipe,
            new UTF8Encoding(false),
            1024,
            leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n",
        };

        using var reader = new StreamReader(
            pipe,
            new UTF8Encoding(false, true),
            false,
            1024,
            leaveOpen: true);

        writer.WriteLine("{not-json}");

        var line = reader.ReadLine();
        Assert.NotNull(line);

        var response = LocalControlJson.DeserializeResponse(line);

        Assert.False(response.Success);
        Assert.Equal(string.Empty, response.RequestId);
        Assert.Equal(0, invoked);

        await serverTask;
    }

    [Fact]
    public void M20G_H_InvalidRequestsFailWithoutMutationAndEchoId()
    {
        using var fixture = Fixture("M20Invalid", initialValue: false, allowed: true);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(1, NcsTime.Zero);

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);

        var before = fixture.Store.Bytes!.ToArray();

        var badVersion = handler.Handle(
            Request(
                "bad-version",
                LocalControlCommands.Status,
                version: "999"));

        Assert.False(badVersion.Success);
        Assert.Equal("bad-version", badVersion.RequestId);

        var unknown = handler.Handle(
            Request("unknown", "does-not-exist"));

        Assert.False(unknown.Success);
        Assert.Equal("unknown", unknown.RequestId);

        var invalidSet = handler.Handle(
            Request(
                "bad-set",
                LocalControlCommands.Set,
                ("signalId", "sensor"),
                ("value", "not-bool"),
                ("logicalTimestampNanoseconds", "1")));

        Assert.False(invalidSet.Success);
        Assert.Equal(before, fixture.Store.Bytes);
        Assert.Equal(0, fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public async Task M20I_J_StatusUsesIndependentNamedPipeConnections()
    {
        using var fixture = Fixture("M20Status", initialValue: false, allowed: true);
        fixture.Session.Start();

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);
        var pipeName = TestPipeName();
        var server = new NamedPipeLocalControlServer(pipeName);
        var client = new NamedPipeLocalControlClient(pipeName);

        var first = await SendAsync(
            server,
            handler,
            client,
            Request("status-1", LocalControlCommands.Status));

        var second = await SendAsync(
            server,
            handler,
            client,
            Request("status-2", LocalControlCommands.Status));

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Equal("status-1", first.RequestId);
        Assert.Equal("status-2", second.RequestId);
        Assert.Equal(
            ProductionHostState.Ready.ToString(),
            first.Result["state"]);
        Assert.Equal(first.Result["state"], second.Result["state"]);
    }

    [Fact]
    public void M20L_MissingServerDoesNotChangeProduction()
    {
        using var fixture = Fixture("M20NoServer", initialValue: false, allowed: true);
        fixture.Session.Start();

        var before = HealthSignature(fixture.Session.Health);
        var client = new NamedPipeLocalControlClient(TestPipeName());

        Assert.ThrowsAny<Exception>(
            () => client.Send(
                Request("missing", LocalControlCommands.Status),
                connectTimeoutMilliseconds: 250));

        Assert.Equal(before, HealthSignature(fixture.Session.Health));
    }

    [Fact]
    public async Task M20M_SetAndRunRemainSafetyGated()
    {
        using var fixture = Fixture("M20Safety", initialValue: false, allowed: false);
        fixture.Session.Start();
        fixture.Session.ConnectVendor(1, NcsTime.Zero);

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);
        var pipeName = TestPipeName();
        var server = new NamedPipeLocalControlServer(pipeName);
        var client = new NamedPipeLocalControlClient(pipeName);

        Assert.True(
            (await SendAsync(
                server,
                handler,
                client,
                Request(
                    "set",
                    LocalControlCommands.Set,
                    ("signalId", "sensor"),
                    ("value", "true"),
                    ("logicalTimestampNanoseconds", "1000000"))))
                .Success);

        Assert.True(
            (await SendAsync(
                server,
                handler,
                client,
                Request("run", LocalControlCommands.Run)))
                .Success);

        Assert.Equal(0, fixture.Vendor.ExternalCreateCount);

        var records = fixture.Records();

        Assert.Contains(
            records,
            static record =>
                record.RecordType == ExecutionLogRecordType.SafetyDecision &&
                record.Attributes["allowed"] == "false");

        Assert.DoesNotContain(
            records,
            static record =>
                record.RecordType == ExecutionLogRecordType.ActionDispatched);
    }

    [Fact]
    public void M20N_ConnectDisconnectPreservesGenerationRules()
    {
        using var fixture = Fixture("M20Generation", initialValue: false, allowed: true);
        fixture.Session.Start();

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);

        Assert.True(
            handler.Handle(
                Request(
                    "connect-1",
                    LocalControlCommands.Connect,
                    ("generation", "1"),
                    ("logicalTimestampNanoseconds", "0")))
                .Success);

        Assert.True(
            handler.Handle(
                Request("disconnect-1", LocalControlCommands.Disconnect))
                .Success);

        Assert.True(
            handler.Handle(
                Request(
                    "connect-2",
                    LocalControlCommands.Connect,
                    ("generation", "2"),
                    ("logicalTimestampNanoseconds", "1000000")))
                .Success);

        Assert.True(
            handler.Handle(
                Request("disconnect-2", LocalControlCommands.Disconnect))
                .Success);

        Assert.False(
            handler.Handle(
                Request(
                    "connect-stale",
                    LocalControlCommands.Connect,
                    ("generation", "1"),
                    ("logicalTimestampNanoseconds", "2000000")))
                .Success);
    }

    [Fact]
    public void M20O_OutcomeAndReconciliationPreserveExecutionIdentity()
    {
        using var fixture = PendingActionFixture("M20Outcome");

        var receipt = Assert.Single(fixture.Vendor.Executions);
        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);

        var outcome = handler.Handle(
            Request(
                "outcome",
                LocalControlCommands.Outcome,
                ("executionId", receipt.ExecutionId.Value),
                ("status", ActionOutcomeStatus.Completed.ToString()),
                ("logicalTimestampNanoseconds", "2000000")));

        Assert.True(outcome.Success);
        Assert.Equal(1, fixture.Vendor.ExternalCreateCount);

        fixture.Session.Stop();

        var sink = new MemoryLogSink();
        using var log = new AppendOnlyExecutionLogWriter(sink);
        using var restarted = new GanglionLocalSession(
            Definition(fixture.Deployment, fixture.Module, allowed: true),
            SafetyKernel(allowed: true),
            fixture.Vendor,
            fixture.Store,
            log);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        var restartedHandler = new LocalControlCommandHandler(
            restarted,
            fixture.Vendor);

        var reconciliation = restartedHandler.Handle(
            Request("reconcile", LocalControlCommands.Reconcile));

        Assert.True(reconciliation.Success);
        Assert.Equal(
            ActionLifecycleReconciliationStatus.Completed.ToString(),
            reconciliation.Result["reconciliationStatus"]);
        Assert.Equal(1, fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public async Task M20P_Q_GanglionCtlControlsHostAndStopIsIdempotent()
    {
        using var fixture = Fixture("M20Ctl", initialValue: false, allowed: true);
        fixture.Session.Start();

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);
        var pipeName = TestPipeName();
        var server = new NamedPipeLocalControlServer(pipeName);

        var serverTask = Task.Run(
            () => server.ServeOnce(handler.Handle));

        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = Ganglion.ControlCli.GanglionControlCli.Run(
            ["--pipe", pipeName, "status"],
            stdout,
            stderr);

        await serverTask;

        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, stderr.ToString());

        var response = LocalControlJson.DeserializeResponse(
            stdout.ToString().Trim());

        Assert.True(response.Success);
        Assert.Equal(
            ProductionHostState.Ready.ToString(),
            response.Result["state"]);

        var stop = handler.Handle(
            Request("stop", LocalControlCommands.Stop));

        Assert.True(stop.Success);
        Assert.True(fixture.Session.IsStopped);

        fixture.Session.Stop();
        Assert.True(fixture.Session.IsStopped);
    }

    [Fact]
    public void M20S_TransportMetadataDoesNotEnterCheckpointOrLog()
    {
        using var left = Fixture("M20Metadata", initialValue: false, allowed: true);
        using var right = Fixture(
            "M20Metadata",
            left.Deployment,
            initialValue: false,
            allowed: true);

        RunEquivalentControlSequence(left, "left-request");
        RunEquivalentControlSequence(right, "right-request");

        Assert.Equal(left.Store.Bytes, right.Store.Bytes);
        Assert.Equal(left.Sink.Bytes, right.Sink.Bytes);

        var leftText = Encoding.UTF8.GetString(left.Sink.Bytes);
        var rightText = Encoding.UTF8.GetString(right.Sink.Bytes);

        Assert.DoesNotContain("left-request", leftText, StringComparison.Ordinal);
        Assert.DoesNotContain("right-request", rightText, StringComparison.Ordinal);
    }

    private static void RunEquivalentControlSequence(
        LocalFixture fixture,
        string requestPrefix)
    {
        fixture.Session.Start();

        var handler = new LocalControlCommandHandler(
            fixture.Session,
            fixture.Vendor);

        Assert.True(
            handler.Handle(
                Request(
                    $"{requestPrefix}-connect",
                    LocalControlCommands.Connect,
                    ("generation", "1"),
                    ("logicalTimestampNanoseconds", "0")))
                .Success);

        Assert.True(
            handler.Handle(
                Request(
                    $"{requestPrefix}-set",
                    LocalControlCommands.Set,
                    ("signalId", "sensor"),
                    ("value", "true"),
                    ("logicalTimestampNanoseconds", "1000000")))
                .Success);

        Assert.True(
            handler.Handle(
                Request(
                    $"{requestPrefix}-run",
                    LocalControlCommands.Run))
                .Success);
    }

    private static async Task<LocalControlResponse> SendAsync(
        NamedPipeLocalControlServer server,
        LocalControlCommandHandler handler,
        NamedPipeLocalControlClient client,
        LocalControlRequest request)
    {
        var serverTask = Task.Run(
            () => server.ServeOnce(handler.Handle));

        var response = client.Send(request);
        var served = await serverTask;

        Assert.Equal(
            LocalControlJson.SerializeResponse(served),
            LocalControlJson.SerializeResponse(response));

        return response;
    }

    private static LocalControlRequest Request(
        string requestId,
        string command,
        params (string Key, string Value)[] arguments) =>
        Request(
            requestId,
            command,
            LocalControlContract.Version1,
            arguments);

    private static LocalControlRequest Request(
        string requestId,
        string command,
        string version,
        params (string Key, string Value)[] arguments) =>
        new(
            version,
            requestId,
            command,
            arguments.ToDictionary(
                static pair => pair.Key,
                static pair => pair.Value,
                StringComparer.Ordinal));

    private static string TestPipeName() =>
        $"ganglion-m20-{Guid.NewGuid():N}";

    private static LocalFixture PendingActionFixture(string module)
    {
        var fixture = Fixture(module, initialValue: true, allowed: true);
        fixture.Session.Start();
        fixture.Session.ConnectVendor(1, NcsTime.Zero);
        fixture.Session.RunUntilQuiescent();
        Assert.Single(fixture.Vendor.Executions);
        return fixture;
    }

    private static LocalFixture Fixture(
        string module,
        DeploymentBytes? deployment = null,
        bool initialValue = false,
        bool allowed = true)
    {
        var actualDeployment = deployment ?? CompileDeployment(Program(module));
        var vendor = Vendor(module, initialValue);
        var store = new MemoryCheckpointStore();
        var sink = new MemoryLogSink();
        var writer = new AppendOnlyExecutionLogWriter(sink);
        var session = new GanglionLocalSession(
            Definition(actualDeployment, module, allowed),
            SafetyKernel(allowed),
            vendor,
            store,
            writer);

        return new LocalFixture(
            module,
            actualDeployment,
            vendor,
            store,
            sink,
            session);
    }

    private static LocalSessionDefinition Definition(
        DeploymentBytes deployment,
        string module,
        bool allowed) =>
        new(
            deployment.ArtifactBytes,
            deployment.ManifestBytes,
            FeedbackBinding(module),
            SafetyContext(allowed),
            4096);

    private static VirtualVendorAdapter Vendor(
        string module,
        bool initialValue) =>
        new(
            [
                new VirtualBooleanSignalDefinition(
                    new HardwareBooleanChannelBinding(
                        new HardwareSignalId("sensor"),
                        new BooleanSensoryBinding(
                            new SemanticInputBindingId($"{module}::sensor"),
                            SensoryBindingMode.LevelWithReconciliation,
                            new NeuronId($"{module}::SensorTrue"),
                            new NeuronId($"{module}::SensorFalse"),
                            new NeuronId($"{module}::SensorUnknown"))),
                    initialValue,
                    ObservationQuality.Good,
                    99),
            ]);

    private static OutcomeFeedbackBinding FeedbackBinding(string module) =>
        new(
            new SemanticInputBindingId($"{module}::OutcomeFeedback"),
            AcceptedSourceNeuronId: new NeuronId($"{module}::Outcome"),
            StartedSourceNeuronId: new NeuronId($"{module}::Outcome"),
            CompletedSourceNeuronId: new NeuronId($"{module}::Outcome"),
            FailedSourceNeuronId: new NeuronId($"{module}::Outcome"),
            CancelledSourceNeuronId: new NeuronId($"{module}::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel(bool allowed) =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion("m20-policy"),
                allowed ? ["Permit"] : ["Deny"]));

    private static SafetyContextSnapshot SafetyContext(bool allowed) =>
        new(
            "m20-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(10_000),
            [
                new SafetyFact(
                    allowed ? "Permit" : "Deny",
                    allowed),
            ]);

    private static DeploymentBytes CompileDeployment(string source)
    {
        var compile = GanglionCompiler.Compile(
            new GanglionCompilation(
                [
                    new SourceText("m20.ganglion", source),
                ]));

        Assert.True(
            compile.Success,
            string.Join(
                Environment.NewLine,
                compile.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact = Assert.IsType<CompiledGanglionArtifact>(compile.Artifact);
        var artifactBytes = Encoding.UTF8.GetBytes(
            CanonicalArtifactSerializer.Serialize(artifact));
        var inspection = DeploymentArtifactInspector.Inspect(artifactBytes);

        Assert.True(inspection.IsValid);

        var manifestBytes = Encoding.UTF8.GetBytes(
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(inspection)));

        return new DeploymentBytes(artifactBytes, manifestBytes);
    }

    private static string Program(string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Outcome;
            neuron Output accumulator threshold 1.0;
            connect sensor_output:
                SensorTrue -> Output
                weight 1.0
                delay 0ms;
            action Act
                from Output
                intent "Run"
                resource "Tool"
                payload "Payload";
        }
        """;

    private static ExecutionLogRecord[] ParseRecords(byte[] bytes) =>
        Encoding.UTF8.GetString(bytes)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(ExecutionLogCanonical.Deserialize)
            .ToArray();

    private static string HealthSignature(ProductionHostHealth health) =>
        string.Join(
            "|",
            health.State,
            health.ControlState,
            health.HardwareState,
            health.CurrentLogicalTime?.Nanoseconds,
            health.PendingExecutionCount,
            health.Fault?.Kind);

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record LocalFixture(
        string Module,
        DeploymentBytes Deployment,
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        GanglionLocalSession Session)
        : IDisposable
    {
        public ExecutionLogRecord[] Records() =>
            ParseRecords(Sink.Bytes);

        public void Dispose() =>
            Session.Dispose();
    }

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; private set; }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(ReadOnlySpan<byte> bytes)
        {
            Bytes = bytes.ToArray();
        }
    }

    private sealed class MemoryLogSink
        : IExecutionLogSink
    {
        private readonly List<byte> bytes = [];

        public byte[] Bytes => bytes.ToArray();

        public void Append(ReadOnlySpan<byte> value)
        {
            foreach (var item in value)
                bytes.Add(item);
        }

        public void Dispose()
        {
        }
    }
}
