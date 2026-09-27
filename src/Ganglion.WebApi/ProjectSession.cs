using System.Text;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Cli;

namespace Ganglion.WebApi;

public enum ProjectBuildState
{
    Unbuilt = 0,
    Current = 1,
    Outdated = 2,
}

public sealed class ProjectRevisionConflictException
    : InvalidOperationException
{
    public ProjectRevisionConflictException(
        long expected,
        long actual)
        : base(
            $"Project revision conflict. Expected '{expected}', current revision is '{actual}'.")
    {
        Expected = expected;
        Actual = actual;
    }

    public long Expected { get; }
    public long Actual { get; }
}

public sealed class ProjectSession
{
    private static readonly UTF8Encoding StrictUtf8 =
        new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    private readonly object gate =
        new();

    private GanglionProjectSyntax project;
    private string savedCanonical;
    private long revision;
    private GeneratedEquipmentProject? build;
    private long? buildRevision;
    private IReadOnlyList<ProjectDiagnosticDto>
        validationDiagnostics = [];

    private ProjectSession(
        string path,
        GanglionProjectSyntax project,
        string canonical)
    {
        Path = path;
        this.project = project;
        savedCanonical = canonical;
        revision = 1;
    }

    public string Path { get; private set; }

    public static ProjectSession Open(
        string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            path);

        var fullPath =
            System.IO.Path.GetFullPath(
                path);

        var bytes =
            File.ReadAllBytes(
                fullPath);

        string text;

        try
        {
            text =
                StrictUtf8.GetString(
                    bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException(
                "Project Document is not valid UTF-8.",
                exception);
        }

        var parsed =
            ParseValid(
                fullPath,
                text);

        var canonical =
            GanglionProjectSerializer.Serialize(
                parsed);

        EnsureBuildValid(
            fullPath,
            canonical);

        return new ProjectSession(
            fullPath,
            parsed,
            canonical);
    }

    public ProjectStatusDto Status()
    {
        lock (gate)
        {
            return StatusCore();
        }
    }

    public EquipmentSectionDto Equipment()
    {
        lock (gate)
        {
            return ProjectDtoMapper.Equipment(
                project.Equipment!);
        }
    }

    public DeploymentSectionDto? Deployment()
    {
        lock (gate)
        {
            return ProjectDtoMapper.Deployment(
                project.Deployment);
        }
    }

    public AnalysisSectionDto? Analysis()
    {
        lock (gate)
        {
            return ProjectDtoMapper.Analysis(
                project.Analysis);
        }
    }

    public ProjectCapabilitiesDto Capabilities()
    {
        lock (gate)
        {
            var status =
                StatusCore();

            if (!status.Valid)
            {
                return new ProjectCapabilitiesDto(
                    revision,
                    false,
                    status.Diagnostics,
                    null);
            }

            var canonical =
                CanonicalizeStructure(
                    project,
                    Path);

            var source =
                new SourceText(
                    Path,
                    canonical);

            var generated =
                GanglionProjectGenerator.Generate(
                    source);

            AnalysisPatternArtifact? pattern =
                null;

            if (project.Analysis is not null)
            {
                var patternFile =
                    generated.Files.Single(
                        static file =>
                            file.FileName.EndsWith(
                                ".gngp",
                                StringComparison.Ordinal));

                pattern =
                    AnalysisPatternArtifactSerializer.Load(
                        StrictUtf8.GetBytes(
                            patternFile.Content));
            }

            var result =
                CapabilityUsageAnalyzer
                    .AnalyzeValidatedProjectV1(
                        new ValidatedProjectCapabilityInput(
                            project,
                            generated.Artifact,
                            pattern));

            var diagnostics =
                result.Diagnostics
                    .Select(
                        static diagnostic =>
                            new ProjectDiagnosticDto(
                                diagnostic.Code,
                                diagnostic.Severity.ToString(),
                                diagnostic.Message,
                                diagnostic.Span.Start,
                                diagnostic.Span.Length))
                    .ToArray();

            return new ProjectCapabilitiesDto(
                revision,
                result.Success,
                diagnostics,
                result.Success
                    ? result.Report
                    : null);
        }
    }

