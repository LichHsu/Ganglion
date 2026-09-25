using System.Text;
using Ganglion.Authoring;
using Ganglion.Cli;

namespace Ganglion.Runtime.Tests;

public sealed class M24ProjectSerializerTests
{
    [Fact]
    public void M24CanonicalProjectSerializationRoundTripsStocker()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        var parsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Stocker.dev.ganglion",
                    File.ReadAllText(
                        path,
                        Encoding.UTF8)));

        Assert.Empty(parsed.Diagnostics);

        var canonical =
            GanglionProjectSerializer.Serialize(
                parsed);

        var reparsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Stocker.dev.ganglion",
                    canonical));

        Assert.Empty(reparsed.Diagnostics);

        Assert.Equal(
            canonical,
            GanglionProjectSerializer.Serialize(
                reparsed));

        Assert.Equal(
            parsed.Equipment!.Name,
            reparsed.Equipment!.Name);

        Assert.Equal(
            parsed.Equipment.Declarations.Count,
            reparsed.Equipment.Declarations.Count);

        Assert.Equal(
            parsed.Deployment!.VendorAdapterId,
            reparsed.Deployment!.VendorAdapterId);

        Assert.Equal(
            parsed.Analysis!.ProfileId,
            reparsed.Analysis!.ProfileId);

        var generated =
            GanglionProjectGenerator.Generate(
                new SourceText(
                    "Stocker.dev.ganglion",
                    canonical));

        Assert.Equal(
            "Stocker",
            generated.EquipmentName);
    }

    [Fact]
    public void M24SerializerEscapesProjectStringsDeterministically()
    {
        var span =
            new SourceSpan(
                0,
                0);

        var project =
            new GanglionProjectSyntax(
                1,
                string.Empty,
                new EquipmentSyntax(
                    "Machine",
                    [
                        new EquipmentRoleDeclarationSyntax(
                            "Axis",
                            span),
                        new EquipmentOperationDeclarationSyntax(
                            "Move",
                            "Axis",
                            "Move\"Axis",
                            "Axis\\One",
                            "{\"speed\":1}",
                            "0",
                            span),
                    ],
                    span),
                null,
                null,
                []);

        var canonical =
            GanglionProjectSerializer.Serialize(
                project);

        var reparsed =
            GanglionProjectParser.Parse(
                new SourceText(
                    "Machine.ganglion",
                    canonical));

        Assert.Empty(reparsed.Diagnostics);

        var operation =
            Assert.Single(
                reparsed.Equipment!.Declarations
                    .OfType<
                        EquipmentOperationDeclarationSyntax>());

        Assert.Equal(
            "Move\"Axis",
            operation.IntentType);
        Assert.Equal(
            "Axis\\One",
            operation.Resource);
        Assert.Equal(
            "{\"speed\":1}",
            operation.Payload);
    }

    [Fact]
    public void M24CanonicalSerializationIgnoresNonSemanticCollectionOrder()
    {
        var span = new SourceSpan(0, 0);

        var first =
            new GanglionProjectSyntax(
                1,
                string.Empty,
                new EquipmentSyntax(
                    "Machine",
                    [
                        new EquipmentOperationDeclarationSyntax(
                            "Move",
                            "Axis",
                            "MoveAxis",
                            "Axis",
                            "{}",
                            "0",
                            span),
                        new EquipmentRoleDeclarationSyntax(
                            "Axis",
                            span),
                        new EquipmentObservationDeclarationSyntax(
                            "Ready",
                            EquipmentObservationModeSyntax.Level,
                            "Axis",
                            span),
                    ],
                    span),
                new ProjectDeploymentSyntax(
                    "virtual",
                    [
                        new ProjectObservationBindingSyntax(
                            "Ready",
                            "ready-signal",
                            true,
                            "Good",
                            null,
                            span),
                    ],
                    new ProjectSafetySyntax(
                        "safety",
                        ["B", "A"],
                        new ProjectSafetyContextSyntax(
                            "context",
                            0,
                            10,
                            "Simulation",
                            new Dictionary<string, bool>
                            {
                                ["Z"] = true,
                                ["A"] = false,
                            },
                            span),
                        span),
                    new ProjectLocalHostSyntax(
                        1,
                        0,
                        10,
                        "pipe",
                        span),
                    span),
                new ProjectAnalysisSyntax(
                    1,
                    "profile",
                    [
                        new ProjectAnalysisRuleSyntax(
                            "z",
                            "Forbid",
                            new ProjectAnalysisMatchSyntax(
                                "FaultRaised",
                                new Dictionary<string, string>(),
                                span),
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            span),
                        new ProjectAnalysisRuleSyntax(
                            "a",
                            "Forbid",
                            new ProjectAnalysisMatchSyntax(
                                "FaultRaised",
                                new Dictionary<string, string>(),
                                span),
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            span),
                    ],
                    span),
                []);

        var second =
            first with
            {
                Equipment =
                    first.Equipment! with
                    {
                        Declarations =
                            first.Equipment.Declarations
                                .Reverse()
                                .ToArray(),
                    },
                Deployment =
                    first.Deployment! with
                    {
                        Safety =
                            first.Deployment.Safety! with
                            {
                                RequiredTrueFacts =
                                    first.Deployment.Safety.RequiredTrueFacts
                                        .Reverse()
                                        .ToArray(),
                            },
                    },
                Analysis =
                    first.Analysis! with
                    {
                        Rules =
                            first.Analysis.Rules
                                .Reverse()
                                .ToArray(),
                    },
            };

        Assert.Equal(
            GanglionProjectSerializer.Serialize(first),
            GanglionProjectSerializer.Serialize(second));
    }
}
