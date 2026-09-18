using System.Globalization;

namespace Ganglion.Authoring;

public static class GanglionParser
{
    public static CompilationUnitSyntax Parse(SourceText source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var lexer = new Lexer(source);
        var tokens = lexer.Lex();

        var parser = new Parser(source, tokens);
        var result = parser.ParseCompilationUnit();

        var diagnostics = lexer.Diagnostics
            .Concat(result.Diagnostics)
            .OrderBy(static diagnostic => diagnostic, AuthoringDiagnostic.DeterministicComparer)
            .ToArray();

        return result with { Diagnostics = diagnostics };
    }

    private sealed class Parser
    {
        private readonly SourceText source;
        private readonly IReadOnlyList<SyntaxToken> tokens;
        private readonly List<AuthoringDiagnostic> diagnostics = [];
        private int position;

        public Parser(
            SourceText source,
            IReadOnlyList<SyntaxToken> tokens)
        {
            this.source = source;
            this.tokens = tokens;
        }

        public CompilationUnitSyntax ParseCompilationUnit()
        {
            var version = 0;

            if (MatchIdentifier("ganglion"))
            {
                var versionToken = Expect(TokenKind.Number, "Expected authoring language version.");
                if (versionToken.Kind == TokenKind.Number &&
                    !int.TryParse(
                        versionToken.Text,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out version))
                {
                    Report(
                        versionToken.Span,
                        "Language version must be a positive integer.");
                }

                Expect(TokenKind.Semicolon, "Expected ';' after authoring language version.");
            }
            else
            {
                Report(Current.Span, "Expected 'ganglion <version>;' declaration.");
            }

            if (version != 1)
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    AuthoringDiagnosticCodes.UnsupportedLanguageVersion,
                    DiagnosticSeverity.Error,
                    $"Unsupported Ganglion authoring language version '{version}'.",
                    source.NormalizedPath,
                    Current.Span));
            }

            ModuleSyntax? module = null;

            if (MatchIdentifier("module"))
            {
                var moduleStart = Previous.Span.Start;
                var name = ExpectIdentifier("Expected module name.");

                Expect(TokenKind.OpenBrace, "Expected '{' after module name.");

                var declarations = new List<DeclarationSyntax>();

                while (Current.Kind != TokenKind.EndOfFile &&
                       Current.Kind != TokenKind.CloseBrace)
                {
                    var declaration = ParseDeclaration();
                    if (declaration is not null)
                    {
                        declarations.Add(declaration);
                    }
                    else
                    {
                        SynchronizeDeclaration();
                    }
                }

                var closeBrace = Expect(TokenKind.CloseBrace, "Expected '}' at end of module.");
                var moduleEnd = closeBrace.Span.End;

                module = new ModuleSyntax(
                    name,
                    declarations,
                    SourceSpan.FromBounds(moduleStart, moduleEnd));
            }
            else
            {
                Report(Current.Span, "Expected module declaration.");
            }

            if (Current.Kind != TokenKind.EndOfFile)
            {
                Report(Current.Span, "Unexpected tokens after module.");
            }

            return new CompilationUnitSyntax(
                version,
                module,
                diagnostics
                    .OrderBy(static diagnostic => diagnostic, AuthoringDiagnostic.DeterministicComparer)
                    .ToArray());
        }

        private DeclarationSyntax? ParseDeclaration()
        {
            if (!TryReadIdentifier(out var keyword))
            {
                Report(Current.Span, "Expected declaration.");
                return null;
            }

            return keyword.Text switch
            {
                "input" => ParseInput(keyword.Span.Start),
                "neuron" => ParseNeuron(keyword.Span.Start),
                "connect" => ParseConnect(keyword.Span.Start),
                "timeout" => ParseTimeout(keyword.Span.Start),
                "watchdog" => ParseWatchdog(keyword.Span.Start),
                "debounce" => ParseDebounce(keyword.Span.Start),
                "latch" => ParseLatch(keyword.Span.Start),
                "sequence" => ParseSequence(keyword.Span.Start),
                "action" => ParseAction(keyword.Span.Start),
                _ => UnknownDeclaration(keyword),
            };
        }

        private DeclarationSyntax? ParseInput(int start)
        {
            if (MatchIdentifier("pulse"))
            {
                var name = ExpectIdentifier("Expected pulse input name.");
                var end = Expect(TokenKind.Semicolon, "Expected ';' after pulse input.").Span.End;
                return new PulseInputDeclarationSyntax(
                    name,
                    SourceSpan.FromBounds(start, end));
            }

            if (MatchIdentifier("bool"))
            {
                var name = ExpectIdentifier("Expected Boolean input name.");
                ExpectIdentifierValue("mode", "Expected 'mode' in Boolean input.");

                BooleanInputModeSyntax mode;

                if (MatchIdentifier("edge"))
                {
                    mode = BooleanInputModeSyntax.Edge;
                }
                else if (MatchIdentifier("level"))
                {
                    mode = BooleanInputModeSyntax.Level;
                }
                else
                {
                    Report(Current.Span, "Expected Boolean input mode 'edge' or 'level'.");
                    mode = BooleanInputModeSyntax.Edge;
                }

                Expect(TokenKind.OpenBrace, "Expected '{' for Boolean input mapping.");

                ExpectIdentifierValue("true", "Expected 'true' mapping.");
                Expect(TokenKind.Arrow, "Expected '->' after 'true'.");
                var trueTarget = ExpectIdentifier("Expected true target symbol.");
                Expect(TokenKind.Semicolon, "Expected ';' after true mapping.");

                ExpectIdentifierValue("false", "Expected 'false' mapping.");
                Expect(TokenKind.Arrow, "Expected '->' after 'false'.");
                var falseTarget = ExpectIdentifier("Expected false target symbol.");
                Expect(TokenKind.Semicolon, "Expected ';' after false mapping.");

                ExpectIdentifierValue("unknown", "Expected 'unknown' mapping.");
                Expect(TokenKind.Arrow, "Expected '->' after 'unknown'.");
                var unknownTarget = ExpectIdentifier("Expected unknown target symbol.");
                Expect(TokenKind.Semicolon, "Expected ';' after unknown mapping.");

                Expect(TokenKind.CloseBrace, "Expected '}' after Boolean input mapping.");
                var end = Expect(TokenKind.Semicolon, "Expected ';' after Boolean input.").Span.End;

                return new BooleanInputDeclarationSyntax(
                    name,
                    mode,
                    trueTarget,
                    falseTarget,
                    unknownTarget,
                    SourceSpan.FromBounds(start, end));
            }

            Report(Current.Span, "Expected input kind 'pulse' or 'bool'.");
            return null;
        }

        private DeclarationSyntax ParseNeuron(int start)
        {
            var name = ExpectIdentifier("Expected neuron name.");

            if (MatchIdentifier("accumulator"))
            {
                ExpectIdentifierValue("threshold", "Expected 'threshold'.");
                var threshold = Expect(TokenKind.Number, "Expected threshold decimal.");

                string? refractory = null;
                if (MatchIdentifier("refractory"))
                {
                    refractory = Expect(TokenKind.Number, "Expected refractory duration.").Text;
                }

                var end = Expect(TokenKind.Semicolon, "Expected ';' after neuron.").Span.End;

                return new AccumulatorNeuronDeclarationSyntax(
                    name,
                    threshold.Text,
                    refractory,
                    SourceSpan.FromBounds(start, end));
            }

            if (MatchIdentifier("leaky"))
            {
                ExpectIdentifierValue("threshold", "Expected 'threshold'.");
                var threshold = Expect(TokenKind.Number, "Expected threshold decimal.");

                ExpectIdentifierValue("leak", "Expected 'leak'.");
                var leakAmount = Expect(TokenKind.Number, "Expected leak amount decimal.");

                ExpectIdentifierValue("every", "Expected 'every'.");
                var leakInterval = Expect(TokenKind.Number, "Expected leak interval duration.");

                string? refractory = null;
                if (MatchIdentifier("refractory"))
                {
                    refractory = Expect(TokenKind.Number, "Expected refractory duration.").Text;
                }

                var end = Expect(TokenKind.Semicolon, "Expected ';' after neuron.").Span.End;

                return new LeakyAccumulatorNeuronDeclarationSyntax(
                    name,
                    threshold.Text,
                    leakAmount.Text,
                    leakInterval.Text,
                    refractory,
                    SourceSpan.FromBounds(start, end));
            }

            Report(
                Current.Span,
                "Expected neuron kind 'accumulator' or 'leaky'.");

            var fallbackEnd =
                Expect(TokenKind.Semicolon, "Expected ';' after neuron.").Span.End;

            return new AccumulatorNeuronDeclarationSyntax(
                name,
                string.Empty,
                null,
                SourceSpan.FromBounds(start, fallbackEnd));
        }

        private DeclarationSyntax ParseConnect(int start)
        {
            var name = ExpectIdentifier("Expected connection name.");
            Expect(TokenKind.Colon, "Expected ':' after connection name.");

            var sourceReference = ParseSymbolReference();
            Expect(TokenKind.Arrow, "Expected '->' in connection.");
            var targetReference = ParseSymbolReference();

            ExpectIdentifierValue("weight", "Expected 'weight' in connection.");
            var weight = Expect(TokenKind.Number, "Expected connection weight.");

            ExpectIdentifierValue("delay", "Expected 'delay' in connection.");
            var delay = Expect(TokenKind.Number, "Expected connection delay.");

            var end = Expect(TokenKind.Semicolon, "Expected ';' after connection.").Span.End;

            return new ConnectDeclarationSyntax(
                name,
                sourceReference,
                targetReference,
                weight.Text,
                delay.Text,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseTimeout(int start)
        {
            var name = ExpectIdentifier("Expected timeout name.");
            ExpectIdentifierValue("from", "Expected 'from'.");
            var sourceReference = ParseSymbolReference();
            ExpectIdentifierValue("duration", "Expected 'duration'.");
            var duration = Expect(TokenKind.Number, "Expected timeout duration.");
            var end = Expect(TokenKind.Semicolon, "Expected ';' after timeout.").Span.End;

            return new TimeoutDeclarationSyntax(
                name,
                sourceReference,
                duration.Text,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseWatchdog(int start)
        {
            var name = ExpectIdentifier("Expected watchdog name.");
            ExpectIdentifierValue("from", "Expected 'from'.");
            var sourceReference = ParseSymbolReference();
            ExpectIdentifierValue("timeout", "Expected 'timeout'.");
            var timeout = Expect(TokenKind.Number, "Expected watchdog timeout.");
            var end = Expect(TokenKind.Semicolon, "Expected ';' after watchdog.").Span.End;

            return new WatchdogDeclarationSyntax(
                name,
                sourceReference,
                timeout.Text,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseDebounce(int start)
        {
            var name = ExpectIdentifier("Expected debounce name.");
            ExpectIdentifierValue("from", "Expected 'from'.");
            var sourceReference = ParseSymbolReference();
            ExpectIdentifierValue("quiet", "Expected 'quiet'.");
            var quiet = Expect(TokenKind.Number, "Expected debounce quiet duration.");
            var end = Expect(TokenKind.Semicolon, "Expected ';' after debounce.").Span.End;

            return new DebounceDeclarationSyntax(
                name,
                sourceReference,
                quiet.Text,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseLatch(int start)
        {
            var name = ExpectIdentifier("Expected latch name.");
            ExpectIdentifierValue("set", "Expected 'set'.");
            var setReference = ParseSymbolReference();
            ExpectIdentifierValue("reset", "Expected 'reset'.");
            var resetReference = ParseSymbolReference();
            var end = Expect(TokenKind.Semicolon, "Expected ';' after latch.").Span.End;

            return new LatchDeclarationSyntax(
                name,
                setReference,
                resetReference,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseSequence(int start)
        {
            var name = ExpectIdentifier("Expected sequence name.");
            ExpectIdentifierValue("from", "Expected 'from'.");
            var sourceReference = ParseSymbolReference();
            ExpectIdentifierValue("delay", "Expected 'delay'.");
            var delay = Expect(TokenKind.Number, "Expected sequence delay.");
            ExpectIdentifierValue("steps", "Expected 'steps'.");

            var steps = new List<string>();

            if (Current.Kind == TokenKind.Identifier)
            {
                steps.Add(ExpectIdentifier("Expected sequence step."));

                while (Match(TokenKind.Comma))
                {
                    steps.Add(ExpectIdentifier("Expected sequence step after ','."));
                }
            }

            var end = Expect(TokenKind.Semicolon, "Expected ';' after sequence.").Span.End;

            return new SequenceDeclarationSyntax(
                name,
                sourceReference,
                delay.Text,
                steps,
                SourceSpan.FromBounds(start, end));
        }

        private DeclarationSyntax ParseAction(int start)
        {
            var name = ExpectIdentifier("Expected action name.");
            ExpectIdentifierValue("from", "Expected 'from'.");
            var sourceReference = ParseSymbolReference();

            ExpectIdentifierValue("intent", "Expected 'intent'.");
            var intent = Expect(TokenKind.String, "Expected action intent string.");

            ExpectIdentifierValue("resource", "Expected 'resource'.");
            var resource = Expect(TokenKind.String, "Expected action resource string.");

            ExpectIdentifierValue("payload", "Expected 'payload'.");
            var payload = Expect(TokenKind.String, "Expected action payload string.");

            string? priority = null;
            if (MatchIdentifier("priority"))
            {
                priority = Expect(TokenKind.Number, "Expected action priority integer.").Text;
            }

            var end = Expect(TokenKind.Semicolon, "Expected ';' after action.").Span.End;

            return new ActionDeclarationSyntax(
                name,
                sourceReference,
                intent.Value ?? string.Empty,
                resource.Value ?? string.Empty,
                payload.Value ?? string.Empty,
                priority,
                SourceSpan.FromBounds(start, end));
        }

        private SymbolReferenceSyntax ParseSymbolReference()
        {
            var first = Expect(TokenKind.Identifier, "Expected symbol reference.");
            if (first.Kind != TokenKind.Identifier)
            {
                return new SymbolReferenceSyntax(
                    null,
                    string.Empty,
                    first.Span);
            }

            if (!Match(TokenKind.ColonColon))
            {
                return new SymbolReferenceSyntax(
                    null,
                    first.Text,
                    first.Span);
            }

            var second = Expect(TokenKind.Identifier, "Expected symbol after '::'.");

            return new SymbolReferenceSyntax(
                first.Text,
                second.Text,
                SourceSpan.FromBounds(first.Span.Start, second.Span.End));
        }

        private DeclarationSyntax? UnknownDeclaration(SyntaxToken keyword)
        {
            Report(
                keyword.Span,
                $"Unknown declaration keyword '{keyword.Text}'.");
            return null;
        }

        private void SynchronizeDeclaration()
        {
            while (Current.Kind != TokenKind.EndOfFile &&
                   Current.Kind != TokenKind.CloseBrace)
            {
                if (Current.Kind == TokenKind.Semicolon)
                {
                    NextToken();
                    return;
                }

                NextToken();
            }
        }

        private string ExpectIdentifier(string message)
        {
            var token = Expect(TokenKind.Identifier, message);
            return token.Kind == TokenKind.Identifier
                ? token.Text
                : string.Empty;
        }

        private void ExpectIdentifierValue(
            string value,
            string message)
        {
            if (!MatchIdentifier(value))
            {
                Report(Current.Span, message);
            }
        }

        private bool MatchIdentifier(string value)
        {
            if (Current.Kind == TokenKind.Identifier &&
                string.Equals(Current.Text, value, StringComparison.Ordinal))
            {
                NextToken();
                return true;
            }

            return false;
        }

        private bool TryReadIdentifier(out SyntaxToken token)
        {
            if (Current.Kind == TokenKind.Identifier)
            {
                token = NextToken();
                return true;
            }

            token = default;
            return false;
        }

        private bool Match(TokenKind kind)
        {
            if (Current.Kind != kind)
            {
                return false;
            }

            NextToken();
            return true;
        }

        private SyntaxToken Expect(
            TokenKind kind,
            string message)
        {
            if (Current.Kind == kind)
            {
                return NextToken();
            }

            Report(Current.Span, message);

            return new SyntaxToken(
                kind,
                string.Empty,
                null,
                new SourceSpan(Current.Span.Start, 0));
        }

        private void Report(
            SourceSpan span,
            string message)
        {
            diagnostics.Add(new AuthoringDiagnostic(
                AuthoringDiagnosticCodes.SyntaxError,
                DiagnosticSeverity.Error,
                message,
                source.NormalizedPath,
                span));
        }

        private SyntaxToken Current =>
            Peek(0);

        private SyntaxToken Previous =>
            position == 0
                ? tokens[0]
                : tokens[Math.Min(position - 1, tokens.Count - 1)];

        private SyntaxToken Peek(int offset)
        {
            var index = position + offset;
            if (index >= tokens.Count)
            {
                return tokens[^1];
            }

            return tokens[index];
        }

        private SyntaxToken NextToken()
        {
            var current = Current;

            if (position < tokens.Count - 1)
            {
                position++;
            }

            return current;
        }
    }
}
