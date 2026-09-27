using System.Globalization;

namespace Ganglion.Authoring;

public static class GanglionProjectParser
{
    public const int SupportedProjectFormatVersion = 1;
    public const int AnalysisSourceVersion = 1;

    public static GanglionProjectSyntax Parse(
        SourceText source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var lexer =
            new Lexer(source);

        var tokens =
            lexer.Lex();

        var parser =
            new Parser(
                source,
                tokens);

        var result =
            parser.ParseProject();

        var diagnostics =
            lexer.Diagnostics
                .Concat(
                    result.Diagnostics)
                .Distinct()
                .OrderBy(
                    static diagnostic =>
                        diagnostic,
                    AuthoringDiagnostic
                        .DeterministicComparer)
                .ToArray();

        return result with
        {
            Diagnostics = diagnostics,
        };
    }

    private sealed class Parser
    {
        private const string EquipmentPrefix =
            "ganglion 2;\n";

        private readonly SourceText source;
        private readonly IReadOnlyList<SyntaxToken> tokens;
        private readonly List<AuthoringDiagnostic>
            diagnostics = [];

        private int position;

        public Parser(
            SourceText source,
            IReadOnlyList<SyntaxToken> tokens)
        {
            this.source = source;
            this.tokens = tokens;
        }

        public GanglionProjectSyntax ParseProject()
        {
            ExpectIdentifierValue(
                "ganglion",
                "Expected 'ganglion project <version>;' declaration.");
            ExpectIdentifierValue(
                "project",
                "Expected 'project' after 'ganglion'.");

            var version =
                ExpectInt(
                    "Expected Project Document format version.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after Project Document format version.");

            if (version !=
                SupportedProjectFormatVersion)
            {
                diagnostics.Add(
                    new AuthoringDiagnostic(
                        AuthoringDiagnosticCodes
                            .UnsupportedProjectFormatVersion,
                        DiagnosticSeverity.Error,
                        $"Unsupported Ganglion Project Document format version '{version}'.",
                        source.NormalizedPath,
                        CurrentOrPreviousSpan()));
            }

            var (
                equipmentSource,
                equipment) =
                ParseEquipmentSection();

            ProjectDeploymentSyntax? deployment =
                null;

            ProjectAnalysisSyntax? analysis =
                null;

            if (MatchIdentifier(
                    "deployment",
                    out var deploymentToken))
            {
                deployment =
                    ParseDeployment(
                        deploymentToken.Span.Start);
            }

            if (MatchIdentifier(
                    "analysis",
                    out var analysisToken))
            {
                analysis =
                    ParseAnalysis(
                        analysisToken.Span.Start);
            }

            if (Current.Kind !=
                TokenKind.EndOfFile)
            {
                Report(
                    Current.Span,
                    $"Unexpected top-level Project token '{Current.Text}'.");
            }

            return new GanglionProjectSyntax(
                version,
                equipmentSource,
                equipment,
                deployment,
                analysis,
                diagnostics
                    .OrderBy(
                        static diagnostic =>
                            diagnostic,
                        AuthoringDiagnostic
                            .DeterministicComparer)
                    .ToArray());
        }

