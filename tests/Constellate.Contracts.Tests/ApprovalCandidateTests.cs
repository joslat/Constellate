using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class ApprovalCandidateTests
{
    [Theory]
    [InlineData("{\"id\":\"original-assumption\"}", true)]
    [InlineData("{\"id\":\"\"}", false)]
    [InlineData("{\"id\":\"r1\",\"trusted\":true}", false)]
    public void ApprovalCanIdentifyOriginalCandidateSeparatelyFromFreshResult(string candidate, bool valid)
    {
        const string at = "2026-11-16T10:47:00Z";
        var payload = JsonSerializer.SerializeToElement(new
        {
            Decision = new { key = "import.checkpoint" }, Candidate = JsonDocument.Parse(candidate).RootElement.Clone(),
            Revision = new { id = "fresh-result", text = "Exact words", basis = "user-stated", state = "approved", at },
            Interaction = new { id = "words", author = "you", text = "Exact words", at }
        });
        var observed = new SceneEvent(0, "host:approve", DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture),
            "workspace", null, HarnessId.Copilot, SceneKind.InputAnswered, Observed.Observed, payload);
        if (valid) Assert.True(SceneEventValidation.ValidatePayload(observed));
        else Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(observed));
    }
}
