using Ganglion.Authoring;

namespace Ganglion.Runtime.Tests;

public sealed class AuthoringParserTests
{
    [Fact]
    public void ParsesMinimalGraphSyntax()
    {
        var syntax = GanglionParser.Parse(new SourceText(
            "demo.ganglion",
            """
            ganglion 1;

            module Demo {
                input pulse A;
                input pulse B;
                neuron C accumulator threshold 1.0;
                connect A_C: A -> C weight 0.4 delay 0ms;
                connect B_C: B -> C weight 0.7 delay 0ms;
            }
            """));

        Assert.Empty(syntax.Diagnostics);
        Assert.Equal(1, syntax.LanguageVersion);

        var module = Assert.IsType<ModuleSyntax>(syntax.Module);
        Assert.Equal("Demo", module.Name);
        Assert.Collection(
            module.Declarations,
            declaration => Assert.IsType<PulseInputDeclarationSyntax>(declaration),
            declaration => Assert.IsType<PulseInputDeclarationSyntax>(declaration),
            declaration => Assert.IsType<AccumulatorNeuronDeclarationSyntax>(declaration),
            declaration => Assert.IsType<ConnectDeclarationSyntax>(declaration),
            declaration => Assert.IsType<ConnectDeclarationSyntax>(declaration));
    }

    [Fact]
    public void ParsesAllM5Constructs()
    {
        var syntax = GanglionParser.Parse(new SourceText(
            "all.ganglion",
            """
            ganglion 1;
            module Cell {
                input pulse Start;
                input pulse Reset;
                input bool Door mode level {
                    true -> DoorClosed;
                    false -> DoorOpen;
                    unknown -> DoorUnknown;
                };
                neuron Evidence accumulator threshold 1.25 refractory 10ms;
                neuron LeakyEvidence leaky threshold 1.5 leak 0.2 every 100ms refractory 10ms;
                connect start_evidence: Start -> Evidence weight 0.5 delay 2ms;
                timeout TimedOut from Start duration 500ms;
                watchdog CommLost from Start timeout 1000ms;
                debounce Settled from Start quiet 50ms;
                latch HasPart set Start reset Reset;
                sequence Transfer from Start delay 10ms steps Clamp, Vacuum, Move;
                action MoveAxis from Move intent "MoveAxis" resource "Axis1" payload "Target=100" priority -1;
            }
            """));

        Assert.Empty(syntax.Diagnostics);

        var module = Assert.IsType<ModuleSyntax>(syntax.Module);

        Assert.Contains(
            module.Declarations,
            static declaration => declaration is BooleanInputDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is LeakyAccumulatorNeuronDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is TimeoutDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is WatchdogDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is DebounceDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is LatchDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is SequenceDeclarationSyntax);
        Assert.Contains(
            module.Declarations,
            static declaration => declaration is ActionDeclarationSyntax);
    }

    [Fact]
    public void CommentsWhitespaceAndPathDoNotChangeSyntaxMeaning()
    {
        const string compact = """
            ganglion 1;
            module Demo {
                input pulse A;
                neuron B accumulator threshold 1.0;
                connect edge: A -> B weight 1.0 delay 0ms;
            }
            """;

        const string decorated = """
            // file header
            ganglion   1 ; /* same program */

            module Demo
            {
                input pulse A; // external pulse

                neuron B accumulator
                    threshold 1.0;

                connect edge:
                    A -> B
                    weight 1.0
                    delay 0ms;
            }
            """;

        var left = GanglionParser.Parse(new SourceText("one/path.ganglion", compact));
        var right = GanglionParser.Parse(new SourceText("other/path.ganglion", decorated));

        Assert.Empty(left.Diagnostics);
        Assert.Empty(right.Diagnostics);

        Assert.Equal(
            Normalize(left.Module!),
            Normalize(right.Module!));
    }

    [Fact]
    public void ParsesEquipmentLanguageV2()
    {
        var syntax = GanglionParser.Parse(new SourceText(
            "equipment.ganglion",
            """
            ganglion 2;

            equipment TransferCell {
                role Axis;
                observation level DoorClosed on Axis;
                observation edge StartRequested on Axis;
                condition Ready from DoorClosed;
                operation Move on Axis
                    intent "MoveAxis"
                    resource "TransferAxis"
                    payload "Target=Process"
                    priority -1;
            }
            """));

        Assert.Empty(syntax.Diagnostics);
        Assert.Equal(2, syntax.LanguageVersion);
        Assert.Null(syntax.Module);

        var equipment =
            Assert.IsType<EquipmentSyntax>(
                syntax.Equipment);

        Assert.Equal(
            "TransferCell",
            equipment.Name);

        Assert.Collection(
            equipment.Declarations,
            declaration =>
                Assert.IsType<EquipmentRoleDeclarationSyntax>(
                    declaration),
            declaration =>
            {
                var observation =
                    Assert.IsType<EquipmentObservationDeclarationSyntax>(
                        declaration);
                Assert.Equal(
                    EquipmentObservationModeSyntax.Level,
                    observation.Mode);
                Assert.Equal(
                    "Axis",
                    observation.RoleName);
            },
            declaration =>
            {
                var observation =
                    Assert.IsType<EquipmentObservationDeclarationSyntax>(
                        declaration);
                Assert.Equal(
                    EquipmentObservationModeSyntax.Edge,
                    observation.Mode);
            },
            declaration =>
            {
                var condition =
                    Assert.IsType<EquipmentConditionDeclarationSyntax>(
                        declaration);
                Assert.Equal(
                    "DoorClosed",
                    condition.ObservationName);
            },
            declaration =>
            {
                var operation =
                    Assert.IsType<EquipmentOperationDeclarationSyntax>(
                        declaration);
                Assert.Equal(
                    "Axis",
                    operation.RoleName);
                Assert.Equal(
                    "MoveAxis",
                    operation.IntentType);
                Assert.Equal(
                    "TransferAxis",
                    operation.Resource);
                Assert.Equal(
                    "Target=Process",
                    operation.Payload);
                Assert.Equal(
                    "-1",
                    operation.PriorityText);
            });
    }

