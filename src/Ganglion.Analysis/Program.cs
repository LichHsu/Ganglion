using System.Text;
using System.Text.Json;

namespace Ganglion.Analysis;

public static class Program
{
    public static int Main(
        string[] args)
    {
        if (args.Length == 0 ||
            !string.Equals(
                args[0],
                "compile",
                StringComparison.Ordinal))
        {
            Usage();
            return 2;
        }

        try
        {
            return Compile(
                args[1..]);
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine(
                exception.Message);
            return 3;
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(
                exception.Message);
            return 3;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(
                exception.Message);
            return 4;
        }
    }

    private static int Compile(
        string[] args)
    {
        if (args.Length < 5)
        {
            Usage();
            return 2;
        }

        var sourcePath =
            args[0];

        string? artifactPath =
            null;
        string? outputPath =
            null;
        var format =
            "text";

        for (var index = 1;
             index < args.Length;
             index++)
        {
            switch (args[index])
            {
                case "--artifact"
                    when index + 1 <
                         args.Length:
                    artifactPath =
                        args[++index];
                    break;

                case "--output"
                    when index + 1 <
                         args.Length:
                    outputPath =
                        args[++index];
                    break;

                case "--format"
                    when index + 1 <
                         args.Length:
                    format =
                        args[++index];
                    break;

                default:
                    Usage();
                    return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(
                artifactPath) ||
            string.IsNullOrWhiteSpace(
                outputPath) ||
            format is not ("text" or "json"))
        {
            Usage();
            return 2;
        }

        var result =
            AnalysisPatternCompiler.Compile(
                File.ReadAllBytes(
                    sourcePath),
                File.ReadAllBytes(
                    artifactPath));

        if (!result.Success ||
            result.Artifact is null)
        {
            WriteDiagnostics(
                result.Diagnostics,
                format);

            return 1;
        }

        var bytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    result.Artifact);

        File.WriteAllBytes(
            outputPath,
            bytes);

        if (format == "json")
        {
            Console.WriteLine(
                SerializeSuccess(
                    result.Artifact));
        }
        else
        {
            Console.WriteLine(
                $"patternArtifactVersion={result.Artifact.PatternArtifactVersion}");
            Console.WriteLine(
                $"targetArtifactFileDigest={result.Artifact.TargetArtifactFileDigest}");
            Console.WriteLine(
                $"rules={result.Artifact.Rules.Count}");
        }

        return 0;
    }

    private static void WriteDiagnostics(
        IReadOnlyList<AnalysisPatternDiagnostic> diagnostics,
        string format)
    {
        if (format == "json")
        {
            using var stream =
                new MemoryStream();

            using (var writer =
                   new Utf8JsonWriter(
                       stream,
                       new JsonWriterOptions
                       {
                           Indented = false,
                       }))
            {
                writer.WriteStartObject();
                writer.WriteBoolean(
                    "success",
                    false);
                writer.WritePropertyName(
                    "diagnostics");
                writer.WriteStartArray();

                foreach (var item in diagnostics)
                {
                    writer.WriteStartObject();
                    writer.WriteString(
                        "code",
                        item.Code);
                    writer.WriteString(
                        "message",
                        item.Message);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
                writer.Flush();
            }

            Console.WriteLine(
                Encoding.UTF8.GetString(
                    stream.ToArray()));

            return;
        }

        foreach (var item in diagnostics)
        {
            Console.Error.WriteLine(
                $"{item.Code}: {item.Message}");
        }
    }

    private static string SerializeSuccess(
        AnalysisPatternArtifact artifact)
    {
        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                   }))
        {
            writer.WriteStartObject();
            writer.WriteBoolean(
                "success",
                true);
            writer.WriteString(
                "patternArtifactVersion",
                artifact.PatternArtifactVersion);
            writer.WriteString(
                "targetArtifactFileDigest",
                artifact.TargetArtifactFileDigest);
            writer.WriteNumber(
                "ruleCount",
                artifact.Rules.Count);
            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    private static void Usage() =>
        Console.Error.WriteLine(
            "Usage: Ganglion.Analysis compile <source.gnga> --artifact <target.gngc> --output <pattern.gngp> [--format text|json]");
}
