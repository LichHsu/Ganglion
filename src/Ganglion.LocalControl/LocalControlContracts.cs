namespace Ganglion.LocalControl;

public static class LocalControlContract
{
    public const string Version = "1";
    public const string DefaultPipeName = "ganglion-local";
}

public static class LocalControlCommands
{
    public const string Status = "status";
    public const string Set = "set";
    public const string Run = "run";
    public const string Outcome = "outcome";
    public const string Reconcile = "reconcile";
    public const string Connect = "connect";
    public const string Disconnect = "disconnect";
    public const string Stop = "stop";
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