    [Fact]
    public void EquipmentLanguageV2SyntaxIsWhitespaceAndPathIndependent()
    {
        const string compact =
            """
            ganglion 2;
            equipment Cell {
                role Axis;
                observation level Ready on Axis;
                condition CanMove from Ready;
                operation Move on Axis intent "Move" resource "Axis" payload "P";
            }
            """;

        const string decorated =
            """
            // v2 equipment source
            ganglion 2;

            equipment Cell
            {
                role Axis;

                observation level Ready on Axis;

                condition CanMove
                    from Ready;

                operation Move on Axis
                    intent "Move"
                    resource "Axis"
                    payload "P";
            }
            """;

        var left =
            GanglionParser.Parse(
                new SourceText(
                    "one/equipment.ganglion",
                    compact));
        var right =
            GanglionParser.Parse(
                new SourceText(
                    "other/equipment.ganglion",
                    decorated));

        Assert.Empty(left.Diagnostics);
        Assert.Empty(right.Diagnostics);
        Assert.Equal(
            Normalize(left.Equipment!),
            Normalize(right.Equipment!));
    }

    [Fact]
    public void ReportsUnsupportedLanguageVersion()
    {
        var syntax = GanglionParser.Parse(new SourceText(
            "version.ganglion",
            """
            ganglion 3;
            module Demo {
            }
            """));

        var diagnostic = Assert.Single(
            syntax.Diagnostics,
            static diagnostic =>
                diagnostic.Code == AuthoringDiagnosticCodes.UnsupportedLanguageVersion);

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void ReportsSyntaxErrorsDeterministically()
    {
        const string source = """
            ganglion 1;
            module Demo {
                input pulse ;
                action A from Missing intent "x" resource "r" payload "p"
            }
            """;

        var first = GanglionParser.Parse(new SourceText("bad.ganglion", source));
        var second = GanglionParser.Parse(new SourceText("bad.ganglion", source));

        Assert.NotEmpty(first.Diagnostics);
        Assert.Equal(first.Diagnostics, second.Diagnostics);
        Assert.All(
            first.Diagnostics,
            static diagnostic =>
                Assert.StartsWith("GNG1", diagnostic.Code, StringComparison.Ordinal));
    }

    [Fact]
    public void ParsesQualifiedReferences()
    {
        var syntax = GanglionParser.Parse(new SourceText(
            "qualified.ganglion",
            """
            ganglion 1;
            module Consumer {
                neuron Target accumulator threshold 1.0;
                connect cross: Producer::Input -> Target weight 1.0 delay 0ms;
            }
            """));

        Assert.Empty(syntax.Diagnostics);

        var connection = Assert.IsType<ConnectDeclarationSyntax>(
            Assert.IsType<ModuleSyntax>(syntax.Module).Declarations[1]);

        Assert.Equal("Producer", connection.Source.ModuleName);
        Assert.Equal("Input", connection.Source.Name);
        Assert.Equal("Producer::Input", connection.Source.DisplayName);
    }

    private static string Normalize(ModuleSyntax module) =>
        string.Join(
            "|",
            module.Declarations.Select(static declaration => declaration switch
            {
                PulseInputDeclarationSyntax pulse =>
                    $"pulse:{pulse.Name}",

                AccumulatorNeuronDeclarationSyntax neuron =>
                    $"neuron:{neuron.Name}:{neuron.ThresholdText}:{neuron.RefractoryDurationText}",

                LeakyAccumulatorNeuronDeclarationSyntax neuron =>
                    $"leaky:{neuron.Name}:{neuron.ThresholdText}:{neuron.LeakAmountText}:{neuron.LeakIntervalText}:{neuron.RefractoryDurationText}",

                ConnectDeclarationSyntax connect =>
                    $"connect:{connect.Name}:{connect.Source.DisplayName}:{connect.Target.DisplayName}:{connect.WeightText}:{connect.DelayText}",

                _ => $"{declaration.GetType().Name}:{declaration.Name}",
            }));

    private static string Normalize(EquipmentSyntax equipment) =>
        string.Join(
            "|",
            equipment.Declarations.Select(static declaration => declaration switch
            {
                EquipmentRoleDeclarationSyntax role =>
                    $"role:{role.Name}",

                EquipmentObservationDeclarationSyntax observation =>
                    $"observation:{observation.Mode}:{observation.Name}:{observation.RoleName}",

                EquipmentConditionDeclarationSyntax condition =>
                    $"condition:{condition.Name}:{condition.ObservationName}",

                EquipmentOperationDeclarationSyntax operation =>
                    $"operation:{operation.Name}:{operation.RoleName}:{operation.IntentType}:{operation.Resource}:{operation.Payload}:{operation.PriorityText}",

                _ =>
                    $"{declaration.GetType().Name}:{declaration.Name}",
            }));
}
