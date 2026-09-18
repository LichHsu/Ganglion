using System.Globalization;
using System.Text;

namespace Ganglion.Authoring;

internal enum TokenKind
{
    EndOfFile = 0,
    Identifier,
    Number,
    String,
    Semicolon,
    Colon,
    ColonColon,
    Comma,
    OpenBrace,
    CloseBrace,
    Arrow,
    Invalid,
}

internal readonly record struct SyntaxToken(
    TokenKind Kind,
    string Text,
    string? Value,
    SourceSpan Span);

internal sealed class Lexer
{
    private readonly SourceText source;
    private readonly List<AuthoringDiagnostic> diagnostics = [];
    private int position;

    public Lexer(SourceText source)
    {
        this.source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public IReadOnlyList<AuthoringDiagnostic> Diagnostics => diagnostics;

    public IReadOnlyList<SyntaxToken> Lex()
    {
        var tokens = new List<SyntaxToken>();

        while (true)
        {
            SkipTrivia();

            if (position >= source.Text.Length)
            {
                tokens.Add(new SyntaxToken(
                    TokenKind.EndOfFile,
                    string.Empty,
                    null,
                    new SourceSpan(position, 0)));
                break;
            }

            tokens.Add(LexToken());
        }

        return tokens;
    }

    private SyntaxToken LexToken()
    {
        var start = position;
        var current = source.Text[position];

        if (IsIdentifierStart(current))
        {
            position++;
            while (position < source.Text.Length &&
                   IsIdentifierPart(source.Text[position]))
            {
                position++;
            }

            var text = source.Text[start..position];
            return new SyntaxToken(
                TokenKind.Identifier,
                text,
                text,
                SourceSpan.FromBounds(start, position));
        }

        if (char.IsDigit(current) ||
            (current == '-' &&
             position + 1 < source.Text.Length &&
             char.IsDigit(source.Text[position + 1])))
        {
            position++;
            var seenDot = false;

            while (position < source.Text.Length)
            {
                var ch = source.Text[position];

                if (char.IsDigit(ch))
                {
                    position++;
                    continue;
                }

                if (ch == '.' && !seenDot)
                {
                    seenDot = true;
                    position++;
                    continue;
                }

                if (char.IsLetter(ch))
                {
                    position++;
                    continue;
                }

                break;
            }

            var text = source.Text[start..position];
            return new SyntaxToken(
                TokenKind.Number,
                text,
                text,
                SourceSpan.FromBounds(start, position));
        }

        if (current == '"')
        {
            return LexString();
        }

        position++;

        return current switch
        {
            ';' => Simple(TokenKind.Semicolon, start),
            ',' => Simple(TokenKind.Comma, start),
            '{' => Simple(TokenKind.OpenBrace, start),
            '}' => Simple(TokenKind.CloseBrace, start),

            ':' when position < source.Text.Length &&
                     source.Text[position] == ':' =>
                TwoCharacter(TokenKind.ColonColon, start),

            ':' => Simple(TokenKind.Colon, start),

            '-' when position < source.Text.Length &&
                     source.Text[position] == '>' =>
                TwoCharacter(TokenKind.Arrow, start),

            _ => InvalidToken(start),
        };
    }

    private SyntaxToken LexString()
    {
        var start = position;
        position++;
        var builder = new StringBuilder();
        var terminated = false;

        while (position < source.Text.Length)
        {
            var ch = source.Text[position++];

            if (ch == '"')
            {
                terminated = true;
                break;
            }

            if (ch != '\\')
            {
                builder.Append(ch);
                continue;
            }

            if (position >= source.Text.Length)
            {
                break;
            }

            var escaped = source.Text[position++];

            switch (escaped)
            {
                case '"':
                    builder.Append('"');
                    break;
                case '\\':
                    builder.Append('\\');
                    break;
                case '/':
                    builder.Append('/');
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'u':
                    if (!TryReadUnicodeEscape(builder))
                    {
                        AddSyntaxError(
                            start,
                            Math.Max(1, position - start),
                            "Invalid Unicode escape sequence.");
                    }
                    break;
                default:
                    AddSyntaxError(
                        position - 2,
                        2,
                        $"Unsupported escape sequence '\\{escaped}'.");
                    builder.Append(escaped);
                    break;
            }
        }

        if (!terminated)
        {
            AddSyntaxError(
                start,
                Math.Max(1, position - start),
                "Unterminated string literal.");
        }

        var text = source.Text[start..position];
        return new SyntaxToken(
            TokenKind.String,
            text,
            builder.ToString(),
            SourceSpan.FromBounds(start, position));
    }

    private bool TryReadUnicodeEscape(StringBuilder builder)
    {
        if (position + 4 > source.Text.Length)
        {
            position = source.Text.Length;
            return false;
        }

        var hex = source.Text.AsSpan(position, 4);

        if (!ushort.TryParse(
                hex,
                NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture,
                out var codeUnit))
        {
            position += 4;
            return false;
        }

        position += 4;
        builder.Append((char)codeUnit);
        return true;
    }

    private void SkipTrivia()
    {
        while (position < source.Text.Length)
        {
            if (char.IsWhiteSpace(source.Text[position]))
            {
                position++;
                continue;
            }

            if (source.Text[position] == '/' &&
                position + 1 < source.Text.Length)
            {
                if (source.Text[position + 1] == '/')
                {
                    position += 2;
                    while (position < source.Text.Length &&
                           source.Text[position] != '\n')
                    {
                        position++;
                    }

                    continue;
                }

                if (source.Text[position + 1] == '*')
                {
                    var start = position;
                    position += 2;
                    var closed = false;

                    while (position + 1 < source.Text.Length)
                    {
                        if (source.Text[position] == '*' &&
                            source.Text[position + 1] == '/')
                        {
                            position += 2;
                            closed = true;
                            break;
                        }

                        position++;
                    }

                    if (!closed)
                    {
                        position = source.Text.Length;
                        AddSyntaxError(
                            start,
                            Math.Max(1, position - start),
                            "Unterminated block comment.");
                    }

                    continue;
                }
            }

            break;
        }
    }

    private SyntaxToken InvalidToken(int start)
    {
        var text = source.Text[start..position];

        AddSyntaxError(
            start,
            1,
            $"Invalid character '{text}'.");

        return new SyntaxToken(
            TokenKind.Invalid,
            text,
            null,
            new SourceSpan(start, 1));
    }

    private SyntaxToken Simple(TokenKind kind, int start) =>
        new(
            kind,
            source.Text[start..position],
            null,
            SourceSpan.FromBounds(start, position));

    private SyntaxToken TwoCharacter(TokenKind kind, int start)
    {
        position++;
        return new SyntaxToken(
            kind,
            source.Text[start..position],
            null,
            SourceSpan.FromBounds(start, position));
    }

    private void AddSyntaxError(
        int start,
        int length,
        string message)
    {
        diagnostics.Add(new AuthoringDiagnostic(
            AuthoringDiagnosticCodes.SyntaxError,
            DiagnosticSeverity.Error,
            message,
            source.NormalizedPath,
            new SourceSpan(start, length)));
    }

    private static bool IsIdentifierStart(char ch) =>
        ch == '_' ||
        (ch <= 127 && char.IsLetter(ch));

    private static bool IsIdentifierPart(char ch) =>
        ch == '_' ||
        (ch <= 127 && char.IsLetterOrDigit(ch));
}
