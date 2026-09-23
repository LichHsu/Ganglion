using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.ControlCli;
using Ganglion.Core;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Operator;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22OperatorValidationTests
    : IDisposable
{
    private readonly string root;

    public M22OperatorValidationTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-ui-validation",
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
    public async Task M22AU_OperatorAndGanglionCtlProduceEquivalentOperationAdmission()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var operatorFixture =
            CreateFixture(
                "operator",
                generated);

        var cliFixture =
            CreateFixture(
                "cli",
                generated);

        using var operatorSession =
            operatorFixture.Session;

        using var cliSession =
            cliFixture.Session;

        operatorSession.Start();
        cliSession.Start();

        operatorSession.ConnectVendor(
            1,
            NcsTime.Zero);

        cliSession.ConnectVendor(
            1,
            NcsTime.Zero);

        var operatorPipe =
            $"ganglion-m22-ui-operator-{Guid.NewGuid():N}";

        var cliPipe =
            $"ganglion-m22-ui-cli-{Guid.NewGuid():N}";

        using var operatorOwner =
            GanglionLocalCore.OpenOwner(
                operatorSession,
                operatorFixture.Vendor,
                operatorPipe);

        using var cliOwner =
            GanglionLocalCore.OpenOwner(
                cliSession,
                cliFixture.Vendor,
                cliPipe);

        using var operatorClient =
            GanglionLocalCore.OpenClient(
                operatorPipe);

        var controller =
            new OperatorController(
                operatorClient,
                descriptor);

        var refreshServe =
            ServeOnce(
                operatorOwner);

        var state =
            controller.Refresh(
                1000);

        await refreshServe;

        Assert.True(
            state.ControlsEnabled,
            state.ControlBlockReason);

        var operatorServe =
            ServeOnce(
                operatorOwner);

        var operatorAdmission =
            controller.InvokeOperation(
                1);

        await operatorServe;

        var cliOutput =
            new StringWriter();

        var cliError =
            new StringWriter();

        var cliServe =
            ServeOnce(
                cliOwner);

        var cliExit =
            GanglionControlCli.Run(
                [
                    "--pipe",
                    cliPipe,
                    "operation",
                    "Stocker::MoveX",
                    "0",
                ],
                cliOutput,
                cliError);

        await cliServe;

        Assert.Equal(
            0,
            cliExit);

        Assert.Equal(
            string.Empty,
            cliError.ToString());

        var operatorDescription =
            operatorOwner
                .Describe()
                .Description!;

        var cliDescription =
            cliOwner
                .Describe()
                .Description!;

        Assert.Equal(
            "Stocker::MoveX",
            operatorAdmission.Result[
                "operationId"]);

        Assert.Equal(
            operatorDescription.RecentOperation,
            cliDescription.RecentOperation);

        Assert.Equal(
            operatorFixture.Store.Bytes,
            cliFixture.Store.Bytes);

        Assert.Equal(
            operatorFixture.Sink.Bytes,
            cliFixture.Sink.Bytes);

        Assert.Equal(
            0,
            operatorFixture.Vendor
                .ExternalCreateCount);

        Assert.Equal(
            0,
            cliFixture.Vendor
                .ExternalCreateCount);
    }

    [Fact]
    public void M22AU_RepeatedOperatorPilotProducesIdenticalSemanticAndEvidenceBoundaries()
    {
        var first =
            RunOwnerOperatorScenario(
                "first");

        var second =
            RunOwnerOperatorScenario(
                "second");

        Assert.Equal(
            first.OperationId,
            second.OperationId);

        Assert.Equal(
            first.OperationInvocationId,
            second.OperationInvocationId);

        Assert.Equal(
            first.RootSpikeSequence,
            second.RootSpikeSequence);

        Assert.Equal(
            first.ExecutionId,
            second.ExecutionId);

        Assert.Equal(
            first.IntentId,
            second.IntentId);

        Assert.Equal(
            first.CorrelationSequence,
            second.CorrelationSequence);

        Assert.Equal(
            first.CheckpointBytes,
            second.CheckpointBytes);

        Assert.Equal(
            first.LogBytes,
            second.LogBytes);

        Assert.Equal(
            first.LogRootHash,
            second.LogRootHash);
    }

    [Fact]
    public void M22AU_MetadataRenderingAndUnavailableStateAreExplicitWithoutGuessing()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "unavailable",
                generated);

        using var session =
            fixture.Session;

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                $"ganglion-m22-ui-unavailable-{Guid.NewGuid():N}");

        var controller =
            new OperatorController(
                owner,
                descriptor);

        var unavailable =
            controller.Refresh();

        var unavailableText =
            Render(
                unavailable);

        Assert.False(
            unavailable.ControlsEnabled);

        Assert.Contains(
            "equipment=Unavailable",
            unavailableText,
            StringComparison.Ordinal);

        Assert.Contains(
            "controls=disabled",
            unavailableText,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "value=true",
            unavailableText,
            StringComparison.Ordinal);

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        var available =
            controller.Refresh();

        var availableText =
            Render(
                available);

        Assert.True(
            available.ControlsEnabled,
            available.ControlBlockReason);

        foreach (var operation in
                 descriptor.Equipment.Operations)
        {
            Assert.Contains(
                operation.Id,
                availableText,
                StringComparison.Ordinal);
        }

        foreach (var observation in
                 descriptor.Equipment.Observations)
        {
            Assert.Contains(
                observation.Id,
                availableText,
                StringComparison.Ordinal);
        }

        foreach (var condition in
                 descriptor.Equipment.Conditions)
        {
            Assert.Contains(
                condition.Id,
                availableText,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "$observation:",
            availableText,
            StringComparison.Ordinal);
    }

    private OperatorScenarioEvidence
        RunOwnerOperatorScenario(
            string name)
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                name,
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                $"ganglion-m22-ui-determinism-{name}-{Guid.NewGuid():N}");

        var controller =
            new OperatorController(
                owner,
                descriptor);

        var state =
            controller.Refresh();

        Assert.True(
            state.ControlsEnabled,
            state.ControlBlockReason);

        var admission =
            controller.InvokeOperation(
                1);

        Assert.True(
            admission.Success,
            admission.Error);

        var run =
            controller.Run();

        Assert.True(
            run.Success,
            run.Error);

        var execution =
            Assert.Single(
                fixture.Vendor.Executions);

        var description =
            owner.Describe()
                .Description!;

        return new OperatorScenarioEvidence(
            admission.Result[
                "operationId"],
            admission.Result[
                "operationInvocationId"],
            admission.Result[
                "rootSpikeSequence"],
            execution.ExecutionId.Value,
            execution.IntentId.Value,
            execution.CorrelationSequence,
            fixture.Store.Bytes!,
            fixture.Sink.Bytes,
            description.Host.LogRootHash);
    }

    private Fixture CreateFixture(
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
                new AppendOnlyExecutionLogWriter(
                    sink));

        return new Fixture(
            vendor,
            store,
            sink,
            session);
    }

    private static Task ServeOnce(
        GanglionLocalCore owner) =>
        Task.Run(
            () =>
                owner.ServeOnce(
                    TestContext.Current
                        .CancellationToken),
            TestContext.Current
                .CancellationToken);

    private static string Render(
        OperatorViewState state)
    {
        var writer =
            new StringWriter();

        OperatorConsoleRenderer.Render(
            state,
            writer);

        return writer.ToString();
    }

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

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;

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

    private sealed record Fixture(
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        GanglionLocalSession Session);

    private sealed record OperatorScenarioEvidence(
        string OperationId,
        string OperationInvocationId,
        string RootSpikeSequence,
        string ExecutionId,
        string IntentId,
        ulong CorrelationSequence,
        byte[] CheckpointBytes,
        byte[] LogBytes,
        string LogRootHash);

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
            ReadOnlySpan<byte> value)
        {
            Bytes =
                value.ToArray();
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
