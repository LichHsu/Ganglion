using System.Text;
using System.Text.Json;

namespace Ganglion.VendorConformance;

public static class Program
{
    public static int Main(
        string[] args)
    {
        try
        {
            string? outputPath =
                null;

            for (var index = 0;
                 index < args.Length;
                 index++)
            {
                if (args[index] !=
                    "--output" ||
                    index + 1 >=
                    args.Length)
                {
                    throw new ArgumentException(
                        "Usage: Ganglion.VendorConformance [--output <report.json>]");
                }

                outputPath =
                    args[++index];
            }

            var report =
                VendorConformanceRunner.Run(
                    static () =>
                        new VirtualVendorConformanceDriver());

            var json =
                JsonSerializer.Serialize(
                    report,
                    new JsonSerializerOptions
                    {
                        PropertyNamingPolicy =
                            JsonNamingPolicy.CamelCase,
                        WriteIndented = true,
                    });

            if (outputPath is not null)
            {
                var directory =
                    Path.GetDirectoryName(
                        outputPath);

                if (!string.IsNullOrEmpty(
                        directory))
                {
                    Directory.CreateDirectory(
                        directory);
                }

                File.WriteAllText(
                    outputPath,
                    json + Environment.NewLine,
                    new UTF8Encoding(
                        encoderShouldEmitUTF8Identifier:
                            false));
            }

            Console.WriteLine(
                json);

            return report.Passed
                ? 0
                : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(
                exception.Message);

            return 1;
        }
    }
}
