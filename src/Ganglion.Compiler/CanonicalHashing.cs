using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Core;

namespace Ganglion.Compiler;

internal static partial class CanonicalHashing
{
    public static NetworkVersion ComputeNetworkVersion(
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses,
        string runtimeSemanticVersion)
    {
        var bytes = WriteCanonical(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("runtimeSemanticVersion", runtimeSemanticVersion);
            WriteNetworkContent(writer, neurons, synapses);
            writer.WriteEndObject();
        });

        return new NetworkVersion(Hash(bytes));
    }

    public static ArtifactVersion ComputeArtifactVersion(
        string authoringLanguageVersion,
        string compilerVersion,
        string standardLibraryVersion,
        string runtimeSemanticVersion,
        NetworkDefinition network,
        IEnumerable<BooleanSensoryBinding> sensoryBindings,
        IEnumerable<ActionBinding> actionBindings)
    {
        var bytes = WriteCanonical(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("authoringLanguageVersion", authoringLanguageVersion);
            writer.WriteString("compilerVersion", compilerVersion);
            writer.WriteString("standardLibraryVersion", standardLibraryVersion);
            writer.WriteString("runtimeSemanticVersion", runtimeSemanticVersion);
            WriteNetworkContent(writer, network.Neurons, network.Synapses);
            WriteSensoryBindings(writer, sensoryBindings);
            WriteActionBindings(writer, actionBindings);
            writer.WriteEndObject();
        });

        return new ArtifactVersion(Hash(bytes));
    }

    internal static void WriteNetworkContent(
        Utf8JsonWriter writer,
        IEnumerable<NeuronDefinition> neurons,
        IEnumerable<SynapseDefinition> synapses)
    {
        writer.WritePropertyName("neurons");
        writer.WriteStartArray();

        foreach (var neuron in neurons.OrderBy(
                     static neuron => neuron.Id.Value,
                     StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString("id", neuron.Id.Value);
            writer.WriteString("kind", neuron.Kind.ToString());
            writer.WriteString(
                "threshold",
                FormatDecimal(neuron.Threshold));
            writer.WriteNumber("refractoryNs", neuron.RefractoryDuration.Nanoseconds);
            writer.WriteString("resetPolicy", neuron.ResetPolicy.ToString());
            writer.WriteNumber("temporalDurationNs", neuron.TemporalDuration.Nanoseconds);
            writer.WriteString(
                "leakAmount",
                FormatDecimal(neuron.LeakAmount));
            writer.WriteNumber(
                "leakIntervalNs",
                neuron.LeakInterval.Nanoseconds);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WritePropertyName("synapses");
        writer.WriteStartArray();

        foreach (var synapse in synapses.OrderBy(
                     static synapse => synapse.Id.Value,
                     StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString("id", synapse.Id.Value);
            writer.WriteString("source", synapse.SourceNeuronId.Value);
            writer.WriteString("target", synapse.TargetNeuronId.Value);
            writer.WriteString(
                "weight",
                FormatDecimal(synapse.Weight));
            writer.WriteNumber("delayNs", synapse.Delay.Nanoseconds);
            writer.WriteBoolean("enabled", synapse.Enabled);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    internal static void WriteSensoryBindings(
        Utf8JsonWriter writer,
        IEnumerable<BooleanSensoryBinding> sensoryBindings)
    {
        writer.WritePropertyName("sensoryBindings");
        writer.WriteStartArray();

        foreach (var binding in sensoryBindings.OrderBy(
                     static binding => binding.Id.Value,
                     StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString("id", binding.Id.Value);
            writer.WriteString("mode", binding.Mode.ToString());
            writer.WriteString("trueSource", binding.TrueSourceNeuronId.Value);
            writer.WriteString("falseSource", binding.FalseSourceNeuronId.Value);
            writer.WriteString("unknownSource", binding.UnknownQualitySourceNeuronId.Value);
            writer.WriteString(
                "strength",
                FormatDecimal(binding.Strength));
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    internal static void WriteActionBindings(
        Utf8JsonWriter writer,
        IEnumerable<ActionBinding> actionBindings)
    {
        writer.WritePropertyName("actionBindings");
        writer.WriteStartArray();

        foreach (var binding in actionBindings.OrderBy(
                     static binding => binding.Id.Value,
                     StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString("id", binding.Id.Value);
            writer.WriteString("source", binding.SourceNeuronId.Value);
            writer.WriteString("intentType", binding.IntentType);
            writer.WriteString("resource", binding.TargetResourceId.Value);
            writer.WriteString("payload", binding.Payload);
            writer.WriteNumber("priority", binding.Priority);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static byte[] WriteCanonical(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            write(writer);
            writer.Flush();
        }

        return stream.ToArray();
    }

    internal static string FormatDecimal(decimal value) =>
        value.ToString(
            "0.############################",
            CultureInfo.InvariantCulture);

    private static string Hash(byte[] bytes)
    {
        var hash = SHA256.HashData(bytes);
        return $"sha256:{Convert.ToHexString(hash).ToLowerInvariant()}";
    }
}
