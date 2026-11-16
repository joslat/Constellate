using Constellate.Contracts;
using GitHub.Copilot;
using System.Text;
using System.Text.Json;
using Xunit;

#pragma warning disable GHCP001 // Pinned SDK actor attribution is experimental; absence never grants a child actor authority.

namespace Constellate.Recorder.Ahp.Tests;

public sealed class CodingSourceWorkspaceTests
{
    [Theory]
    [InlineData(CodingRole.Importer, CodingSourceFile.ImportBatch, true)]
    [InlineData(CodingRole.Importer, CodingSourceFile.SummaryExport, false)]
    [InlineData(CodingRole.Control, CodingSourceFile.SummaryExport, true)]
    [InlineData(CodingRole.Control, CodingSourceFile.ImportBatch, false)]
    [InlineData(CodingRole.Proposer, CodingSourceFile.ImportBatch, false)]
    [InlineData(CodingRole.Proposer, CodingSourceFile.SummaryExport, false)]
    [InlineData(CodingRole.Fixer, CodingSourceFile.ImportBatch, true)]
    [InlineData(CodingRole.Fixer, CodingSourceFile.SummaryExport, false)]
    public async Task OnlyTheBoundRoleCanWriteItsFixedTarget(CodingRole role, CodingSourceFile file, bool allowed)
    {
        using var f = new CodingTestFiles(); var sink = new Sink();
        var source = f.Source(sink.Record);
        var operation = source.WriteAsync(role, "native", "workspace", "registered-session", () => true, file,
            "exact source\r\n", Call(), default);
        if (allowed) Assert.NotNull(await operation);
        else await Assert.ThrowsAsync<InvalidOperationException>(() => operation);
        Assert.Equal(allowed ? 1 : 0, sink.Items.Count);
    }

