using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.Operator;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22OperatorUiTests
    : IDisposable
{
    private readonly string root;

    public M22OperatorUiTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-operator",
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
    public void M22AN_AO_OperatorRequiresExactArtifactAndReferencesOnlyLocalCore()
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
                "gate",
                generated);

        using var session =
            fixture.Session;

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        session.ConnectVendor(
            1,
            NcsTime.Zero);

        var pipeName =
            $"ganglion-m22-operator-gate-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipeName);

        var controller =
            new OperatorController(
                owner,
                descriptor);

        var state =
            controller.Refresh();

        Assert.True(
            state.ControlsEnabled,
            state.ControlBlockReason);

        Assert.Equal(
            generated.Artifact
                .ArtifactVersion
                .Value,
            state.Description!
                .ArtifactVersion);

        Assert.Equal(
            [
                "Stocker::MoveX",
                "Stocker::MoveY",
                "Stocker::MoveZ",
            ],
            state.Operations
                .Select(
                    static item =>
                        item.Id)
                .ToArray());

        var mismatched =
            descriptor with
            {
                ArtifactVersion =
                    "sha256:mismatch",
            };

        var blocked =
            new OperatorController(
                owner,
                mismatched)
            .Refresh();

        Assert.False(
            blocked.ControlsEnabled);

        Assert.Contains(
            "ArtifactVersion",
            blocked.ControlBlockReason,
            StringComparison.Ordinal);

        var references =
            typeof(OperatorController)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        Assert.Contains(
            "Ganglion.LocalCore",
            references);

        foreach (var forbidden in
                 new[]
                 {
                     "Ganglion.Runtime",
                     "Ganglion.Hosting",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Hardware",
                     "Ganglion.Production",
                     "Ganglion.LocalControl",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }
    }

    [Fact]
    public void M22AQ_AR_SafetyDenialAndUnknownStaleEvidenceRemainVisibleWithoutBypass()
    {
        var seed =
            LoadCommittedSeed();

        var deniedSeed =
            seed with
            {
                Safety =
                    seed.Safety with
                    {
                        ContextVersion =
                            "stocker-operator-denied",
                        Facts =
                            new Dictionary<string, bool>(
                                StringComparer.Ordinal)
                            {
                                ["EmergencyStopHealthy"] =
                                    true,
                                ["PermitMotion"] =
                                    false,
                            },
                    },
            };

        var generated =
            EquipmentProjectGenerator.Generate(
                deniedSeed);

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "denied",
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
                $"ganglion-m22-operator-denied-{Guid.NewGuid():N}");

        var controller =
            new OperatorController(
                owner,
                descriptor);

        var state =
            controller.Refresh();

        var rendered =
            Render(
                state);

        Assert.Contains(
            "PermitMotion=false",
            rendered,
            StringComparison.Ordinal);

        Assert.True(
            state.ControlsEnabled);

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

        Assert.Equal(
            0,
            fixture.Vendor
                .ExternalCreateCount);

        var setUnknown =
            owner.Execute(
                GanglionLocalCoreCommand.Set,
                Arguments(
                    ("signalId", "x-axis-ready"),
                    ("value", "true"),
                    ("logicalTimestampNanoseconds", "1"),
                    ("quality", "Unknown")));

        Assert.True(
            setUnknown.Success,
            setUnknown.Error);

        var unknown =
            Render(
                controller.Refresh());

        Assert.Contains(
            "Stocker::XAxisReady",
            unknown,
            StringComparison.Ordinal);

        Assert.Contains(
            "value=Unknown quality=Unknown",
            unknown,
            StringComparison.Ordinal);

        var disconnected =
            owner.Disconnect();

        Assert.True(
            disconnected.Success,
            disconnected.Error);

        var stale =
            Render(
                controller.Refresh());

        Assert.Contains(
            "evidence=Stale",
            stale,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task M22AP_OperatorClientSelectionUsesSameLocalCoreOperationContract()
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
                "client",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        var pipeName =
            $"ganglion-m22-operator-client-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipeName);

        using var client =
            GanglionLocalCore.OpenClient(
                pipeName);

        var controller =
            new OperatorController(
                client,
                descriptor);

        var refreshServe =
            ServeOnce(
                owner);

        var state =
            controller.Refresh(
                1000);

        await refreshServe;

        Assert.Equal(
            GanglionLocalReadConnectionState.Connected,
            state.ConnectionState);

        Assert.True(
            state.ControlsEnabled,
            state.ControlBlockReason);

        var operationServe =
            ServeOnce(
                owner);

        var admission =
            controller.InvokeOperation(
                1);

        await operationServe;

        Assert.True(
            admission.Success,
            admission.Error);

        Assert.Equal(
            "Stocker::MoveX",
            admission.Result[
                "operationId"]);

        Assert.Equal(
            0,
            fixture.Vendor
                .ExternalCreateCount);

        var runServe =
            ServeOnce(
                owner);

        var run =
            controller.Run();

        await runServe;

        Assert.True(
            run.Success,
            run.Error);

        Assert.Equal(
            1,
            fixture.Vendor
                .ExternalCreateCount);

        var recentServe =
            ServeOnce(
                owner);

        var recent =
            controller.Refresh(
                1000);

        await recentServe;

        Assert.Equal(
            "Stocker::MoveX",
            recent.Description!
                .RecentOperation!
                .OperationId);
    }

    [Fact]
    public async Task M22AS_AT_OperatorExecutableSupportsClientAndCompactOwnerWithoutRawIds()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var ownerDirectory =
            Path.Combine(
                root,
                "compact");

        var ownerPipe =
            $"ganglion-m22-operator-owner-{Guid.NewGuid():N}";

        WriteGeneratedProject(
            generated,
            ownerDirectory,
            ownerPipe);

        var ownerOutput =
            new StringWriter();

        var ownerError =
            new StringWriter();

        var ownerExit =
            GanglionOperator.Run(
                [
                    Path.Combine(
                        ownerDirectory,
                        "operator-ui.json"),
                    "--mode",
                    "Owner",
                    "--owner-config",
                    Path.Combine(
                        ownerDirectory,
                        "local-host.json"),
                ],
                new StringReader(
                    "q\n"),
                ownerOutput,
                ownerError);

        Assert.Equal(
            0,
            ownerExit);

        Assert.Equal(
            string.Empty,
            ownerError.ToString());

        Assert.Contains(
            "connection=Owner",
            ownerOutput.ToString(),
            StringComparison.Ordinal);

        Assert.Contains(
            "[1] Stocker::MoveX",
            ownerOutput.ToString(),
            StringComparison.Ordinal);

        var fixture =
            CreateFixture(
                "client-app",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        var clientPipe =
            $"ganglion-m22-operator-app-client-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                clientPipe);

        var serve =
            ServeOnce(
                owner);

        var clientOutput =
            new StringWriter();

        var clientError =
            new StringWriter();

        var clientExit =
            GanglionOperator.Run(
                [
                    Path.Combine(
                        ownerDirectory,
                        "operator-ui.json"),
                    "--mode",
                    "Client",
                    "--pipe",
                    clientPipe,
                ],
                new StringReader(
                    "q\n"),
                clientOutput,
                clientError);

        await serve;

        Assert.Equal(
            0,
            clientExit);

        Assert.Equal(
            string.Empty,
            clientError.ToString());

        Assert.Contains(
            "connection=Connected",
            clientOutput.ToString(),
            StringComparison.Ordinal);

        Assert.Contains(
            "controls=enabled",
            clientOutput.ToString(),
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "$observation:",
            clientOutput.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void M22AM_OperatorDescriptorParserRejectsUnknownPropertiesAndBrokenReferences()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var json =
            GeneratedFile(
                generated,
                "operator-ui.json");

        var unknownProperty =
            json.Replace(
                "\"schemaVersion\": 1,",
                "\"schemaVersion\": 1,\n  \"unknown\": true,",
                StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(
            () =>
                OperatorUiDescriptorLoader.Deserialize(
                    unknownProperty));

        var brokenRole =
            json.Replace(
                "\"roleId\": \"Stocker::XAxis\"",
                "\"roleId\": \"Stocker::Missing\"",
                StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(
            () =>
                OperatorUiDescriptorLoader.Deserialize(
                    brokenRole));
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
                new AppendOnlyExecutionLogWriter(
                    new MemoryLogSink()));

        return new Fixture(
            vendor,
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

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;

    private static void WriteGeneratedProject(
        GeneratedEquipmentProject generated,
        string directory,
        string pipeName)
    {
        Directory.CreateDirectory(
            directory);

        foreach (var file in
                 generated.Files)
        {
            var content =
                file.FileName ==
                    "local-host.json"
                    ? file.Content.Replace(
                        "\"controlPipeName\": \"ganglion-local\"",
                        $"\"controlPipeName\": \"{pipeName}\"",
                        StringComparison.Ordinal)
                    : file.Content;

            File.WriteAllText(
                Path.Combine(
                    directory,
                    file.FileName),
                content,
                new UTF8Encoding(false));
        }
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

    private sealed record Fixture(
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
