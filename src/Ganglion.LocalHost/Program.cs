using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Production;
using Ganglion.Vendors.Virtual;

namespace Ganglion.LocalHost;

public static class Program
{
    public static int Main(
        string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine(
                "Usage: Ganglion.LocalHost <local-host.json>");
            return 2;
        }

        try
        {
            return Run(
                args[0]);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(
                exception.Message);
            return 1;
        }
    }

    private static int Run(
        string configurationPath)
    {
        var configuration =
            LocalHostFileConfiguration.Load(
                configurationPath);

        var vendor =
            configuration.CreateVirtualVendor();

        var checkpointStore =
            new FileRecoveryCheckpointStore(
                configuration.CheckpointPath);

        using var log =
            new AppendOnlyExecutionLogWriter(
                new FileExecutionLogSink(
                    configuration.ExecutionLogPath));

        using var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    File.ReadAllBytes(
                        configuration.ArtifactPath),
                    File.ReadAllBytes(
                        configuration.ManifestPath),
                    configuration.CreateOutcomeFeedback(),
                    configuration.CreateSafetyContext(),
                    configuration.MaxTimestampStepsPerRun),
                configuration.CreateSafetyKernel(),
                vendor,
                checkpointStore,
                log);

        var gate =
            new object();

        Console.CancelKeyPress +=
            (_, eventArgs) =>
            {
                eventArgs.Cancel = true;

                lock (gate)
                {
                    if (!session.IsStopped)
                    {
                        session.Stop();
                    }
                }
            };

        lock (gate)
        {
            var health =
                session.Start();

            PrintHealth(
                health);

            if (health.State ==
                ProductionHostState.Ready)
            {
                session.ConnectVendor(
                    configuration.ConnectionGeneration,
                    new NcsTime(
                        configuration.InitialLogicalTimeNanoseconds));
            }
        }

        while (!session.IsStopped)
        {
            Console.Write("> ");

            var line =
                Console.ReadLine();

            if (line is null)
            {
                lock (gate)
                {
                    if (!session.IsStopped)
                    {
                        session.Stop();
                    }
                }

                break;
            }

            var parts =
                line.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

            if (parts.Length == 0)
            {
                continue;
            }

            lock (gate)
            {
                if (session.IsStopped)
                {
                    break;
                }

                if (!ExecuteCommand(
                        parts,
                        session,
                        vendor))
                {
                    session.Stop();
                    break;
                }
            }
        }

        return session.Health.State ==
            ProductionHostState.Faulted
            ? 1
            : 0;
    }

    private static bool ExecuteCommand(
        string[] parts,
        GanglionLocalSession session,
        VirtualVendorAdapter vendor)
    {
        switch (parts[0].ToLowerInvariant())
        {
            case "set":
                RequireLength(
                    parts,
                    4,
                    5);

                var quality =
                    parts.Length == 5
                        ? Enum.Parse<ObservationQuality>(
                            parts[4],
                            ignoreCase: true)
                        : ObservationQuality.Good;

                vendor.SetBoolean(
                    new HardwareSignalId(
                        parts[1]),
                    bool.Parse(
                        parts[2]),
                    quality,
                    new NcsTime(
                        long.Parse(
                            parts[3],
                            CultureInfo.InvariantCulture)));

                session.DrainVendorFrames();
                return true;

            case "run":
                session.RunUntilQuiescent();
                return true;

            case "reconcile":
                session.Reconcile();
                return true;

            case "disconnect":
                session.DisconnectVendor();
                return true;

            case "connect":
                RequireLength(
                    parts,
                    3,
                    3);

                session.ConnectVendor(
                    ulong.Parse(
                        parts[1],
                        CultureInfo.InvariantCulture),
                    new NcsTime(
                        long.Parse(
                            parts[2],
                            CultureInfo.InvariantCulture)));

                return true;

            case "outcome":
                RequireLength(
                    parts,
                    4,
                    4);

                var executionId =
                    new ActionExecutionId(
                        parts[1]);

                var receipt =
                    vendor.Executions.Single(
                        item =>
                            item.ExecutionId ==
                            executionId);

                var status =
                    Enum.Parse<ActionOutcomeStatus>(
                        parts[2],
                        ignoreCase: true);

                var timestamp =
                    new NcsTime(
                        long.Parse(
                            parts[3],
                            CultureInfo.InvariantCulture));

                var outcome =
                    new ActionOutcome(
                        new ActionOutcomeId(
                            $"{executionId.Value}/{status.ToString().ToLowerInvariant()}/{timestamp.Nanoseconds.ToString(CultureInfo.InvariantCulture)}"),
                        executionId,
                        receipt.IntentId,
                        status,
                        timestamp,
                        receipt.CorrelationSequence);

                vendor.RecordOutcome(
                    outcome);

                session.SubmitOutcome(
                    outcome);

                return true;

            case "status":
                PrintHealth(
                    session.Health);
                return true;

            case "quit":
            case "stop":
                return false;

            default:
                Console.Error.WriteLine(
                    "Commands: set, run, outcome, reconcile, connect, disconnect, status, quit");
                return true;
        }
    }

    private static void RequireLength(
        string[] parts,
        int minimum,
        int maximum)
    {
        if (parts.Length < minimum ||
            parts.Length > maximum)
        {
            throw new ArgumentException(
                "Invalid command argument count.");
        }
    }

    private static void PrintHealth(
        ProductionHostHealth health) =>
        Console.WriteLine(
            $"state={health.State} control={health.ControlState} hardware={health.HardwareState} logical={health.CurrentLogicalTime?.Nanoseconds}");
}
