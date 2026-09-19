using Ganglion.Core;
using Ganglion.LocalControl;
using Ganglion.Production;

namespace Ganglion.LocalHost;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: Ganglion.LocalHost <local-host.json>");
            return 2;
        }

        try
        {
            return Run(args[0]);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static int Run(string configurationPath)
    {
        var configuration = LocalHostFileConfiguration.Load(configurationPath);
        var vendor = configuration.CreateVirtualVendor();
        var checkpointStore = new FileRecoveryCheckpointStore(configuration.CheckpointPath);

        using var log = new AppendOnlyExecutionLogWriter(
            new FileExecutionLogSink(configuration.ExecutionLogPath));

        using var session = new GanglionLocalSession(
            new LocalSessionDefinition(
                File.ReadAllBytes(configuration.ArtifactPath),
                File.ReadAllBytes(configuration.ManifestPath),
                configuration.CreateOutcomeFeedback(),
                configuration.CreateSafetyContext(),
                configuration.MaxTimestampStepsPerRun),
            configuration.CreateSafetyKernel(),
            vendor,
            checkpointStore,
            log);

        using var cancellation = new CancellationTokenSource();

        Console.CancelKeyPress +=
            (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                cancellation.Cancel();
            };

        var health = session.Start();
        PrintHealth(health);

        if (health.State == ProductionHostState.Ready)
        {
            session.ConnectVendor(
                configuration.ConnectionGeneration,
                new NcsTime(configuration.InitialLogicalTimeNanoseconds));
        }

        var handler = new LocalControlCommandHandler(session, vendor);
        var server = new NamedPipeLocalControlServer(configuration.ControlPipeName);

        Console.WriteLine($"controlPipe={configuration.ControlPipeName}");

        try
        {
            while (!session.IsStopped &&
                   !cancellation.IsCancellationRequested)
            {
                server.ServeOnce(
                    handler.Handle,
                    cancellation.Token);
            }
        }
        catch (OperationCanceledException)
            when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            if (!session.IsStopped)
            {
                session.Stop();
            }
        }

        return session.Health.State == ProductionHostState.Faulted ? 1 : 0;
    }

    private static void PrintHealth(ProductionHostHealth health) =>
        Console.WriteLine(
            $"state={health.State} control={health.ControlState} hardware={health.HardwareState} logical={health.CurrentLogicalTime?.Nanoseconds}");
}