    [Theory]
    [InlineData("not-ready")] [InlineData("other-session")] [InlineData("other-tool")]
    [InlineData("child-agent")] [InlineData("missing-call")] [InlineData("unknown-file")]
    public async Task UntrustedInvocationOrMissingCapabilityCannotWrite(string invalid)
    {
        using var f = new CodingTestFiles(); var sink = new Sink();
        var call = Call();
        if (invalid == "other-session") call.SessionId = "another-session";
        if (invalid == "other-tool") call.ToolName = "arbitrary-tool";
        if (invalid == "child-agent") call.AgentId = "unapproved-child";
        if (invalid == "missing-call") call.ToolCallId = "";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Source(sink.Record).WriteAsync(CodingRole.Importer,
            "native", "workspace", "registered-session", () => invalid != "not-ready",
            invalid == "unknown-file" ? (CodingSourceFile)99 : CodingSourceFile.ImportBatch, "source", call, default));
        Assert.Empty(sink.Items); Assert.Empty(Directory.GetFiles(f.Workspace));
    }

    [Fact]
    public async Task ExactBytesAndImmutableSnapshotAreRetainedAcrossIdenticalRetryWithoutRewritingTheFile()
    {
        using var f = new CodingTestFiles(); var sink = new Sink(); var source = f.Source(sink.Record);
        const string text = "\uFEFF// é🌟\r\nexact\n";
        var first = await Write(source, text);
        var item = Assert.Single(sink.Items);
        Assert.Equal(Encoding.UTF8.GetBytes(text), await File.ReadAllBytesAsync(item.SnapshotPath));
        Assert.Equal(Encoding.UTF8.GetBytes(text), await File.ReadAllBytesAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs"), "later independent bytes");
        Assert.Equal(first, await Write(source, text));
        Assert.Equal("later independent bytes", await File.ReadAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
        Assert.Single(sink.Items);
        Assert.Equal(item.Event.SourceId, sink.Items[0].Event.SourceId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Write(source, text + "changed"));
    }

    [Fact]
    public async Task LostReceiptBlocksOtherWritesAndRetriesOnlyTheOriginalRecordingIdentity()
    {
        using var f = new CodingTestFiles(); var sink = new Sink { LoseFirst = true }; var source = f.Source(sink.Record);
        await Assert.ThrowsAsync<IOException>(() => Write(source, "first"));
        var original = Assert.Single(sink.Items);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Write(source, "second", "other-call"));
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs"), "external change proves no rewrite");
        var recovered = await Write(source, "first");
        Assert.Equal(original.ArtifactId, recovered.ArtifactId);
        Assert.Equal(2, sink.Items.Count); Assert.Equal(original.Event, sink.Items[1].Event);
        Assert.Equal("external change proves no rewrite", await File.ReadAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
    }

    [Theory]
    [InlineData("source-id")] [InlineData("content")] [InlineData("raw-only")] [InlineData("sequence")]
    public async Task AFalseReceiptCannotUnblockAnotherWrite(string invalid)
    {
        using var f = new CodingTestFiles(); var sink = new Sink { Invalid = invalid }; var source = f.Source(sink.Record);
        await Assert.ThrowsAsync<IOException>(() => Write(source, "one"));
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs"), "preserve current bytes after invalid receipt");
        await Assert.ThrowsAsync<IOException>(() => Write(source, "one"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Write(source, "two", "new-call"));
        Assert.Single(sink.Items);
        Assert.Equal("preserve current bytes after invalid receipt", await File.ReadAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
    }

    [Fact]
    public async Task PendingReceiptCancellationRetainsTheSameTaskAndCannotRepeatAWriteOrPost()
    {
        using var f = new CodingTestFiles(); var sink = new Sink { Pending = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var source = f.Source(sink.Record); using var caller = new CancellationTokenSource();
        var writing = Write(source, "one", ct: caller.Token);
        await sink.Started.Task.WaitAsync(TimeSpan.FromSeconds(3)); caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writing);
        var retry = Write(source, "one");
        sink.Pending.SetResult(Receipt(Assert.Single(sink.Items)));
        await retry.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Single(sink.Items);
    }

    [Fact]
    public async Task ExistingSnapshotCollisionIsNeverAdoptedOrOverwritten()
    {
        using var f = new CodingTestFiles(); var sink = new Sink(); var source = f.Source(sink.Record);
        await Write(source, "one");
        var snapshot = Assert.Single(sink.Items).SnapshotPath;
        await File.WriteAllTextAsync(snapshot, "tampered snapshot");
        await Assert.ThrowsAsync<IOException>(() => Write(source, "one"));
        Assert.Equal("tampered snapshot", await File.ReadAllTextAsync(snapshot));
    }

    [Theory]
    [InlineData(CodingRole.Control, CodingSourceFile.SummaryExport, true)]
    [InlineData(CodingRole.Control, CodingSourceFile.ImportBatch, false)]
    [InlineData(CodingRole.Proposer, CodingSourceFile.ImportBatch, true)]
    [InlineData(CodingRole.Proposer, CodingSourceFile.SummaryExport, false)]
    public async Task SourceReadsRespectTheIndependentControlAndNeverExposeArbitraryPaths(CodingRole role, CodingSourceFile file, bool allowed)
    {
        using var f = new CodingTestFiles(); var source = f.Source(new Sink().Record);
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs"), "import exact\r\n");
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "SummaryExport.cs"), "control exact\n");
        var call = Call(); call.ToolName = "read_source";
        var read = source.ReadAsync(role, "native", () => true, file, call, default);
        if (allowed) Assert.Equal(file == CodingSourceFile.ImportBatch ? "import exact\r\n" : "control exact\n", await read);
        else await Assert.ThrowsAsync<InvalidOperationException>(() => read);
    }

    [Fact]
    public void SourceSchemasHideInvocationAuthorityAndOnlyTheirTwoHandlersSkipNativePermission()
    {
        using var f = new CodingTestFiles(); var tools = new CodingSourceTools(f.Source(new Sink().Record), CodingRole.Importer, "native", () => false);
        foreach (var tool in tools.Definitions)
        {
            Assert.True((bool)tool.AdditionalProperties!["skip_permission"]!);
            var names = tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(property => property.Name).Order().ToArray();
            Assert.Equal(tool.Name == "read_source" ? ["file"] : new[] { "content", "file" }, names);
        }
    }

    [Fact]
    public async Task FixerVersionSupersedesOnlyThePreviouslyRecordedImporterAndKeepsBothSnapshots()
    {
        using var f = new CodingTestFiles(); var sink = new Sink(); var source = f.Source(sink.Record);
        var first = await Write(source, "first importer");
        var call = Call("fix-call"); call.SessionId = "fix-native";
        var second = await source.WriteAsync(CodingRole.Fixer, "fix-native", "workspace", "fix-session", () => true,
            CodingSourceFile.ImportBatch, "second importer", call, default);
        Assert.NotEqual(first.ArtifactId, second.ArtifactId);
        Assert.Equal(first.ArtifactId, sink.Items[1].Event.Payload.GetProperty("SUPERSEDES").GetString());
        Assert.Equal("first importer", await File.ReadAllTextAsync(sink.Items[0].SnapshotPath));
        Assert.Equal("second importer", await File.ReadAllTextAsync(sink.Items[1].SnapshotPath));
    }

    [Fact]
    public async Task ANewInProcessObserverDoesNotAdoptOrRewriteAPreexistingCallJournal()
    {
        using var f = new CodingTestFiles(); var sink = new Sink(); await Write(f.Source(sink.Record), "original");
        await File.WriteAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs"), "preserve current file");
        await Assert.ThrowsAsync<IOException>(() => Write(f.Source(sink.Record), "original"));
        Assert.Equal("preserve current file", await File.ReadAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
        Assert.Single(sink.Items);
    }

    [Fact]
    public async Task SourceTargetDirectoryCannotRedirectAnAuthorizedWrite()
    {
        using var f = new CodingTestFiles(); var sink = new Sink();
        Directory.CreateDirectory(Path.Combine(f.Workspace, "ImportBatch.cs"));
        await Assert.ThrowsAsync<IOException>(() => Write(f.Source(sink.Record), "never written"));
        Assert.Empty(sink.Items);
    }

    [Fact]
    public async Task UnixSourceSymlinkCannotChangeAnOwnedDecoyTarget()
    {
        if (OperatingSystem.IsWindows()) return; // Windows exercises the directory/refusal path; Unix additionally exercises symlink semantics.
        using var f = new CodingTestFiles(); var sink = new Sink();
        var decoy = Path.Combine(f.Root, "decoy.cs"); await File.WriteAllTextAsync(decoy, "unchanged owned decoy");
        File.CreateSymbolicLink(Path.Combine(f.Workspace, "ImportBatch.cs"), decoy);
        await Assert.ThrowsAsync<IOException>(() => Write(f.Source(sink.Record), "never redirected"));
        Assert.Equal("unchanged owned decoy", await File.ReadAllTextAsync(decoy)); Assert.Empty(sink.Items);
    }

    [Fact]
    public async Task CompletedReceiptAfterSynchronousCancellationCannotPublishWriteSuccessOrTriggerAnotherPost()
    {
        using var f = new CodingTestFiles(); using var caller = new CancellationTokenSource(); var calls = 0;
        Task<RecordedEvent> Record(CodingFileObservation value, CancellationToken ct)
        { calls++; caller.Cancel(); return Task.FromResult(Receipt(value)); }
        var source = f.Source(Record);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Write(source, "exact", ct: caller.Token));
        await Write(source, "exact"); Assert.Equal(1, calls);
    }

    [Fact]
    public async Task CleanupCannotClaimAnUnresolvedReceiptOrResumeWritingAfterItStopsWaiters()
    {
        using var f = new CodingTestFiles(); var sink = new Sink { Pending = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var source = f.Source(sink.Record); var writing = Write(source, "one");
        await sink.Started.Task.WaitAsync(TimeSpan.FromSeconds(3)); source.StopWaiting();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writing);
        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.DrainAsync(deadline.Token));
        sink.Pending.SetResult(Receipt(Assert.Single(sink.Items)));
        await Assert.ThrowsAsync<IOException>(() => source.DrainAsync(default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Write(source, "different", "new-call"));
        Assert.Equal("one", await File.ReadAllTextAsync(Path.Combine(f.Workspace, "ImportBatch.cs")));
        Assert.Single(sink.Items);
    }

    private static ToolInvocation Call(string id = "call") => new() { SessionId = "native", ToolCallId = id, ToolName = "write_source" };
    private static Task<CodingSourceResult> Write(CodingSourceWorkspace source, string text, string id = "call", CancellationToken ct = default) =>
        source.WriteAsync(CodingRole.Importer, "native", "workspace", "registered-session", () => true, CodingSourceFile.ImportBatch, text, Call(id), ct);
    internal static RecordedEvent Receipt(CodingFileObservation item) => new(item.Event with { Seq = 1 },
        new("receipt", item.Event.Workspace, item.Event.SourceId, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    private sealed class Sink
    {
        internal List<CodingFileObservation> Items { get; } = [];
        internal bool LoseFirst;
        internal string? Invalid;
        internal TaskCompletionSource<RecordedEvent>? Pending;
        internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task<RecordedEvent> Record(CodingFileObservation item, CancellationToken ct)
        {
            Items.Add(item); Started.TrySetResult();
            if (Pending is not null) return Pending.Task;
            if (LoseFirst && Items.Count == 1) return Task.FromException<RecordedEvent>(new IOException("private native recording failure"));
            var receipt = Receipt(item);
            return Task.FromResult(Invalid switch
            {
                "source-id" => receipt with { Receipt = receipt.Receipt with { SourceId = "other" } },
                "content" => receipt with { Event = receipt.Event with { At = receipt.Event.At.AddSeconds(1) } },
                "raw-only" => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.RawOnly } },
                "sequence" => receipt with { Receipt = receipt.Receipt with { Seq = 0 } }, _ => receipt
            });
        }
    }
}

internal sealed class CodingTestFiles : IDisposable
{
    private readonly string temp;
    internal string Root { get; }
    internal string Workspace { get; }
    internal string State { get; }
    internal CodingTestFiles()
    {
        var path = Path.GetFullPath(Path.GetTempPath()); var current = new DirectoryInfo(Path.GetPathRoot(path)!);
        foreach (var segment in path[Path.GetPathRoot(path)!.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        { current = new(Path.Combine(current.FullName, segment)); if (current.LinkTarget is not null) current = (DirectoryInfo)current.ResolveLinkTarget(true)!; }
        temp = current.FullName; Root = Path.Combine(temp, "constellate-coding-tests-" + Guid.NewGuid().ToString("N"));
        Workspace = Path.Combine(Root, "workspace"); State = Path.Combine(Root, "state");
        Directory.CreateDirectory(Workspace); Directory.CreateDirectory(State);
    }
    internal CodingSourceWorkspace Source(CodingArtifactSink sink) => new(new(Workspace, State), sink, TimeSpan.FromSeconds(3));
    public void Dispose()
    {
        if (!Path.GetFullPath(Root).StartsWith(temp.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar + "constellate-coding-tests-", StringComparison.Ordinal))
            throw new IOException("Invalid owned coding test cleanup root.");
        Directory.Delete(Root, true);
    }
}
