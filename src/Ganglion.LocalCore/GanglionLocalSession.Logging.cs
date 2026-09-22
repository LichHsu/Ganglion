using System.Globalization;
using System.Security.Cryptography;
using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;

namespace Ganglion.LocalHost;

public sealed partial class GanglionLocalSession
{
    private void AppendControlStep(
        LifecycleControlStep step)
    {
        if (step.RuntimeStep.Advanced)
        {
            Append(
                ExecutionLogRecordType.RuntimeTimestampAdvanced,
                step.RuntimeStep.CurrentTime.Nanoseconds,
                Attributes(
                    ("controlState",
                        step.State.ToString())));
        }

        foreach (var spike in
                 step.RuntimeStep.NewGeneratedSpikes)
        {
            Append(
                ExecutionLogRecordType.SpikeEmitted,
                spike.Timestamp.Nanoseconds,
                Attributes(
                    ("spikeSequence",
                        spike.Sequence.ToString(
                            CultureInfo.InvariantCulture)),
                    ("sourceNeuronId",
                        spike.SourceId.Value),
                    ("microstep",
                        spike.Microstep.ToString(
                            CultureInfo.InvariantCulture)),
                    ("strength",
                        spike.Strength.ToString(
                            CultureInfo.InvariantCulture)),
                    ("causeSequence",
                        Optional(
                            spike.CauseSequence)),
                    ("correlationSequence",
                        spike.CorrelationSequence.ToString(
                            CultureInfo.InvariantCulture))));
        }

        foreach (var intent in
                 step.RuntimeStep.NewActionIntents)
        {
            AppendIntent(
                intent);
        }

        foreach (var decision in
                 step.ArbitrationDecisions)
        {
            Append(
                ExecutionLogRecordType.ArbitrationDecision,
                decision.Intent.LogicalTimestamp.Nanoseconds,
                Attributes(
                    ("intentId",
                        decision.Intent.Id.Value),
                    ("status",
                        decision.Status.ToString()),
                    ("reasonCode",
                        decision.ReasonCode)));
        }

        foreach (var decision in
                 step.SafetyDecisions)
        {
            Append(
                ExecutionLogRecordType.SafetyDecision,
                step.CurrentTime.Nanoseconds,
                Attributes(
                    ("decisionId",
                        decision.Id.Value),
                    ("intentId",
                        decision.IntentId.Value),
                    ("allowed",
                        decision.Allowed
                            ? "true"
                            : "false"),
                    ("policyVersion",
                        decision.PolicyVersion.Value),
                    ("contextVersion",
                        decision.ContextVersion ??
                        string.Empty),
                    ("reasons",
                        string.Join(
                            ",",
                            decision.Reasons.Select(
                                static reason =>
                                    reason.FactName is null
                                        ? reason.Code
                                        : $"{reason.Code}:{reason.FactName}")))));
        }

        foreach (var receipt in
                 step.DispatchReceipts)
        {
            Append(
                ExecutionLogRecordType.ActionDispatched,
                step.CurrentTime.Nanoseconds,
                Attributes(
                    ("executionId",
                        receipt.ExecutionId.Value),
                    ("intentId",
                        receipt.IntentId.Value),
                    ("correlationSequence",
                        receipt.CorrelationSequence.ToString(
                            CultureInfo.InvariantCulture))));
        }
    }

    private void AppendIntent(
        ActionIntent intent)
    {
        Append(
            ExecutionLogRecordType.ActionIntentProduced,
            intent.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("intentId",
                    intent.Id.Value),
                ("bindingId",
                    intent.BindingId.Value),
                ("intentType",
                    intent.IntentType),
                ("resourceId",
                    intent.TargetResourceId.Value),
                ("payload",
                    intent.Payload),
                ("sourceSpikeSequence",
                    intent.SourceSpikeSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("correlationSequence",
                    intent.CorrelationSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("networkVersion",
                    intent.NetworkVersion.Value),
                ("priority",
                    intent.Priority.ToString(
                        CultureInfo.InvariantCulture))));
    }

    private void AppendOutcome(
        ActionOutcome outcome)
    {
        Append(
            ExecutionLogRecordType.ActionOutcomeAccepted,
            outcome.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("outcomeId",
                    outcome.Id.Value),
                ("executionId",
                    outcome.ExecutionId.Value),
                ("intentId",
                    outcome.IntentId.Value),
                ("status",
                    outcome.Status.ToString()),
                ("correlationSequence",
                    outcome.CorrelationSequence.ToString(
                        CultureInfo.InvariantCulture)),
                ("detail",
                    outcome.Detail ??
                    string.Empty)));
    }

