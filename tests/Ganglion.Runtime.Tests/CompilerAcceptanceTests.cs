using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Circuits;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Runtime;
using Ganglion.Safety;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class CompilerAcceptanceTests
{
    [Fact]
    public void M5A_MinimalPulseGraphCompilesToStableExecutableIds()
    {
        var artifact = Compile(
            new SourceText(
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

        Assert.Equal(
            ["Demo::A", "Demo::B", "Demo::C"],
            artifact.Network.Neurons
                .Select(static neuron => neuron.Id.Value)
                .ToArray());

        Assert.Equal(
            ["Demo::A_C", "Demo::B_C"],
            artifact.Network.Synapses
                .Select(static synapse => synapse.Id.Value)
                .ToArray());

        var runtime = new ReferenceRuntime(artifact.Network);
        runtime.InjectExternalSpike(
            new NeuronId("Demo::A"),
            1m,
            NcsTime.FromMilliseconds(10));
        runtime.InjectExternalSpike(
            new NeuronId("Demo::B"),
            1m,
            NcsTime.FromMilliseconds(15));
        runtime.RunUntilIdle();

        var spike = Assert.Single(
            runtime.GeneratedSpikes,
            static spike => spike.SourceId.Value == "Demo::C");

        Assert.Equal(NcsTime.FromMilliseconds(15), spike.Timestamp);
    }

    [Fact]
    public void M5B_RepeatedCompilationIsByteDeterministic()
    {
        var source = new SourceText(
            "same.ganglion",
            """
            ganglion 1;
            module Same {
                input pulse A;
                watchdog Lost from A timeout 1s;
            }
            """);

        var first = Compile(source);
        var second = Compile(source);

        Assert.Equal(
            CanonicalArtifactSerializer.Serialize(first),
            CanonicalArtifactSerializer.Serialize(second));
        Assert.Equal(
            first.Network.Version,
            second.Network.Version);
        Assert.Equal(
            first.ArtifactVersion,
            second.ArtifactVersion);
        Assert.Equal(
            first.SymbolMap.Select(static item => item.GeneratedId),
            second.SymbolMap.Select(static item => item.GeneratedId));
    }

    [Fact]
    public void M5B_EquivalentDecimalSpellingsProduceIdenticalVersions()
    {
        var compact = CompileText(
            """
            ganglion 1;
            module Numeric {
                input pulse A;
                neuron B accumulator threshold 1;
                connect e: A -> B weight 0.5 delay 0ms;
            }
            """);

        var scaled = CompileText(
            """
            ganglion 1;
            module Numeric {
                input pulse A;
                neuron B accumulator threshold 1.00;
                connect e: A -> B weight 0.500 delay 0ms;
            }
            """);

        Assert.Equal(compact.Network.Version, scaled.Network.Version);
        Assert.Equal(compact.ArtifactVersion, scaled.ArtifactVersion);
    }

    [Fact]
    public void M5C_SourceUnitInputOrderDoesNotAffectArtifact()
    {
        var producer = new SourceText(
            "producer.ganglion",
            """
            ganglion 1;
            module Producer {
                input pulse Input;
            }
            """);

        var consumer = new SourceText(
            "consumer.ganglion",
            """
            ganglion 1;
            module Consumer {
                neuron Target accumulator threshold 1.0;
                connect cross: Producer::Input -> Target weight 1.0 delay 0ms;
            }
            """);

        var forward = Compile(producer, consumer);
        var reverse = Compile(consumer, producer);

        Assert.Equal(
            CanonicalArtifactSerializer.Serialize(forward),
            CanonicalArtifactSerializer.Serialize(reverse));
        Assert.Equal(forward.Network.Version, reverse.Network.Version);
        Assert.Equal(forward.ArtifactVersion, reverse.ArtifactVersion);
    }

    [Fact]
    public void M5D_CosmeticChangesDoNotAffectExecutableVersions()
    {
        var compact = Compile(new SourceText(
            "one/original.ganglion",
            """
            ganglion 1;
            module Demo {
                input pulse A;
                neuron B accumulator threshold 1.0;
                connect edge: A -> B weight 1.0 delay 0ms;
            }
            """));

        var decorated = Compile(new SourceText(
            "moved/renamed.ganglion",
            """
            // formatting is intentionally different
            ganglion 1;

            module Demo
            {
                input pulse A; /* same input */

                neuron B accumulator
                    threshold 1.0;

                connect edge:
                    A -> B
                    weight 1.0
                    delay 0ms;
            }
            """));

        Assert.Equal(compact.Network.Version, decorated.Network.Version);
        Assert.Equal(compact.ArtifactVersion, decorated.ArtifactVersion);
        Assert.Equal(
            NetworkSignature(compact.Network),
            NetworkSignature(decorated.Network));
        Assert.NotEqual(
            compact.SymbolMap.Select(static entry => entry.SourcePath),
            decorated.SymbolMap.Select(static entry => entry.SourcePath));
    }

    [Fact]
    public void M5E_BooleanInputProducesExplicitLevelBindingAndUnknownNeuron()
    {
        var artifact = Compile(new SourceText(
            "bool.ganglion",
            """
            ganglion 1;
            module IO {
                input bool Door mode level {
                    true -> DoorClosed;
                    false -> DoorOpen;
                    unknown -> DoorUnknown;
                };
            }
            """));

        var binding = Assert.Single(artifact.SensoryBindings);

        Assert.Equal(
            new SemanticInputBindingId("IO::Door"),
            binding.Id);
        Assert.Equal(
            SensoryBindingMode.LevelWithReconciliation,
            binding.Mode);
        Assert.Equal(
            new NeuronId("IO::DoorClosed"),
            binding.TrueSourceNeuronId);
        Assert.Equal(
            new NeuronId("IO::DoorOpen"),
            binding.FalseSourceNeuronId);
        Assert.Equal(
            new NeuronId("IO::DoorUnknown"),
            binding.UnknownQualitySourceNeuronId);

        Assert.Contains(
            artifact.Network.Neurons,
            static neuron => neuron.Id.Value == "IO::DoorUnknown");
    }

    [Fact]
    public void M5F_StandardCircuitsLowerToExistingReferenceDefinitions()
    {
        var artifact = Compile(new SourceText(
            "circuits.ganglion",
            """
            ganglion 1;
            module Cell {
                input pulse Start;
                input pulse Reset;
                timeout TimedOut from Start duration 500ms;
                watchdog CommLost from Start timeout 1000ms;
                debounce Settled from Start quiet 50ms;
                latch HasPart set Start reset Reset;
                sequence Transfer from Start delay 10ms steps Clamp, Vacuum, Move;
            }
            """));

        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$timeout:TimedOut:input");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$watchdog:CommLost:input");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$debounce:Settled:input");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$latch:HasPart:set");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$latch:HasPart:reset");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$sequence:Transfer:edge:0000");
        Assert.Contains(
            artifact.Network.Synapses,
            static synapse =>
                synapse.Id.Value ==
                "Cell::$sequence:Transfer:edge:0002");

        Assert.Equal(
            NeuronKind.ResettableTimeout,
            artifact.Network.Neurons.Single(
                static neuron =>
                    neuron.Id.Value == "Cell::TimedOut").Kind);
        Assert.Equal(
            NeuronKind.SetResetLatch,
            artifact.Network.Neurons.Single(
                static neuron =>
                    neuron.Id.Value == "Cell::HasPart").Kind);
    }

    [Fact]
    public void M5G_ActionDeclarationProducesBindingWithoutExecutingAnything()
    {
        var artifact = Compile(new SourceText(
            "action.ganglion",
            """
            ganglion 1;
            module Cell {
                input pulse Move;
                action MoveAxis
                    from Move
                    intent "MoveAxis"
                    resource "Axis1"
                    payload "Target=100"
                    priority -2;
            }
            """));

        var binding = Assert.Single(artifact.ActionBindings);

        Assert.Equal(
            new ActionBindingId("Cell::MoveAxis"),
            binding.Id);
        Assert.Equal(
            new NeuronId("Cell::Move"),
            binding.SourceNeuronId);
        Assert.Equal("MoveAxis", binding.IntentType);
        Assert.Equal(
            new ResourceId("Axis1"),
            binding.TargetResourceId);
        Assert.Equal("Target=100", binding.Payload);
        Assert.Equal(-2, binding.Priority);
    }

    [Fact]
    public void M5H_InvalidProgramsReturnStableDiagnosticCodesAndNoArtifact()
    {
        AssertInvalid(
            """
            ganglion 2;
            module X { }
            """,
            AuthoringDiagnosticCodes.UnsupportedLanguageVersion);

        AssertInvalid(
            """
            ganglion 1;
            module X { input pulse ; }
            """,
            AuthoringDiagnosticCodes.SyntaxError);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                input pulse A;
                input pulse A;
            }
            """,
            CompilerDiagnosticCodes.DuplicateSymbol);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                neuron C accumulator threshold 1.0;
                connect e: Missing -> C weight 1.0 delay 0ms;
            }
            """,
            CompilerDiagnosticCodes.UnknownSymbol);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                neuron C accumulator threshold 0;
            }
            """,
            CompilerDiagnosticCodes.InvalidThreshold);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                input pulse A;
                timeout T from A duration -1ms;
            }
            """,
            CompilerDiagnosticCodes.InvalidDuration);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                input pulse A;
                sequence Empty from A delay 1ms steps;
            }
            """,
            CompilerDiagnosticCodes.SequenceHasNoSteps);

        AssertInvalid(
            """
            ganglion 1;
            module X {
                input pulse A;
                action Bad from A intent "" resource "R" payload "P";
            }
            """,
            CompilerDiagnosticCodes.InvalidActionDefinition);
    }

    [Fact]
    public void M5I_NetworkAndArtifactVersionsHaveSeparateDomains()
    {
        var original = CompileText(
            """
            ganglion 1;
            module X {
                input pulse A;
                neuron B accumulator threshold 1.0;
                connect e: A -> B weight 0.5 delay 0ms;
                action Act from B intent "Do" resource "R" payload "One";
            }
            """);

        var weightChanged = CompileText(
            """
            ganglion 1;
            module X {
                input pulse A;
                neuron B accumulator threshold 1.0;
                connect e: A -> B weight 0.6 delay 0ms;
                action Act from B intent "Do" resource "R" payload "One";
            }
            """);

        var payloadChanged = CompileText(
            """
            ganglion 1;
            module X {
                input pulse A;
                neuron B accumulator threshold 1.0;
                connect e: A -> B weight 0.5 delay 0ms;
                action Act from B intent "Do" resource "R" payload "Two";
            }
            """);

        Assert.NotEqual(
            original.Network.Version,
            weightChanged.Network.Version);
        Assert.NotEqual(
            original.ArtifactVersion,
            weightChanged.ArtifactVersion);

        Assert.Equal(
            original.Network.Version,
            payloadChanged.Network.Version);
        Assert.NotEqual(
            original.ArtifactVersion,
            payloadChanged.ArtifactVersion);
    }

    [Fact]
    public void M5J_CanonicalSerializationRoundTripsByteIdentically()
    {
        var artifact = CompileText(
            """
            ganglion 1;
            module X {
                input bool Door mode edge {
                    true -> Closed;
                    false -> Open;
                    unknown -> Unknown;
                };
                input pulse Start;
                watchdog Lost from Start timeout 1s;
                action Alarm from Lost intent "Alarm" resource "Alarm1" payload "CommLost";
            }
            """);

        var json = CanonicalArtifactSerializer.Serialize(artifact);
        var restored = CanonicalArtifactSerializer.Deserialize(json);
        var jsonAgain = CanonicalArtifactSerializer.Serialize(restored);

        Assert.Equal(json, jsonAgain);
        Assert.Equal(
            artifact.Network.Version,
            restored.Network.Version);
        Assert.Equal(
            artifact.ArtifactVersion,
            restored.ArtifactVersion);
    }

    [Fact]
    public void M5K_AllCompilerGeneratedCircuitDefinitionsHaveSourceMapCoverage()
    {
        var artifact = CompileText(
            """
            ganglion 1;
            module X {
                input pulse Start;
                input pulse Reset;
                timeout T from Start duration 10ms;
                watchdog W from Start timeout 20ms;
                debounce D from Start quiet 2ms;
                latch L set Start reset Reset;
                sequence S from Start delay 1ms steps A, B;
            }
            """);

        var generatedIds = artifact.Network.Neurons
            .Select(static neuron => neuron.Id.Value)
            .Concat(
                artifact.Network.Synapses.Select(
                    static synapse => synapse.Id.Value))
            .Where(static id =>
                id.Contains("::$", StringComparison.Ordinal) ||
                id is "X::T" or "X::W" or "X::D" or "X::L" or "X::A" or "X::B")
            .ToArray();

        foreach (var generatedId in generatedIds)
        {
            Assert.Contains(
                artifact.SymbolMap,
                entry => entry.GeneratedId == generatedId);
        }

        var before = CanonicalArtifactSerializer.Serialize(artifact);
        _ = artifact.SymbolMap.ToArray();
        var after = CanonicalArtifactSerializer.Serialize(artifact);
        Assert.Equal(before, after);
    }

    [Fact]
    public void M5L_CompiledGraphMatchesEquivalentHandBuiltClosedLoop()
    {
        var compiled = CompileText(
            """
            ganglion 1;
            module Cell {
                input pulse Excite;
                input pulse Inhibit;
                input pulse Completed;
                neuron Gate accumulator threshold 1.0;
                connect excite_gate: Excite -> Gate weight 1.2 delay 0ms;
                connect inhibit_gate: Inhibit -> Gate weight -0.5 delay 0ms;
                timeout TimedOut from Excite duration 100ms;
                action Fire from Gate intent "Fire" resource "Tool" payload "Run";
            }
            """);

        var handNetwork = new NetworkDefinition(
            compiled.Network.Version,
            [
                new NeuronDefinition(new NeuronId("Cell::Excite"), 1m),
                new NeuronDefinition(new NeuronId("Cell::Inhibit"), 1m),
                new NeuronDefinition(new NeuronId("Cell::Completed"), 1m),
                new NeuronDefinition(new NeuronId("Cell::Gate"), 1m),
                NeuronDefinition.ResettableTimeout(
                    new NeuronId("Cell::TimedOut"),
                    NcsTime.FromMilliseconds(100)),
            ],
            [
                new SynapseDefinition(
                    new SynapseId("Cell::excite_gate"),
                    new NeuronId("Cell::Excite"),
                    new NeuronId("Cell::Gate"),
                    1.2m,
                    NcsTime.Zero),
                new SynapseDefinition(
                    new SynapseId("Cell::inhibit_gate"),
                    new NeuronId("Cell::Inhibit"),
                    new NeuronId("Cell::Gate"),
                    -0.5m,
                    NcsTime.Zero),
                new SynapseDefinition(
                    new SynapseId("Cell::$timeout:TimedOut:input"),
                    new NeuronId("Cell::Excite"),
                    new NeuronId("Cell::TimedOut"),
                    1m,
                    NcsTime.Zero),
            ]);

        var handBindings = new[]
        {
            new ActionBinding(
                new ActionBindingId("Cell::Fire"),
                new NeuronId("Cell::Gate"),
                "Fire",
                new ResourceId("Tool"),
                "Run",
                0),
        };

        Assert.Equal(
            handNetwork.Neurons.ToArray(),
            compiled.Network.Neurons.ToArray());
        Assert.Equal(
            handNetwork.Synapses.ToArray(),
            compiled.Network.Synapses.ToArray());
        Assert.Equal(
            ActionSignature(handBindings),
            ActionSignature(compiled.ActionBindings));

        var compiledResult = RunClosedLoop(
            compiled.Network,
            compiled.ActionBindings);
        var handResult = RunClosedLoop(
            handNetwork,
            handBindings);

        Assert.Equal(
            compiledResult,
            handResult);
    }

    [Fact]
    public void M5M_CompilationIsCultureIndependent()
    {
        const string text = """
            ganglion 1;
            module Culture {
                input pulse A;
                neuron B accumulator threshold 1.25;
                connect e: A -> B weight 0.75 delay 10ms;
            }
            """;

        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var french = CompileText(text);

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
            var turkish = CompileText(text);

            Assert.Equal(
                CanonicalArtifactSerializer.Serialize(french),
                CanonicalArtifactSerializer.Serialize(turkish));
            Assert.Equal(
                french.Network.Version,
                turkish.Network.Version);
            Assert.Equal(
                french.ArtifactVersion,
                turkish.ArtifactVersion);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void CompilerRejectsUnsupportedRuntimeOrStandardLibraryTarget()
    {
        const string source = """
            ganglion 1;
            module Versioned {
                input pulse A;
            }
            """;

        var runtimeMismatch = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText("versioned.ganglion", source)],
                new CompilerOptions(
                    RuntimeSemanticVersion: "9.9",
                    StandardLibraryVersion: GanglionCompiler.StandardLibraryVersion)));

        Assert.Null(runtimeMismatch.Artifact);
        Assert.Contains(
            runtimeMismatch.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnsupportedRuntimeSemanticVersion);

        var standardLibraryMismatch = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText("versioned.ganglion", source)],
                new CompilerOptions(
                    RuntimeSemanticVersion: GanglionCompiler.SupportedRuntimeSemanticVersion,
                    StandardLibraryVersion: "999")));

        Assert.Null(standardLibraryMismatch.Artifact);
        Assert.Contains(
            standardLibraryMismatch.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnsupportedStandardLibraryVersion);
    }

    [Fact]
    public void M21G_EquipmentDefinitionIdentityIgnoresCosmeticAndDeclarationOrderChanges()
    {
        var first =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "one/path.ganglion",
                            """
                            ganglion 2;
                            equipment TransferCell {
                                role Axis;
                                observation level DoorClosed on Axis;
                                condition Ready from DoorClosed;
                                operation Move on Axis
                                    intent "MoveAxis"
                                    resource "TransferAxis"
                                    payload "Target=Process";
                            }
                            """),
                    ]));

        var second =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "other/path.ganglion",
                            """
                            // declaration order and formatting are non-semantic
                            ganglion 2;

                            equipment TransferCell {
                                operation Move on Axis
                                    intent "MoveAxis"
                                    resource "TransferAxis"
                                    payload "Target=Process";

                                condition Ready from DoorClosed;
                                observation level DoorClosed on Axis;
                                role Axis;
                            }
                            """),
                    ]));

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Equal(
            first.DefinitionVersion,
            second.DefinitionVersion);

        var definition =
            Assert.IsType<EquipmentDefinition>(
                first.Definition);

        Assert.Equal(
            ["TransferCell::Axis"],
            definition.Roles
                .Select(static role => role.Id.Value)
                .ToArray());
        Assert.Equal(
            ["TransferCell::DoorClosed"],
            definition.Observations
                .Select(static observation => observation.Id.Value)
                .ToArray());
        Assert.Contains(
            definition.Relations,
            static relation =>
                relation.Kind == EquipmentRelationKind.Targets &&
                relation.Source.Value == "TransferCell::Move" &&
                relation.Target.Value == "TransferCell::Axis");
    }

    [Fact]
    public void M21H_EquipmentSemanticChangeChangesDefinitionVersion()
    {
        var original =
            CompileEquipmentVersion(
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

        var changed =
            CompileEquipmentVersion(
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
            original,
            changed);
    }

    [Fact]
    public void M21L_EquipmentSemanticReferencesFailDeterministically()
    {
        var unknownRole =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "unknown-role.ganglion",
                            """
                            ganglion 2;
                            equipment Cell {
                                observation level Ready on Missing;
                            }
                            """),
                    ]));

        Assert.Null(
            unknownRole.Definition);
        Assert.Contains(
            unknownRole.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnknownEquipmentRole);

        var unknownObservation =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "unknown-observation.ganglion",
                            """
                            ganglion 2;
                            equipment Cell {
                                condition Ready from Missing;
                            }
                            """),
                    ]));

        Assert.Null(
            unknownObservation.Definition);
        Assert.Contains(
            unknownObservation.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnknownEquipmentObservation);

        var duplicate =
            GanglionCompiler.CompileEquipmentSemantics(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "duplicate.ganglion",
                            """
                            ganglion 2;
                            equipment Cell {
                                role Axis;
                                role Axis;
                            }
                            """),
                    ]));

        Assert.Null(
            duplicate.Definition);
        Assert.Contains(
            duplicate.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.DuplicateEquipmentSubject);
    }

    [Fact]
    public void M21M_EquipmentLoweringProducesExplicitProjection()
    {
        var result =
            CompileEquipmentExecutable(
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
                        priority 3;
                }
                """);

        var observation =
            Assert.Single(
                result.Projection!.Observations);
        var condition =
            Assert.Single(
                result.Projection.Conditions);
        var operation =
            Assert.Single(
                result.Projection.Operations);
        var role =
            Assert.Single(
                result.Projection.Roles);

        Assert.Equal(
            "TransferCell::DoorClosed::$observation:input",
            observation.BindingId.Value);
        Assert.Equal(
            SensoryBindingMode.LevelWithReconciliation,
            Assert.Single(
                result.SensoryBindings).Mode);

        Assert.Equal(
            observation.TrueSourceNeuronId,
            condition.PositiveEvidenceNeuronId);
        Assert.Equal(
            observation.FalseSourceNeuronId,
            condition.NegativeEvidenceNeuronId);
        Assert.Equal(
            observation.UnknownQualitySourceNeuronId,
            condition.UnknownEvidenceNeuronId);

        var actionBinding =
            Assert.Single(
                result.ActionBindings);

        Assert.Equal(
            operation.ActionSourceNeuronId,
            actionBinding.SourceNeuronId);
        Assert.Equal(
            "MoveAxis",
            actionBinding.IntentType);
        Assert.Equal(
            new ResourceId(
                "TransferAxis"),
            actionBinding.TargetResourceId);
        Assert.Equal(
            3,
            actionBinding.Priority);

        Assert.Equal(
            [
                EquipmentSubjectKind.Observation,
                EquipmentSubjectKind.Condition,
                EquipmentSubjectKind.Operation,
            ],
            role.OwnedSubjects
                .Select(static subject =>
                    subject.Kind)
                .ToArray());
    }

    [Fact]
    public void M21K_LeafOperationUsesExistingRuntimeAndActionProjection()
    {
        var result =
            CompileEquipmentExecutable(
                """
                ganglion 2;
                equipment Cell {
                    role Axis;
                    operation Move on Axis
                        intent "Move"
                        resource "Axis"
                        payload "Target=10";
                }
                """);

        var operation =
            Assert.Single(
                result.Projection!.Operations);

        var runtime =
            new ReferenceRuntime(
                result.Network!);

        var root =
            runtime.InjectExternalSpike(
                operation.InvocationSourceNeuronId,
                1m,
                NcsTime.Zero);

        runtime.RunUntilIdle();

        var generated =
            Assert.Single(
                runtime.GeneratedSpikes,
                spike =>
                    spike.SourceId ==
                    operation.ActionSourceNeuronId);

        Assert.Equal(
            root.Sequence,
            generated.CauseSequence);

        var projector =
            new ActionIntentProjector(
                result.Network!.Version,
                result.ActionBindings);

        var intent =
            Assert.Single(
                projector.Project(
                    generated));

        Assert.Equal(
            "Move",
            intent.IntentType);
        Assert.Equal(
            new ResourceId(
                "Axis"),
            intent.TargetResourceId);
        Assert.Equal(
            generated.Sequence,
            intent.SourceSpikeSequence);
    }

    [Fact]
    public void M21J_EquipmentExecutableLoweringIsDeclarationOrderIndependent()
    {
        var first =
            CompileEquipmentExecutable(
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
            CompileEquipmentExecutable(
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
            first.DefinitionVersion,
            second.DefinitionVersion);
        Assert.Equal(
            first.Network!.Version,
            second.Network!.Version);
        Assert.Equal(
            EquipmentProjectionSignature(
                first.Projection!),
            EquipmentProjectionSignature(
                second.Projection!));
    }

    [Fact]
    public void M5N_QualifiedCrossModuleReferenceIsOrderIndependent()
    {
        var producer = new SourceText(
            "producer.ganglion",
            """
            ganglion 1;
            module Producer {
                input pulse Source;
            }
            """);

        var consumer = new SourceText(
            "consumer.ganglion",
            """
            ganglion 1;
            module Consumer {
                neuron Target accumulator threshold 1.0;
                connect cross: Producer::Source -> Target weight 1.0 delay 0ms;
            }
            """);

        var first = Compile(producer, consumer);
        var second = Compile(consumer, producer);

        Assert.Equal(
            first.Network.Version,
            second.Network.Version);

        var invalid = GanglionCompiler.Compile(
            new GanglionCompilation(
                [
                    producer,
                    new SourceText(
                        "bad.ganglion",
                        """
                        ganglion 1;
                        module Bad {
                            neuron Target accumulator threshold 1.0;
                            connect cross: Source -> Target weight 1.0 delay 0ms;
                        }
                        """),
                ]));

        Assert.Null(invalid.Artifact);
        Assert.Contains(
            invalid.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnknownSymbol);
    }

    private static EquipmentExecutableCompilationResult CompileEquipmentExecutable(
        string source)
    {
        var result =
            GanglionCompiler.CompileEquipmentExecutable(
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
                result.Diagnostics.Select(static diagnostic =>
                    $"${diagnostic.Code}: ${diagnostic.Message}")));

        return result;
    }

    private static string EquipmentProjectionSignature(
        EquipmentProjection projection) =>
        string.Join(
            "|",
            projection.Observations.Select(static item =>
                $"O:${item.ObservationId.Value}:${item.BindingId.Value}:${item.TrueSourceNeuronId.Value}:${item.FalseSourceNeuronId.Value}:${item.UnknownQualitySourceNeuronId.Value}")
            .Concat(
                projection.Conditions.Select(static item =>
                    $"C:${item.ConditionId.Value}:${item.SourceObservationId.Value}:${item.PositiveEvidenceNeuronId.Value}:${item.NegativeEvidenceNeuronId.Value}:${item.UnknownEvidenceNeuronId.Value}"))
            .Concat(
                projection.Operations.Select(static item =>
                    $"P:${item.OperationId.Value}:${item.InvocationBindingId.Value}:${item.InvocationSourceNeuronId.Value}:${item.ActionSourceNeuronId.Value}:${string.Join(",", item.ActionBindingIds.Select(static id => id.Value))}")));

    private static EquipmentDefinitionVersion CompileEquipmentVersion(
        string source)
    {
        var result =
            GanglionCompiler.CompileEquipmentSemantics(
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
                result.Diagnostics.Select(static diagnostic =>
                    $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<EquipmentDefinitionVersion>(
            result.DefinitionVersion);
    }

    private static CompiledGanglionArtifact CompileText(
        string text) =>
        Compile(new SourceText("source.ganglion", text));

    private static CompiledGanglionArtifact Compile(
        params SourceText[] sources)
    {
        var result = GanglionCompiler.Compile(
            new GanglionCompilation(sources));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(static diagnostic =>
                    $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }

    private static void AssertInvalid(
        string source,
        string expectedCode)
    {
        var first = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText("invalid.ganglion", source)]));
        var second = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText("invalid.ganglion", source)]));

        Assert.Null(first.Artifact);
        Assert.Equal(
            first.Diagnostics,
            second.Diagnostics);
        Assert.Contains(
            first.Diagnostics,
            diagnostic =>
                diagnostic.Code == expectedCode);
    }

    private static string NetworkSignature(
        NetworkDefinition network) =>
        string.Join(
            "|",
            network.Neurons.Select(static neuron =>
                $"N:{neuron.Id.Value}:{neuron.Kind}:{neuron.Threshold}:{neuron.RefractoryDuration.Nanoseconds}:{neuron.TemporalDuration.Nanoseconds}")
            .Concat(
                network.Synapses.Select(static synapse =>
                    $"S:{synapse.Id.Value}:{synapse.SourceNeuronId.Value}:{synapse.TargetNeuronId.Value}:{synapse.Weight}:{synapse.Delay.Nanoseconds}:{synapse.Enabled}")));

    private static string ActionSignature(
        IEnumerable<ActionBinding> bindings) =>
        string.Join(
            "|",
            bindings
                .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
                .Select(static binding =>
                    $"{binding.Id.Value}:{binding.SourceNeuronId.Value}:{binding.IntentType}:{binding.TargetResourceId.Value}:{binding.Payload}:{binding.Priority}"));

    private static ClosedLoopResult RunClosedLoop(
        NetworkDefinition network,
        IEnumerable<ActionBinding> bindings)
    {
        var executor =
            new VirtualActionExecutor(new NcsTime(1));

        var safety = new ReferenceSafetyKernel(
            new SafetyPolicy(
                new SafetyPolicyVersion("policy"),
                ["Ready"]));

        var loop = new ClosedLoopSimulation(
            network,
            bindings,
            safety,
            executor,
            new OutcomeFeedbackAdapter(
                new OutcomeFeedbackBinding(
                    new SemanticInputBindingId("feedback"),
                    CompletedSourceNeuronId:
                        new NeuronId("Cell::Completed"))));

        loop.Inject(new SemanticInput(
            new SemanticInputBindingId("input"),
            new NeuronId("Cell::Excite"),
            NcsTime.Zero,
            1m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            42));

        loop.RunUntilQuiescent(
            new SafetyContextSnapshot(
                "context",
                NcsTime.Zero,
                NcsTime.FromMilliseconds(200),
                [new SafetyFact("Ready", true)]));

        return new ClosedLoopResult(
            string.Join(
                "|",
                loop.Runtime.GeneratedSpikes.Select(static spike =>
                    $"{spike.SourceId.Value}:{spike.Timestamp.Nanoseconds}:{spike.Strength}:{spike.CorrelationSequence}")),
            string.Join(
                "|",
                loop.Intents.Select(static intent =>
                    $"{intent.Id.Value}:{intent.IntentType}:{intent.TargetResourceId.Value}:{intent.Payload}:{intent.CorrelationSequence}")),
            string.Join(
                "|",
                loop.SafetyDecisions.Select(static decision =>
                    $"{decision.Id.Value}:{decision.Allowed}:{decision.PolicyVersion.Value}:{decision.ContextVersion}")),
            string.Join(
                "|",
                loop.Outcomes.Select(static outcome =>
                    $"{outcome.Id.Value}:{outcome.Status}:{outcome.LogicalTimestamp.Nanoseconds}:{outcome.CorrelationSequence}")),
            RuntimeSnapshotJson.Serialize(loop.Simulation.Snapshot()));
    }

    private sealed record ClosedLoopResult(
        string Spikes,
        string Intents,
        string SafetyDecisions,
        string Outcomes,
        string Snapshot);
}
