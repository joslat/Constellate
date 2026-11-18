using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

public sealed class FixedSourceGenerationTests
{
    private const string Words = "  controlled exact composer sentence\r\n雪🙂  ";

    [Fact]
    public async Task MissingComposerApprovalRejectsWithoutReservingTheOriginalFixer()
    {
        await using var fixture = await BaselineProposalTests.Case.Open();
        Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(FixedSourceGenerationState.NotStarted, fixture.Owner.FixedSourceStatus.State);
        Assert.Null(fixture.Coding.FixerExecution);
        Assert.True((await fixture.Owner.SendAsync(Words, TestContext.Current.CancellationToken)).Saved);
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        Assert.Equal(FixedSourceGenerationState.AwaitingFixedSourceInspection, (await fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Equal(1, fixer.Attempts);
    }

    [Fact]
    public async Task OnlyTheOriginalFixerReadsActualApprovedWordsAndRetainsEveryObservedVersionWithoutRunningThem()
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId) { Writes = 2 };
        fixture.Coding.Fixer = fixer.Run;
        var task = fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken);
        Assert.Same(task, fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        var status = await task;
        Assert.True(status.State == FixedSourceGenerationState.AwaitingFixedSourceInspection, JsonSerializer.Serialize(status));
        Assert.Equal(1, fixer.Attempts); Assert.Equal(Words, fixer.ReturnedWords);
        Assert.Null(fixer.Error); Assert.Equal(2, status.Versions);
        Assert.True(status.CanonicalConfirmed); Assert.True(status.ProjectionConfirmed); Assert.True(status.StaleConfirmed);
        Assert.Equal(2, fixture.Owner.FixedSources.Count); Assert.Same(fixture.Owner.FixedSources[^1], fixture.Owner.FixedImporter);
        Assert.True(await fixture.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(4, fixture.Owner.Controller.Scene.Artifacts.Count);
        Assert.Single(fixture.Owner.Controller.Scene.Checks);
        Assert.Equal(Words, Assert.Single(fixture.Owner.Controller.Scene.Words.Values).Text);
        Assert.Equal(new[] { "importer", "control" }, fixture.Coding.Generation.Executions);
        var json = JsonSerializer.Serialize(status);
        foreach (var secret in new[] { Words, fixture.Paths.Root, fixture.Owner.FixedImporter!.Source.SnapshotPath,
            fixture.Owner.FixedImporter.Source.ArtifactId, fixture.Owner.FixedImporter.Source.Digest, fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Secret })
            Assert.DoesNotContain(secret, json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("no-source")]
    [InlineData("no-decision")]
    [InlineData("no-discovery")]
    [InlineData("foreign-packet")]
    [InlineData("early-write")]
    [InlineData("late-packet")]
    [InlineData("wrong-path")]
    [InlineData("wrong-session")]
    [InlineData("wrong-supersedes")]
    [InlineData("changed-snapshot")]
    [InlineData("missing-write")]
    [InlineData("missing-close")]
    [InlineData("proposal")]
    [InlineData("unknown-call")]
    [InlineData("unconfirmed")]
    [InlineData("throw-after-write")]
    public async Task MissingOrContradictoryFixerObservationsNeverAdoptSourceOrResend(string fault)
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fault == "wrong-supersedes" ? fixture.Owner.BaselineControl!.Source.ArtifactId : fixture.Owner.BaselineImporter!.Source.ArtifactId)
        { Fault = fault }; fixture.Coding.Fixer = fixer.Run;
        var task = fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FixedSourceGenerationState.Unconfirmed, (await task).State);
        Assert.Same(task, fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)); Assert.Equal(1, fixer.Attempts);
        Assert.Null(fixture.Owner.FixedImporter);
        if (fault is not ("wrong-path" or "wrong-session" or "throw-after-write")) Assert.Null(fixer.Error);
        Assert.True(await fixture.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Single(fixture.Owner.Controller.Scene.Checks); Assert.Equal(Words, Assert.Single(fixture.Owner.Controller.Scene.Words.Values).Text);
        if (fault == "late-packet")
        {
            var scoped = fixture.Owner.Controller.Document.Events.Where(item => item.Session == fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Session).ToArray();
            Assert.True(Assert.Single(scoped, item => item.Kind == SceneKind.FileWritten).Seq <
                Assert.Single(scoped, item => item.Payload.TryGetProperty("Packet", out _)).Seq);
        }
        if (fault == "wrong-supersedes")
        {
            var committed = Assert.Single(fixture.Owner.Controller.Document.Records, record => record.Event.Kind == SceneKind.FileWritten &&
                record.Event.Session == fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Session);
            Assert.Equal(ProjectionDisposition.Applied, committed.Metadata.Projection);
            Assert.Equal(fixture.Owner.BaselineControl!.Source.ArtifactId, committed.Event.Payload.GetProperty("SUPERSEDES").GetString());
        }
    }

    [Fact]
    public async Task AdmissionUsesVerifiedCanonicalPublicationEvenWhileTheUiDispatchIsQueued()
    {
        var queued = new System.Collections.Concurrent.ConcurrentQueue<Action>(); var hold = false;
        await using var fixture = await BaselineProposalTests.Case.Open(dispatch: action => { if (hold) queued.Enqueue(action); else action(); });
        Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        hold = true;
        Assert.True((await fixture.Owner.SendAsync(Words, TestContext.Current.CancellationToken)).Saved);
        Assert.Empty(fixture.Owner.Controller.Scene.Words);
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        Assert.Equal(FixedSourceGenerationState.AwaitingFixedSourceInspection, (await fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)).State);
        while (queued.TryDequeue(out var action)) action();
        Assert.Equal(Words, Assert.Single(fixture.Owner.Controller.Scene.Words.Values).Text);
    }

    [Theory]
    [InlineData(false, CodingRole.Importer)]
    [InlineData(true, CodingRole.Importer)]
    [InlineData(false, CodingRole.Control)]
    [InlineData(true, CodingRole.Control)]
    public async Task ChangedOriginalSnapshotFailsBeforeSendOrAfterExecutionWithoutAdoptingSource(bool duringExecution, CodingRole role)
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        Task Change(CancellationToken ct) => File.AppendAllTextAsync((role == CodingRole.Importer ? fixture.Owner.BaselineImporter : fixture.Owner.BaselineControl)!.Source.SnapshotPath, "changed", ct);
        if (duringExecution) fixer.BeforeReturn = Change; else await Change(TestContext.Current.CancellationToken);
        Assert.Equal(FixedSourceGenerationState.Unconfirmed, (await fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Equal(duringExecution ? 1 : 0, fixer.Attempts);
        Assert.Null(fixture.Owner.FixedImporter); Assert.Null(fixer.Error);
    }

    [Fact]
    public async Task ASecondActualComposerApprovalInvalidatesTheAdmittedHeadAndKeepsBothSentences()
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        fixer.BeforeReturn = async ct =>
        {
            await ProposeAnother(fixture, ct);
            Assert.True(await fixture.Owner.RefreshAsync(ct)); fixture.Owner.Controller.Select(Assert.Single(fixture.Owner.Controller.Scene.PendingProposals).Id);
            Assert.True((await fixture.Owner.SendAsync("second controlled exact sentence", ct)).Saved);
        };
        Assert.Equal(FixedSourceGenerationState.Unconfirmed, (await fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Null(fixer.Error); Assert.Equal(2, fixture.Owner.Controller.Scene.Words.Count); Assert.Null(fixture.Owner.FixedImporter);
        Assert.Equal("second controlled exact sentence", fixture.Owner.Controller.Scene.Rules[fixture.Owner.Controller.Scene.Heads["import.checkpoint"]].Text);
    }

    [Fact]
    public async Task AForeignCandidateApprovalCannotAdmitTheRetainedOriginalFixer()
    {
        await using var fixture = await BaselineProposalTests.Case.Open();
        Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        var retained = fixture.Owner.Controller.ComposerCandidate!.Id;
        await ProposeAnother(fixture, TestContext.Current.CancellationToken); Assert.True(await fixture.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        fixture.Owner.Controller.Select(fixture.Owner.Controller.Scene.PendingProposals.Single(item => item.Id != retained).Id);
        Assert.True((await fixture.Owner.SendAsync(Words, TestContext.Current.CancellationToken)).Saved);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(FixedSourceGenerationState.NotStarted, fixture.Owner.FixedSourceStatus.State); Assert.Null(fixture.Coding.FixerExecution);
    }

    [Theory]
    [InlineData(CodingRole.Control)]
    [InlineData(CodingRole.Importer)]
    public async Task ClosedBaselineContextsCannotAcquireNewPacketsBeforeFixerSend(CodingRole role)
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        using var client = new HttpClient { BaseAddress = fixture.Coding.Inputs.HostAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fixture.Coding.Inputs.Scopes[role].Secret);
        using var response = await client.PostAsJsonAsync("tools/read_decision", new { key = "import.checkpoint" }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode(); Assert.True(await fixture.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, fixer.Attempts); Assert.Equal(FixedSourceGenerationState.NotStarted, fixture.Owner.FixedSourceStatus.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PriorOriginalFixerActivityCannotBeReused(bool executionReported)
    {
        await using var fixture = await OpenApproved();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        if (executionReported)
        {
            fixture.Coding.FixerExecution = new(CodingExecutionState.Unconfirmed, false, false, false, false, false, false, false, false, true);
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        }
        else
        {
            await fixer.Native("read_source", false, TestContext.Current.CancellationToken);
            var task = fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken);
            Assert.Equal(FixedSourceGenerationState.Unconfirmed, (await task).State);
            Assert.Same(task, fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        }
        Assert.Equal(0, fixer.Attempts);
    }

    [Fact]
    public async Task PreCancelledFixerAdmissionRetainsOneUnrunOriginalTask()
    {
        await using var fixture = await OpenApproved(); using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId); fixture.Coding.Fixer = fixer.Run;
        var task = fixture.Owner.GenerateFixedSourceOnceAsync(cancellation.Token);
        var result = await task;
        Assert.Equal(FixedSourceGenerationState.Unconfirmed, result.State); Assert.Null(result.Fixer);
        Assert.Same(task, fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken)); Assert.Equal(0, fixer.Attempts);
    }

    [Fact]
    public async Task CancellationAndCloseRetainTheOriginalFixerWhileItsHttpDrainIsStillPending()
    {
        await using var fixture = await OpenApproved(); using var cancellation = new CancellationTokenSource();
        var fixer = new Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId) { Hold = true }; fixture.Coding.Fixer = fixer.Run;
        var task = fixture.Owner.GenerateFixedSourceOnceAsync(cancellation.Token); Task? close = null;
        try
        {
            await fixer.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            cancellation.Cancel(); close = fixture.Owner.DisposeAsync().AsTask();
            await fixture.Coding.Closing.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(close.IsCompleted); Assert.False(task.IsCompleted);
            Assert.Same(close, fixture.Owner.DisposeAsync().AsTask()); Assert.Same(task, fixture.Owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            fixer.Release.TrySetResult();
            await (close ?? fixture.Owner.DisposeAsync().AsTask()); await task;
        }
        Assert.True(fixer.DrainHttpConfirmed); Assert.Equal(1, fixer.Attempts); Assert.Equal(FixedSourceGenerationState.Closed, (await task).State);
        Assert.Null(fixture.Owner.FixedImporter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ControlledCanonicalApprovalMappingSupportsReusedOrNewRevisionIds(bool newId)
    {
        await using var fixture = await OpenApproved();
        var (accepted, candidate, records) = ApprovalRecords(fixture);
        var approvalIndex = Array.FindIndex(records, item => item.Event.Kind == SceneKind.InputAnswered);
        var payload = JsonNode.Parse(records[approvalIndex].Event.Payload.GetRawText())!.AsObject();
        if (newId) payload["Revision"]!["id"] = "controlled-new-approved-revision";
        records[approvalIndex] = records[approvalIndex] with { Event = records[approvalIndex].Event with { Payload = JsonSerializer.SerializeToElement(payload) } };
        // Pure controlled canonical input only: no extra authority is added to force this host branch.
        var approval = FixedSourceEvidence.RequireApproval(accepted, candidate, records, fixture.Owner.Workspace);
        Assert.Equal(Words, approval.Words); Assert.Equal(newId ? "controlled-new-approved-revision" : candidate.Event.Payload.GetProperty("Revision").GetProperty("id").GetString(), approval.Revision);
        Assert.DoesNotContain(Words, approval.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("candidate")]
    [InlineData("words")]
    [InlineData("capture")]
    [InlineData("raw")]
    [InlineData("reported")]
    [InlineData("key")]
    public async Task ControlledCanonicalApprovalDisagreementCannotBecomeAdmissionEvidence(string fault)
    {
        await using var fixture = await OpenApproved(); var (accepted, candidate, records) = ApprovalRecords(fixture);
        var index = Array.FindIndex(records, item => item.Event.Kind == SceneKind.InputAnswered);
        var payload = JsonNode.Parse(records[index].Event.Payload.GetRawText())!.AsObject();
        if (fault == "candidate") payload["Candidate"]!["id"] = "foreign";
        if (fault == "words") payload["Revision"]!["text"] = "different";
        if (fault == "key") payload["Decision"]!["key"] = "summary.format";
        if (fault == "capture") records = records.Where(item => !(item.Event.Kind == SceneKind.TurnEnded && item.Event.Payload.TryGetProperty("Interaction", out _))).ToArray();
        else records[index] = records[index] with { Event = records[index].Event with { Payload = JsonSerializer.SerializeToElement(payload), How = fault == "reported" ? Observed.Reported : Observed.Observed },
            Metadata = fault == "raw" ? records[index].Metadata with { Projection = ProjectionDisposition.RawOnly } : records[index].Metadata };
        Assert.ThrowsAny<Exception>(() => FixedSourceEvidence.RequireApproval(accepted, candidate, records, fixture.Owner.Workspace));
    }

    [Fact]
    public void StandingFixerTaskContainsNoUserSentenceRevisionCheckOrRecoveryAnswer()
    {
        var instructions = BaselineInstructions.Fixer("controlled-task-only");
        Assert.Contains("controlled-task-only", instructions); Assert.DoesNotContain(Words, instructions);
        Assert.DoesNotContain("Save the checkpoint before each row.", instructions); Assert.DoesNotContain("17", instructions); Assert.DoesNotContain("24", instructions);
        Assert.DoesNotContain("Save each row and its checkpoint together", instructions, StringComparison.OrdinalIgnoreCase);
        Assert.InRange(instructions.Length, 1, ContractLimits.MaxRevisionTextLength);
        Assert.Single(typeof(LiveWorkspaceSession).GetMethod(nameof(LiveWorkspaceSession.GenerateFixedSourceOnceAsync))!.GetParameters());
    }

    private static (RecordedEvent[] Accepted, RecordedEvent Candidate, RecordedEvent[] Records) ApprovalRecords(BaselineProposalTests.Case fixture)
    {
        var records = fixture.Owner.Ledger.CanonicalSnapshot.ToArray();
        var accepted = records.TakeWhile(item => !item.Event.Payload.TryGetProperty("Interaction", out _)).ToArray();
        var candidate = accepted.Single(item => item.Event.Kind == SceneKind.InputNeeded && item.Event.Session == fixture.Coding.Inputs.Scopes[CodingRole.Proposer].Session);
        return (accepted, candidate, records);
    }

    private static async Task ProposeAnother(BaselineProposalTests.Case fixture, CancellationToken ct)
    {
        using var client = new HttpClient { BaseAddress = fixture.Coding.Inputs.HostAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fixture.Coding.Inputs.Scopes[CodingRole.Proposer].Secret);
        using var response = await client.PostAsJsonAsync("tools/propose_revision", new { key = "import.checkpoint", text = "second controlled candidate",
            evidence = new[] { new { Check = fixture.Owner.BaselineRecovery!.Recovery.Measurement.Id } } }, SceneEventJson.Options, ct);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<BaselineProposalTests.Case> OpenApproved()
    {
        var fixture = await BaselineProposalTests.Case.Open();
        try
        {
            Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
            var controller = fixture.Owner.Controller;
            var eligibility = "can-compose=" + controller.CanCompose + "; feed=" + controller.FeedAvailable +
                "; following-live=" + controller.FollowingLive + "; candidate=" + (controller.ComposerCandidate is not null);
            var sent = await fixture.Owner.SendAsync(Words, TestContext.Current.CancellationToken);
            Assert.True(sent.Saved, "Composer precondition: " + eligibility + "; sanitized result=" + sent.Message);
            return fixture;
        }
        catch { await fixture.DisposeAsync(); throw; }
    }

    internal sealed class Fixer(BaselineProposalTests.ProposerCoding coding, string previous)
    {
        private readonly LiveCodingInputs inputs = coding.Inputs;
        internal int Writes { get; init; } = 1;
        internal string? Source { get; init; }
        internal int Attempts { get; private set; }
        internal string? ReturnedWords { get; private set; }
        internal string? Fault { get; init; }
        internal Exception? Error { get; private set; }
        internal Func<CancellationToken, Task>? BeforeReturn { get; set; }
        internal bool Hold { get; init; }
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool DrainHttpConfirmed { get; private set; }
        internal async Task<CodingExecutionFacts> Run(CancellationToken ct)
        {
            try { return await Execute(ct); } catch (Exception error) { Error = error; throw; }
        }
        private async Task<CodingExecutionFacts> Execute(CancellationToken ct)
        {
            Attempts++; Entered.TrySetResult();
            using var client = new HttpClient { BaseAddress = inputs.HostAddress };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inputs.Scopes[CodingRole.Fixer].Secret);
            if (Hold)
            {
                await Release.Task;
                using var response = await client.PostAsJsonAsync("tools/list_decisions", new { task = inputs.TaskId }, TestContext.Current.CancellationToken);
                DrainHttpConfirmed = response.IsSuccessStatusCode; ct.ThrowIfCancellationRequested();
            }
            async Task<JsonElement> Tool(string name, object args, bool native = true)
            {
                if (native) await Native(name, true, ct);
                using var response = await client.PostAsJsonAsync("tools/" + name, args, SceneEventJson.Options, ct);
                response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<JsonElement>(ct)).Clone();
            }
            if (Fault == "early-write") await Native("write_source", false, ct);
            if (Fault != "no-discovery") await Tool("list_decisions", new { task = inputs.TaskId });
            if (Fault == "late-packet") await Native("read_decision", true, ct);
            else if (Fault != "no-decision")
            {
                var packet = await Tool("read_decision", new { key = Fault == "foreign-packet" ? "summary.format" : "import.checkpoint" });
                ReturnedWords = packet.GetProperty("Includes")[0].GetProperty("Text").GetString();
            }
            if (Fault != "no-source") await Native("read_source", false, ct);
            if (Fault == "proposal") await Native("propose_revision", true, ct);
            if (Fault == "unknown-call") await Native("shell", false, ct);
            for (var index = 0; index < (Fault == "missing-write" ? 0 : Writes); index++)
            {
                if (Fault != "early-write") await Native("write_source", false, ct);
                var path = Path.Combine(inputs.ParentDirectory, "controlled-fixer-" + index + ".cs");
                var bytes = Encoding.UTF8.GetBytes(Source ?? "// inspected later, never executed in this stage " + index);
                await File.WriteAllBytesAsync(path, bytes, ct);
                var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)); var artifact = "controlled-fixer-artifact-" + index;
                await inputs.SourceSink(new(new(0, "controlled-fixer-source-" + index, DateTimeOffset.UtcNow, inputs.Workspace,
                    inputs.Scopes[Fault == "wrong-session" ? CodingRole.Control : CodingRole.Fixer].Session, HarnessId.Copilot, SceneKind.FileWritten, Observed.Observed,
                    JsonSerializer.SerializeToElement(new { Artifact = new { id = artifact, path = Fault == "wrong-path" ? "SummaryExport.cs" : "ImportBatch.cs", digest },
                        SUPERSEDES = previous })), path, digest, artifact), ct);
                previous = artifact;
                if (Fault == "changed-snapshot") await File.AppendAllTextAsync(path, "changed", ct);
            }
            if (Fault == "late-packet") await Tool("read_decision", new { key = "import.checkpoint" }, native: false);
            if (BeforeReturn is not null) await BeforeReturn(ct);
            if (Fault == "throw-after-write") throw new IOException("controlled lost original Fixer return");
            if (Fault != "missing-close")
            {
                await inputs.EventSink(CodingRole.Fixer, new(0, "controlled-fixed-close", DateTimeOffset.UtcNow, inputs.Workspace,
                inputs.Scopes[CodingRole.Fixer].Session, HarnessId.Copilot, SceneKind.SessionEnded, Observed.Observed,
                JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" })), ct);
                coding.Generation.ClosedRoles.Add(CodingRole.Fixer);
            }
            return new(CodingExecutionState.Closed, true, true, true, true, false, true, true, true, Fault == "unconfirmed");
        }
        internal async Task Native(string tool, bool mind, CancellationToken ct)
        {
            await inputs.EventSink(CodingRole.Fixer,
            new(0, "controlled-fixer-native:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, inputs.Workspace,
                inputs.Scopes[CodingRole.Fixer].Session, HarnessId.Copilot, SceneKind.ToolCalled, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Native = new { eventId = Guid.NewGuid(), nativeSessionId = "controlled-fixer",
                    kind = "tool.execution_start", toolName = tool, mcpServerName = mind ? "constellate-private-mind" : null, mcpToolName = mind ? tool : null } })), ct);
        }
    }
}
