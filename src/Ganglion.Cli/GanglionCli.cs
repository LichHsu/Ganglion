using System.Text;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Deployment;

namespace Ganglion.Cli;

public static partial class GanglionCli
{
    public const string ToolVersion = "1.1.0";

    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public static int Run(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        ArgumentException.ThrowIfNullOrWhiteSpace(
            workingDirectory);

        try
        {
            return RunCore(
                args,
                stdout,
                workingDirectory);
        }
        catch (UsageException exception)
        {
            stderr.WriteLine(
                $"error: {exception.Message}");
            stderr.WriteLine(UsageText);
            return 2;
        }
        catch (InvalidDataException exception)
        {
            stderr.WriteLine(
                $"error: {exception.Message}");
            return 1;
        }
        catch (Exception exception)
            when (exception is IOException or
                  UnauthorizedAccessException or
                  DecoderFallbackException)
        {
            stderr.WriteLine(
                $"error: {exception.Message}");
            return 3;
        }
        catch (Exception exception)
        {
            stderr.WriteLine(
                $"internal error: {exception.Message}");
            return 4;
        }
    }

    private static int RunCore(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        if (args.Length == 0)
        {
            throw new UsageException(
                "A command is required.");
        }

        return args[0] switch
        {
            "compile" => RunBuildCommand(
                isCompile: true,
                args[1..],
                stdout,
                workingDirectory),

            "verify" => RunBuildCommand(
                isCompile: false,
                args[1..],
                stdout,
                workingDirectory),

            "inspect" => RunArtifactCommand(
                ArtifactCommandKind.Inspect,
                args[1..],
                stdout,
                workingDirectory),

            "manifest" => RunArtifactCommand(
                ArtifactCommandKind.Manifest,
                args[1..],
                stdout,
                workingDirectory),

            "validate" => RunArtifactCommand(
                ArtifactCommandKind.Validate,
                args[1..],
                stdout,
                workingDirectory),

            "seed" => RunSeedCommand(
                args[1..],
                stdout,
                workingDirectory),

            "generate" => RunGenerateCommand(
                args[1..],
                stdout,
                workingDirectory),

            "project-build" => RunProjectBuildCommand(
                args[1..],
                stdout,
                workingDirectory),

            "capabilities" => RunCapabilitiesCommand(
                args[1..],
                stdout,
                workingDirectory),

            "evidence" => RunEvidenceCommand(
                args[1..],
                stdout,
                workingDirectory),

            "version" => RunVersion(
                args[1..],
                stdout),

            "--help" or "-h" or "help" =>
                RunHelp(args[1..], stdout),

            _ => throw new UsageException(
                $"Unknown command '{args[0]}'."),
        };
    }

    private static int RunBuildCommand(
        bool isCompile,
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed = ParseBuildArguments(
            isCompile,
            args);

        var sources = DiscoverSources(
            parsed.Inputs,
            workingDirectory);

        if (sources.Count == 0)
        {
            throw new UsageException(
                "No .ganglion source files were discovered.");
        }

        var sourceTexts = sources
            .Select(path => new SourceText(
                ToDisplayPath(
                    workingDirectory,
                    path),
                ReadStrictUtf8(path)))
            .ToArray();

        var verificationMode =
            parsed.Strict
                ? VerificationMode.Strict
                : VerificationMode.Advisory;

        var result =
            GanglionCompiler.CompileByAuthoringVersion(
                new GanglionCompilation(
                    sourceTexts,
                    new CompilerOptions(
                        VerificationMode:
                            verificationMode)));

        var reportJson =
            ToolReportSerializer.Serialize(
                result,
                verificationMode);

        if (parsed.ReportPath is { } reportPath)
        {
            WriteUtf8(
                ResolveOutputPath(
                    workingDirectory,
                    reportPath),
                reportJson);
        }

        var hasErrors =
            result.Diagnostics.Any(
                static diagnostic =>
                    diagnostic.Severity ==
                    DiagnosticSeverity.Error);

        if (hasErrors)
        {
            WriteConsole(
                stdout,
                parsed.Format,
                result,
                verificationMode,
                reportJson);
            return 1;
        }

        if (isCompile)
        {
            var artifact =
                result.Artifact
                ?? throw new InvalidOperationException(
                    "Compiler succeeded without an artifact.");

            var outputPath =
                ResolveOutputPath(
                    workingDirectory,
                    parsed.OutputPath!);

            var artifactJson =
                CanonicalArtifactSerializer.Serialize(
                    artifact);

            WriteUtf8(
                outputPath,
                artifactJson);
        }

        WriteConsole(
            stdout,
            parsed.Format,
            result,
            verificationMode,
            reportJson);

        return 0;
    }


