namespace Ganglion.LogVerifier;

public static class Program
{
    public static int Main(
        string[] args)
    {
        if (args.Length == 0 ||
            !string.Equals(
                args[0],
                "verify",
                StringComparison.Ordinal))
        {
            Usage();
            return 2;
        }

        try
        {
            return Verify(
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

    private static int Verify(
        string[] args)
    {
        if (args.Length < 3)
        {
            Usage();
            return 2;
        }

        var logPath =
            args[0];

        string? patternPath =
            null;
        var format =
            "text";

        for (var index = 1;
             index < args.Length;
             index++)
        {
            switch (args[index])
            {
                case "--pattern"
                    when index + 1 <
                         args.Length:
                    patternPath =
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
                patternPath) ||
            format is not ("text" or "json"))
        {
            Usage();
            return 2;
        }

        var result =
            StaticLogVerifier.Verify(
                File.ReadAllBytes(
                    logPath),
                File.ReadAllBytes(
                    patternPath));

        if (format == "json")
        {
            Console.WriteLine(
                LogVerificationReportSerializer
                    .Serialize(
                        result));
        }
        else
        {
            Console.WriteLine(
                result.IsValid
                    ? "PASS"
                    : "FAIL");
            Console.WriteLine(
                $"integrity={result.IntegrityStatus}");
            Console.WriteLine(
                $"generic={result.GenericStatus}");
            Console.WriteLine(
                $"pattern={result.PatternStatus}");
            Console.WriteLine(
                $"logRootHash={result.LogRootHash}");
            Console.WriteLine(
                $"patternArtifactVersion={result.PatternArtifactVersion}");

            foreach (var finding in
                     result.Findings)
            {
                Console.WriteLine(
                    $"{finding.Category}:{finding.RuleId}:{finding.Code}:{finding.RecordSequence}:{finding.RelatedRecordSequence}:{finding.MessageKey}");
            }
        }

        return result.IsValid
            ? 0
            : 1;
    }

    private static void Usage() =>
        Console.Error.WriteLine(
            "Usage: Ganglion.LogVerifier verify <execution.gnglog> --pattern <pattern.gngp> [--format text|json]");
}
