using Ganglion.LocalCore;

namespace Ganglion.Operator;

public static class GanglionOperator
{
    public const string ToolVersion =
        "1.0.0";

    public static int Run(
        string[] args,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(
            args);
        ArgumentNullException.ThrowIfNull(
            input);
        ArgumentNullException.ThrowIfNull(
            output);
        ArgumentNullException.ThrowIfNull(
            error);

        try
        {
            var options =
                OperatorStartupOptions.Parse(
                    args);

            var descriptor =
                OperatorUiDescriptorLoader.Load(
                    options.DescriptorPath);

            if (options.Mode ==
                GanglionLocalCoreMode.Owner)
            {
                using var owner =
                    GanglionLocalCoreOwnerHost.Open(
                        options.OwnerConfigurationPath!);

                return RunInteractive(
                    owner.Core,
                    descriptor,
                    input,
                    output);
            }

            using var client =
                GanglionLocalCore.OpenClient(
                    options.PipeName);

            return RunInteractive(
                client,
                descriptor,
                input,
                output);
        }
        catch (ArgumentException exception)
        {
            error.WriteLine(
                exception.Message);
            WriteUsage(
                error);
            return 2;
        }
        catch (Exception exception)
        {
            error.WriteLine(
                exception.Message);
            return 1;
        }
    }

    public static int RunInteractive(
        GanglionLocalCore core,
        OperatorUiDescriptor descriptor,
        TextReader input,
        TextWriter output)
    {
        var controller =
            new OperatorController(
                core,
                descriptor);

        while (true)
        {
            var state =
                controller.Refresh();

            OperatorConsoleRenderer.Render(
                state,
                output);

            output.WriteLine(
                "controls: <number>=Operation r=Run q=Quit");
            output.Write(
                "> ");

            var command =
                input.ReadLine();

            if (command is null ||
                string.Equals(
                    command.Trim(),
                    "q",
                    StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (string.Equals(
                    command.Trim(),
                    "r",
                    StringComparison.OrdinalIgnoreCase))
            {
                WriteResult(
                    controller.Run(),
                    output);
                continue;
            }

            if (int.TryParse(
                    command.Trim(),
                    out var selection))
            {
                WriteResult(
                    controller.InvokeOperation(
                        selection),
                    output);
                continue;
            }

            output.WriteLine(
                "invalidSelection");
        }
    }

    private static void WriteResult(
        GanglionLocalCoreResult result,
        TextWriter output)
    {
        output.WriteLine(
            result.Success
                ? "result=accepted"
                : $"result=rejected error={result.Error}");
    }

    private static void WriteUsage(
        TextWriter writer) =>
        writer.WriteLine(
            "Usage: Ganglion.Operator <operator-ui.json> [--mode Client|Owner] [--pipe <name>] [--owner-config <local-host.json>]");

    private sealed record OperatorStartupOptions(
        string DescriptorPath,
        GanglionLocalCoreMode Mode,
        string PipeName,
        string? OwnerConfigurationPath)
    {
        public static OperatorStartupOptions Parse(
            string[] args)
        {
            if (args.Length == 0 ||
                string.IsNullOrWhiteSpace(
                    args[0]))
            {
                throw new ArgumentException(
                    "operator-ui.json path is required.");
            }

            var descriptorPath =
                args[0];

            var mode =
                GanglionLocalCoreMode.Client;

            var pipeName =
                GanglionLocalCore.DefaultPipeName;

            string? ownerConfigurationPath =
                null;

            for (var index = 1;
                 index < args.Length;
                 index++)
            {
                switch (args[index])
                {
                    case "--mode":
                        mode =
                            Enum.Parse<GanglionLocalCoreMode>(
                                RequireValue(
                                    args,
                                    ref index,
                                    "--mode"),
                                ignoreCase: true);
                        break;

                    case "--pipe":
                        pipeName =
                            RequireValue(
                                args,
                                ref index,
                                "--pipe");
                        break;

                    case "--owner-config":
                        ownerConfigurationPath =
                            RequireValue(
                                args,
                                ref index,
                                "--owner-config");
                        break;

                    default:
                        throw new ArgumentException(
                            $"Unknown operator option '{args[index]}'.");
                }
            }

            if (mode ==
                    GanglionLocalCoreMode.Owner &&
                string.IsNullOrWhiteSpace(
                    ownerConfigurationPath))
            {
                throw new ArgumentException(
                    "Owner mode requires --owner-config <local-host.json>.");
            }

            if (mode ==
                    GanglionLocalCoreMode.Client &&
                ownerConfigurationPath is not null)
            {
                throw new ArgumentException(
                    "--owner-config is valid only in Owner mode.");
            }

            return new OperatorStartupOptions(
                descriptorPath,
                mode,
                pipeName,
                ownerConfigurationPath);
        }

        private static string RequireValue(
            string[] args,
            ref int index,
            string option)
        {
            index++;

            if (index >= args.Length ||
                string.IsNullOrWhiteSpace(
                    args[index]))
            {
                throw new ArgumentException(
                    $"Operator option '{option}' requires a value.");
            }

            return args[index];
        }
    }
}