    private void AppendSemanticInput(
        SemanticInput input,
        ExecutionLogRecordType type)
    {
        Append(
            type,
            input.LogicalTimestamp.Nanoseconds,
            Attributes(
                ("bindingId",
                    input.BindingId.Value),
                ("sourceNeuronId",
                    input.SourceNeuronId.Value),
                ("kind",
                    input.Kind.ToString()),
                ("quality",
                    input.Quality.ToString()),
                ("strength",
                    input.Strength.ToString(
                        CultureInfo.InvariantCulture)),
                ("connectionGeneration",
                    input.ConnectionGeneration.ToString(
                        CultureInfo.InvariantCulture)),
                ("correlationSequence",
                    Optional(
                        input.CorrelationSequence))));
    }

    private void AppendCheckpointEvidence()
    {
        byte[]? bytes;

        try
        {
            bytes =
                checkpointStore.TryRead();
        }
        catch
        {
            Append(
                ExecutionLogRecordType.FaultRaised,
                production.Health
                    .CurrentLogicalTime?
                    .Nanoseconds,
                Attributes(
                    ("faultScope",
                        "LocalHost"),
                    ("faultKind",
                        LocalHostFaultKind
                            .CheckpointEvidenceReadFailure
                            .ToString())));

            throw;
        }

        if (bytes is null)
        {
            Append(
                ExecutionLogRecordType.FaultRaised,
                production.Health
                    .CurrentLogicalTime?
                    .Nanoseconds,
                Attributes(
                    ("faultScope",
                        "LocalHost"),
                    ("faultKind",
                        LocalHostFaultKind
                            .CheckpointEvidenceReadFailure
                            .ToString())));

            throw new InvalidOperationException(
                "Production reported success but no recovery checkpoint is readable.");
        }

        var digest =
            "sha256:" +
            Convert.ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();

        Append(
            ExecutionLogRecordType.CheckpointCommitted,
            production.Health
                .CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("digest",
                    digest)));
    }

    private void AppendHostFault()
    {
        if (faultLogged)
        {
            return;
        }

        var health =
            production.Health;

        Append(
            ExecutionLogRecordType.FaultRaised,
            health.CurrentLogicalTime?
                .Nanoseconds,
            Attributes(
                ("faultScope",
                    "ProductionHost"),
                ("hostFaultKind",
                    health.Fault?.Kind.ToString() ??
                    string.Empty),
                ("controlFaultKind",
                    health.Fault?.ControlFault?.Kind.ToString() ??
                    string.Empty),
                ("hardwareFaultKind",
                    health.Fault?.HardwareFault?.Kind.ToString() ??
                    string.Empty)));

        faultLogged = true;
    }

    private ExecutionLogRecord Append(
        ExecutionLogRecordType type,
        long? logicalTimestampNanoseconds,
        IEnumerable<KeyValuePair<string, string>> attributes) =>
        log.Append(
            type,
            logicalTimestampNanoseconds,
            attributes);

    private static IReadOnlyList<KeyValuePair<string, string>>
        Attributes(
            params (string Key, string Value)[] values) =>
        values
            .Select(
                static value =>
                    new KeyValuePair<string, string>(
                        value.Key,
                        value.Value))
            .ToArray();

    private static string Optional(
        ulong? value) =>
        value?.ToString(
            CultureInfo.InvariantCulture) ??
        string.Empty;
}
