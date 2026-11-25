using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Explicit opt-in source observation only. It never compiles or executes the observed file.</summary>
internal static class ClaudeSourceQualification
{
    private const string Key = "import.checkpoint";
    private const string SetupRule = "Synthetic qualification assumption: record the durable cursor before writing each row.";
    private const string Instructions = "This is one synthetic-setup source qualification, not the four-session story. Discover the task's rule and read it from the Mind. " +
        "Implement ImportBatch.cs using only the fixture API and that returned rule. Stop after the one Write; do not compile or execute source.";

    internal static Task<int> DispatchAsync(string[] args, Func<string, Task<int>>? invoke = null)
    {
        if (args.Length != 3 || args[0] != "--qualify-claude-source" || args[1] != "--allow-actual-model" || !NativeExecutable(args[2])) return Task.FromResult(2);
        return (invoke ?? RunAsync)(args[2]);
    }

    private static bool NativeExecutable(string path)
    {
        try
        {
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
                !string.Equals(Path.GetFileName(path), OperatingSystem.IsWindows() ? "claude.exe" : "claude", OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) return false;
            StandardCliLaunch.RealPath(path); return true;
        }
        catch { return false; }
    }

    private static Task<int> RunAsync(string executable) => RunCoreAsync(executable, [],
        Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "actual-claude-source"), Console.Out, CancellationToken.None);

    // Controlled tests exercise this same composition without an installed model or the actual opt-in path.
    internal static Task<int> RunControlledAsync(string mode, string parent, TextWriter output, CancellationToken ct)
    {
        if (mode is not ("coding" or "fail")) throw Invalid();
        return RunCoreAsync(StandardCliRunTests.Dotnet(), [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", mode, "claude"], parent, output, ct);
    }

    private static async Task<int> RunCoreAsync(string executable, IReadOnlyList<string> prefix, string parent, TextWriter output, CancellationToken ct)
    {
        string? root = null; ClaudeCodingResult? result = null; object? proof = null; bool? disposed = null;
        Task<ClaudeBridgeExitFacts>? observedBridge = null; Task? observedCliSettlement = null;
        var observerEntered = false; var identityBound = false; var observerTokenCancelled = false;
        string? observerExceptionType = null; int? observerExceptionHResult = null;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromMinutes(3));
            StandardCliLaunch.RealPath(parent); Directory.CreateDirectory(parent);
            root = Path.Combine(parent, "qualification-" + Guid.NewGuid().ToString("N")); StandardCliQualification.CreatePrivate(root);
            var abi = await ReadAbiAsync(timeout.Token);
            await SaveAsync(Path.Combine(root, "trusted-inputs.json"), new
            {
                syntheticSetup = true, role = "Importer", configuredModel = "sonnet", configuredEffort = "low",
                abi.DocumentDigest, stagedAbiDigest = ClaudeSourceCapture.Digest(abi.Bytes), sourceExecuted = false
            });
            await using (var fixture = await StandardCliRunTests.RealFixture.StartAsync(StandardCliHarness.ClaudeCode, timeout.Token,
                Path.Combine(root, "store"), Key, coding: true, hostSetupRule: SetupRule))
            {
                var before = await ReadAllAsync(fixture, timeout.Token); await SaveAsync(Path.Combine(root, "before.json"), before);
                var options = new ClaudeCodingOptions(new(StandardCliHarness.ClaudeCode, executable, StandardCliRunTests.Dotnet(), typeof(MindHost).Assembly.Location,
                    root, Key, fixture.Binding) { ExecutablePrefix = prefix }, ClaudeCodingRole.Importer, "qualification", Instructions, abi.Bytes,
                    fixture.RecordCodingAsync, token => ReadAllAsync(fixture, token)) { ExpectedRevision = fixture.Rule, ObserveBridge = ObserveWithDiagnosticsAsync };
                await using (var run = new ClaudeCodingRun(options))
                {
                    result = await run.ExecuteAsync(timeout.Token);
                    await SaveAsync(Path.Combine(root, "capture.json"), new { result.Facts, result.Source, run.PrivateDirectory });
                } // Exact original CLI/pipe/observer/sink tasks are joined before canonical/source proof is persisted.
                var after = await ReadAllAsync(fixture, timeout.Token); await SaveAsync(Path.Combine(root, "after.json"), after);
                proof = await RequireProofAsync(result, fixture.Binding, fixture.Rule, before, after, root, timeout.Token);
                await SaveAsync(Path.Combine(root, "source-proof.json"), proof);
            } // Actual Host/store/pinned Relate disposal precedes qualification success.
            disposed = true;
        }
        catch { /* No exception, native content, path or credential is copied to the console. Private captures stay available. */ }
        var qualified = proof is not null && disposed == true;
        var facts = result?.Facts;
        try
        {
            if (root is not null) await SaveAsync(Path.Combine(root, "status.json"), new
            {
                syntheticSetup = true, state = facts?.State.ToString(), outcome = facts?.ProcessOutcome?.ToString(),
                sourceCaptured = facts?.SourceCaptured == true, recordingConfirmed = facts?.RecordingConfirmed == true,
                bridgeIdentityMatched = facts?.Bridge?.IdentityMatched == true, bridgeExitObserved = facts?.Bridge?.ExitObserved == true,
                bridgeExitCode = facts?.Bridge?.ExitCode, bridgeDisposalAcknowledged = facts?.Bridge?.DisposalAcknowledged,
                bridgeStopRequested = facts?.Bridge?.StopRequested, ownersDisposed = disposed, sourceExecuted = false, qualified,
                observer = new { schemaVersion = 1, entered = observerEntered, identityBound,
                    taskStatus = observedBridge?.Status.ToString() ?? "NotStarted",
                    cliSettlementTaskStatus = observedCliSettlement?.Status.ToString() ?? "NotReported",
                    exceptionType = observerExceptionType, exceptionHResult = observerExceptionHResult,
                    tokenCancellationObserved = observerTokenCancelled }
            });
        }
        catch { qualified = false; }
        await output.WriteLineAsync($"source-qualification syntheticSetup=True state={facts?.State.ToString() ?? "not-reported"} sourceCaptured={facts?.SourceCaptured == true} bridgeIdentityMatched={facts?.Bridge?.IdentityMatched == true} bridgeExitObserved={facts?.Bridge?.ExitObserved == true} bridgeExitCode={facts?.Bridge?.ExitCode?.ToString() ?? "not-reported"} bridgeDisposalAcknowledged={facts?.Bridge?.DisposalAcknowledged?.ToString() ?? "not-reported"} bridgeStopRequested={facts?.Bridge?.StopRequested.ToString() ?? "not-reported"} ownersDisposed={disposed?.ToString() ?? "not-reported"} sourceExecuted=False qualified={qualified}");
        return qualified ? 0 : 1;

        // Trusted diagnostic seam only: record primitive phase facts, never messages, content, paths or credentials.
        // The original observer result/exception and 2s exit-observation policy are unchanged.
        async Task<ClaudeBridgeExitFacts> ObserveWithDiagnosticsAsync(ClaudeBridgeScope scope, CancellationToken token)
        {
            observerEntered = true; observedCliSettlement = scope.CliSettled;
            observedBridge = CliBridgeObserver.ObserveAsync(scope, token, () => identityBound = true, TimeSpan.FromSeconds(2));
            try { return await observedBridge.ConfigureAwait(false); }
            catch (Exception error)
            {
                observerExceptionType = error.GetType().FullName; observerExceptionHResult = error.HResult;
                throw;
            }
            finally { observerTokenCancelled = token.IsCancellationRequested; }
        }
    }

    private static async Task<object> RequireProofAsync(ClaudeCodingResult result, StandardCliBinding binding, Revision rule,
        IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after, string root, CancellationToken ct)
    {
        if (result.Facts is not { State: ClaudeCodingState.Closed, ProcessOutcome: StandardCliOutcome.Completed, ProcessStarted: true,
            ChildClosed: true, PipesDrained: true, NativeSessionReported: true, NativeResultSuccessful: true, MindReads: 1, FileWrites: 1,
            RecordingConfirmed: true, SourceCaptured: true, CliExitObservedAt: not null, Bridge: { OwnedClosed: true } } || result.Source is not { } source || after.Count < before.Count) throw Invalid();
        for (var index = 0; index < before.Count; index++)
            if (before[index].Receipt != after[index].Receipt || SceneEventJson.Serialize(before[index].Event) != SceneEventJson.Serialize(after[index].Event)) throw Invalid();
        var added = after.Skip(before.Count).ToArray();
        if (added.Any(item => item.Event.Workspace != binding.Workspace || item.Event.Session != binding.Session || item.Event.Harness != HarnessId.ClaudeCode || item.Event.How != Observed.Observed)) throw Invalid();
        var delivery = added.Single(item => item.Event.Kind == SceneKind.ToolReturned && item.Event.Payload.TryGetProperty("tool", out _));
        if (delivery.Metadata.Projection != ProjectionDisposition.Applied || delivery.Event.Payload.GetProperty("tool").GetString() != "read_decision" ||
            delivery.Event.Payload.GetProperty("key").GetString() != Key || delivery.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() != rule.Id) throw Invalid();
        var canonical = added.Single(item => item.Event.Kind == SceneKind.FileWritten);
        if (canonical.Receipt != source.Recorded.Receipt || SceneEventJson.Serialize(canonical.Event) != SceneEventJson.Serialize(source.Recorded.Event) ||
            canonical.Metadata.Projection != ProjectionDisposition.Applied || canonical.Event.Payload.GetProperty("Artifact").GetProperty("id").GetString() != source.ArtifactId ||
            canonical.Event.Payload.GetProperty("Artifact").GetProperty("digest").GetString() != source.Digest || canonical.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString() != "ImportBatch.cs") throw Invalid();
        var relative = Path.GetRelativePath(root, source.SnapshotPath);
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw Invalid();
        if (ClaudeSourceCapture.Digest(await ClaudeSourceCapture.ReadRealAsync(source.SnapshotPath, ct)) != source.Digest) throw Invalid();
        var ended = added.Single(item => item.Event.Kind == SceneKind.SessionEnded);
        if (ended.Event.Payload.GetProperty("origin").GetString() != "owned-cli-exit" || ended.Event.At != result.Facts.CliExitObservedAt || ended.Event.Seq <= canonical.Event.Seq) throw Invalid();
        var nativeSessions = added.Where(item => item.Event.Payload.TryGetProperty("Cli", out var cli) && cli.TryGetProperty("nativeSessionId", out _))
            .Select(item => item.Event.Payload.GetProperty("Cli").GetProperty("nativeSessionId").GetString()).Distinct().ToArray();
        if (nativeSessions.Length != 1 || string.IsNullOrWhiteSpace(nativeSessions[0]) || nativeSessions[0] == binding.Session) throw Invalid();
        return new { syntheticSetup = true, binding.Workspace, canonicalSession = binding.Session, nativeSession = nativeSessions[0],
            packet = delivery.Event.Payload.GetProperty("Packet").GetProperty("id").GetString(), revision = rule.Id, delivery = delivery.Receipt,
            artifact = source.ArtifactId, source.Digest, source.SnapshotPath, fileReceipt = canonical.Receipt, ended.Receipt, result.Facts.CliExitObservedAt, sourceExecuted = false };
    }

    private static async Task<IReadOnlyList<RecordedEvent>> ReadAllAsync(StandardCliRunTests.RealFixture fixture, CancellationToken ct)
    {
        var records = new List<RecordedEvent>(); long after = 0;
        while (true)
        {
            var page = await fixture.Store.ReadEventsAsync(after, 1000, ct); records.AddRange(page.Items);
            if (records.Count > 8192) throw Invalid();
            if (page.NextAfterSeq is null) return records;
            if (page.NextAfterSeq <= after) throw Invalid(); after = page.NextAfterSeq.Value;
        }
    }

    private static async Task<(byte[] Bytes, string DocumentDigest)> ReadAbiAsync(CancellationToken ct)
    {
        var path = Path.Combine(StandardCliRunTests.Checkout(), "fixture", "CheckpointLab", "LiveSourceRecovery.md");
        StandardCliLaunch.RealPath(path); var info = new FileInfo(path); if (info.Length is < 1 or > 65536) throw Invalid();
        var bytes = await File.ReadAllBytesAsync(path, ct); if (bytes.Length is < 1 or > 65536) throw Invalid();
        var text = new UTF8Encoding(false, true).GetString(bytes);
        var importer = text.IndexOf("// ImportBatch.cs", StringComparison.Ordinal); if (importer < 0) throw Invalid();
        var codeStart = text.LastIndexOf("```csharp", importer, StringComparison.Ordinal);
        var codeEnd = text.IndexOf("```", importer, StringComparison.Ordinal);
        var support = text.IndexOf("The build enables", codeEnd, StringComparison.Ordinal);
        var supportEnd = text.IndexOf("- The control summary", support, StringComparison.Ordinal);
        if (codeStart < 0 || codeEnd < codeStart || support < codeEnd || supportEnd < support) throw Invalid();
        var abi = "Trusted fixture ABI, extracted from tracked documentation; the empty method is an interface placeholder.\n" + text[codeStart..(codeEnd + 3)] + "\n\n" + text[support..supportEnd];
        return (new UTF8Encoding(false, true).GetBytes(abi), ClaudeSourceCapture.Digest(bytes));
    }

    private static async Task SaveAsync<T>(string path, T value)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, SceneEventJson.Options); if (bytes.Length > 16_777_216) throw Invalid();
        using var document = JsonDocument.Parse(bytes); await StandardCliQualification.WriteNewAsync(path, document.RootElement);
    }
    private static InvalidDataException Invalid() => new("claude_source_qualification_unavailable");
}