        private (
            string Source,
            EquipmentSyntax? Equipment)
            ParseEquipmentSection()
        {
            if (!IsIdentifier(
                    Current,
                    "equipment"))
            {
                Report(
                    Current.Span,
                    "Project Document requires one Equipment section.");
                return (
                    string.Empty,
                    null);
            }

            var sectionStart =
                Current.Span.Start;

            var scan =
                position;

            while (scan <
                       tokens.Count &&
                   tokens[scan].Kind !=
                       TokenKind.OpenBrace &&
                   tokens[scan].Kind !=
                       TokenKind.EndOfFile)
            {
                scan++;
            }

            if (scan >=
                    tokens.Count ||
                tokens[scan].Kind !=
                    TokenKind.OpenBrace)
            {
                Report(
                    Current.Span,
                    "Expected '{' in Equipment section.");
                position =
                    tokens.Count - 1;
                return (
                    string.Empty,
                    null);
            }

            var depth = 0;
            var closeIndex = -1;

            for (var index = scan;
                 index < tokens.Count;
                 index++)
            {
                if (tokens[index].Kind ==
                    TokenKind.OpenBrace)
                {
                    depth++;
                }
                else if (tokens[index].Kind ==
                         TokenKind.CloseBrace)
                {
                    depth--;

                    if (depth == 0)
                    {
                        closeIndex =
                            index;
                        break;
                    }
                }
                else if (tokens[index].Kind ==
                         TokenKind.EndOfFile)
                {
                    break;
                }
            }

            if (closeIndex < 0)
            {
                Report(
                    tokens[scan].Span,
                    "Unterminated Equipment section.");
                position =
                    tokens.Count - 1;
                return (
                    string.Empty,
                    null);
            }

            var sectionEnd =
                tokens[closeIndex]
                    .Span
                    .End;

            var sectionText =
                source.Text[
                    sectionStart..
                    sectionEnd];

            position =
                closeIndex + 1;

            var equipmentSource =
                EquipmentPrefix +
                sectionText +
                "\n";

            var parsed =
                GanglionParser.Parse(
                    new SourceText(
                        source.Path,
                        equipmentSource));

            var delta =
                sectionStart -
                EquipmentPrefix.Length;

            foreach (var diagnostic in
                     parsed.Diagnostics)
            {
                diagnostics.Add(
                    diagnostic with
                    {
                        SourcePath =
                            source.NormalizedPath,
                        Span =
                            Shift(
                                diagnostic.Span,
                                delta),
                    });
            }

            return (
                equipmentSource,
                parsed.Equipment is null
                    ? null
                    : Shift(
                        parsed.Equipment,
                        delta));
        }