    private static int RunArtifactCommand(
        ArtifactCommandKind kind,
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseArtifactArguments(
                kind,
                args);

        var artifactPath =
            ResolveInputPath(
                workingDirectory,
                parsed.ArtifactPath,
                ".gngc",
                "artifact");

        var artifactBytes =
            File.ReadAllBytes(artifactPath);

        ArtifactInspectionResult result;

        if (kind == ArtifactCommandKind.Validate &&
            parsed.ManifestPath is { } manifestPath)
        {
            var manifestFullPath =
                ResolveInputPath(
                    workingDirectory,
                    manifestPath,
                    ".gngm",
                    "manifest");

            result =
                DeploymentArtifactInspector.ValidateWithManifest(
                    artifactBytes,
                    File.ReadAllBytes(
                        manifestFullPath));
        }
        else
        {
            result =
                DeploymentArtifactInspector.Inspect(
                    artifactBytes);
        }

        if (kind == ArtifactCommandKind.Manifest &&
            result.IsValid)
        {
            var manifest =
                DeploymentArtifactInspector.CreateManifest(
                    result);

            var manifestJson =
                DeploymentManifestSerializer.Serialize(
                    manifest);

            var outputPath =
                ResolveOutputPath(
                    workingDirectory,
                    parsed.OutputPath!);

            WriteUtf8(
                outputPath,
                manifestJson);

            result =
                result with
                {
                    Manifest = manifest,
                };
        }

        var reportJson =
            DeploymentToolReportSerializer.Serialize(
                result);

        if (parsed.Format == ConsoleFormat.Json)
        {
            stdout.WriteLine(reportJson);
        }
        else
        {
            stdout.WriteLine(
                DeploymentToolReportSerializer.FormatText(
                    result));
        }

        return result.IsValid ? 0 : 1;
    }

    private static ArtifactCommandArguments
        ParseArtifactArguments(
            ArtifactCommandKind kind,
            string[] args)
    {
        string? artifactPath = null;
        string? outputPath = null;
        string? manifestPath = null;
        var format = ConsoleFormat.Text;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument = args[index];

            switch (argument)
            {
                case "--output":
                case "-o":
                    outputPath = ReadOptionValue(
                        args,
                        ref index,
                        argument);
                    break;

                case "--manifest":
                    manifestPath = ReadOptionValue(
                        args,
                        ref index,
                        argument);
                    break;

                case "--format":
                    var formatText =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);

                    format = formatText switch
                    {
                        "text" => ConsoleFormat.Text,
                        "json" => ConsoleFormat.Json,
                        _ => throw new UsageException(
                            "--format must be 'text' or 'json'."),
                    };
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown option '{argument}'.");
                    }

                    if (artifactPath is not null)
                    {
                        throw new UsageException(
                            "Exactly one .gngc artifact is required.");
                    }

