using Ganglion.LocalCore;
using Ganglion.LocalControl;

namespace Ganglion.ControlCli;

public static class GanglionControlCli
{
    public const string ToolVersion = "1.0.0";

    public static int Run(
        string[] args,
        TextWriter output,
        TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        try
        {
            var index = 0;
            var pipeName =
                LocalControlContract.DefaultPipeName;

            if (args.Length >= 2 &&
                string.Equals(
                    args[0],
                    "--pipe",
                    StringComparison.Ordinal))
            {
                pipeName =
                    args[1];
                index = 2;
            }

            if (index >= args.Length)
            {
                WriteUsage(error);
                return 2;
            }

            var command =
                args[index]
                    .ToLowerInvariant();

            var commandArgs =
                args
                    .Skip(index + 1)
                    .ToArray();

            var invocation =
                BuildInvocation(
                    command,
                    commandArgs);

            var core =
                GanglionLocalCore.OpenClient(
                    pipeName);

            var result =
                core.Execute(
                    invocation.Command,
                    invocation.Arguments);

            output.WriteLine(
                GanglionLocalCore.SerializeResult(
                    result));

            return result.Success
                ? 0
                : 1;
        }
        catch (ArgumentException exception)
        {
            error.WriteLine(
                exception.Message);

            WriteUsage(error);
            return 2;
        }
        catch (Exception exception)
        {
            error.WriteLine(
                exception.Message);
            return 1;
        }
    }

    private static CommandInvocation
        BuildInvocation(
            string command,
            string[] args)
    {
        var arguments =
            new SortedDictionary<string, string>(
                StringComparer.Ordinal);

        GanglionLocalCoreCommand localCoreCommand;

        switch (command)
        {
            case "status":
                localCoreCommand =
                    GanglionLocalCoreCommand.Status;
                RequireCount(args, 0, 0);
                break;

            case "run":
                localCoreCommand =
                    GanglionLocalCoreCommand.Run;
                RequireCount(args, 0, 0);
                break;

            case "reconcile":
                localCoreCommand =
                    GanglionLocalCoreCommand.Reconcile;
                RequireCount(args, 0, 0);
                break;

            case "disconnect":
                localCoreCommand =
                    GanglionLocalCoreCommand.Disconnect;
                RequireCount(args, 0, 0);
                break;

            case "stop":
                localCoreCommand =
                    GanglionLocalCoreCommand.Stop;
                RequireCount(args, 0, 0);
                break;

            case "set":
                localCoreCommand =
                    GanglionLocalCoreCommand.Set;
                RequireCount(args, 3, 4);
                arguments["signalId"] = args[0];
                arguments["value"] = args[1];
                arguments["logicalTimestampNanoseconds"] =
                    args[2];

                if (args.Length == 4)
                {
                    arguments["quality"] =
                        args[3];
                }

                break;

            case "outcome":
                localCoreCommand =
                    GanglionLocalCoreCommand.Outcome;
                RequireCount(args, 3, 3);
                arguments["executionId"] =
                    args[0];
                arguments["status"] =
                    args[1];
                arguments["logicalTimestampNanoseconds"] =
                    args[2];
                break;

            case "connect":
                localCoreCommand =
                    GanglionLocalCoreCommand.Connect;
                RequireCount(args, 2, 2);
                arguments["generation"] =
                    args[0];
                arguments["logicalTimestampNanoseconds"] =
                    args[1];
                break;

            case "operation":
                localCoreCommand =
                    GanglionLocalCoreCommand.Operation;
                RequireCount(args, 2, 3);
                arguments["operationId"] =
                    args[0];
                arguments["logicalTimestampNanoseconds"] =
                    args[1];

                if (args.Length == 3)
                {
                    arguments["correlationSequence"] =
                        args[2];
                }

                break;

            default:
                throw new ArgumentException(
                    $"Unknown local-control command '{command}'.");
        }

        return new CommandInvocation(
            localCoreCommand,
            arguments);
    }

    private static void RequireCount(
        string[] args,
        int minimum,
        int maximum)
    {
        if (args.Length < minimum ||
            args.Length > maximum)
        {
            throw new ArgumentException(
                "Invalid local-control command argument count.");
        }
    }

    private static void WriteUsage(
        TextWriter writer) =>
        writer.WriteLine(
            "Usage: ganglionctl [--pipe <name>] <status|set|run|outcome|reconcile|connect|disconnect|stop|operation> [arguments]");

    private sealed record CommandInvocation(
        GanglionLocalCoreCommand Command,
        IReadOnlyDictionary<string, string> Arguments);
}
