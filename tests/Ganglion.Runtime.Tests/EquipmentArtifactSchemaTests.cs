using System.Text.Json;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentArtifactSchemaTests
{
    [Fact]
    public void M21P_EquipmentArtifactUsesSchema3AndRoundTripsCanonically()
    {
        var artifact =
            CompileEquipment(
                """
                ganglion 2;
                equipment TransferCell {
                    role Axis;
                    observation level DoorClosed on Axis;
                    condition Ready from DoorClosed;
                    operation Move on Axis
                        intent "MoveAxis"
                        resource "TransferAxis"
                        payload "Target=Process"
                        priority 2;
                }
                """);

        var json =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        using var document =
            JsonDocument.Parse(
                json);

        Assert.Equal(
            CanonicalArtifactSerializer.EquipmentSchemaVersion,
            document.RootElement
                .GetProperty(
                    "schemaVersion")
                .GetInt32());

        var restored =
            CanonicalArtifactSerializer.Deserialize(
                json);

        Assert.Equal(
            GanglionCompiler.EquipmentAuthoringLanguageVersion,
            restored.AuthoringLanguageVersion);
        Assert.Equal(
            GanglionCompiler.EquipmentCompilerVersion,
            restored.CompilerVersion);
        Assert.Equal(
            GanglionCompiler.SupportedRuntimeSemanticVersion,
            restored.RuntimeSemanticVersion);
        Assert.NotNull(
            restored.EquipmentDefinition);
        Assert.NotNull(
            restored.EquipmentDefinitionVersion);
        Assert.NotNull(
            restored.EquipmentProjection);

        Assert.Equal(
            json,
            CanonicalArtifactSerializer.Serialize(
                restored));
    }

    [Fact]
    public void M21Q_Schema2LegacyArtifactRoundTripsWithoutFabricatedEquipment()
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "legacy.ganglion",
                            """
                            ganglion 1;
                            module Legacy {
                                input pulse Start;
                                neuron Ready accumulator threshold 1.0;
                                connect start_ready:
                                    Start -> Ready
                                    weight 1.0
                                    delay 0ms;
                            }
                            """),
                    ]));

        Assert.True(
            result.Success);

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        var json =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        using var document =
            JsonDocument.Parse(
                json);

        Assert.Equal(
            CanonicalArtifactSerializer.SchemaVersion,
            document.RootElement
                .GetProperty(
                    "schemaVersion")
                .GetInt32());

        var restored =
            CanonicalArtifactSerializer.Deserialize(
                json);

        Assert.Equal(
            CanonicalArtifactSerializer.SchemaVersion,
            restored.SchemaVersion);
        Assert.Null(
            restored.EquipmentDefinition);
        Assert.Null(
            restored.EquipmentDefinitionVersion);
        Assert.Null(
            restored.EquipmentProjection);
        Assert.Equal(
            json,
            CanonicalArtifactSerializer.Serialize(
                restored));
    }

    [Fact]
    public void M21J_EquipmentArtifactBytesIgnoreDeclarationOrder()
    {
        var first =
            CompileEquipment(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    observation edge Start on Axis;
                    condition Requested from Start;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "P";
                }
                """);

        var second =
            CompileEquipment(
                """
                ganglion 2;
                equipment Cell {
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "P";
                    condition Requested from Start;
                    observation edge Start on Axis;
                    role Axis;
                }
                """);

        Assert.Equal(
            first.ArtifactVersion,
            second.ArtifactVersion);
        Assert.Equal(
            first.Network.Version,
            second.Network.Version);
        Assert.Equal(
            CanonicalArtifactSerializer.Serialize(
                first),
            CanonicalArtifactSerializer.Serialize(
                second));
    }

    [Fact]
    public void M21R_EquipmentSemanticChangeChangesArtifactVersionWithoutRuntimeVersionChange()
    {
        var first =
            CompileEquipment(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "A";
                }
                """);

        var second =
            CompileEquipment(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "B";
                }
                """);

        Assert.NotEqual(
            first.ArtifactVersion,
            second.ArtifactVersion);
        Assert.Equal(
            GanglionCompiler.SupportedRuntimeSemanticVersion,
            first.RuntimeSemanticVersion);
        Assert.Equal(
            first.RuntimeSemanticVersion,
            second.RuntimeSemanticVersion);
    }

    [Fact]
    public void Schema3RejectsTamperedEquipmentSemanticContent()
    {
        var artifact =
            CompileEquipment(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Original";
                }
                """);

        var canonical =
            CanonicalArtifactSerializer.Serialize(
                artifact);

        var tampered =
            canonical.Replace(
                @"""payload"":""Original""",
                @"""payload"":""Tampered""",
                StringComparison.Ordinal);

        Assert.NotEqual(
            canonical,
            tampered);

        Assert.Throws<InvalidOperationException>(
            () =>
                CanonicalArtifactSerializer.Deserialize(
                    tampered));
    }

    [Fact]
    public void Schema3RequiresCompleteEquipmentMetadata()
    {
        var legacy =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "legacy.ganglion",
                            """
                            ganglion 1;
                            module Legacy {
                                input pulse Start;
                            }
                            """),
                    ]));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                legacy.Artifact);

        Assert.Throws<InvalidOperationException>(
            () =>
                CanonicalArtifactSerializer.Serialize(
                    artifact with
                    {
                        SchemaVersion =
                            CanonicalArtifactSerializer
                                .EquipmentSchemaVersion,
                    }));
    }

    private static CompiledGanglionArtifact CompileEquipment(
        string source)
    {
        var result =
            GanglionCompiler.CompileEquipmentArtifact(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "equipment.ganglion",
                            source),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }
}
