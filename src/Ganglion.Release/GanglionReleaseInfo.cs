using System.Text;
using System.Text.Json;
using Ganglion.Cli;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.Hosting;
using Ganglion.Production;
using Ganglion.Recovery;
using Ganglion.Runtime;

namespace Ganglion.Release;

public sealed record GanglionReleaseBaseline(
    string ReleaseVersion,
    string RuntimeSemanticVersion,
    string SnapshotFormatVersion,
    string CompilerVersion,
    int CompiledArtifactSchema,
    string AuthoringLanguageVersion,
    string StandardLibraryVersion,
    int DeploymentManifestSchema,
    string CliVersion,
    string RuntimeSessionContractVersion,
    string ControlSessionContractVersion,
    string ActionLifecycleContractVersion,
    string RecoveryContractVersion,
    int RecoveryCheckpointFormatVersion,
    string HardwareIntegrationContractVersion,
    string ProductionHostContractVersion);

public static class GanglionReleaseInfo
{
    public const string ReleaseVersion = "1.0.0";

    public static GanglionReleaseBaseline Current =>
        new(
            ReleaseVersion,
            ReferenceRuntime.SemanticVersion,
            ReferenceRuntime.SnapshotFormatVersion,
            GanglionCompiler.CompilerVersion,
            CanonicalArtifactSerializer.SchemaVersion,
            GanglionCompiler.AuthoringLanguageVersion,
            GanglionCompiler.StandardLibraryVersion,
            DeploymentManifestSerializer.SchemaVersion,
            GanglionCli.ToolVersion,
            GanglionRuntimeSession.ContractVersion,
            GanglionControlSession.ContractVersion,
            GanglionLifecycleControlSession.ContractVersion,
            GanglionLifecycleControlSession.RecoveryContractVersion,
            ActionLifecycleRecoveryCheckpointJson.FormatVersion,
            HardwareIntegrationContract.Version,
            ProductionHostContract.Version);

    public static string Serialize(
        GanglionReleaseBaseline? baseline = null)
    {
        var value =
            baseline ??
            Current;

        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "releaseVersion",
                value.ReleaseVersion);
            writer.WriteString(
                "runtimeSemanticVersion",
                value.RuntimeSemanticVersion);
            writer.WriteString(
                "snapshotFormatVersion",
                value.SnapshotFormatVersion);
            writer.WriteString(
                "compilerVersion",
                value.CompilerVersion);
            writer.WriteNumber(
                "compiledArtifactSchema",
                value.CompiledArtifactSchema);
            writer.WriteString(
                "authoringLanguageVersion",
                value.AuthoringLanguageVersion);
            writer.WriteString(
                "standardLibraryVersion",
                value.StandardLibraryVersion);
            writer.WriteNumber(
                "deploymentManifestSchema",
                value.DeploymentManifestSchema);
            writer.WriteString(
                "cliVersion",
                value.CliVersion);
            writer.WriteString(
                "runtimeSessionContractVersion",
                value.RuntimeSessionContractVersion);
            writer.WriteString(
                "controlSessionContractVersion",
                value.ControlSessionContractVersion);
            writer.WriteString(
                "actionLifecycleContractVersion",
                value.ActionLifecycleContractVersion);
            writer.WriteString(
                "recoveryContractVersion",
                value.RecoveryContractVersion);
            writer.WriteNumber(
                "recoveryCheckpointFormatVersion",
                value.RecoveryCheckpointFormatVersion);
            writer.WriteString(
                "hardwareIntegrationContractVersion",
                value.HardwareIntegrationContractVersion);
            writer.WriteString(
                "productionHostContractVersion",
                value.ProductionHostContractVersion);
            writer.WriteEndObject();
            writer.Flush();
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }
}
