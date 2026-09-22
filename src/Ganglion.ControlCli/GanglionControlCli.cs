using Ganglion.LocalControl;

namespace Ganglion.ControlCli;

public static class GanglionControlCli
{
    public const string ToolVersion = "1.0.0";

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        try
        {
            var index = 0;
            var pipeName = LocalControlContract.DefaultPipeName;
            if (args.Length >= 2 && string.Equals(args[0], "--pipe", StringComparison.Ordinal))
            {
                pipeName = args[1];
                index = 2;
            }

            if (index >= args.Length)
            {
                WriteUsage(error);
                return 2;
            }

            var command = args[index].ToLowerInvariant();
            var commandArgs = args.Skip(index + 1).ToArray();
            var request = BuildRequest(command, commandArgs);
            var response = new NamedPipeLocalControlClient(pipeName).Send(request);
            output.WriteLine(LocalControlJson.SerializeResponse(response));
            return response.Success ? 0 : 1;
        }
        catch (ArgumentException exception)
        {
            error.WriteLine(exception.Message);
            WriteUsage(error);
            return 2;
        }
        catch (Exception exception)
        {
            error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static LocalControlRequest BuildRequest(string command, string[] args)
    {
        var arguments = new SortedDictionary<string, string>(StringComparer.Ordinal);
        switch (command)
        {
            case LocalControlCommands.Status:
            case LocalControlCommands.Run:
            case LocalControlCommands.Reconcile:
            case LocalControlCommands.Disconnect:
            case LocalControlCommands.Stop:
                RequireCount(args, 0, 0);
                break;
            case LocalControlCommands.Set:
                RequireCount(args, 3, 4);
                arguments["signalId"] = args[0];
                arguments["value"] = args[1];
                arguments["logicalTimestampNanoseconds"] = args[2];
                if (args.Length == 4) arguments["quality"] = args[3];
                break;
            case LocalControlCommands.Outcome:
                RequireCount(args, 3, 3);
                arguments["executionId"] = args[0];
                arguments["status"] = args[1];
                arguments["logicalTimestampNanoseconds"] = args[2];
                break;
            case LocalControlCommands.Connect:
                RequireCount(args, 2, 2);
                arguments["generation"] = args[0];
                arguments["logicalTimestampNanoseconds"] = args[1];
                break;
            case LocalControlCommands.Operation:
                RequireCount(args, 2, 3);
                arguments["operationId"] = args[0];
                arguments["logicalTimestampNanoseconds"] = args[1];
                if (args.Length == 3)
                    arguments["correlationSequence"] = args[2];
                break;
            default:
                throw new ArgumentException($"Unknown local-control command '{command}'.");
        }

        return new LocalControlRequest(
            LocalControlContract.CurrentVersion,
            "ganglionctl",
            command,
            arguments);
    }

    private static void RequireCount(string[] args, int minimum, int maximum)
    {
        if (args.Length < minimum || args.Length > maximum)
            throw new ArgumentException("Invalid local-control command argument count.");
    }

    private static void WriteUsage(TextWriter writer) =>
        writer.WriteLine("Usage: ganglionctl [--pipe <name>] <status|set|run|outcome|reconcile|connect|disconnect|stop|operation> [arguments]");
}
