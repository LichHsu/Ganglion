namespace Ganglion.Authoring;

public sealed record SourceText(string Path, string Text)
{
    public SourceText(string text)
        : this(string.Empty, text)
    {
    }

    public string NormalizedPath =>
        (Path ?? string.Empty).Replace('\\', '/');
}

public readonly record struct SourceSpan(int Start, int Length)
{
    public int End => checked(Start + Length);

    public static SourceSpan FromBounds(int start, int end) =>
        new(start, checked(end - start));
}