        private ProjectDeploymentSyntax ParseDeployment(
            int start)
        {
            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after deployment.");

            ExpectIdentifierValue(
                "vendor",
                "Expected deployment vendor.");

            var vendor =
                ExpectString(
                    "Expected vendor adapter ID string.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after deployment vendor.");

            var observations =
                new List<ProjectObservationBindingSyntax>();

            while (MatchIdentifier(
                       "observation",
                       out var observationToken))
            {
                observations.Add(
                    ParseObservationBinding(
                        observationToken.Span.Start));
            }

            ProjectSafetySyntax? safety =
                null;

            if (MatchIdentifier(
                    "safety",
                    out var safetyToken))
            {
                safety =
                    ParseSafety(
                        safetyToken.Span.Start);
            }
            else
            {
                Report(
                    Current.Span,
                    "Deployment requires a safety block.");
            }

            ProjectLocalHostSyntax? local =
                null;

            if (MatchIdentifier(
                    "local",
                    out var localToken))
            {
                local =
                    ParseLocal(
                        localToken.Span.Start);
            }
            else
            {
                Report(
                    Current.Span,
                    "Deployment requires a local block.");
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after deployment.")
                .Span
                .End;

            return new ProjectDeploymentSyntax(
                vendor,
                observations,
                safety,
                local,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectObservationBindingSyntax
            ParseObservationBinding(
                int start)
        {
            var observationName =
                ExpectIdentifier(
                    "Expected Observation name.");

            Expect(
                TokenKind.Arrow,
                "Expected '->' after Observation name.");

            var signalId =
                ExpectString(
                    "Expected HardwareSignalId string.");

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Observation deployment binding.");

            ExpectIdentifierValue(
                "initial",
                "Expected 'initial' in Observation deployment binding.");

            var initialValue =
                ExpectBoolean(
                    "Expected initial Boolean value.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after initial value.");

            ExpectIdentifierValue(
                "quality",
                "Expected 'quality' in Observation deployment binding.");

            var quality =
                ExpectIdentifier(
                    "Expected Observation quality.");

            if (quality is not
                ("Good" or
                 "Unknown" or
                 "Bad"))
            {
                Report(
                    Previous.Span,
                    "Observation quality must be 'Good', 'Unknown', or 'Bad'.");
            }

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after Observation quality.");

            ulong? correlation =
                null;

            if (MatchIdentifier(
                    "correlation",
                    out _))
            {
                correlation =
                    ExpectUlong(
                        "Expected non-negative correlation sequence.");

                Expect(
                    TokenKind.Semicolon,
                    "Expected ';' after correlation sequence.");
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Observation deployment binding.")
                .Span
                .End;

            return new ProjectObservationBindingSyntax(
                observationName,
                signalId,
                initialValue,
                quality,
                correlation,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectSafetySyntax ParseSafety(
            int start)
        {
            var policyVersion =
                ExpectString(
                    "Expected Safety policy version string.");

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Safety policy version.");

            var required =
                new List<string>();

            while (MatchIdentifier(
                       "require",
                       out _))
            {
                required.Add(
                    ExpectString(
                        "Expected required Safety fact name."));

                Expect(
                    TokenKind.Semicolon,
                    "Expected ';' after required Safety fact.");
            }

            ProjectSafetyContextSyntax? context =
                null;

            if (MatchIdentifier(
                    "context",
                    out var contextToken))
            {
                context =
                    ParseSafetyContext(
                        contextToken.Span.Start);
            }
            else
            {
                Report(
                    Current.Span,
                    "Safety block requires a context block.");
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Safety block.")
                .Span
                .End;

            return new ProjectSafetySyntax(
                policyVersion,
                required,
                context,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectSafetyContextSyntax ParseSafetyContext(
            int start)
        {
            var contextVersion =
                ExpectString(
                    "Expected Safety context version string.");

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Safety context version.");

            ExpectIdentifierValue(
                "observed_at",
                "Expected 'observed_at' in Safety context.");

            var observedAt =
                ExpectLong(
                    "Expected observed_at integer.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after observed_at.");

            ExpectIdentifierValue(
                "valid_until",
                "Expected 'valid_until' in Safety context.");

            var validUntil =
                ExpectLong(
                    "Expected valid_until integer.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after valid_until.");

            ExpectIdentifierValue(
                "mode",
                "Expected 'mode' in Safety context.");

            var operatingMode =
                ExpectString(
                    "Expected Safety operating mode string.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after Safety operating mode.");

            var facts =
                new SortedDictionary<string, bool>(
                    StringComparer.Ordinal);

            while (MatchIdentifier(
                       "fact",
                       out var factToken))
            {
                var name =
                    ExpectString(
                        "Expected Safety fact name.");

                var value =
                    ExpectBoolean(
                        "Expected Safety fact Boolean value.");

                Expect(
                    TokenKind.Semicolon,
                    "Expected ';' after Safety fact.");

                if (!facts.TryAdd(
                        name,
                        value))
                {
                    Report(
                        factToken.Span,
                        $"Duplicate Safety fact '{name}'.");
                }
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Safety context.")
                .Span
                .End;

            return new ProjectSafetyContextSyntax(
                contextVersion,
                observedAt,
                validUntil,
                operatingMode,
                facts,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectLocalHostSyntax ParseLocal(
            int start)
        {
            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after local.");

            ExpectIdentifierValue(
                "connection_generation",
                "Expected 'connection_generation' in local block.");

            var connectionGeneration =
                ExpectUlong(
                    "Expected connection generation.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after connection generation.");

            ExpectIdentifierValue(
                "initial_logical_time",
                "Expected 'initial_logical_time' in local block.");

            var initialLogicalTime =
                ExpectLong(
                    "Expected initial logical time.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after initial logical time.");

            ExpectIdentifierValue(
                "max_steps",
                "Expected 'max_steps' in local block.");

            var maxSteps =
                ExpectInt(
                    "Expected max_steps integer.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after max_steps.");

            ExpectIdentifierValue(
                "pipe",
                "Expected 'pipe' in local block.");

            var pipe =
                ExpectString(
                    "Expected local pipe name string.");

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after pipe.");

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after local block.")
                .Span
                .End;

            return new ProjectLocalHostSyntax(
                connectionGeneration,
                initialLogicalTime,
                maxSteps,
                pipe,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectAnalysisSyntax ParseAnalysis(
            int start)
        {
            var sourceVersion =
                ExpectInt(
                    "Expected Analysis Source version.");

            if (sourceVersion !=
                AnalysisSourceVersion)
            {
                Report(
                    Previous.Span,
                    $"Unsupported Analysis Source version '{sourceVersion}'.");
            }

            var profileId =
                ExpectString(
                    "Expected Analysis profile ID string.");

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Analysis profile.");

            var rules =
                new List<ProjectAnalysisRuleSyntax>();

            while (MatchIdentifier(
                       "rule",
                       out var ruleToken))
            {
                rules.Add(
                    ParseAnalysisRule(
                        ruleToken.Span.Start));
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Analysis section.")
                .Span
                .End;

            return new ProjectAnalysisSyntax(
                sourceVersion,
                profileId,
                rules,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectAnalysisRuleSyntax ParseAnalysisRule(
            int start)
        {
            var id =
                ExpectString(
                    "Expected Analysis rule ID string.");

            var kind =
                ExpectIdentifier(
                    "Expected Analysis rule kind.");

            if (kind is not
                ("Forbid" or
                 "RequireCount" or
                 "Before" or
                 "EventuallyAfter" or
                 "MaxOpen"))
            {
                Report(
                    Previous.Span,
                    $"Unknown Analysis rule kind '{kind}'.");
            }

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Analysis rule.");

            ProjectAnalysisMatchSyntax? match = null;
            ProjectAnalysisMatchSyntax? prerequisite = null;
            ProjectAnalysisMatchSyntax? target = null;
            ProjectAnalysisMatchSyntax? trigger = null;
            ProjectAnalysisMatchSyntax? begin = null;
            ProjectAnalysisMatchSyntax? endMatch = null;
            IReadOnlyList<string>? correlateBy = null;
            int? minimum = null;
            int? maximumCount = null;
            long? maxLogicalNanoseconds = null;
            int? maximumOpen = null;

            var seen =
                new HashSet<string>(
                    StringComparer.Ordinal);

            while (Current.Kind !=
                       TokenKind.CloseBrace &&
                   Current.Kind !=
                       TokenKind.EndOfFile)
            {
                if (Current.Kind !=
                    TokenKind.Identifier)
                {
                    Report(
                        Current.Span,
                        "Expected Analysis rule clause.");
                    Advance();
                    continue;
                }

                var clause =
                    Current;

                Advance();

                if (!seen.Add(
                        clause.Text))
                {
                    Report(
                        clause.Span,
                        $"Duplicate Analysis rule clause '{clause.Text}'.");
                }

                switch (clause.Text)
                {
                    case "match":
                        match =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "prerequisite":
                        prerequisite =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "target":
                        target =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "trigger":
                        trigger =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "begin":
                        begin =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "end":
                        endMatch =
                            ParseAnalysisMatch(
                                clause.Span.Start);
                        break;

                    case "correlate_by":
                        correlateBy =
                            ParseStringList();
                        break;

                    case "minimum":
                        minimum =
                            ExpectInt(
                                "Expected minimum integer.");
                        Expect(
                            TokenKind.Semicolon,
                            "Expected ';' after minimum.");
                        break;

                    case "maximum_count":
                        maximumCount =
                            ExpectInt(
                                "Expected maximum_count integer.");
                        Expect(
                            TokenKind.Semicolon,
                            "Expected ';' after maximum_count.");
                        break;

                    case "max_logical_nanoseconds":
                        maxLogicalNanoseconds =
                            ExpectLong(
                                "Expected max_logical_nanoseconds integer.");
                        Expect(
                            TokenKind.Semicolon,
                            "Expected ';' after max_logical_nanoseconds.");
                        break;

                    case "maximum_open":
                        maximumOpen =
                            ExpectInt(
                                "Expected maximum_open integer.");
                        Expect(
                            TokenKind.Semicolon,
                            "Expected ';' after maximum_open.");
                        break;

                    default:
                        Report(
                            clause.Span,
                            $"Unknown Analysis rule clause '{clause.Text}'.");
                        SynchronizeStatement();
                        break;
                }
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Analysis rule.")
                .Span
                .End;

            return new ProjectAnalysisRuleSyntax(
                id,
                kind,
                match,
                prerequisite,
                target,
                trigger,
                begin,
                endMatch,
                correlateBy,
                minimum,
                maximumCount,
                maxLogicalNanoseconds,
                maximumOpen,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private ProjectAnalysisMatchSyntax ParseAnalysisMatch(
            int start)
        {
            var recordType =
                ExpectIdentifier(
                    "Expected execution-log record type.");

            Expect(
                TokenKind.OpenBrace,
                "Expected '{' after Analysis match record type.");

            var attributes =
                new SortedDictionary<string, string>(
                    StringComparer.Ordinal);

            while (MatchIdentifier(
                       "attribute",
                       out var attributeToken))
            {
                var key =
                    ExpectString(
                        "Expected Analysis match attribute key.");

                var value =
                    ExpectString(
                        "Expected Analysis match attribute value.");

                Expect(
                    TokenKind.Semicolon,
                    "Expected ';' after Analysis match attribute.");

                if (!attributes.TryAdd(
                        key,
                        value))
                {
                    Report(
                        attributeToken.Span,
                        $"Duplicate Analysis match attribute '{key}'.");
                }
            }

            var end =
                Expect(
                    TokenKind.CloseBrace,
                    "Expected '}' after Analysis match.")
                .Span
                .End;

            return new ProjectAnalysisMatchSyntax(
                recordType,
                attributes,
                SourceSpan.FromBounds(
                    start,
                    end));
        }

        private IReadOnlyList<string> ParseStringList()
        {
            var values =
                new List<string>
                {
                    ExpectString(
                        "Expected correlate_by value string."),
                };

            while (Current.Kind ==
                   TokenKind.Comma)
            {
                Advance();

                values.Add(
                    ExpectString(
                        "Expected correlate_by value string after ','."));
            }

            Expect(
                TokenKind.Semicolon,
                "Expected ';' after correlate_by.");

            return values;
        }

        private void SynchronizeStatement()
        {
            while (Current.Kind !=
                       TokenKind.EndOfFile &&
                   Current.Kind !=
                       TokenKind.CloseBrace &&
                   Current.Kind !=
                       TokenKind.Semicolon)
            {
                Advance();
            }

            if (Current.Kind ==
                TokenKind.Semicolon)
            {
                Advance();
            }
        }

        private int ExpectInt(
            string message)
        {
            var token =
                Expect(
                    TokenKind.Number,
                    message);

            if (token.Kind ==
                    TokenKind.Number &&
                int.TryParse(
                    token.Text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var value))
            {
                return value;
            }

            if (token.Kind ==
                TokenKind.Number)
            {
                Report(
                    token.Span,
                    message);
            }

            return 0;
        }

        private long ExpectLong(
            string message)
        {
            var token =
                Expect(
                    TokenKind.Number,
                    message);

            if (token.Kind ==
                    TokenKind.Number &&
                long.TryParse(
                    token.Text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var value))
            {
                return value;
            }

            if (token.Kind ==
                TokenKind.Number)
            {
                Report(
                    token.Span,
                    message);
            }

            return 0;
        }

        private ulong ExpectUlong(
            string message)
        {
            var token =
                Expect(
                    TokenKind.Number,
                    message);

            if (token.Kind ==
                    TokenKind.Number &&
                ulong.TryParse(
                    token.Text,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var value))
            {
                return value;
            }

            if (token.Kind ==
                TokenKind.Number)
            {
                Report(
                    token.Span,
                    message);
            }

            return 0;
        }

        private bool ExpectBoolean(
            string message)
        {
            var token =
                Expect(
                    TokenKind.Identifier,
                    message);

            if (token.Kind ==
                TokenKind.Identifier)
            {
                if (string.Equals(
                        token.Text,
                        "true",
                        StringComparison.Ordinal))
                {
                    return true;
                }

                if (string.Equals(
                        token.Text,
                        "false",
                        StringComparison.Ordinal))
                {
                    return false;
                }

                Report(
                    token.Span,
                    message);
            }

            return false;
        }

        private string ExpectIdentifier(
            string message)
        {
            var token =
                Expect(
                    TokenKind.Identifier,
                    message);

            return token.Kind ==
                TokenKind.Identifier
                    ? token.Text
                    : string.Empty;
        }

        private string ExpectString(
            string message)
        {
            var token =
                Expect(
                    TokenKind.String,
                    message);

            return token.Kind ==
                TokenKind.String
                    ? token.Value ??
                      string.Empty
                    : string.Empty;
        }

        private void ExpectIdentifierValue(
            string expected,
            string message)
        {
            var token =
                Expect(
                    TokenKind.Identifier,
                    message);

            if (token.Kind ==
                    TokenKind.Identifier &&
                !string.Equals(
                    token.Text,
                    expected,
                    StringComparison.Ordinal))
            {
                Report(
                    token.Span,
                    message);
            }
        }

        private SyntaxToken Expect(
            TokenKind kind,
            string message)
        {
            var token =
                Current;

            if (token.Kind ==
                kind)
            {
                Advance();
                return token;
            }

            Report(
                token.Span,
                message);

            if (token.Kind !=
                TokenKind.EndOfFile)
            {
                Advance();
            }

            return token;
        }

        private bool MatchIdentifier(
            string value,
            out SyntaxToken token)
        {
            token =
                Current;

            if (!IsIdentifier(
                    token,
                    value))
            {
                return false;
            }

            Advance();
            return true;
        }

        private static bool IsIdentifier(
            SyntaxToken token,
            string value) =>
            token.Kind ==
                TokenKind.Identifier &&
            string.Equals(
                token.Text,
                value,
                StringComparison.Ordinal);

        private SyntaxToken Current =>
            tokens[
                Math.Min(
                    position,
                    tokens.Count - 1)];

        private SyntaxToken Previous =>
            tokens[
                Math.Max(
                    0,
                    Math.Min(
                        position - 1,
                        tokens.Count - 1))];

        private void Advance()
        {
            if (position <
                tokens.Count - 1)
            {
                position++;
            }
        }

        private SourceSpan CurrentOrPreviousSpan() =>
            position == 0
                ? Current.Span
                : Previous.Span;

        private void Report(
            SourceSpan span,
            string message)
        {
            diagnostics.Add(
                new AuthoringDiagnostic(
                    AuthoringDiagnosticCodes
                        .ProjectSyntaxError,
                    DiagnosticSeverity.Error,
                    message,
                    source.NormalizedPath,
                    span));
        }

        private static SourceSpan Shift(
            SourceSpan span,
            int delta) =>
            new(
                checked(
                    span.Start +
                    delta),
                span.Length);

        private static EquipmentSyntax Shift(
            EquipmentSyntax equipment,
            int delta) =>
            equipment with
            {
                Span =
                    Shift(
                        equipment.Span,
                        delta),
                Declarations =
                    equipment.Declarations
                        .Select(
                            declaration =>
                                Shift(
                                    declaration,
                                    delta))
                        .ToArray(),
            };

        private static EquipmentDeclarationSyntax Shift(
            EquipmentDeclarationSyntax declaration,
            int delta) =>
            declaration switch
            {
                EquipmentRoleDeclarationSyntax role =>
                    role with
                    {
                        Span =
                            Shift(
                                role.Span,
                                delta),
                    },

                EquipmentObservationDeclarationSyntax
                    observation =>
                    observation with
                    {
                        Span =
                            Shift(
                                observation.Span,
                                delta),
                    },

                EquipmentConditionDeclarationSyntax
                    condition =>
                    condition with
                    {
                        Span =
                            Shift(
                                condition.Span,
                                delta),
                    },

                EquipmentOperationDeclarationSyntax
                    operation =>
                    operation with
                    {
                        Span =
                            Shift(
                                operation.Span,
                                delta),
                    },

                EquipmentProcedureDeclarationSyntax
                    procedure =>
                    procedure with
                    {
                        Span =
                            Shift(
                                procedure.Span,
                                delta),
                        Steps =
                            procedure.Steps
                                .Select(
                                    step =>
                                        Shift(
                                            step,
                                            delta))
                                .ToArray(),
                    },

                _ =>
                    declaration,
            };
        private static ProcedureStepSyntax Shift(
            ProcedureStepSyntax step,
            int delta) =>
            step switch
            {
                ProcedureInvokeStepSyntax invoke =>
                    invoke with
                    {
                        Span = Shift(invoke.Span, delta),
                    },
                ProcedureAwaitStepSyntax awaitStep =>
                    awaitStep with
                    {
                        Span = Shift(awaitStep.Span, delta),
                    },
                ProcedureAwaitWithinStepSyntax bounded =>
                    bounded with
                    {
                        Span = Shift(bounded.Span, delta),
                    },
                ProcedureCompleteStepSyntax complete =>
                    complete with
                    {
                        Span = Shift(complete.Span, delta),
                    },
                ProcedureFailStepSyntax fail =>
                    fail with
                    {
                        Span = Shift(fail.Span, delta),
                    },
                _ => step,
            };

    }
}
