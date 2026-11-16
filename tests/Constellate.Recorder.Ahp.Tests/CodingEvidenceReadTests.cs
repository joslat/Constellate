using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using GitHub.Copilot;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed partial class CopilotCodingRunTests
{
    private const string EvidenceCheck = "original-failed-check";
    private const string EvidenceArtifact = "original-importer-version";

    [Fact]
    public async Task EvidenceBindingBelongsToOneOriginalProposerBeforeItsOnlyAttemptAndGrantsNoReadiness()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var proposer = contexts.Single(context => context.Role == CodingRole.Proposer);
        Assert.Null(proposer.ExecutionStatus.EvidenceRead);
        foreach (var other in contexts.Where(context => context.Role != CodingRole.Proposer))
            Assert.Throws<InvalidOperationException>(() => run.BindProposerEvidence(other, EvidenceCheck, EvidenceArtifact));
        foreach (var bad in new[] { "", " ", "bad\nidentity", new string('x', 257) })
        {
            Assert.Throws<ArgumentException>(() => run.BindProposerEvidence(proposer, bad, EvidenceArtifact));
            Assert.Throws<ArgumentException>(() => run.BindProposerEvidence(proposer, EvidenceCheck, bad));
        }
        using var foreignFiles = new CodingTestFiles(); await using var foreign = Run(foreignFiles, new Runtime());
        var foreignProposer = (await foreign.CreateAsync()).Single(context => context.Role == CodingRole.Proposer);
        Assert.Throws<InvalidOperationException>(() => run.BindProposerEvidence(foreignProposer, EvidenceCheck, EvidenceArtifact));
        run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact);
        run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact);
        Assert.Throws<InvalidOperationException>(() => run.BindProposerEvidence(proposer, "another-check", EvidenceArtifact));
        Assert.Throws<InvalidOperationException>(() => run.BindProposerEvidence(proposer, EvidenceCheck, "another-artifact"));
        Assert.Equal(CodingEvidenceReadState.NotReported, proposer.ExecutionStatus.EvidenceRead);
        Assert.False(proposer.Status.Prepared); Assert.False(proposer.Status.InferenceEnabled); Assert.All(runtime.Contexts, context => Assert.Equal(0, context.Sends));
        await run.StartRecordingAsync(RecordingBindings(files, contexts), (_, observed, _) => Task.FromResult(EventReceipt(observed)));
        await proposer.PrepareMindAsync(Launch(files, "Proposer"));
        runtime.Sending = (context, _, turn) => { EmitEvidenceExecution(context, turn); return Task.FromResult("submitted"); };
        Assert.Equal(CodingEvidenceReadState.ConfirmedBeforeProposal, (await run.ExecuteOnceAsync(proposer, "fixed application instruction")).EvidenceRead);
        Assert.Throws<InvalidOperationException>(() => run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact));
        await run.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact));
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("identical-replay")]
    [InlineData("later-native-turn")]
    [InlineData("known-read-decision")]
    [InlineData("known-list-decisions")]
    [InlineData("known-read-source")]
    [InlineData("known-write-source")]
    public async Task EvidenceProofRetainsEarlyExactRootCompletionBeforeProposalWithoutRawPayload(string mode)
    {
        var (facts, payloads) = await EvidenceScenarioAsync(mode);
        Assert.Equal(CodingExecutionState.Closed, facts.State);
        Assert.Equal(CodingEvidenceReadState.ConfirmedBeforeProposal, facts.EvidenceRead);
        Assert.True(facts.SendAcknowledged); Assert.True(facts.RecordingConfirmed); Assert.True(facts.SessionDeleted);
        var serialized = JsonSerializer.Serialize(facts);
        Assert.DoesNotContain("private-evidence", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain(EvidenceCheck, serialized, StringComparison.Ordinal);
        Assert.DoesNotContain(EvidenceArtifact, serialized, StringComparison.Ordinal);
        foreach (var payload in payloads)
        {
            var json = payload.GetRawText();
            Assert.DoesNotContain("private-evidence", json, StringComparison.Ordinal);
            Assert.DoesNotContain(EvidenceCheck, json, StringComparison.Ordinal);
            Assert.DoesNotContain(EvidenceArtifact, json, StringComparison.Ordinal);
            if (!payload.TryGetProperty("Native", out var native)) continue;
            Assert.Equal(new[] { "agentId", "clientTurnId", "eventId", "kind", "mcpServerName", "mcpToolName", "messageId", "nativeSessionId", "nativeTurnId", "originatingMessageId", "parentToolCallId", "previousEventId", "toolCallId", "toolName" },
                native.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        }
    }

    [Theory]
    [InlineData("wrong-check")]
    [InlineData("extra-argument")]
    [InlineData("wrong-argument-case")]
    [InlineData("duplicate-argument")]
    [InlineData("wrong-result-check")]
    [InlineData("wrong-artifact")]
    [InlineData("passing-result")]
    [InlineData("missing-verdict")]
    [InlineData("failed-completion")]
    [InlineData("reported-error")]
    [InlineData("text-only")]
    [InlineData("metadata-only")]
    [InlineData("string-result")]
    [InlineData("lowercase-result")]
    [InlineData("duplicate-result")]
    [InlineData("wrong-call")]
    [InlineData("wrong-turn")]
    [InlineData("blank-turn")]
    [InlineData("child-start")]
    [InlineData("empty-agent")]
    [InlineData("parent-start")]
    [InlineData("empty-parent")]
    [InlineData("program-start")]
    [InlineData("empty-program")]
    [InlineData("child-completion")]
    [InlineData("parent-completion")]
    [InlineData("program-completion")]
    [InlineData("wrong-server")]
    [InlineData("wrong-user")]
    [InlineData("wrong-client-turn")]
    [InlineData("early-proposal")]
    [InlineData("duplicate-call")]
    [InlineData("conflicting-event")]
    [InlineData("ambiguous-missing-raw")]
    [InlineData("ambiguous-empty-raw")]
    [InlineData("ambiguous-unknown-raw")]
    [InlineData("ambiguous-custom")]
    [InlineData("orphan-completion")]
    [InlineData("pre-user-orphan")]
    [InlineData("unrelated-orphan")]
    public async Task EvidenceProofCannotBeMintedByMalformedUnrelatedOrLateNativeFacts(string mode)
    {
        var (facts, _) = await EvidenceScenarioAsync(mode);
        Assert.Equal(CodingExecutionState.Closed, facts.State); // This observational proof never changes existing execution policy.
        Assert.Equal(CodingEvidenceReadState.Unavailable, facts.EvidenceRead);
    }

    [Fact]
    public async Task EvidenceReadWithoutProposalIsHistoricalCompletionAndUnboundExecutionHasNoEvidenceProof()
    {
        Assert.Equal(CodingEvidenceReadState.AwaitingProposal, (await EvidenceScenarioAsync("no-proposal")).Facts.EvidenceRead);
        Assert.Null((await EvidenceScenarioAsync("unbound")).Facts.EvidenceRead);
    }

    [Fact]
    public async Task EvidenceQueueOverflowCannotLeaveSuccessfulEvidenceProofAndDoesNotStopOwnedCleanup()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var run = new CopilotCodingRun(files.Root, Sink, _ => runtime, new() { EventQueueCapacity = 8 });
        var contexts = await run.CreateAsync(); var proposer = contexts.Single(context => context.Role == CodingRole.Proposer);
        var sink = new EventSink(files) { PendingRaw = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record); await proposer.PrepareMindAsync(Launch(files, "Proposer"));
        run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact);
        runtime.Sending = async (context, _, turn) =>
        {
            EmitEvidenceExecution(context, turn); await sink.RawEntered.Task;
            for (var index = 0; index < 32; index++) context.Emit(EvidenceEvent("session.idle", new JsonObject()));
            sink.PendingRaw.TrySetResult(EventReceipt(sink.Items.Last())); return "submitted";
        };
        await Assert.ThrowsAsync<IOException>(() => run.ExecuteOnceAsync(proposer, "fixed application instruction"));
        Assert.Equal(CodingEvidenceReadState.Unavailable, proposer.ExecutionStatus.EvidenceRead);
        await run.DisposeAsync(); Assert.All(runtime.Contexts, context => Assert.Equal(1, context.Deleted));
    }

    private static async Task<(CodingExecutionFacts Facts, JsonElement[] Payloads)> EvidenceScenarioAsync(string mode)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var proposer = contexts.Single(context => context.Role == CodingRole.Proposer); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record); await proposer.PrepareMindAsync(Launch(files, "Proposer"));
        if (mode != "unbound") run.BindProposerEvidence(proposer, EvidenceCheck, EvidenceArtifact);
        runtime.Sending = (context, _, turn) => { EmitEvidenceExecution(context, turn, mode); return Task.FromResult("submitted"); };
        var facts = await run.ExecuteOnceAsync(proposer, "fixed application instruction");
        await run.DisposeAsync(); Assert.Equal(facts, proposer.ExecutionStatus); Assert.Equal(1, runtime.Contexts[2].Sends);
        return (facts, sink.Items.Select(item => item.Payload).ToArray());
    }

    private static void EmitEvidenceExecution(Context context, string clientTurn, string mode = "valid")
    {
        var orphan = new JsonObject { ["toolCallId"] = mode == "unrelated-orphan" ? "unmatched-call" : "read-call", ["success"] = true, ["turnId"] = "native-turn" };
        if (mode == "pre-user-orphan") context.Emit(EvidenceEvent("tool.execution_complete", orphan));
        context.Emit(EvidenceEvent("user.message", new JsonObject { ["content"] = "private-evidence-system-instruction", ["messageId"] = mode == "wrong-user" ? "another-message" : "submitted", ["clientTurnId"] = mode == "wrong-client-turn" ? "another-client-turn" : clientTurn, ["source"] = "system", ["turnId"] = "native-turn" }));
        if (mode is "orphan-completion" or "unrelated-orphan") context.Emit(EvidenceEvent("tool.execution_complete", orphan));
        if (mode.StartsWith("ambiguous-", StringComparison.Ordinal))
        {
            var hidden = ToolData("hidden-first-proposal", "propose_revision");
            if (mode == "ambiguous-missing-raw") hidden.Remove("mcpToolName");
            if (mode == "ambiguous-empty-raw") hidden["mcpToolName"] = "";
            if (mode == "ambiguous-unknown-raw") hidden["mcpToolName"] = "unidentified-raw-name";
            if (mode == "ambiguous-custom") { hidden.Remove("mcpServerName"); hidden.Remove("mcpToolName"); hidden["toolName"] = "unidentified-custom-name"; }
            context.Emit(EvidenceEvent("tool.execution_start", hidden));
        }
        if (mode.StartsWith("known-", StringComparison.Ordinal))
        {
            var name = mode switch { "known-read-decision" => "read_decision", "known-list-decisions" => "list_decisions", "known-read-source" => "read_source", _ => "write_source" };
            var known = ToolData("known-call", name);
            if (name is "read_source" or "write_source") { known.Remove("mcpServerName"); known.Remove("mcpToolName"); known["toolName"] = name; }
            context.Emit(EvidenceEvent("tool.execution_start", known));
            context.Emit(EvidenceEvent("tool.execution_complete", new JsonObject { ["toolCallId"] = "known-call", ["success"] = true, ["turnId"] = "native-turn" }));
        }
        var arguments = new JsonObject { ["check"] = mode == "wrong-check" ? "another-check" : EvidenceCheck };
        if (mode == "extra-argument") arguments["private-evidence-extra"] = "private-evidence-argument";
        if (mode == "wrong-argument-case") { arguments.Remove("check"); arguments["Check"] = EvidenceCheck; }
        var start = ToolData("read-call", "read_evidence"); start["arguments"] = arguments;
        if (mode == "wrong-server") start["mcpServerName"] = "another-server";
        if (mode == "blank-turn") start["turnId"] = " ";
        if (mode is "parent-start" or "empty-parent") start["parentToolCallId"] = mode == "empty-parent" ? "" : "parent";
        if (mode is "program-start" or "empty-program") start["programToolCallId"] = mode == "empty-program" ? "" : "program";
        var read = EvidenceEvent("tool.execution_start", start);
        if (mode is "child-start" or "empty-agent") read.AgentId = mode == "empty-agent" ? "" : "child";
        if (mode == "duplicate-argument") read = NativeObservation("tool.execution_start", Guid.NewGuid(), start.ToJsonString().Replace(arguments.ToJsonString(), "{\"check\":\"" + EvidenceCheck + "\",\"check\":\"" + EvidenceCheck + "\"}", StringComparison.Ordinal));
        read.Timestamp = DateTimeOffset.UtcNow;
        var proposal = ToolData("proposal-call", "propose_revision");
        if (mode == "later-native-turn") proposal["turnId"] = "next-native-turn";
        if (mode == "early-proposal") context.Emit(EvidenceEvent("tool.execution_start", proposal));
        context.Emit(read); if (mode == "identical-replay") context.Emit(read);
        if (mode == "duplicate-call") context.Emit(EvidenceEvent("tool.execution_start", start));
        var check = new JsonObject { ["Id"] = mode == "wrong-result-check" ? "another-check" : EvidenceCheck, ["Passed"] = mode == "passing-result" };
        if (mode == "missing-verdict") check.Remove("Passed");
        var structured = new JsonObject { ["Check"] = check, ["Artifact"] = new JsonObject { ["Id"] = mode == "wrong-artifact" ? "another-version" : EvidenceArtifact, ["Path"] = "private-evidence-path", ["Digest"] = "private-evidence-digest" } };
        var result = new JsonObject { ["content"] = "private-evidence-truncated-text", ["detailedContent"] = "private-evidence-detailed-text", ["structuredContent"] = structured };
        if (mode is "text-only" or "metadata-only")
        { result["content"] = structured.ToJsonString(); result["detailedContent"] = structured.ToJsonString(); result.Remove("structuredContent"); }
        if (mode == "string-result") result["structuredContent"] = structured.ToJsonString();
        if (mode == "lowercase-result") { structured.Remove("Check"); structured["check"] = check; }
        var completionData = new JsonObject { ["toolCallId"] = mode == "wrong-call" ? "another-call" : "read-call", ["success"] = mode != "failed-completion", ["turnId"] = mode == "wrong-turn" ? "another-turn" : "native-turn", ["result"] = result };
        if (mode == "metadata-only") completionData["mcpMeta"] = structured.DeepClone();
        if (mode == "reported-error") completionData["error"] = new JsonObject { ["message"] = "private-evidence-error" };
        if (mode == "parent-completion") completionData["parentToolCallId"] = "parent";
        if (mode == "program-completion") completionData["programToolCallId"] = "program";
        var complete = EvidenceEvent("tool.execution_complete", completionData);
        if (mode == "child-completion") complete.AgentId = "child";
        if (mode == "duplicate-result") complete = NativeObservation("tool.execution_complete", Guid.NewGuid(), completionData.ToJsonString().Replace(check.ToJsonString(), "{\"Id\":\"" + EvidenceCheck + "\",\"Id\":\"" + EvidenceCheck + "\",\"Passed\":false}", StringComparison.Ordinal));
        complete.Timestamp = DateTimeOffset.UtcNow; context.Emit(complete);
        if (mode == "identical-replay") context.Emit(complete);
        if (mode == "conflicting-event")
        {
            var changed = EvidenceEvent("tool.execution_complete", completionData); changed.Id = complete.Id; changed.Timestamp = complete.Timestamp;
            ((ToolExecutionCompleteEvent)changed).Data.Success = false; context.Emit(changed);
        }
        if (mode is not ("early-proposal" or "no-proposal")) context.Emit(EvidenceEvent("tool.execution_start", proposal));
        if (mode is "wrong-user" or "wrong-client-turn")
            context.Emit(EvidenceEvent("user.message", new JsonObject { ["content"] = "private-evidence-original-instruction", ["messageId"] = "submitted", ["clientTurnId"] = clientTurn, ["source"] = "system", ["turnId"] = "native-turn" }));
        context.Emit(EvidenceEvent("assistant.message", new JsonObject { ["content"] = "private-evidence-assistant-words", ["messageId"] = "assistant", ["originatingMessageId"] = "submitted", ["turnId"] = "native-turn" }));
        context.Emit(EvidenceEvent("session.idle", new JsonObject()));
    }

    private static JsonObject ToolData(string call, string tool) => new() { ["toolCallId"] = call, ["toolName"] = "native-tool-name", ["mcpServerName"] = MindBridgeProtocol.ServerName, ["mcpToolName"] = tool, ["turnId"] = "native-turn" };
    private static SessionEvent EvidenceEvent(string kind, JsonObject data)
    { var value = NativeObservation(kind, Guid.NewGuid(), data.ToJsonString()); value.Timestamp = DateTimeOffset.UtcNow; return value; }
}
