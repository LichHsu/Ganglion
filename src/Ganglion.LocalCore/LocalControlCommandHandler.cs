using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.Equipment;
using Ganglion.LocalControl;
using Ganglion.LocalCore;
using Ganglion.Production;
using Ganglion.Vendors.Virtual;

namespace Ganglion.LocalHost;

public sealed class LocalControlCommandHandler
{
    private readonly GanglionLocalSession session;
    private readonly VirtualVendorAdapter vendor;

    public LocalControlCommandHandler(
        GanglionLocalSession session,
        VirtualVendorAdapter vendor)
    {
        this.session = session ?? throw new ArgumentNullException(nameof(session));
        this.vendor = vendor ?? throw new ArgumentNullException(nameof(vendor));
    }

    public LocalControlResponse Handle(LocalControlRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!LocalControlContract.IsSupportedVersion(
                request.ContractVersion))
        {
            return Failure(
                request,
                $"Unsupported local-control contract version '{request.ContractVersion}'.");
        }

        if (string.Equals(
                request.ContractVersion,
                LocalControlContract.Version1,
                StringComparison.Ordinal) &&
            request.Command is
                LocalControlCommands.Operation or
                LocalControlCommands.Describe or
                LocalControlCommands.SetObservation)
        {
            return Failure(
                request,
                $"Local-control command '{request.Command}' requires contract version '{LocalControlContract.Version2}'.");
        }

        if (string.IsNullOrWhiteSpace(request.RequestId))
            return Failure(request, "Local-control request ID must be non-empty.");

