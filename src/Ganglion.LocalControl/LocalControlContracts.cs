namespace Ganglion.LocalControl;

public static class LocalControlContract
{
    public const string Version1 = "1";
    public const string Version2 = "2";

    // M20 compatibility alias. New callers use CurrentVersion.
    public const string Version = Version1;
    public const string CurrentVersion = Version2;

    public const string DefaultPipeName = "ganglion-local";

    public static bool IsSupportedVersion(
        string version) =>
        string.Equals(
            version,
            Version1,
            StringComparison.Ordinal) ||
        string.Equals(
            version,
            Version2,
            StringComparison.Ordinal);
}

public static class LocalControlCommands
{
    public const string Status = "status";
    public const string Set = "set";
    public const string SetObservation = "set-observation";
    public const string Run = "run";
    public const string Outcome = "outcome";
    public const string Reconcile = "reconcile";
    public const string Connect = "connect";
    public const string Disconnect = "disconnect";
    public const string Stop = "stop";
    public const string Operation = "operation";
    public const string Describe = "describe";
}

public sealed record LocalControlRequest(
    string ContractVersion,
    string RequestId,
    string Command,
    IReadOnlyDictionary<string, string> Arguments);

public sealed record LocalControlResponse(
    string ContractVersion,
    string RequestId,
    bool Success,
    IReadOnlyDictionary<string, string> Result,
    string? Error);
