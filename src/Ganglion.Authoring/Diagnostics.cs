namespace Ganglion.Authoring;

public enum DiagnosticSeverity
{
    Info = 0,
    Warning = 1,
    Error = 2,
}

public sealed record AuthoringDiagnostic(
    string Code,
    DiagnosticSeverity Severity,
    string Message,
    string SourcePath,
    SourceSpan Span)
{
    public static readonly IComparer<AuthoringDiagnostic> DeterministicComparer =
        Comparer<AuthoringDiagnostic>.Create(static (left, right) =>
        {
            var result = string.CompareOrdinal(left.SourcePath, right.SourcePath);
            if (result != 0) return result;

            result = left.Span.Start.CompareTo(right.Span.Start);
            if (result != 0) return result;

            result = left.Span.End.CompareTo(right.Span.End);
            if (result != 0) return result;

            result = left.Severity.CompareTo(right.Severity);
            if (result != 0) return result;

            result = string.CompareOrdinal(left.Code, right.Code);
            if (result != 0) return result;

            return string.CompareOrdinal(left.Message, right.Message);
        });
}

public static class AuthoringDiagnosticCodes
{
    public const string UnsupportedLanguageVersion = "GNG1001";
    public const string SyntaxError = "GNG1002";
    public const string UnsupportedProjectFormatVersion = "GNG1101";
    public const string ProjectSyntaxError = "GNG1102";
}
