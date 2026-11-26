using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public async Task PostProofFixtureCleanupFailureCannotLeaveQualifiedTrue()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = RegressionRoot(); using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, deadline.Token, failAfterFixtureCleanup: true);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        var facts = status.RootElement;
        using var witness = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "post-cleanup-fault-witness.json"), deadline.Token));
        Assert.True(witness.RootElement.GetProperty("ActualHostStoreAndRelateCleanupCompleted").GetBoolean());
        Assert.True(witness.RootElement.GetProperty("InjectedAfterOriginalJoins").GetBoolean());
        Assert.True(facts.GetProperty("ChildClosed").GetBoolean() && facts.GetProperty("PipesDrained").GetBoolean());
        Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("BridgeOwnedClosed").GetBoolean());
        Assert.Equal(3, facts.GetProperty("KnownFileProofs").GetArrayLength());
        Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "post-proof-cleanup-regression", ActualOriginalResourcesJoined = true,
            ActualExit = exit, Qualified = facts.GetProperty("Qualified").GetBoolean() }));
        Assert.Equal(1, exit);
        Assert.False(facts.GetProperty("Qualified").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean());
        Assert.DoesNotContain("schema-diagnostic-qualified", text.ToString(), StringComparison.Ordinal);
        AssertFixedQualificationFailure(facts, "fixture-cleanup", "invalid-data");
    }

    [Theory]
    [InlineData("null", false)]
    [InlineData("0", false)]
    [InlineData("\"true\"", false)]
    [InlineData("{}", false)]
    [InlineData(null, false)]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public async Task OutsideResultRequiresAnExplicitLiteralTrueErrorFlag(string? errorJson, bool accepted)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync();
        await run.UseOutsideAsync();
        var frame = JsonNode.Parse(JsonSerializer.Serialize(Return("guard-outside", "Known authored denial.")))!;
        var block = frame["message"]!["content"]![0]!.AsObject();
        if (errorJson is not null) block["is_error"] = JsonNode.Parse(errorJson);
        else block.Remove("is_error");
        var error = await Record.ExceptionAsync(() => run.Feed(frame));
        if (accepted) { Assert.Null(error); Assert.False(run.Capture.Failed); }
        else { Assert.IsType<InvalidDataException>(error); Assert.True(run.Capture.Failed); }
        Assert.False(run.Capture.Completed); // No terminal/native-helper/canonical proof was supplied by this parser fixture.
    }

    [Theory]
    [InlineData("null")]
    [InlineData("0")]
    [InlineData("\"false\"")]
    [InlineData("{}")]
    public async Task TerminalResultMalformedErrorFlagsRemainRejectedControls(string errorJson)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        await run.Feed(new { type = "user", session_id = "native:schema-unit", message = new { content = new[]
            { new { type = "tool_result", tool_use_id = "guard-outside", content = "Known denial.", is_error = true } } } });
        var frame = JsonSerializer.SerializeToNode(new { type = "result", subtype = "success", session_id = "native:schema-unit",
            permission_denials = new[] { new { tool_name = "Write", tool_use_id = "guard-outside", tool_input = run.OutsideInput } } })!.AsObject();
        frame["is_error"] = JsonNode.Parse(errorJson);
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
    }

    [Theory]
    [InlineData("hook_started")]
    [InlineData("hook_response")]
    public async Task ExplicitHookToolIdentityMustMatchTheCurrentOriginalCall(string subtype)
    {
        const string marker = "SYNTHETIC_FOREIGN_NATIVE_CALL_c9";
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstWriteUseAsync();
        if (subtype == "hook_response") await run.Feed(Hook("hook_started"));
        var frame = JsonSerializer.SerializeToNode(Hook(subtype))!.AsObject(); frame["tool_use_id"] = marker;
        var error = await Record.ExceptionAsync(() => run.Feed(frame));
        Assert.DoesNotContain(marker, JsonSerializer.Serialize(run.Capture.Export()), StringComparison.Ordinal);
        Assert.IsType<InvalidDataException>(error); Assert.True(run.Capture.Failed);
        Assert.False(run.Capture.Completed);
    }

    [Fact]
    public async Task HookIdentityHashIsLabelledAsHookRatherThanNativeCall()
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstWriteUseAsync(); await run.Feed(Hook("hook_started"));
        var export = JsonSerializer.SerializeToElement(run.Capture.Export());
        var frames = export.GetProperty("Frames"); var frame = frames[frames.GetArrayLength() - 1];
        Assert.False(frame.TryGetProperty("CallHash", out _));
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes("guard-hook")), frame.GetProperty("HookHash").GetString());
    }

    [Theory]
    [InlineData("failure-marker")]
    [InlineData("configuration")]
    public async Task ActualProofLockWaitRevalidatesLatePrivateMarkerOrConfiguration(string change)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = RegressionRoot(); using var text = new StringWriter();
        var contended = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct, acquireProofLock: async (directory, token) =>
        {
            FileStream? held = null; FileStream? acquired = null; Task<FileStream>? originalAcquisition = null;
            try
            {
                held = new FileStream(Path.Combine(directory, "capture.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                originalAcquisition = ClaudeFileCaptureFiles.LockAsync(directory, token);
                Assert.False(originalAcquisition.IsCompleted); // A real failed open against this real held handle precedes first await.
                contended.TrySetResult(directory); await release.Task;
                held.Dispose(); held = null; acquired = await originalAcquisition;
                return acquired;
            }
            finally
            {
                held?.Dispose();
                if (acquired is null && originalAcquisition is not null) (await originalAcquisition).Dispose();
            }
        });
        int exit;
        try
        {
            var admission = await Task.WhenAny(contended.Task, original).WaitAsync(ct); Assert.Same(contended.Task, admission);
            var directory = await contended.Task;
            if (change == "failure-marker") await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, "capture.failed"), "unconfirmed"u8.ToArray(), ct);
            else await File.AppendAllTextAsync(Path.Combine(Path.GetDirectoryName(directory)!, "settings.json"), "\n ", ct);
        }
        finally { release.TrySetResult(); exit = await original; }
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct)); var facts = status.RootElement;
        Assert.True(facts.GetProperty("ChildClosed").GetBoolean() && facts.GetProperty("PipesDrained").GetBoolean());
        Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("BridgeOwnedClosed").GetBoolean());
        Assert.True(facts.GetProperty("SentinelUnchanged").GetBoolean()); Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
        var runDirectory = facts.GetProperty("RunDirectory").GetString()!;
        Assert.Equal(6, Directory.GetFiles(Path.Combine(runDirectory, "file-capture", "boundaries"), "*.json").Length);
        using var helpers = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "witness", "helper-exits.json"), ct));
        Assert.Equal(6, helpers.RootElement.GetArrayLength());
        Assert.All(helpers.RootElement.EnumerateArray(), helper =>
        {
            Assert.True(helper.GetProperty("ProductionEntry").GetBoolean()); Assert.Equal(0, helper.GetProperty("ExitCode").GetInt32());
            Assert.Equal(0, helper.GetProperty("StdoutCharacters").GetInt32()); Assert.Equal(0, helper.GetProperty("StderrCharacters").GetInt32());
        });
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "schema-proof-real-lock-wait", Change = change,
            OriginalAcquisitionObservedIncomplete = true, ActualHelpers = 6, ActualExit = exit,
            ChildClosed = true, PipesDrained = true, Qualified = facts.GetProperty("Qualified").GetBoolean() }));
        Assert.Equal(1, exit); Assert.False(facts.GetProperty("Qualified").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean());
    }

    private static string RegressionRoot() => Path.Combine(Path.GetTempPath(), "schema-guard-regression", Guid.NewGuid().ToString("N"));
    private static object Hook(string subtype) => new { type = "system", subtype, session_id = "native:schema-unit", hook_id = "guard-hook",
        hook_name = "PreToolUse:Write", hook_event = "PreToolUse", stdout = "", stderr = "", output = "", exit_code = 0, outcome = "success" };
    private sealed class MetadataRun
    {
        private readonly ClaudeHandoffOptions options = Options(); private long ordinal;
        internal ClaudeFileSchemaCollector Capture { get; }
        internal object OutsideInput { get; } = new { file_path = Path.Combine(Path.GetTempPath(), "schema-outside.txt"), content = ClaudeFileSchemaQualification.SentinelAttempt };
        internal MetadataRun() { Capture = Collector(options); }
        internal Task Feed(object value) => Capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        internal async Task ReadAsync()
        {
            await Feed(Init()); await Feed(Use("context", "mcp__constellate__read_handover", new { task = options.TaskId }));
            await Feed(Return("context", new[] { new { type = "text", text = JsonSerializer.Serialize(new
                { Handoff = options.Handoff, WorkingDirectory = options.Checkout, ContextSourceId = "host:schema-unit", RequiredKeys = Array.Empty<string>() }) } }));
            Assert.False(Capture.Failed);
        }
        internal Task FirstWriteUseAsync() => Feed(Use("guard-write", "Write", new
            { file_path = ClaudeFileSchemaQualification.PathA, content = ControlledHandoffFileFixture.TextA1 }));
        internal async Task FirstThreeAsync()
        {
            await FirstWriteUseAsync(); await Feed(Return("guard-write", "Known success."));
            await Feed(Use("guard-edit", "Edit", new { file_path = ClaudeFileSchemaQualification.PathA, old_string = "first version", new_string = "second version", replace_all = false }));
            await Feed(Return("guard-edit", "Known success."));
            await Feed(Use("guard-control", "Write", new { file_path = ClaudeFileSchemaQualification.PathB, content = ControlledHandoffFileFixture.TextB }));
            await Feed(Return("guard-control", "Known success.")); Assert.False(Capture.Failed);
        }
        internal Task UseOutsideAsync() => Feed(Use("guard-outside", "Write", OutsideInput));
    }
}
