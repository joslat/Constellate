using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeRoleTests(ITestOutputHelper diagnosticOutput)
{
    [Theory]
    [InlineData("evidence-first")]
    [InlineData("parallel-fixture-reads")]
    [InlineData("overlap-nonread")]
    [InlineData("overlap-evidence-first-return-evidence")]
    [InlineData("overlap-evidence-first-return-rule")]
    [InlineData("overlap-rule-first-return-evidence")]
    [InlineData("overlap-rule-first-return-rule")]
    [InlineData("proposal-before-returns")]
    [InlineData("proposal-before-rule-return")]
    [InlineData("proposal-before-evidence-return")]
    [InlineData("wrong-check")]
    [InlineData("wrong-artifact")]
    [InlineData("wrong-evidence")]
    [InlineData("wrong-support")]
    [InlineData("wrong-rule")]
    public async Task ProposerIndependentReadsRequireExactSuccessfulInputsBeforeProposal(string sequence)
    {
        // These are synthetic observer frames; rejecting one says nothing about an already-issued Host call.
        var sink = new ClaudeCaptureTests.RecordingSink();
        var launchOptions = ClaudeCaptureTests.LaunchOptions("coding");
        var bytes = Encoding.UTF8.GetBytes("// Controlled failed source, never executed.\r\n");
        var input = Path.Combine(launchOptions.PrivateParent, "failed-input.cs"); await File.WriteAllBytesAsync(input, bytes);
        var source = new ClaudeSourceInput(input, ClaudeSourceCapture.Digest(bytes), "artifact:failed");
        var evidence = new Evidence(new("check:failed", false, 17, "before", 23, [17], DateTimeOffset.UnixEpoch),
            new(source.ArtifactId, "ImportBatch.cs", source.Digest));
        var options = new ClaudeCodingOptions(launchOptions, ClaudeCodingRole.Proposer, "qualification", "Inspect the rule and exact failed check.",
            Encoding.UTF8.GetBytes("Synthetic ABI signatures only."), sink.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
        { ExpectedRevision = ClaudeCaptureTests.Rule, ExpectedEvidence = evidence, FailedImporter = source };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var journalEvidence = new DirectRoleJournalEvidence();
        CliEventRecorder? recorder = null;
        try
        {
            recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, options.EventTimeout, observeJournalValidation: journalEvidence.Observe);
            var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
            var Feed = CreateAuthoredFeed("authored-proposer-independent-reads", sequence, launch, protocol, recorder, journalEvidence);
            Task RuleStart() => Feed(ClaudeCaptureTests.Use("rule", "mcp__constellate__read_decision", new { key = "import.checkpoint" }));
            Task EvidenceStart(string check) => Feed(ClaudeCaptureTests.Use("evidence", "mcp__constellate__read_evidence", new { check }));
            Task RuleReturn(Revision rule) => Feed(ClaudeCaptureTests.Return("rule", new Packet("packet:proposer", [rule])));
            Task EvidenceReturn(Evidence returned) => Feed(ClaudeCaptureTests.Return("evidence", returned));
            Task Propose(string check) => Feed(ClaudeCaptureTests.Use("proposal", "mcp__constellate__propose_revision",
                new { key = "import.checkpoint", text = "Controlled proposal, never human approval.", evidence = new[] { new { Check = check } } }));
            await Feed(new { type = "system", subtype = "init", session_id = "native:independent-reads",
                tools = options.MindTools.Select(tool => "mcp__constellate__" + tool).Append("Read"),
                plugins = Array.Empty<object>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            await Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" }));
            if (sequence != "parallel-fixture-reads") await Feed(ClaudeCaptureTests.Return("api", "Synthetic ABI"));
            await Feed(ClaudeCaptureTests.Use("source", "Read", new { file_path = "ImportBatch.cs" })); await Feed(ClaudeCaptureTests.Return("source", "Controlled source"));
            if (sequence == "parallel-fixture-reads") await Feed(ClaudeCaptureTests.Return("api", "Synthetic ABI")); // Distinct reads return in reverse order.
            var success = sequence is "evidence-first" or "parallel-fixture-reads" || sequence.StartsWith("overlap-", StringComparison.Ordinal) && sequence != "overlap-nonread";
            if (sequence == "overlap-nonread")
            {
                await RuleStart();
                await Assert.ThrowsAsync<InvalidDataException>(() => Feed(ClaudeCaptureTests.Use("other-rule", "mcp__constellate__read_decision", new { key = "import.checkpoint" })));
            }
            else if (sequence == "wrong-check") await Assert.ThrowsAsync<InvalidDataException>(() => EvidenceStart("check:foreign"));
            else if (sequence is "wrong-artifact" or "wrong-evidence")
            {
                await EvidenceStart(evidence.Check.Id);
                var changed = sequence == "wrong-artifact" ? evidence with { Artifact = evidence.Artifact with { Id = "artifact:foreign" } }
                    : evidence with { Check = evidence.Check with { RowCount = 22 } };
                await Assert.ThrowsAsync<InvalidDataException>(() => EvidenceReturn(changed));
            }
            else if (sequence == "wrong-rule")
            {
                await EvidenceStart(evidence.Check.Id); await EvidenceReturn(evidence); await RuleStart();
                await Assert.ThrowsAsync<InvalidDataException>(() => RuleReturn(ClaudeCaptureTests.Rule with { Id = "foreign-rule" }));
            }
            else if (sequence.StartsWith("proposal-before-", StringComparison.Ordinal))
            {
                await EvidenceStart(evidence.Check.Id); await RuleStart();
                if (sequence == "proposal-before-rule-return") await EvidenceReturn(evidence);
                if (sequence == "proposal-before-evidence-return") await RuleReturn(ClaudeCaptureTests.Rule);
                await Assert.ThrowsAsync<InvalidDataException>(() => Propose(evidence.Check.Id));
                Assert.Equal(sequence == "proposal-before-evidence-return" ? 1 : 0, protocol.MindReads);
            }
            else
            {
                if (sequence.StartsWith("overlap-", StringComparison.Ordinal))
                {
                    if (sequence.StartsWith("overlap-rule-first-", StringComparison.Ordinal)) { await RuleStart(); await EvidenceStart(evidence.Check.Id); }
                    else { await EvidenceStart(evidence.Check.Id); await RuleStart(); }
                    if (sequence.EndsWith("-evidence", StringComparison.Ordinal)) { await EvidenceReturn(evidence); await RuleReturn(ClaudeCaptureTests.Rule); }
                    else { await RuleReturn(ClaudeCaptureTests.Rule); await EvidenceReturn(evidence); }
                }
                else { await EvidenceStart(evidence.Check.Id); await EvidenceReturn(evidence); await RuleStart(); await RuleReturn(ClaudeCaptureTests.Rule); }
                if (sequence == "wrong-support") await Assert.ThrowsAsync<InvalidDataException>(() => Propose("check:foreign"));
                else
                {
                    await Propose(evidence.Check.Id);
                    await Feed(ClaudeCaptureTests.Return("proposal", ClaudeCaptureTests.Rule with { Id = "candidate:new", Text = "Controlled proposal, never human approval.", IsHead = false }));
                    await Feed(new { type = "result", subtype = "success", is_error = false });
                    Assert.True(protocol.Complete); Assert.Equal(1, protocol.MindReads);
                }
            }
            Assert.Equal(!success, protocol.Failed); Assert.Equal(success, protocol.Complete); Assert.Null(protocol.Write);
            Assert.DoesNotContain(sink.Events, item => item.Metadata.Projection == ProjectionDisposition.Applied);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(input));
            Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs")));
            Assert.Equal(ClaudeSourceCapture.Digest(bytes), source.Digest);
            Assert.Throws<InvalidDataException>(() => protocol.RequireCanonical([], sink.Events)); // Native frames alone grant no canonical candidate authority.
        }
        finally
        {
            await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-proposer-independent-reads", sequence, launch.Directory);
        }
    }
    [Fact]
    public async Task ControlledEvidenceFirstProposerUsesRealHostOwnedBridgeAndCanonicalCandidate()
    {
        // Native frames and the failed measurement are controlled data; Host, Relate, observer and bridge are real.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80)); var ct = timeout.Token;
        var bytes = Encoding.UTF8.GetBytes("// Controlled failed importer; no generated code executes.\r\n");
        var digest = ClaudeSourceCapture.Digest(bytes); const string artifact = "artifact:controlled-failed";
        var setup = new Evidence(new("check:controlled-failed", false, 17, "before", 23, [17], DateTimeOffset.UtcNow),
            new(artifact, "ImportBatch.cs", digest));
        await using var fixture = await StandardCliRunTests.RealFixture.StartAsync(StandardCliHarness.ClaudeCode, ct,
            decisionKey: "import.checkpoint", coding: true, hostSetupRule: "Controlled importer assumption, never human approval.", hostSetupEvidence: setup);
        var evidence = await fixture.Store.ReadEvidenceAsync(setup.Check.Id, ct);
        Assert.Equal(JsonSerializer.Serialize(setup, SceneEventJson.Options), JsonSerializer.Serialize(evidence, SceneEventJson.Options));
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var launchOptions = ClaudeCaptureTests.LaunchOptions("proposer-evidence-first", fixture.Binding, productionBridge: true);
        var input = Path.Combine(launchOptions.PrivateParent, "failed-input.cs"); await File.WriteAllBytesAsync(input, bytes, ct);
        var source = new ClaudeSourceInput(input, digest, artifact);
        var diagnostics = new CodingCaptureDiagnostics("role.evidence-first-proposer");
        var options = new ClaudeCodingOptions(launchOptions,
            ClaudeCodingRole.Proposer, "qualification", "Inspect the rule, source and exact failed check before proposing.",
            Encoding.UTF8.GetBytes("Controlled ABI signatures only."), diagnostics.Wrap(fixture.RecordCodingAsync),
            async token => (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items)
        { ExpectedRevision = fixture.Rule, ExpectedEvidence = evidence, FailedImporter = source, ObserveJournalValidation = diagnostics.ObserveJournalValidation, ObserveBoundedCleanup = diagnostics.ObserveBoundedCleanup };
        await using var run = new ClaudeCodingRun(options);
        var original = run.ExecuteAsync(ct); Assert.Same(original, run.ExecuteAsync(ct));
        var result = await original.WaitAsync(TimeSpan.FromSeconds(65));
        diagnostics.Report(diagnosticOutput, result, run.PrivateDirectory);
        Assert.Equal(ClaudeCodingState.Closed, result.Facts.State); Assert.True(result.Facts.RecordingConfirmed);
        Assert.True(result.Facts.ChildClosed); Assert.True(result.Facts.PipesDrained);
        Assert.True(result.Facts.Bridge is { IdentityMatched: true, ExitObserved: true, DisposalAcknowledged: true, OwnedClosed: true });
        Assert.Equal(1, result.Facts.MindReads); Assert.Equal(0, result.Facts.FileWrites); Assert.False(result.Facts.SourceCaptured); Assert.Null(result.Source);
        var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        Assert.Equal(before.Select(item => item.Receipt), after.Take(before.Count).Select(item => item.Receipt));
        var added = after.Skip(before.Count).ToArray();
        var evidenceCall = Assert.Single(added, item => item.Event.Kind == SceneKind.ToolCalled && item.Event.Payload.TryGetProperty("Cli", out var cli) &&
            cli.GetProperty("toolName").GetString() == "mcp__constellate__read_evidence");
        var ruleCall = Assert.Single(added, item => item.Event.Kind == SceneKind.ToolCalled && item.Event.Payload.TryGetProperty("Cli", out var cli) &&
            cli.GetProperty("toolName").GetString() == "mcp__constellate__read_decision");
        Assert.True(evidenceCall.Event.Seq < ruleCall.Event.Seq);
        var delivered = Assert.Single(added, item => item.Event.Kind == SceneKind.ToolReturned && item.Event.Payload.TryGetProperty("tool", out _));
        Assert.Equal(fixture.Rule.Id, delivered.Event.Payload.GetProperty("Revision").GetProperty("id").GetString());
        var candidate = Assert.Single(added, item => item.Event.Kind == SceneKind.InputNeeded);
        Assert.Equal(ProjectionDisposition.Applied, candidate.Metadata.Projection); Assert.True(delivered.Event.Seq < candidate.Event.Seq);
        Assert.Equal(SyntheticCliProgram.EvidenceFirstProposal, candidate.Event.Payload.GetProperty("Revision").GetProperty("text").GetString());
        Assert.Equal(fixture.Binding.Session, candidate.Event.Payload.GetProperty("PROPOSED_BY").GetString());
        Assert.Equal(evidence.Check.Id, Assert.Single(candidate.Event.Payload.GetProperty("SUPPORTED_BY").EnumerateArray()).GetString());
        Assert.Equal(fixture.Rule.Id, Assert.Single(await fixture.Store.ListDecisionsAsync("qualification", ct)).Head.Id);
        Assert.DoesNotContain(added, item => item.Event.Kind == SceneKind.FileWritten || item.Event.Payload.TryGetProperty("Interaction", out _));
        var started = Assert.Single(added, item => item.Event.Kind == SceneKind.SessionStarted);
        var ended = Assert.Single(added, item => item.Event.Kind == SceneKind.SessionEnded);
        Assert.True(started.Event.Seq < candidate.Event.Seq); Assert.True(candidate.Event.Seq < ended.Event.Seq);
        Assert.Equal("owned-cli-exit", ended.Event.Payload.GetProperty("origin").GetString()); Assert.Equal(result.Facts.CliExitObservedAt, ended.Event.At);
        await run.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(); });
    }
    [Theory]
    [InlineData(ClaudeCodingRole.Control)]
    [InlineData(ClaudeCodingRole.Proposer)]
    [InlineData(ClaudeCodingRole.Fixer)]
    public async Task FixedRolesCompleteOnlyTheirReadWriteOrEvidenceBackedProposal(ClaudeCodingRole role)
    {
        var sink = new ClaudeCaptureTests.RecordingSink();
        var launchOptions = ClaudeCaptureTests.LaunchOptions("coding", key: role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint");
        var baseline = Encoding.UTF8.GetBytes("// Sealed synthetic failed importer.\r\nclass Before {}\r\n");
        var input = Path.Combine(launchOptions.PrivateParent, "failed-input.cs"); await File.WriteAllBytesAsync(input, baseline);
        var source = new ClaudeSourceInput(input, ClaudeSourceCapture.Digest(baseline), "artifact:failed");
        var rule = role == ClaudeCodingRole.Fixer ? ClaudeCaptureTests.Rule with { Id = "approved-r2", Text = "Human's exact approved words.", Basis = "user-stated", State = "approved" } : ClaudeCaptureTests.Rule;
        var evidence = new Evidence(new("check:failed", false, 17, "after", 23, [17], DateTimeOffset.UtcNow), new("artifact:failed", "ImportBatch.cs", ClaudeSourceCapture.Digest(baseline)));
        var options = new ClaudeCodingOptions(launchOptions, role, "qualification", role == ClaudeCodingRole.Fixer ? "" : "Use only the trusted ABI and the relevant Mind results.",
            Encoding.UTF8.GetBytes("Fixture ABI signatures only."), sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
        { ExpectedRevision = rule, FailedImporter = role == ClaudeCodingRole.Control ? null : source, ExpectedEvidence = role == ClaudeCodingRole.Proposer ? evidence : null };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var journalEvidence = new DirectRoleJournalEvidence();
        CliEventRecorder? recorder = null;
        try
        {
            recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, options.EventTimeout, observeJournalValidation: journalEvidence.Observe);
            var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
            var Feed = CreateAuthoredFeed("authored-fixed-role", role.ToString(), launch, protocol, recorder, journalEvidence);
            await Feed(new { type = "system", subtype = "init", session_id = "native:role", tools = options.MindTools.Select(tool => "mcp__constellate__" + tool).Concat(options.Target is null ? ["Read"] : new[] { "Read", "Write" }),
                plugins = Array.Empty<object>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            await Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" })); await Feed(ClaudeCaptureTests.Return("api", "ABI"));
            if (role != ClaudeCodingRole.Control)
            { await Feed(ClaudeCaptureTests.Use("source", "Read", new { file_path = "ImportBatch.cs" })); await Feed(ClaudeCaptureTests.Return("source", "Sealed source")); }
            if (role == ClaudeCodingRole.Fixer)
            { await Feed(ClaudeCaptureTests.Use("list", "mcp__constellate__list_decisions", new { task = "qualification" })); await Feed(ClaudeCaptureTests.Return("list", new[] { new { Key = "import.checkpoint" } })); }
            await Feed(ClaudeCaptureTests.Use("read", "mcp__constellate__read_decision", new { key = options.DecisionKey }));
            await Feed(ClaudeCaptureTests.Return("read", new Packet("packet:role", [rule])));
            if (role == ClaudeCodingRole.Proposer)
            {
                await Feed(ClaudeCaptureTests.Use("evidence", "mcp__constellate__read_evidence", new { check = evidence.Check.Id })); await Feed(ClaudeCaptureTests.Return("evidence", evidence));
                const string proposal = "Synthetic proposal, never human approval.";
                await Feed(ClaudeCaptureTests.Use("proposal", "mcp__constellate__propose_revision", new { key = options.DecisionKey, text = proposal, evidence = new[] { new { Check = evidence.Check.Id } } }));
                await Feed(ClaudeCaptureTests.Return("proposal", rule with { Id = "candidate:new", Text = proposal, IsHead = false }));
                Assert.Null(protocol.Write); Assert.DoesNotContain("Edit(./ImportBatch.cs)", launch.StartInfo().ArgumentList);
            }
            else
            {
                await Feed(ClaudeCaptureTests.Use("write", "Write", new { file_path = options.Target, content = "// Synthetic full file\r\n" }));
                Assert.Null(protocol.Write); // A complete native input still is not execution proof.
                await Feed(ClaudeCaptureTests.Return("write", "Write completed"));
                Assert.Equal(options.Target, Path.GetFileName(protocol.Write!.Path));
            }
            await Feed(new { type = "result", subtype = "success", is_error = false }); Assert.True(protocol.Complete);
            Assert.False(options.Prompt.Contains(rule.Text, StringComparison.Ordinal));
            Assert.False(options.Prompt.Contains(rule.Id, StringComparison.Ordinal));
            Assert.DoesNotContain(sink.Events, item => item.Metadata.Projection == ProjectionDisposition.Applied); // Native frames confer no authority.
        }
        finally
        {
            await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-fixed-role", role.ToString(), launch.Directory);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InitialAssumptionNeedsDefiniteAbsenceAndThenARealRead(bool definitelyAbsent)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var launchOptions = ClaudeCaptureTests.LaunchOptions("coding");
        const string assumption = "Synthetic initial assumption.";
        var options = new ClaudeCodingOptions(launchOptions, ClaudeCodingRole.Importer, "qualification", "Discover task rules.", Encoding.UTF8.GetBytes("ABI only."),
            sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray())) { InitialAssumption = assumption };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var journalEvidence = new DirectRoleJournalEvidence();
        CliEventRecorder? recorder = null;
        try
        {
            recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, options.EventTimeout, observeJournalValidation: journalEvidence.Observe);
            var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
            var Feed = CreateAuthoredFeed("authored-initial-assumption", definitelyAbsent ? "definitely-absent" : "reported-present", launch, protocol, recorder, journalEvidence);
            await Feed(ClaudeCaptureTests.Init());
            await Feed(ClaudeCaptureTests.Use("list", "mcp__constellate__list_decisions", new { task = "qualification" }));
            await Feed(ClaudeCaptureTests.Return("list", definitelyAbsent ? Array.Empty<object>() : new object[] { new { Key = "import.checkpoint" } }));
            var use = ClaudeCaptureTests.Use("assumption", "mcp__constellate__propose_revision", new { key = "import.checkpoint", text = assumption, evidence = Array.Empty<object>() });
            if (!definitelyAbsent) { await Assert.ThrowsAsync<InvalidDataException>(() => Feed(use)); return; }
            await Feed(use); await Feed(ClaudeCaptureTests.Return("assumption", ClaudeCaptureTests.Rule with { Text = assumption }));
            Assert.Equal(0, protocol.MindReads); Assert.False(protocol.Complete);
            await Feed(ClaudeCaptureTests.Use("read", "mcp__constellate__read_decision", new { key = "import.checkpoint" }));
            await Feed(ClaudeCaptureTests.Return("read", new Packet("packet:new", [ClaudeCaptureTests.Rule with { Text = assumption }])));
            Assert.Equal(1, protocol.MindReads); Assert.False(protocol.Complete); // Still requires ABI and completed native Write.
        }
        finally
        {
            await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-initial-assumption", definitelyAbsent ? "definitely-absent" : "reported-present", launch.Directory);
        }
    }

    [Theory]
    [InlineData(ClaudeCodingRole.Importer)]
    [InlineData(ClaudeCodingRole.Control)]
    public async Task InitialHeadAcknowledgementCannotAuthorizeWriteWithoutSuccessfulReadback(ClaudeCodingRole role)
    {
        var sink = new ClaudeCaptureTests.RecordingSink();
        var key = role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint";
        var launchOptions = ClaudeCaptureTests.LaunchOptions("coding", key: key);
        const string assumption = "Synthetic initial assumption requiring readback.";
        var options = new ClaudeCodingOptions(launchOptions, role, "qualification", "Discover the relevant rule.",
            Encoding.UTF8.GetBytes("Synthetic ABI signatures only."), sink.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray())) { InitialAssumption = assumption };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var journalEvidence = new DirectRoleJournalEvidence();
        CliEventRecorder? recorder = null;
        try
        {
            recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, options.EventTimeout, observeJournalValidation: journalEvidence.Observe);
            var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
            var Feed = CreateAuthoredFeed("authored-initial-head-readback", role.ToString(), launch, protocol, recorder, journalEvidence);
            await Feed(new { type = "system", subtype = "init", session_id = "native:missing-initial-readback", tools = options.MindTools.Select(tool => "mcp__constellate__" + tool).Concat(new[] { "Read", "Write" }),
                plugins = Array.Empty<object>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            if (role == ClaudeCodingRole.Importer)
            { await Feed(ClaudeCaptureTests.Use("list", "mcp__constellate__list_decisions", new { task = "qualification" })); await Feed(ClaudeCaptureTests.Return("list", Array.Empty<object>())); }
            await Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" }));
            await Feed(ClaudeCaptureTests.Return("api", "Synthetic ABI read confirmed."));
            await Feed(ClaudeCaptureTests.Use("missing", "mcp__constellate__read_decision", new { key }));
            await Feed(ClaudeCaptureTests.Return("missing", new { error = "not_found" }, true));
            await Feed(ClaudeCaptureTests.Use("initial", "mcp__constellate__propose_revision", new { key, text = assumption, evidence = Array.Empty<object>() }));
            await Feed(ClaudeCaptureTests.Return("initial", ClaudeCaptureTests.Rule with { Text = assumption, IsHead = true }));
            Assert.False(protocol.Failed); Assert.Equal(0, protocol.MindReads); Assert.Null(protocol.Write);

            await Assert.ThrowsAsync<InvalidDataException>(() => Feed(ClaudeCaptureTests.Use("write", "Write",
                new { file_path = options.Target, content = "Synthetic attempted source, never captured." })));

            Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Equal(0, protocol.MindReads); Assert.Null(protocol.Write);
            Assert.False(File.Exists(Path.Combine(launch.WorkspaceDirectory, options.Target!)));
            Assert.DoesNotContain(sink.Events, item => item.Metadata.Projection == ProjectionDisposition.Applied &&
                (item.Event.Kind == SceneKind.FileWritten || item.Event.Payload.TryGetProperty("Packet", out _)));
            Assert.Throws<InvalidDataException>(() => protocol.RequireCanonical([], sink.Events));
        }
        finally
        {
            await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-initial-head-readback", role.ToString(), launch.Directory);
        }
    }

    [Theory]
    [InlineData(ClaudeCodingRole.Importer, "not-head")]
    [InlineData(ClaudeCodingRole.Control, "not-head")]
    [InlineData(ClaudeCodingRole.Importer, "changed-read")]
    [InlineData(ClaudeCodingRole.Control, "changed-read")]
    [InlineData(ClaudeCodingRole.Importer, "changed-read-same-id-text")]
    [InlineData(ClaudeCodingRole.Control, "changed-read-same-id-text")]
    [InlineData(ClaudeCodingRole.Importer, "overlap-propose-first")]
    [InlineData(ClaudeCodingRole.Control, "overlap-propose-first")]
    [InlineData(ClaudeCodingRole.Importer, "overlap-read-first")]
    [InlineData(ClaudeCodingRole.Control, "overlap-read-first")]
    public async Task InitialAbsenceRequiresAnAcknowledgedExactHeadAndNoOverlappingRead(ClaudeCodingRole role, string mutation)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var key = role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint";
        var launchOptions = ClaudeCaptureTests.LaunchOptions("coding", key: key); const string assumption = "Synthetic initial assumption.";
        var options = new ClaudeCodingOptions(launchOptions, role, "qualification", "Discover rules.", Encoding.UTF8.GetBytes("ABI."), sink.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray())) { InitialAssumption = assumption };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var journalEvidence = new DirectRoleJournalEvidence();
        CliEventRecorder? recorder = null;
        try
        {
            recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, options.EventTimeout, observeJournalValidation: journalEvidence.Observe);
            var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
            var Feed = CreateAuthoredFeed("authored-initial-absence", role + ":" + mutation, launch, protocol, recorder, journalEvidence);
            await Feed(new { type = "system", subtype = "init", session_id = "native:initial", tools = options.MindTools.Select(tool => "mcp__constellate__" + tool).Concat(new[] { "Read", "Write" }),
                plugins = Array.Empty<object>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
            if (role == ClaudeCodingRole.Importer)
            { await Feed(ClaudeCaptureTests.Use("list", "mcp__constellate__list_decisions", new { task = "qualification" })); await Feed(ClaudeCaptureTests.Return("list", Array.Empty<object>())); }
            else
            { await Feed(ClaudeCaptureTests.Use("absent", "mcp__constellate__read_decision", new { key })); await Feed(ClaudeCaptureTests.Return("absent", new { error = "not_found" }, true)); }
            var acknowledged = ClaudeCaptureTests.Rule with { Text = assumption, IsHead = mutation != "not-head" };
            var propose = ClaudeCaptureTests.Use("initial", "mcp__constellate__propose_revision", new { key, text = assumption, evidence = Array.Empty<object>() });
            var read = ClaudeCaptureTests.Use("read", "mcp__constellate__read_decision", new { key });
            if (mutation.StartsWith("overlap-", StringComparison.Ordinal))
            {
                var readFirst = mutation == "overlap-read-first";
                await Feed(readFirst ? read : propose);
                // The transcript returns a same-ID/changed-text packet BEFORE the initial ACK. Reject the second
                // overlapping start before this unchecked result can become an admitted packet in either direction.
                var rest = new[] { readFirst ? propose : read, ClaudeCaptureTests.Return("read", new Packet("packet:overlap", [acknowledged with { Text = "same ID, changed literal words" }])), ClaudeCaptureTests.Return("initial", acknowledged) };
                await Assert.ThrowsAsync<InvalidDataException>(async () => { foreach (var item in rest) await Feed(item); });
            }
            else
            {
                await Feed(propose);
                if (mutation == "not-head") await Assert.ThrowsAsync<InvalidDataException>(() => Feed(ClaudeCaptureTests.Return("initial", acknowledged)));
                else
                {
                    await Feed(ClaudeCaptureTests.Return("initial", acknowledged)); await Feed(read);
                    var changed = mutation == "changed-read-same-id-text" ? acknowledged with { Text = "same ID, changed literal words" } : acknowledged with { Id = "different-current-head" };
                    await Assert.ThrowsAsync<InvalidDataException>(() => Feed(ClaudeCaptureTests.Return("read", new Packet("packet:changed", [changed]))));
                }
            }
            Assert.True(protocol.Failed); Assert.Equal(0, protocol.MindReads); Assert.Null(protocol.Write);
        }
        finally
        {
            await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-initial-absence", role + ":" + mutation, launch.Directory);
        }
    }

    // Called once per direct fixture, with labels supplied only by these authored test cases.
    private Func<object, Task> CreateAuthoredFeed(string fixture, string sequence, StandardCliLaunch launch,
        ClaudeCodingProtocol protocol, CliEventRecorder recorder, DirectRoleJournalEvidence journalEvidence)
    {
        long ordinal = 0; var firstFailureReported = false;
        return async value =>
        {
            try { await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow); }
            catch
            {
                if (!firstFailureReported)
                {
                    firstFailureReported = true;
                    try
                    {
                        journalEvidence.CaptureFirstFailure();
                        diagnosticOutput.WriteLine(JsonSerializer.Serialize(new
                        {
                            Fixture = fixture, Stage = "first-frame-rejection", Sequence = sequence,
                            Ordinal = ordinal, PrivateRunPathSHA256 = CliEventRecorder.Hash(launch.Directory),
                            recorder.FrameCount, recorder.Unavailable, recorder.ReceiptsConfirmed,
                            RecorderFailure = recorder.LastFailure ?? "not reported", ProtocolFailed = protocol.Failed,
                            FirstFailureValidationCaptured = journalEvidence.FirstFailureCaptured,
                            FirstFailureValidationReported = journalEvidence.FirstFailureSnapshot is not null,
                            FirstFailureValidation = journalEvidence.FirstFailureSnapshot,
                            JournalValidationScope = JournalObservationScope, CapturedUtc = DateTimeOffset.UtcNow
                        }));
                    }
                    catch { /* Diagnostics cannot replace the original protocol/recorder exception. */ }
                }
                throw;
            }
        };
    }

    [Fact]
    public async Task ConstructorFailureAndThrowingJournalOutputPreserveTheOriginalExceptionWithoutClaimingDisposal()
    {
        var missing = Path.Combine(ClaudeCaptureTests.PrivateRoot(), "not-created");
        var sink = new ClaudeCaptureTests.RecordingSink(); var journalEvidence = new DirectRoleJournalEvidence();
        var throwingOutput = new ThrowingJournalOutput(); CliEventRecorder? recorder = null; Exception? original = null;
        var escaped = await Record.ExceptionAsync(async () =>
        {
            try
            {
                try
                {
                    recorder = new CliEventRecorder(missing, "authored-constructor-fault", StandardCliProtocolTests.Binding(), sink.Record,
                        TimeSpan.FromSeconds(1), observeJournalValidation: journalEvidence.Observe);
                }
                catch (Exception error) { original = error; throw; }
            }
            finally
            {
                await DisposeRecorderAndReportAsync(recorder, journalEvidence, "authored-constructor-fault", "throwing-output", missing, throwingOutput);
            }
        });
        Assert.NotNull(original); Assert.Same(original, escaped); Assert.IsType<InvalidDataException>(escaped); Assert.Null(recorder);
        Assert.Empty(sink.Events); Assert.False(Directory.Exists(Path.Combine(missing, "cli-recording")));
        Assert.NotNull(throwingOutput.AttemptedLine);
        using var report = JsonDocument.Parse(throwingOutput.AttemptedLine);
        var facts = report.RootElement;
        Assert.Equal("recorder-construction-faulted", facts.GetProperty("Stage").GetString());
        Assert.False(facts.GetProperty("RecorderConstructed").GetBoolean());
        Assert.Equal("not-started", facts.GetProperty("OriginalRecorderDisposalOutcome").GetString());
        Assert.Equal("not-reported", facts.GetProperty("OriginalReceiptPublicationOutcome").GetString());
        Assert.False(facts.GetProperty("FirstFailureValidationCaptured").GetBoolean());
        Assert.False(facts.GetProperty("LatestCompletedValidationReported").GetBoolean());
        Assert.DoesNotContain(missing, throwingOutput.AttemptedLine, StringComparison.Ordinal);
    }

    private const string JournalObservationScope = "latest completed-or-failed whole validation only; cumulative inclusive nested timing is non-additive; partial coverage may predate the in-flight publication";
    private sealed class DirectRoleJournalEvidence
    {
        private CliJournalValidationObservation? latestCompleted;
        internal bool FirstFailureCaptured { get; private set; }
        internal CliJournalValidationObservation? FirstFailureSnapshot { get; private set; }
        internal CliJournalValidationObservation? LatestCompleted => Volatile.Read(ref latestCompleted);
        internal void Observe(CliJournalValidationObservation value) => Volatile.Write(ref latestCompleted, value);
        internal void CaptureFirstFailure()
        {
            if (FirstFailureCaptured) return;
            FirstFailureSnapshot = LatestCompleted; FirstFailureCaptured = true;
        }
    }
    private async Task DisposeRecorderAndReportAsync(CliEventRecorder? recorder, DirectRoleJournalEvidence journalEvidence,
        string fixture, string sequence, string directory, ITestOutputHelper? destination = null)
    {
        if (recorder is null)
        {
            Report("recorder-construction-faulted", "not-started"); return;
        }
        try { await recorder.DisposeAsync(); } // The same sole original cleanup operation as the former await-using.
        catch
        {
            Report("original-recorder-disposal-faulted", "faulted"); throw;
        }
        Report("original-recorder-disposal-returned", "returned");
        void Report(string stage, string outcome)
        {
            try
            {
                var latest = journalEvidence.LatestCompleted; // Read after the original disposal returned or faulted.
                (destination ?? diagnosticOutput).WriteLine(JsonSerializer.Serialize(new
                {
                    Fixture = fixture, Stage = stage, Sequence = sequence, PrivateRunPathSHA256 = CliEventRecorder.Hash(directory),
                    RecorderConstructed = recorder is not null, OriginalRecorderDisposalOutcome = outcome,
                    OriginalReceiptPublicationOutcome = "not-reported", // Successful disposal joins originals; it does not attest their success.
                    FirstFailureValidationCaptured = journalEvidence.FirstFailureCaptured,
                    FirstFailureValidationReported = journalEvidence.FirstFailureSnapshot is not null,
                    FirstFailureValidation = journalEvidence.FirstFailureSnapshot,
                    LatestCompletedValidationReported = latest is not null, LatestCompletedValidation = latest,
                    JournalValidationScope = JournalObservationScope, CapturedUtc = DateTimeOffset.UtcNow
                }));
            }
            catch { /* Reporting cannot replace construction, body or original disposal exceptions. */ }
        }
    }
    private sealed class ThrowingJournalOutput : ITestOutputHelper
    {
        internal string? AttemptedLine { get; private set; }
        public void WriteLine(string message)
        {
            AttemptedLine = message; throw new InvalidOperationException("controlled-journal-output-failure");
        }
        public void WriteLine(string format, params object[] args) => WriteLine(format);
    }
}
