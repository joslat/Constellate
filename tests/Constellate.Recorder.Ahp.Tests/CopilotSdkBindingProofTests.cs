using GitHub.Copilot;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class CopilotSdkBindingProofTests
{
    private const string Session = "synthetic-owned-session";
    private static readonly string Workspace = Path.TrimEndingDirectorySeparator(Path.GetFullPath(
        Path.Combine(Path.GetTempPath(), "constellate-binding-proof-workspace")));

    [Theory]
    [InlineData("absent", false, true)]
    [InlineData("complete", true, true)]
    [InlineData("empty", true, false)]
    [InlineData("missing-context", true, false)]
    [InlineData("empty-context", true, false)]
    [InlineData("missing-id", true, false)]
    [InlineData("empty-id", true, false)]
    [InlineData("blank-id", true, false)]
    [InlineData("different-id", true, false)]
    [InlineData("empty-workspace", true, false)]
    [InlineData("blank-workspace", true, false)]
    [InlineData("relative-workspace", true, false)]
    [InlineData("malformed-workspace", true, false)]
    [InlineData("different-workspace", true, false)]
    [InlineData("remote", true, false)]
    public void MetadataObjectPresenceIsReportedIndependentlyAndPresentMetadataMustBeComplete(
        string variant, bool reported, bool accepted)
    {
        SessionMetadata? metadata = new() { SessionId = Session, Context = new() { WorkingDirectory = Workspace } };
        switch (variant)
        {
            case "absent": metadata = null; break;
            case "empty": metadata = new(); break;
            case "missing-context": metadata.Context = null; break;
            case "empty-context": metadata.Context = new(); break;
            case "missing-id": metadata.SessionId = null!; break;
            case "empty-id": metadata.SessionId = ""; break;
            case "blank-id": metadata.SessionId = " \t"; break;
            case "different-id": metadata.SessionId = "different-session"; break;
            case "empty-workspace": metadata.Context!.WorkingDirectory = ""; break;
            case "blank-workspace": metadata.Context!.WorkingDirectory = " \t"; break;
            case "relative-workspace": metadata.Context!.WorkingDirectory = "relative-workspace"; break;
            case "malformed-workspace": metadata.Context!.WorkingDirectory = Workspace + '\0'; break;
            case "different-workspace": metadata.Context!.WorkingDirectory = Workspace + "-other"; break;
            case "remote": metadata.IsRemote = true; break;
        }
        var result = Evaluate(SdkEmptyCopilotRuntime.FromReported(metadata, [Start(null)]));
        var json = JsonSerializer.SerializeToElement(result);
        Assert.True(json.TryGetProperty("MetadataReported", out var presence));
        Assert.Equal(reported, presence.GetBoolean());
        Assert.Equal(accepted, result.StrictBindingAccepted);
        if (!reported)
        {
            Assert.Equal(CopilotObservationCheck.NotReported, result.MetadataSessionId);
            Assert.Equal(CopilotObservationCheck.NotReported, result.MetadataWorkspace);
            Assert.Equal(CopilotObservationCheck.NotReported, result.SdkMappedLocal);
        }
    }

    [Theory]
    [InlineData(false, "missing", true, CopilotObservationCheck.NotReported)]
    [InlineData(true, "missing", true, CopilotObservationCheck.NotReported)]
    [InlineData(false, "matching", true, CopilotObservationCheck.Matches)]
    [InlineData(true, "matching", true, CopilotObservationCheck.Matches)]
    [InlineData(false, "empty", false, CopilotObservationCheck.Mismatch)]
    [InlineData(true, "empty", false, CopilotObservationCheck.Mismatch)]
    [InlineData(false, "blank", false, CopilotObservationCheck.Mismatch)]
    [InlineData(true, "blank", false, CopilotObservationCheck.Mismatch)]
    [InlineData(false, "relative", false, CopilotObservationCheck.Mismatch)]
    [InlineData(true, "relative", false, CopilotObservationCheck.Mismatch)]
    [InlineData(false, "malformed", false, CopilotObservationCheck.Mismatch)]
    [InlineData(true, "malformed", false, CopilotObservationCheck.Mismatch)]
    [InlineData(false, "different", false, CopilotObservationCheck.Mismatch)]
    [InlineData(true, "different", false, CopilotObservationCheck.Mismatch)]
    public void OptionalGitRootsAllowOnlyActualAbsenceOrMatchingAbsolutePaths(
        bool metadataRoot, string variant, bool accepted, CopilotObservationCheck expected)
    {
        var root = variant switch
        {
            "missing" => null, "matching" => Workspace, "empty" => "", "blank" => " \t",
            "relative" => "relative-root", "malformed" => Workspace + '\0', _ => Workspace + "-other"
        };
        var metadata = new SessionMetadata { SessionId = Session, Context = new()
        { WorkingDirectory = Workspace, GitRoot = metadataRoot ? root : null } };
        var result = Evaluate(SdkEmptyCopilotRuntime.FromReported(metadata, [Start(metadataRoot ? null : root)]));
        Assert.Equal(expected, metadataRoot ? result.MetadataGitRoot : result.StartGitRoot);
        Assert.Equal(accepted, result.StrictBindingAccepted);
    }

    [Theory]
    [InlineData(false, "id")] [InlineData(true, "id")]
    [InlineData(false, "missing-id")] [InlineData(true, "missing-id")]
    [InlineData(false, "workspace")] [InlineData(true, "workspace")]
    [InlineData(false, "missing-workspace")] [InlineData(true, "missing-workspace")]
    [InlineData(false, "producer")] [InlineData(true, "producer")]
    [InlineData(false, "missing-producer")] [InlineData(true, "missing-producer")]
    [InlineData(false, "missing-start")] [InlineData(true, "missing-start")]
    [InlineData(false, "duplicate-start")] [InlineData(true, "duplicate-start")]
    [InlineData(false, "extra-event")] [InlineData(true, "extra-event")]
    [InlineData(false, "prior-use")] [InlineData(true, "prior-use")]
    public void OptionalOrCompleteMetadataCannotReplaceRequiredStartProof(bool metadataReported, string invalid)
    {
        var metadata = metadataReported ? new SessionMetadata { SessionId = Session, Context = new() { WorkingDirectory = Workspace } } : null;
        var facts = SdkEmptyCopilotRuntime.FromReported(metadata, [Start(null)]);
        facts = invalid switch
        {
            "id" => facts with { StartSessionId = "different-session" },
            "missing-id" => facts with { StartSessionId = null },
            "workspace" => facts with { StartWorkspace = Workspace + "-other" },
            "missing-workspace" => facts with { StartWorkspace = null },
            "producer" => facts with { Producer = "different-producer" },
            "missing-producer" => facts with { Producer = null },
            "missing-start" => facts with { TotalEvents = 0, StartEvents = 0 },
            "duplicate-start" => facts with { TotalEvents = 2, StartEvents = 2 },
            "extra-event" => facts with { TotalEvents = 2 },
            _ => facts with { AlreadyInUse = true }
        };
        Assert.False(Evaluate(facts).StrictBindingAccepted);
    }

    [Theory]
    [InlineData(null)] [InlineData(false)] [InlineData(true)]
    public void MissingMetadataDoesNotInventAnExplicitPriorUseObservation(bool? priorUse)
    {
        var facts = SdkEmptyCopilotRuntime.FromReported(null, [Start(null)]) with { AlreadyInUse = priorUse };
        var result = Evaluate(facts);
        Assert.Equal(priorUse, result.AlreadyInUse);
        Assert.Equal(priorUse != true, result.StrictBindingAccepted);
        Assert.False(result.ModelProviderReported);
    }

    private static CopilotEmptyObservationDiagnostics Evaluate(EmptyCopilotFacts facts) =>
        CopilotEmptyObservationDiagnostics.Evaluate(facts, Session, Workspace);

    private static SessionEvent Start(string? gitRoot) => SessionEvent.FromJson(JsonSerializer.Serialize(new
    {
        type = "session.start", id = "00000000-0000-0000-0000-000000000001", timestamp = "2026-11-16T10:00:00Z",
        data = new { sessionId = Session, producer = "copilot-agent", version = 1,
            copilotVersion = "1.0.109", startTime = "2026-11-16T10:00:00Z", context = new { cwd = Workspace, gitRoot } }
    }))!;
}
