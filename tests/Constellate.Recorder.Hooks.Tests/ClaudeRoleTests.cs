using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeRoleTests
{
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
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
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
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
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
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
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
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launchOptions.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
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
}