    public ProjectStatusDto ReplaceEquipment(
        EquipmentSectionDto dto,
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var candidate =
                project with
                {
                    Equipment =
                        ProjectDtoMapper.Equipment(
                            dto),
                    EquipmentAuthoringSource =
                        string.Empty,
                    Diagnostics = [],
                };

            ReplaceCore(
                candidate);

            return StatusCore();
        }
    }

    public ProjectStatusDto ReplaceDeployment(
        DeploymentSectionDto dto,
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var candidate =
                project with
                {
                    Deployment =
                        ProjectDtoMapper.Deployment(
                            dto),
                    Diagnostics = [],
                };

            ReplaceCore(
                candidate);

            return StatusCore();
        }
    }

    public ProjectStatusDto ReplaceAnalysis(
        AnalysisSectionDto dto,
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var candidate =
                project with
                {
                    Analysis =
                        ProjectDtoMapper.Analysis(
                            dto),
                    Diagnostics = [],
                };

            ReplaceCore(
                candidate);

            return StatusCore();
        }
    }

    public ProjectStatusDto Save(
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var canonical =
                CanonicalizeStructure(
                    project,
                    Path);

            EnsureBuildValid(
                Path,
                canonical);

            WriteAtomic(
                Path,
                canonical);

            savedCanonical =
                canonical;

            project =
                ParseValid(
                    Path,
                    canonical);

            validationDiagnostics = [];

            return StatusCore();
        }
    }

    public ProjectStatusDto SaveAs(
        string path,
        long expectedRevision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            path);

        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var targetPath =
                System.IO.Path.GetFullPath(
                    path);

            var canonical =
                CanonicalizeStructure(
                    project,
                    targetPath);

            EnsureBuildValid(
                targetPath,
                canonical);

            WriteAtomic(
                targetPath,
                canonical);

            Path =
                targetPath;

            savedCanonical =
                canonical;

            project =
                ParseValid(
                    targetPath,
                    canonical);

            validationDiagnostics = [];

            return StatusCore();
        }
    }

    public ProjectStatusDto Build(
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);

            var canonical =
                CanonicalizeStructure(
                    project,
                    Path);

            build =
                GanglionProjectGenerator.Generate(
                    new SourceText(
                        Path,
                        canonical));

            buildRevision =
                revision;

            validationDiagnostics = [];

            return StatusCore();
        }
    }

    public void EnsureRevision(
        long expectedRevision)
    {
        lock (gate)
        {
            EnsureRevisionCore(
                expectedRevision);
        }
    }

    private void ReplaceCore(
        GanglionProjectSyntax candidate)
    {
        var canonical =
            CanonicalizeStructure(
                candidate,
                Path);

        project =
            ParseValid(
                Path,
                canonical);

        validationDiagnostics =
            BuildDiagnostics(
                Path,
                canonical);

        revision =
            checked(
                revision + 1);
    }

    private static string CanonicalizeStructure(
        GanglionProjectSyntax candidate,
        string sourcePath)
    {
        var canonical =
            GanglionProjectSerializer.Serialize(
                candidate);

        var parsed =
            ParseValid(
                sourcePath,
                canonical);

        return GanglionProjectSerializer.Serialize(
            parsed);
    }

    private static void EnsureBuildValid(
        string sourcePath,
        string canonical)
    {
        GanglionProjectGenerator.Generate(
            new SourceText(
                sourcePath,
                canonical));
    }

    private static IReadOnlyList<ProjectDiagnosticDto>
        BuildDiagnostics(
            string sourcePath,
            string canonical)
    {
        try
        {
            EnsureBuildValid(
                sourcePath,
                canonical);

            return [];
        }
        catch (InvalidDataException exception)
        {
            return
            [
                new ProjectDiagnosticDto(
                    "GNGW2401",
                    "Error",
                    exception.Message,
                    0,
                    0),
            ];
        }
    }

    private static GanglionProjectSyntax ParseValid(
        string path,
        string text)
    {
        var parsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    path,
                    text));

        var errors =
            parsed.Diagnostics
                .Where(
                    static diagnostic =>
                        diagnostic.Severity ==
                        DiagnosticSeverity.Error)
                .ToArray();

        if (errors.Length != 0 ||
            parsed.Equipment is null)
        {
            throw new InvalidDataException(
                "Project Document is invalid: " +
                string.Join(
                    "; ",
                    errors.Select(
                        static diagnostic =>
                            $"{diagnostic.Code}: {diagnostic.Message}")));
        }

        return parsed;
    }

    private ProjectStatusDto StatusCore()
    {
        var canonical =
            GanglionProjectSerializer.Serialize(
                project);

        var dirty =
            !string.Equals(
                canonical,
                savedCanonical,
                StringComparison.Ordinal);

        var buildState =
            build is null
                ? ProjectBuildState.Unbuilt
                : buildRevision ==
                    revision
                    ? ProjectBuildState.Current
                    : ProjectBuildState.Outdated;

        var diagnostics =
            project.Diagnostics.Select(
                static diagnostic =>
                    new ProjectDiagnosticDto(
                        diagnostic.Code,
                        diagnostic.Severity.ToString(),
                        diagnostic.Message,
                        diagnostic.Span.Start,
                        diagnostic.Span.Length))
                .Concat(
                    validationDiagnostics)
                .ToArray();

        return new ProjectStatusDto(
            Path,
            revision,
            dirty,
            diagnostics.All(
                static diagnostic =>
                    !string.Equals(
                        diagnostic.Severity,
                        "Error",
                        StringComparison.Ordinal)),
            buildState.ToString(),
            project.Equipment!.Name,
            diagnostics,
            build is null ||
                buildRevision is null
                ? null
                : new ProjectBuildDto(
                    buildRevision.Value,
                    build.EquipmentName,
                    build.Artifact.ArtifactVersion.Value,
                    build.Artifact
                        .EquipmentDefinitionVersion!
                        .Value
                        .Value,
                    build.Files.Select(
                        static file =>
                            file.FileName)
                        .ToArray()));
    }

    private void EnsureRevisionCore(
        long expectedRevision)
    {
        if (expectedRevision !=
            revision)
        {
            throw new ProjectRevisionConflictException(
                expectedRevision,
                revision);
        }
    }

    private static void WriteAtomic(
        string path,
        string content)
    {
        var directory =
            System.IO.Path.GetDirectoryName(
                path);

        if (string.IsNullOrWhiteSpace(
                directory) ||
            !Directory.Exists(
                directory))
        {
            throw new DirectoryNotFoundException(
                $"Project directory does not exist for '{path}'.");
        }

        var temporaryPath =
            System.IO.Path.Combine(
                directory,
                "." +
                System.IO.Path.GetFileName(
                    path) +
                "." +
                Guid.NewGuid()
                    .ToString("N") +
                ".tmp");

        try
        {
            File.WriteAllText(
                temporaryPath,
                content,
                StrictUtf8);

            File.Move(
                temporaryPath,
                path,
                overwrite: true);
        }
        finally
        {
            if (File.Exists(
                    temporaryPath))
            {
                File.Delete(
                    temporaryPath);
            }
        }
    }
}