        try
        {
            return request.Command switch
            {
                LocalControlCommands.Status => Status(request),
                LocalControlCommands.Set => Set(request),
                LocalControlCommands.SetObservation => SetObservation(request),
                LocalControlCommands.Run => Run(request),
                LocalControlCommands.Outcome => Outcome(request),
                LocalControlCommands.Reconcile => Reconcile(request),
                LocalControlCommands.Connect => Connect(request),
                LocalControlCommands.Disconnect => Disconnect(request),
                LocalControlCommands.Stop => Stop(request),
                LocalControlCommands.Operation => Operation(request),
                LocalControlCommands.Describe => Describe(request),
                _ => Failure(request, $"Unknown local-control command '{request.Command}'."),
            };
        }
        catch (Exception exception)
        {
            return Failure(request, exception.Message, includeHealth: true);
        }
    }

    private LocalControlResponse Status(LocalControlRequest request)
    {
        RequireArguments(request.Arguments, [], []);
        return Success(request);
    }

    private LocalControlResponse Set(LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            ["signalId", "value", "logicalTimestampNanoseconds"],
            ["quality"]);

        var signalId = Require(request.Arguments, "signalId");
        if (!bool.TryParse(Require(request.Arguments, "value"), out var value))
            throw new ArgumentException("Local-control set value must be true or false.");

        var timestamp = ParseLong(request.Arguments, "logicalTimestampNanoseconds");
        var quality = request.Arguments.TryGetValue("quality", out var qualityText)
            ? Enum.Parse<ObservationQuality>(qualityText, ignoreCase: true)
            : ObservationQuality.Good;

        vendor.SetBoolean(
            new HardwareSignalId(signalId),
            value,
            quality,
            new NcsTime(timestamp));

        var drained = session.DrainVendorFrames();

        return Success(
            request,
            ("drainedFrameCount", drained.Count.ToString(CultureInfo.InvariantCulture)));
    }

    private LocalControlResponse SetObservation(
        LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            ["observationId", "value", "logicalTimestampNanoseconds"],
            ["quality"]);

        var observationId =
            new ObservationId(
                Require(
                    request.Arguments,
                    "observationId"));

        if (!bool.TryParse(
                Require(
                    request.Arguments,
                    "value"),
                out var value))
        {
            throw new ArgumentException(
                "Local-control set-observation value must be true or false.");
        }

        var timestamp =
            ParseLong(
                request.Arguments,
                "logicalTimestampNanoseconds");

        var quality =
            request.Arguments.TryGetValue(
                "quality",
                out var qualityText)
                ? Enum.Parse<ObservationQuality>(
                    qualityText,
                    ignoreCase: true)
                : ObservationQuality.Good;

        var bindingId =
            session.ResolveObservationBindingId(
                observationId);

        var channel =
            vendor.HardwareBindings.SingleOrDefault(
                item =>
                    item.SemanticBinding.Id ==
                    bindingId)
            ?? throw new ArgumentException(
                $"Equipment observation '{observationId.Value}' is not bound to the active Virtual Vendor.");

        vendor.SetBoolean(
            channel.SignalId,
            value,
            quality,
            new NcsTime(
                timestamp));

        var drained =
            session.DrainVendorFrames();

        return Success(
            request,
            ("observationId",
                observationId.Value),
            ("drainedFrameCount",
                drained.Count.ToString(
                    CultureInfo.InvariantCulture)));
    }

    private LocalControlResponse Run(LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            [],
            []);

        var result =
            session.RunUntilQuiescent();

        var values =
            new List<(string Key, string Value)>
            {
                ("controlState",
                    result.State.ToString()),
                ("stepCount",
                    result.Steps.Count.ToString(
                        CultureInfo.InvariantCulture)),
            };

        var safetyDecision =
            result.Steps
                .SelectMany(
                    static step =>
                        step.SafetyDecisions)
                .LastOrDefault();

        if (safetyDecision is not null)
        {
            values.Add(
                ("safetyDecisionId",
                    safetyDecision.Id.Value));
            values.Add(
                ("safetyAllowed",
                    safetyDecision.Allowed
                        ? "true"
                        : "false"));
            values.Add(
                ("safetyIntentId",
                    safetyDecision.IntentId.Value));
            values.Add(
                ("safetyReasons",
                    string.Join(
                        ",",
                        safetyDecision.Reasons.Select(
                            static reason =>
                                reason.FactName is null
                                    ? reason.Code
                                    : $"{reason.Code}:{reason.FactName}"))));
        }

        var dispatch =
            result.Steps
                .SelectMany(
                    static step =>
                        step.DispatchReceipts)
                .LastOrDefault();

        if (dispatch is not null)
        {
            values.Add(
                ("lastExecutionId",
                    dispatch.ExecutionId.Value));
            values.Add(
                ("lastIntentId",
                    dispatch.IntentId.Value));
            values.Add(
                ("lastCorrelationSequence",
                    dispatch.CorrelationSequence.ToString(
                        CultureInfo.InvariantCulture)));
        }

        return Success(
            request,
            values.ToArray());
    }

    private LocalControlResponse Outcome(LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            ["executionId", "status", "logicalTimestampNanoseconds"],
            []);

        var executionId = new ActionExecutionId(Require(request.Arguments, "executionId"));
        var status = Enum.Parse<ActionOutcomeStatus>(
            Require(request.Arguments, "status"),
            ignoreCase: true);
        var timestamp = new NcsTime(ParseLong(request.Arguments, "logicalTimestampNanoseconds"));

        var receipt = vendor.Executions.Single(item => item.ExecutionId == executionId);

        var outcome = new ActionOutcome(
            new ActionOutcomeId(
                $"{executionId.Value}/{status.ToString().ToLowerInvariant()}/{timestamp.Nanoseconds.ToString(CultureInfo.InvariantCulture)}"),
            executionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);

        vendor.RecordOutcome(outcome);
        var result = session.SubmitOutcome(outcome);

        return Success(
            request,
            ("outcomeIngressStatus", result.Status.ToString()));
    }

    private LocalControlResponse Reconcile(LocalControlRequest request)
    {
        RequireArguments(request.Arguments, [], []);
        var result = session.Reconcile();
        return Success(
            request,
            ("reconciliationStatus", result.Status.ToString()),
            ("queriedExecutionCount", result.QueriedExecutionIds.Count.ToString(CultureInfo.InvariantCulture)),
            ("acceptedOutcomeCount", result.AcceptedOutcomes.Count.ToString(CultureInfo.InvariantCulture)));
    }

    private LocalControlResponse Connect(LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            ["generation", "logicalTimestampNanoseconds"],
            []);

        var generation = ParseUlong(request.Arguments, "generation");
        var timestamp = new NcsTime(ParseLong(request.Arguments, "logicalTimestampNanoseconds"));
        var result = session.ConnectVendor(generation, timestamp);

        return Success(request, ("ingressStatus", result.Status.ToString()));
    }

    private LocalControlResponse Disconnect(LocalControlRequest request)
    {
        RequireArguments(request.Arguments, [], []);
        session.DisconnectVendor();
        return Success(request);
    }

    private LocalControlResponse Stop(LocalControlRequest request)
    {
        RequireArguments(request.Arguments, [], []);
        session.Stop();
        return Success(request);
    }

    private LocalControlResponse Describe(
        LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            [],
            []);

        var description =
            session.DescribeEquipment();

        return new LocalControlResponse(
            request.ContractVersion,
            request.RequestId,
            true,
            new SortedDictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["description"] =
                    GanglionEquipmentReadModelJson.Serialize(
                        description),
            },
            null);
    }

    private LocalControlResponse Operation(
        LocalControlRequest request)
    {
        RequireArguments(
            request.Arguments,
            ["operationId", "logicalTimestampNanoseconds"],
            ["correlationSequence"]);

        var operationId =
            new OperationId(
                Require(
                    request.Arguments,
                    "operationId"));

        var timestamp =
            new NcsTime(
                ParseLong(
                    request.Arguments,
                    "logicalTimestampNanoseconds"));

        ulong? correlationSequence =
            request.Arguments.TryGetValue(
                "correlationSequence",
                out _)
                ? ParseUlong(
                    request.Arguments,
                    "correlationSequence")
                : null;

        var admission =
            session.SubmitOperation(
                operationId,
                timestamp,
                correlationSequence);

        return Success(
            request,
            ("operationId",
                admission.OperationId.Value),
            ("operationInvocationId",
                admission.InvocationId.Value),
            ("rootSpikeSequence",
                admission.RootSpike.Sequence.ToString(
                    CultureInfo.InvariantCulture)));
    }

    private LocalControlResponse Success(
        LocalControlRequest request,
        params (string Key, string Value)[] values)
    {
        var result = HealthResult();
        foreach (var pair in values)
            result[pair.Key] = pair.Value;

        return new LocalControlResponse(
            request.ContractVersion,
            request.RequestId,
            true,
            result,
            null);
    }

    private LocalControlResponse Failure(
        LocalControlRequest request,
        string error,
        bool includeHealth = false) =>
        new(
            request.ContractVersion,
            request.RequestId,
            false,
            includeHealth
                ? HealthResult()
                : new SortedDictionary<string, string>(StringComparer.Ordinal),
            error);

    private SortedDictionary<string, string> HealthResult()
    {
        var health = session.Health;
        return new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["state"] = health.State.ToString(),
            ["controlState"] = health.ControlState?.ToString() ?? string.Empty,
            ["hardwareState"] = health.HardwareState?.ToString() ?? string.Empty,
            ["logicalTimeNanoseconds"] =
                health.CurrentLogicalTime?.Nanoseconds.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            ["pendingExecutionCount"] =
                health.PendingExecutionCount.ToString(CultureInfo.InvariantCulture),
            ["faultKind"] = health.Fault?.Kind.ToString() ?? string.Empty,
            ["logRootHash"] = session.LogRootHash,
        };
    }

    private static void RequireArguments(
        IReadOnlyDictionary<string, string> arguments,
        IReadOnlyCollection<string> required,
        IReadOnlyCollection<string> optional)
    {
        foreach (var name in required)
        {
            if (!arguments.ContainsKey(name))
                throw new ArgumentException($"Missing local-control argument '{name}'.");
        }

        foreach (var name in arguments.Keys)
        {
            if (!required.Contains(name, StringComparer.Ordinal) &&
                !optional.Contains(name, StringComparer.Ordinal))
                throw new ArgumentException($"Unknown local-control argument '{name}'.");
        }
    }

    private static string Require(
        IReadOnlyDictionary<string, string> arguments,
        string name)
    {
        if (!arguments.TryGetValue(name, out var value) ||
            string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"Local-control argument '{name}' must be non-empty.");
        return value;
    }

    private static long ParseLong(
        IReadOnlyDictionary<string, string> arguments,
        string name)
    {
        if (!long.TryParse(
                Require(arguments, name),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var value))
            throw new ArgumentException($"Local-control argument '{name}' must be an Int64.");
        return value;
    }

    private static ulong ParseUlong(
        IReadOnlyDictionary<string, string> arguments,
        string name)
    {
        if (!ulong.TryParse(
                Require(arguments, name),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var value))
            throw new ArgumentException($"Local-control argument '{name}' must be a UInt64.");
        return value;
    }
}
