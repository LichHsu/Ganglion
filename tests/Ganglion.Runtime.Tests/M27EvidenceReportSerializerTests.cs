using System.Text.Json;
using Ganglion.LogVerifier;

namespace Ganglion.Runtime.Tests;

public sealed class M27EvidenceReportSerializerTests
{
    [Fact]
    public void M27V_CanonicalJsonIsDeterministicAndContractShaped()
    {
        var report = Report();

        var first =
            DesignExecutionEvidenceReportSerializer.Serialize(
                report);
        var second =
            DesignExecutionEvidenceReportSerializer.Serialize(
                report);

        Assert.Equal(first, second);
        Assert.DoesNotContain("\r", first);

        using var document =
            JsonDocument.Parse(first);

        var root =
            document.RootElement;

        Assert.Equal(
            1,
            root.GetProperty(
                "reportContractVersion")
                .GetInt32());
        Assert.Equal(
            "digest",
            root.GetProperty(
                "artifactFileDigest")
                .GetString());
        Assert.Equal(
            "Pass",
            root.GetProperty(
                "verification")
                .GetProperty(
                    "patternStatus")
                .GetString());

        var observations =
            root.GetProperty(
                "entityEvidence");

        Assert.Equal(
            "Cell::A",
            observations[0]
                .GetProperty(
                    "entityId")
                .GetString());
        Assert.Equal(
            "Cell::B",
            observations[1]
                .GetProperty(
                    "entityId")
                .GetString());

        var operations =
            root.GetProperty(
                "operationEvidence");

        Assert.Equal(
            "Cell::Move",
            operations[0]
                .GetProperty(
                    "operationId")
                .GetString());

        Assert.Equal(
            2UL,
            operations[0]
                .GetProperty(
                    "intentEvidence")[0]
                .GetProperty(
                    "producedRecordSequence")
                .GetUInt64());

        var rules =
            root.GetProperty(
                "analysisRuleEvidence");

        Assert.Equal(
            "no-faults",
            rules[0]
                .GetProperty(
                    "ruleId")
                .GetString());
        Assert.Equal(
            "Pass",
            rules[0]
                .GetProperty(
                    "verificationState")
                .GetString());
    }

    [Fact]
    public void M27V_Utf8SerializationMatchesCanonicalJson()
    {
        var report = Report();

        var json =
            DesignExecutionEvidenceReportSerializer.Serialize(
                report);
        var bytes =
            DesignExecutionEvidenceReportSerializer.SerializeUtf8(
                report);

        Assert.Equal(
            json,
            System.Text.Encoding.UTF8.GetString(
                bytes));
        Assert.False(
            bytes.Length >= 3 &&
            bytes[0] == 0xEF &&
            bytes[1] == 0xBB &&
            bytes[2] == 0xBF);
    }

    [Fact]
    public void M27V_TextSerializationIsDeterministicAndLfOnly()
    {
        var report = Report();

        var first =
            DesignExecutionEvidenceReportSerializer.SerializeText(
                report);
        var second =
            DesignExecutionEvidenceReportSerializer.SerializeText(
                report);

        Assert.Equal(first, second);
        Assert.DoesNotContain("\r", first);
        Assert.Contains(
            "Design Execution Evidence Report v1\n",
            first,
            StringComparison.Ordinal);
        Assert.Contains(
            "Observation | Cell::A | evidence=Complete | state=Observed | records=3,7\n",
            first,
            StringComparison.Ordinal);
        Assert.Contains(
            "Cell::Move | evidence=Complete | state=Observed\n",
            first,
            StringComparison.Ordinal);
        Assert.Contains(
            "intent=intent-1 | produced=2 | arbitration=4 | safety=5 | dispatch=6 | outcome=8\n",
            first,
            StringComparison.Ordinal);
        Assert.Contains(
            "no-faults | state=Pass\n",
            first,
            StringComparison.Ordinal);
    }

    private static DesignExecutionEvidenceReport Report() =>
        DesignExecutionEvidenceReport.Create(
            "digest",
            "artifact-v1",
            "network-v1",
            "root-hash",
            new DesignExecutionVerificationSummary(
                VerificationStatus.Pass,
                VerificationStatus.Pass,
                VerificationStatus.Pass),
            entityEvidence:
            [
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::B",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.NotObservedInEvidence),
                new DesignExecutionEntityEvidence(
                    DesignExecutionEntityKind.Observation,
                    "Cell::A",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.Observed,
                    [7, 3, 3]),
            ],
            operationEvidence:
            [
                new DesignExecutionOperationEvidence(
                    "Cell::Move",
                    DesignExecutionEvidenceAvailability.Complete,
                    DesignExecutionObservationState.Observed,
                    [
                        new DesignExecutionIntentEvidence(
                            "intent-1",
                            2,
                            [4],
                            [5],
                            [6],
                            [8]),
                    ]),
            ],
            analysisRuleEvidence:
            [
                new DesignExecutionAnalysisRuleEvidence(
                    "no-faults",
                    AnalysisRuleVerificationState.Pass),
            ]);
}