                    artifactPath = argument;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(
                artifactPath))
        {
            throw new UsageException(
                "Exactly one .gngc artifact is required.");
        }

        if (!string.Equals(
                Path.GetExtension(artifactPath),
                ".gngc",
                StringComparison.Ordinal))
        {
            throw new UsageException(
                "Artifact input must use the .gngc extension.");
        }

        if (kind == ArtifactCommandKind.Manifest)
        {
            if (string.IsNullOrWhiteSpace(
                    outputPath))
            {
                throw new UsageException(
                    "manifest requires --output <file.gngm>.");
            }

            if (!string.Equals(
                    Path.GetExtension(outputPath),
                    ".gngm",
                    StringComparison.Ordinal))
            {
                throw new UsageException(
                    "manifest output must use the .gngm extension.");
            }

            if (manifestPath is not null)
            {
                throw new UsageException(
                    "manifest does not accept --manifest.");
            }
        }
        else if (outputPath is not null)
        {
            throw new UsageException(
                $"{kind.ToString().ToLowerInvariant()} does not accept --output.");
        }

        if (kind != ArtifactCommandKind.Validate &&
            manifestPath is not null)
        {
            throw new UsageException(
                $"{kind.ToString().ToLowerInvariant()} does not accept --manifest.");
        }

        if (manifestPath is not null &&
            !string.Equals(
                Path.GetExtension(manifestPath),
                ".gngm",
                StringComparison.Ordinal))
        {
            throw new UsageException(
                "--manifest input must use the .gngm extension.");
        }

        return new ArtifactCommandArguments(
            artifactPath,
            outputPath,
            manifestPath,
            format);
    }

    private static int RunSeedCommand(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseSeedArguments(
                args);

        EquipmentPilotSeedDocument seed;

        try
        {
            seed =
                EquipmentPilotSeedSerializer
                    .CreateTemplate(
                        parsed.EquipmentName);
        }
        catch (ArgumentException exception)
        {
            throw new UsageException(
                exception.Message);
        }

        var outputPath =
            ResolveOutputPath(
                workingDirectory,
                parsed.OutputPath);

        WriteUtf8(
            outputPath,
            EquipmentPilotSeedSerializer
                .Serialize(seed));

        stdout.WriteLine(
            $"Equipment Pilot Seed v1 written: {ToDisplayPath(workingDirectory, outputPath)}");

        return 0;
    }

    private static int RunGenerateCommand(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseGenerateArguments(
                args);

        var seedPath =
            Path.GetFullPath(
                parsed.SeedPath,
                workingDirectory);

        if (!parsed.SeedPath.EndsWith(
                ".seed.json",
                StringComparison.Ordinal))
        {
            throw new UsageException(
                "generate input must use the .seed.json extension.");
        }

        if (!File.Exists(seedPath))
        {
            throw new FileNotFoundException(
                $"Seed path '{parsed.SeedPath}' does not exist.",
                seedPath);
        }

        var outputDirectory =
            Path.GetFullPath(
                parsed.OutputDirectory,
                workingDirectory);

        if (!Directory.Exists(
                outputDirectory))
        {
            throw new DirectoryNotFoundException(
                $"Output directory does not exist for '{parsed.OutputDirectory}'.");
        }

        var seed =
            EquipmentPilotSeedSerializer
                .Deserialize(
                    ReadStrictUtf8(
                        seedPath));

        var generated =
            EquipmentProjectGenerator
                .Generate(seed);

        foreach (var file in
                 generated.Files)
        {
            WriteUtf8(
                Path.Combine(
                    outputDirectory,
                    file.FileName),
                file.Content);
        }

        stdout.WriteLine(
            $"Generated Equipment project: {generated.EquipmentName}");

        foreach (var file in
                 generated.Files)
        {
            stdout.WriteLine(
                $"  {file.FileName}");
        }

        return 0;
    }


    private static int RunProjectBuildCommand(
        string[] args,
        TextWriter stdout,
        string workingDirectory)
    {
        var parsed =
            ParseProjectBuildArguments(
                args);

        var projectPath =
            ResolveInputPath(
                workingDirectory,
                parsed.ProjectPath,
                ".ganglion",
                "project");

        var outputDirectory =
            Path.GetFullPath(
                parsed.OutputDirectory,
                workingDirectory);

        if (!Directory.Exists(
                outputDirectory))
        {
            throw new DirectoryNotFoundException(
                $"Output directory does not exist for '{parsed.OutputDirectory}'.");
        }

        var generated =
            GanglionProjectGenerator.Generate(
                new SourceText(
                    ToDisplayPath(
                        workingDirectory,
                        projectPath),
                    ReadStrictUtf8(
                        projectPath)));

        foreach (var file in
                 generated.Files)
        {
            WriteUtf8(
                Path.Combine(
                    outputDirectory,
                    file.FileName),
                file.Content);
        }

        stdout.WriteLine(
            $"Built Ganglion Project: {generated.EquipmentName}");

        foreach (var file in
                 generated.Files)
        {
            stdout.WriteLine(
                $"  {file.FileName}");
        }

        return 0;
    }

    private static ProjectBuildArguments ParseProjectBuildArguments(
        string[] args)
    {
        string? projectPath = null;
        string? outputDirectory = null;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument = args[index];

            switch (argument)
            {
                case "--output-dir":
                    outputDirectory =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown project-build option '{argument}'.");
                    }

                    if (projectPath is not null)
                    {
                        throw new UsageException(
                            "project-build accepts exactly one Project Document.");
                    }

                    projectPath = argument;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(projectPath))
        {
            throw new UsageException(
                "project-build requires <file.ganglion>.");
        }

        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new UsageException(
                "project-build requires --output-dir <directory>.");
        }

        return new ProjectBuildArguments(
            projectPath,
            outputDirectory);
    }

    private static int RunVersion(
        string[] args,
        TextWriter stdout)
    {
        if (args.Length != 0)
        {
            throw new UsageException(
                "version does not accept arguments.");
        }

        stdout.WriteLine(
            $"Ganglion CLI {ToolVersion}");
        stdout.WriteLine(
            $"Compiler {GanglionCompiler.CompilerVersion}");
        stdout.WriteLine(
            $"RuntimeSemantic {GanglionCompiler.SupportedRuntimeSemanticVersion}");
        stdout.WriteLine(
            $"ArtifactSchema {CanonicalArtifactSerializer.SchemaVersion}");
        stdout.WriteLine(
            $"AuthoringLanguage {GanglionCompiler.AuthoringLanguageVersion}");
        stdout.WriteLine(
            $"StandardLibrary {GanglionCompiler.StandardLibraryVersion}");
        stdout.WriteLine(
            $"DeploymentManifestSchema {DeploymentManifestSerializer.SchemaVersion}");

        return 0;
    }

    private static int RunHelp(
        string[] args,
        TextWriter stdout)
    {
        if (args.Length != 0)
        {
            throw new UsageException(
                "help does not accept arguments.");
        }

        stdout.WriteLine(UsageText);
        return 0;
    }

    private static BuildArguments ParseBuildArguments(
        bool isCompile,
        string[] args)
    {
        var inputs = new List<string>();
        string? outputPath = null;
        string? reportPath = null;
        var strict = false;
        var format = ConsoleFormat.Text;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument = args[index];

            switch (argument)
            {
                case "--strict":
                    strict = true;
                    break;

                case "--output":
                case "-o":
                    outputPath = ReadOptionValue(
                        args,
                        ref index,
                        argument);
                    break;

                case "--report":
                    reportPath = ReadOptionValue(
                        args,
                        ref index,
                        argument);
                    break;

                case "--format":
                    var formatText =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);

                    format = formatText switch
                    {
                        "text" => ConsoleFormat.Text,
                        "json" => ConsoleFormat.Json,
                        _ => throw new UsageException(
                            "--format must be 'text' or 'json'."),
                    };
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown option '{argument}'.");
                    }

                    inputs.Add(argument);
                    break;
            }
        }

        if (inputs.Count == 0)
        {
            throw new UsageException(
                "At least one input file or directory is required.");
        }

        if (isCompile &&
            string.IsNullOrWhiteSpace(outputPath))
        {
            throw new UsageException(
                "compile requires --output <file.gngc>.");
        }

        if (!isCompile &&
            outputPath is not null)
        {
            throw new UsageException(
                "verify does not accept --output.");
        }

        if (isCompile &&
            !string.Equals(
                Path.GetExtension(outputPath),
                ".gngc",
                StringComparison.Ordinal))
        {
            throw new UsageException(
                "compile output must use the .gngc extension.");
        }

        return new BuildArguments(
            inputs,
            outputPath,
            reportPath,
            strict,
            format);
    }

    private static SeedArguments ParseSeedArguments(
        string[] args)
    {
        string? equipmentName = null;
        string? outputPath = null;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument =
                args[index];

            switch (argument)
            {
                case "--equipment":
                    equipmentName =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);
                    break;

                case "--output":
                case "-o":
                    outputPath =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);
                    break;

                default:
                    throw new UsageException(
                        $"Unknown seed option '{argument}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(
                equipmentName))
        {
            throw new UsageException(
                "seed requires --equipment <name>.");
        }

        if (string.IsNullOrWhiteSpace(
                outputPath))
        {
            throw new UsageException(
                "seed requires --output <file.seed.json>.");
        }

        if (!outputPath.EndsWith(
                ".seed.json",
                StringComparison.Ordinal))
        {
            throw new UsageException(
                "seed output must use the .seed.json extension.");
        }

        return new SeedArguments(
            equipmentName,
            outputPath);
    }

    private static GenerateArguments ParseGenerateArguments(
        string[] args)
    {
        string? seedPath = null;
        string? outputDirectory = null;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            var argument =
                args[index];

            switch (argument)
            {
                case "--output-dir":
                    outputDirectory =
                        ReadOptionValue(
                            args,
                            ref index,
                            argument);
                    break;

                default:
                    if (argument.StartsWith(
                            "-",
                            StringComparison.Ordinal))
                    {
                        throw new UsageException(
                            $"Unknown generate option '{argument}'.");
                    }

                    if (seedPath is not null)
                    {
                        throw new UsageException(
                            "generate accepts exactly one seed input.");
                    }

                    seedPath = argument;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(
                seedPath))
        {
            throw new UsageException(
                "generate requires <file.seed.json>.");
        }

        if (string.IsNullOrWhiteSpace(
                outputDirectory))
        {
            throw new UsageException(
                "generate requires --output-dir <directory>.");
        }

        return new GenerateArguments(
            seedPath,
            outputDirectory);
    }

    private static string ReadOptionValue(
        string[] args,
        ref int index,
        string optionName)
    {
        if (index + 1 >= args.Length)
        {
            throw new UsageException(
                $"{optionName} requires a value.");
        }

        index++;
        return args[index];
    }

    private static IReadOnlyList<string>
        DiscoverSources(
            IEnumerable<string> inputs,
            string workingDirectory)
    {
        var discovered = new HashSet<string>(
            StringComparer.Ordinal);

        foreach (var input in inputs)
        {
            var fullPath =
                Path.GetFullPath(
                    input,
                    workingDirectory);

            if (File.Exists(fullPath))
            {
                if (!string.Equals(
                        Path.GetExtension(fullPath),
                        ".ganglion",
                        StringComparison.Ordinal))
                {
                    throw new UsageException(
                        $"Input file '{input}' must use the .ganglion extension.");
                }

                discovered.Add(
                    NormalizePath(fullPath));
                continue;
            }

            if (Directory.Exists(fullPath))
            {
                foreach (var file in
                         Directory.EnumerateFiles(
                             fullPath,
                             "*",
                             SearchOption.AllDirectories))
                {
                    if (!string.Equals(
                            Path.GetExtension(file),
                            ".ganglion",
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    discovered.Add(
                        NormalizePath(
                            Path.GetFullPath(file)));
                }

                continue;
            }

            throw new IOException(
                $"Input path '{input}' does not exist.");
        }

        return discovered
            .OrderBy(
                static path => path,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string ReadStrictUtf8(
        string path)
    {
        var text =
            StrictUtf8.GetString(
                File.ReadAllBytes(path));

        return text.Length > 0 &&
               text[0] == '﻿'
            ? text[1..]
            : text;
    }

    private static string ToDisplayPath(
        string workingDirectory,
        string fullPath) =>
        NormalizePath(
            Path.GetRelativePath(
                workingDirectory,
                fullPath));


    private static string ResolveInputPath(
        string workingDirectory,
        string path,
        string expectedExtension,
        string kind)
    {
        var fullPath =
            Path.GetFullPath(
                path,
                workingDirectory);

        if (!string.Equals(
                Path.GetExtension(fullPath),
                expectedExtension,
                StringComparison.Ordinal))
        {
            throw new UsageException(
                $"{kind} input must use the {expectedExtension} extension.");
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                $"{kind} path '{path}' does not exist.",
                fullPath);
        }

        return fullPath;
    }

    private static string ResolveOutputPath(
        string workingDirectory,
        string path)
    {
        var fullPath =
            Path.GetFullPath(
                path,
                workingDirectory);

        var parent =
            Path.GetDirectoryName(fullPath);

        if (string.IsNullOrEmpty(parent) ||
            !Directory.Exists(parent))
        {
            throw new DirectoryNotFoundException(
                $"Output directory does not exist for '{path}'.");
        }

        return fullPath;
    }

    private static void WriteUtf8(
        string path,
        string content)
    {
        File.WriteAllText(
            path,
            content,
            StrictUtf8);
    }

    private static void WriteConsole(
        TextWriter stdout,
        ConsoleFormat format,
        CompilationResult result,
        VerificationMode verificationMode,
        string reportJson)
    {
        if (format == ConsoleFormat.Json)
        {
            stdout.WriteLine(reportJson);
            return;
        }

        stdout.WriteLine(
            ToolReportSerializer.FormatText(
                result,
                verificationMode));
    }

    private static string NormalizePath(
        string path) =>
        path.Replace('\\', '/');

    private const string UsageText =
        "Usage:\n" +
        "  ganglion compile <input>... --output <file.gngc> [--strict] [--report <file.json>] [--format text|json]\n" +
        "  ganglion verify <input>... [--strict] [--report <file.json>] [--format text|json]\n" +
        "  ganglion seed --equipment <name> --output <file.seed.json>\n" +
        "  ganglion generate <file.seed.json> --output-dir <directory>\n" +
        "  ganglion project-build <file.ganglion> --output-dir <directory>\n" +
        "  ganglion capabilities <input>... [--format text|json]\n" +
        "  ganglion evidence <project.ganglion> --log <execution.gnglog> [--format text|json]\n" +
        "  ganglion version";

    private sealed record ArtifactCommandArguments(
        string ArtifactPath,
        string? OutputPath,
        string? ManifestPath,
        ConsoleFormat Format);

    private enum ArtifactCommandKind
    {
        Inspect = 0,
        Manifest = 1,
        Validate = 2,
    }

    private sealed record BuildArguments(
        IReadOnlyList<string> Inputs,
        string? OutputPath,
        string? ReportPath,
        bool Strict,
        ConsoleFormat Format);

    private sealed record SeedArguments(
        string EquipmentName,
        string OutputPath);

    private sealed record GenerateArguments(
        string SeedPath,
        string OutputDirectory);

    private sealed record ProjectBuildArguments(
        string ProjectPath,
        string OutputDirectory);

    private enum ConsoleFormat
    {
        Text = 0,
        Json = 1,
    }

    private sealed class UsageException(
        string message)
        : Exception(message);
}
