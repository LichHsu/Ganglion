using Ganglion.Authoring;

namespace Ganglion.Compiler;

public static partial class GanglionCompiler
{
    public static CompilationResult CompileByAuthoringVersion(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        if (compilation.Sources.Count == 0)
        {
            return Compile(compilation);
        }

        var parsedUnits =
            compilation.Sources
                .Select(source =>
                    new RoutedParsedUnit(
                        source,
                        GanglionParser.Parse(
                            source)))
                .OrderBy(
                    static unit =>
                        unit.Source.NormalizedPath,
                    StringComparer.Ordinal)
                .ToArray();

        var diagnostics =
            parsedUnits
                .SelectMany(
                    static unit =>
                        unit.Syntax.Diagnostics)
                .ToList();

        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        var versions =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Syntax.LanguageVersion)
                .Distinct()
                .OrderBy(
                    static version =>
                        version)
                .ToArray();

        if (versions.Length != 1)
        {
            diagnostics.Add(
                new AuthoringDiagnostic(
                    AuthoringDiagnosticCodes.UnsupportedLanguageVersion,
                    DiagnosticSeverity.Error,
                    $"Compilation cannot mix Ganglion authoring language versions '{string.Join("', '", versions)}'.",
                    string.Empty,
                    new SourceSpan(0, 0)));

            return Failure(diagnostics);
        }

        return versions[0] switch
        {
            1 => Compile(compilation),
            2 => CompileEquipmentArtifact(compilation),
            _ => Failure(
                [
                    new AuthoringDiagnostic(
                        AuthoringDiagnosticCodes.UnsupportedLanguageVersion,
                        DiagnosticSeverity.Error,
                        $"Unsupported Ganglion authoring language version '{versions[0]}'.",
                        string.Empty,
                        new SourceSpan(0, 0)),
                ]),
        };
    }

    private sealed record RoutedParsedUnit(
        SourceText Source,
        CompilationUnitSyntax Syntax);
}
