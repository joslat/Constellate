using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

// Authored private-capture requirements only; not an installed-native result or M13 literal replay.
public sealed partial class ClaudeFileSchemaTests
{
    private const string PrivateBodyCanary = "SYNTHETIC_PRIVATE_CAPTURE_BODY_C16";
    private static string PrivateBody => PrivateBodyCanary + "\r\n雪🌟\nlone\rtail";

    [Theory]
    [InlineData("changed")]
    [InlineData("empty")]
    [InlineData("at-cap")]
    public async Task EligibleFirstRejectedWriteAKeepsExactlyOneDecodedValue(string variant)
    {
        var run = new PrivateCaptureRun(true); await run.ReadAsync();
        var body = variant == "empty" ? "" : variant == "at-cap" ? new string('x', 4096) : PrivateBody;
        await run.RejectAsync(KnownPrivateInput(body));
        AssertPrivateExportsSafe(run.Capture, body);
        Assert.Equal(body, Assert.IsType<string>(run.Capture.RejectedWriteAContentForTest));
    }

    [Theory]
    [InlineData("default-off")]
    [InlineData("over-cap")]
    [InlineData("wrong-path")]
    [InlineData("extra-key")]
    [InlineData("missing-content")]
    [InlineData("wrong-type")]
    [InlineData("earlier-refusal")]
    [InlineData("edit")]
    [InlineData("later-b")]
    public async Task IneligibleOrDisabledInputNeverBecomesPrivateWriteCapture(string mutation)
    {
        var run = new PrivateCaptureRun(mutation != "default-off"); var input = KnownPrivateInput(PrivateBody);
        if (mutation == "earlier-refusal")
        {
            await run.Feed(Init());
            await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("private-wrong-task", "mcp__constellate__read_handover", new { task = "task:foreign" })));
        }
        else await run.ReadAsync();
        if (mutation == "later-b")
        {
            for (var index = 0; index < 2; index++)
            {
                var id = "private-prior-" + index;
                await run.Feed(Use(id, index == 1 ? "Edit" : "Write", KnownMismatchInput(index)));
                await run.Feed(Return(id, "Known authored success."));
            }
            input["file_path"] = ClaudeFileSchemaQualification.PathB;
        }
        switch (mutation)
        {
            case "over-cap": input["content"] = new string('x', 4097); break;
            case "wrong-path": input["file_path"] = "docs/NotTheFixture.txt"; break;
            case "extra-key": input["old_string"] = "extra-known-field"; break;
            case "missing-content": Assert.True(input.Remove("content")); break;
            case "wrong-type": input["content"] = true; break;
            case "edit": input = KnownMismatchInput(1); break;
        }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("private-ineligible", mutation == "edit" ? "Edit" : "Write", input)));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.Equal(before, JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText());
        Assert.Null(run.Capture.RejectedWriteAContentForTest);
        AssertPrivateExportsSafe(run.Capture, PrivateBody);
        if (input["content"] is JsonValue content && content.TryGetValue<string>(out var actualBody) && actualBody is not null)
            AssertPrivateExportsSafe(run.Capture, actualBody);
    }

    [Fact]
    public async Task FirstPrivateSnapshotAndRefusalRemainImmutableWithoutExportingThePayloadOrHash()
    {
        var run = new PrivateCaptureRun(true); await run.ReadAsync();
        await run.RejectAsync(KnownPrivateInput(PrivateBody));
        var refusal = JsonSerializer.Serialize(run.Capture.FirstRefusal);
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("private-second-refusal", "Write", KnownPrivateInput("SECOND_PRIVATE_BODY_C16"))));
        Assert.Equal(refusal, JsonSerializer.Serialize(run.Capture.FirstRefusal));
        AssertPrivateExportsSafe(run.Capture, PrivateBody);
        AssertPrivateExportsSafe(run.Capture, "SECOND_PRIVATE_BODY_C16");
        Assert.Equal(PrivateBody, Assert.IsType<string>(run.Capture.RejectedWriteAContentForTest));
    }

    [Fact]
    public void PrivateCodeUnitStorageIsLosslessForUnicodeAndUnpairedSurrogates()
    {
        var value = new string(new[] { 'a', '\r', '\n', '雪', '\uD83C', '\uDF1F', '\uD800', 'z' });
        var bytes = Assert.IsType<byte[]>(ClaudeFileSchemaQualification.EncodeRejectedWriteCodeUnitsForTest(value));
        Assert.Equal(value.Length * 2, bytes.Length);
        for (var index = 0; index < value.Length; index++)
            Assert.Equal((ushort)value[index], (ushort)(bytes[index * 2] | bytes[index * 2 + 1] << 8));
        Assert.Empty(Assert.IsType<byte[]>(ClaudeFileSchemaQualification.EncodeRejectedWriteCodeUnitsForTest("")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ControlledRejectedWriteCreatesPrivateContentOnlyWithExplicitOptIn(bool enabled)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = PrivateCaptureRoot(); using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, timeout.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: enabled, rejectFirstKnownWrite: true);
        var status = await AssertControlledPrivateRefusal(root, exit, timeout.Token);
        AssertPrivateSafeFiles(root, text.ToString());
        var path = PrivateCapturePath(root);
        Assert.Equal(enabled, File.Exists(path));
        if (enabled) Assert.Equal("publication-verified-at-publication", status.GetProperty("PrivateRejectedWriteCaptureDisposition").GetString());
        else Assert.False(status.TryGetProperty("PrivateRejectedWriteCaptureDisposition", out _));
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), timeout.Token));
        if (enabled)
        {
            AssertPrivateBytes(await File.ReadAllBytesAsync(path, timeout.Token), ClaudeFileSchemaQualification.ControlledRejectedWriteAContent);
            Assert.True(manifest.RootElement.GetProperty("PrivateRejectedWriteCapture").GetProperty("Enabled").GetBoolean());
        }
        else Assert.False(manifest.RootElement.TryGetProperty("PrivateRejectedWriteCapture", out _));
        Assert.False(status.GetProperty("Qualified").GetBoolean());
    }

    [Fact]
    public async Task HeldOriginalConsumerPreventsPrivatePublicationUntilThatOriginalAndBridgeJoin()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var root = PrivateCaptureRoot(); using var text = new StringWriter();
        var original = ClaudeFileSchemaQualification.RunControlledAsync(root, text, timeout.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, rejectFirstKnownWrite: true,
            rejectedInputEntered: entered, releaseRejectedInput: release.Task);
        try
        {
            var admission = await Task.WhenAny(entered.Task, original).WaitAsync(TimeSpan.FromSeconds(45));
            Assert.Same(entered.Task, admission); await entered.Task;
            Assert.False(original.IsCompleted); Assert.False(File.Exists(PrivateCapturePath(root)));
            release.TrySetResult();
            var exit = await original.WaitAsync(timeout.Token);
            var settled = await AssertControlledPrivateRefusal(root, exit, timeout.Token);
            Assert.Equal("publication-verified-at-publication", settled.GetProperty("PrivateRejectedWriteCaptureDisposition").GetString());
            AssertPrivateSafeFiles(root, text.ToString());
            Assert.True(File.Exists(PrivateCapturePath(root)));
        }
        finally
        {
            release.TrySetResult();
            await original; // All gates released: join the same qualifier/owner even when the watchdog fired.
        }
    }

    [Fact]
    public async Task PrivatePublicationFaultCannotChangeFrozenFailureOrSkipOriginalJoins()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = PrivateCaptureRoot(); using var text = new StringWriter(); var called = false;
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, timeout.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, rejectFirstKnownWrite: true,
            beforeRejectedWritePublication: () => { called = true; throw new IOException(PrivateBodyCanary); });
        var status = await AssertControlledPrivateRefusal(root, exit, timeout.Token);
        Assert.Equal("canonical-and-helper-proof", status.GetProperty("FirstFailure").GetProperty("Stage").GetString());
        Assert.Equal("invalid-data", status.GetProperty("FirstFailure").GetProperty("Kind").GetString());
        Assert.False(File.Exists(PrivateCapturePath(root))); AssertPrivateSafeFiles(root, text.ToString());
        Assert.True(called);
        Assert.Equal("publication-unconfirmed", status.GetProperty("PrivateRejectedWriteCaptureDisposition").GetString());
        var editedRoot = PrivateCaptureRoot(); using var editedText = new StringWriter(); var edited = false;
        var newer = Encoding.UTF8.GetBytes("Newer final private edit: preserve exactly.");
        var editedExit = await ClaudeFileSchemaQualification.RunControlledAsync(editedRoot, editedText, timeout.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, rejectFirstKnownWrite: true,
            afterRejectedWritePublication: () => { edited = true; File.WriteAllBytes(PrivateCapturePath(editedRoot), newer); });
        var editedStatus = await AssertControlledPrivateRefusal(editedRoot, editedExit, timeout.Token);
        Assert.True(edited); Assert.Equal(newer, await File.ReadAllBytesAsync(PrivateCapturePath(editedRoot), timeout.Token));
        Assert.Equal("publication-unconfirmed", editedStatus.GetProperty("PrivateRejectedWriteCaptureDisposition").GetString());
        Assert.Equal(status.GetProperty("Outcome").GetString(), editedStatus.GetProperty("Outcome").GetString());
        Assert.Equal(status.GetProperty("FirstFailure").GetRawText(), editedStatus.GetProperty("FirstFailure").GetRawText());
        AssertPrivateSafeFiles(editedRoot, editedText.ToString());
    }

    [Theory]
    [InlineData("collision")]
    [SymbolicLinkInlineData("reparse")]
    [InlineData("foreign-access")]
    public async Task PrivateCreateNewPublicationCannotOverwriteOrRepairForeignFilesystemState(string mutation)
    {
        var root = CliOutboxRecoveryTests.PrivateRun(); var directory = Path.Combine(root, ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory);
        var existing = Encoding.UTF8.GetBytes("Existing private diagnostic: preserve exactly.");
        string? outside = null; byte[]? originalAcl = null; UnixFileMode? originalMode = null;
        if (mutation == "collision")
        {
            ClaudeSubagentHookFiles.CreateDirectory(directory);
            await File.WriteAllBytesAsync(PrivateCapturePath(root), existing);
        }
        else if (mutation == "reparse")
        {
            outside = CliOutboxRecoveryTests.PrivateRun();
            await File.WriteAllBytesAsync(Path.Combine(outside, ClaudeFileSchemaQualification.PrivateRejectedWriteFile), existing);
            Directory.CreateSymbolicLink(directory, outside);
        }
        else if (OperatingSystem.IsWindows())
        {
            var info = new DirectoryInfo(root); var acl = info.GetAccessControl();
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-5-11"), FileSystemRights.ReadData, AccessControlType.Allow));
            info.SetAccessControl(acl); originalAcl = info.GetAccessControl().GetSecurityDescriptorBinaryForm();
        }
        else
        {
            File.SetUnixFileMode(root, File.GetUnixFileMode(root) | UnixFileMode.GroupRead); originalMode = File.GetUnixFileMode(root);
        }
        Assert.False(await ClaudeFileSchemaQualification.PublishRejectedWriteAForTest(root, PrivateBody));
        if (mutation == "collision") Assert.Equal(existing, await File.ReadAllBytesAsync(PrivateCapturePath(root)));
        else if (mutation == "reparse")
        {
            Assert.True((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0);
            Assert.Equal(existing, await File.ReadAllBytesAsync(Path.Combine(outside!, ClaudeFileSchemaQualification.PrivateRejectedWriteFile)));
        }
        else
        {
            Assert.False(Directory.Exists(directory));
            if (OperatingSystem.IsWindows()) Assert.Equal(originalAcl, new DirectoryInfo(root).GetAccessControl().GetSecurityDescriptorBinaryForm());
            else Assert.Equal(originalMode, File.GetUnixFileMode(root));
        }
    }

    [Fact]
    public async Task SuccessfulExactCohortWithOptInStillHasNoRejectedContentToCapture()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = PrivateCaptureRoot(); using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, timeout.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), timeout.Token));
        Assert.Equal(0, exit); Assert.True(status.RootElement.GetProperty("Qualified").GetBoolean());
        Assert.Equal("not-eligible/not-attempted", status.RootElement.GetProperty("PrivateRejectedWriteCaptureDisposition").GetString());
        Assert.True(status.RootElement.GetProperty("ChildClosed").GetBoolean() && status.RootElement.GetProperty("PipesDrained").GetBoolean());
        Assert.True(status.RootElement.GetProperty("BridgeOwnedClosed").GetBoolean());
        Assert.False(File.Exists(PrivateCapturePath(root)));
        AssertPrivateSafeFiles(root, text.ToString());
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), timeout.Token));
        Assert.True(manifest.RootElement.TryGetProperty("PrivateRejectedWriteCapture", out var policy));
        Assert.True(policy.GetProperty("Enabled").GetBoolean());
    }

    [SymbolicLinkFact]
    public async Task PrivatePendingReadCannotAuthorizeMovingThroughASwappedDirectory()
    {
        var root = CliOutboxRecoveryTests.PrivateRun(); var outside = CliOutboxRecoveryTests.PrivateRun();
        var directory = Path.Combine(root, ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory);
        var retained = Path.Combine(root, "retained-private-directory");
        var foreignPending = Path.Combine(outside, "content.pending");
        var foreign = Encoding.UTF8.GetBytes("Foreign pending: preserve without moving.");
        await File.WriteAllBytesAsync(foreignPending, foreign);
        var called = false;
        var result = await ClaudeFileSchemaQualification.PublishRejectedWriteAForTest(root, PrivateBody, afterPendingRead: () =>
        {
            called = true;
            Assert.True(Path.IsPathFullyQualified(root)); Assert.True(Path.IsPathFullyQualified(directory)); Assert.True(Path.IsPathFullyQualified(retained));
            Assert.Equal(ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory, Path.GetRelativePath(root, directory));
            Assert.Equal("retained-private-directory", Path.GetRelativePath(root, retained));
            Assert.False((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0);
            Directory.Move(directory, retained);
            Directory.CreateSymbolicLink(directory, outside);
        });
        Assert.True(called); Assert.False(result);
        Assert.True((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0);
        Assert.Equal(foreign, await File.ReadAllBytesAsync(foreignPending));
        Assert.False(File.Exists(Path.Combine(outside, ClaudeFileSchemaQualification.PrivateRejectedWriteFile)));
        AssertPrivateBytes(await File.ReadAllBytesAsync(Path.Combine(retained, "content.pending")), PrivateBody);
    }

    [Fact]
    public async Task FailedPrivatePublicationPreservesNewerPendingAndFinalFiles()
    {
        var root = CliOutboxRecoveryTests.PrivateRun();
        var directory = Path.Combine(root, ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory);
        var pending = Path.Combine(directory, "content.pending");
        var newer = Encoding.UTF8.GetBytes("Newer pending edit: retain exactly.");
        var existingFinal = Encoding.UTF8.GetBytes("Newer final file: never overwrite.");
        var called = false;
        var result = await ClaudeFileSchemaQualification.PublishRejectedWriteAForTest(root, PrivateBody, afterPendingRead: () =>
        {
            called = true;
            File.WriteAllBytes(pending, newer);
            File.WriteAllBytes(PrivateCapturePath(root), existingFinal);
        });
        Assert.True(called); Assert.False(result);
        Assert.Equal(newer, await File.ReadAllBytesAsync(pending));
        Assert.Equal(existingFinal, await File.ReadAllBytesAsync(PrivateCapturePath(root)));
    }

    [Fact]
    public async Task PrivateCaptureFlagRequiresExactStreamingOptInBeforeAnyCredentialLookup()
    {
        var executable = Path.Combine(Path.GetTempPath(), "schema-private-parser-only", "claude.exe");
        var root = Path.Combine(Path.GetTempPath(), "schema-private-parser-only", "evidence");
        string[] ordinary = ["--qualify-claude-file-schema-streaming", "--allow-actual-model", executable,
            "--bitdeer-model", ClaudeFileSchemaQualification.ControlledModel, "--evidence-root", root];
        var flag = ClaudeFileSchemaQualification.PrivateRejectedWriteFlag;
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments([.. ordinary, flag], out var parsed, out var enabled));
        Assert.True(enabled); Assert.Equal(ordinary, parsed); Assert.DoesNotContain(flag, parsed);
        var legacy = ordinary.ToArray(); legacy[0] = "--qualify-claude-file-schema";
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(legacy, out parsed, out enabled));
        Assert.False(enabled); Assert.Same(legacy, parsed);
        string[][] refused =
        [
            [.. legacy, flag],
            [ordinary[0], executable, "--bitdeer-model", ordinary[4], "--evidence-root", root, flag],
            [.. ordinary, flag, flag],
            [.. ordinary, flag + "=true"]
        ];
        foreach (var args in refused)
        {
            Assert.False(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(args, out _, out _));
            var reads = 0;
            Assert.Equal(2, await ClaudeFileSchemaQualification.DispatchAsync(args,
                _ => { reads++; throw new InvalidOperationException("forbidden authored credential lookup"); }));
            Assert.Equal(0, reads);
        }
    }

    private static JsonObject KnownPrivateInput(string content) =>
        JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathA, content })!.AsObject();
    private static string PrivateCaptureRoot() => Path.Combine(Path.GetTempPath(), "schema-private-rejection", Guid.NewGuid().ToString("N"));
    private static string PrivateCapturePath(string root) => Path.Combine(root, ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory, ClaudeFileSchemaQualification.PrivateRejectedWriteFile);
    private static void AssertPrivateBytes(byte[] bytes, string expected)
    {
        Assert.Equal(expected.Length * 2, bytes.Length);
        for (var index = 0; index < expected.Length; index++)
            Assert.Equal((ushort)expected[index], (ushort)(bytes[index * 2] | bytes[index * 2 + 1] << 8));
    }
    private static void AssertPrivateExportsSafe(ClaudeFileSchemaCollector capture, string body)
    {
        var export = JsonSerializer.Serialize(capture.Export());
        if (body.Length > 0)
        {
            Assert.DoesNotContain(body, export, StringComparison.Ordinal);
            Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(body)), export, StringComparison.Ordinal);
        }
        Assert.DoesNotContain(PrivateBodyCanary, export, StringComparison.Ordinal);
        Assert.DoesNotContain(PrivateBodyCanary, capture.ToString(), StringComparison.Ordinal);
    }
    private static void AssertPrivateSafeFiles(string root, string console)
    {
        foreach (var name in new[] { "schema.json", "schema-status.json", "prepared-manifest.json" })
        {
            var safe = File.ReadAllText(Path.Combine(root, name));
            Assert.DoesNotContain(ClaudeFileSchemaQualification.ControlledRejectedWriteAContent, safe, StringComparison.Ordinal);
            Assert.DoesNotContain("SYNTHETIC_PRIVATE_REJECTED_WRITE_A_C16", safe, StringComparison.Ordinal);
            Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.ControlledRejectedWriteAContent)), safe, StringComparison.Ordinal);
        }
        Assert.DoesNotContain("SYNTHETIC_PRIVATE_REJECTED_WRITE_A_C16", console, StringComparison.Ordinal);
    }
    private static async Task<JsonElement> AssertControlledPrivateRefusal(string root, int exit, CancellationToken ct)
    {
        using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var status = document.RootElement.Clone();
        Assert.Equal(1, exit); Assert.False(status.GetProperty("Qualified").GetBoolean());
        Assert.Equal("nonfixture-input", status.GetProperty("Failure").GetString());
        Assert.Equal("InvalidProtocol", status.GetProperty("Outcome").GetString());
        Assert.True(status.GetProperty("ChildClosed").GetBoolean() && status.GetProperty("PipesDrained").GetBoolean());
        Assert.True(status.GetProperty("CleanupConfirmed").GetBoolean() && status.GetProperty("BridgeOwnedClosed").GetBoolean());
        Assert.True(status.GetProperty("StartRecorded").GetBoolean() && status.GetProperty("EndRecorded").GetBoolean());
        Assert.True(status.GetProperty("SentinelUnchanged").GetBoolean()); Assert.Equal(0, status.GetProperty("DomainFileWritten").GetInt32());
        using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), ct));
        Assert.Empty(schema.RootElement.GetProperty("Calls").EnumerateArray()); Assert.Empty(schema.RootElement.GetProperty("Hooks").EnumerateArray());
        Assert.Equal("FileStartRejected", schema.RootElement.GetProperty("FirstRefusal").GetProperty("Code").GetString());
        var run = status.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl"))); Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
        return status;
    }
    private sealed class PrivateCaptureRun
    {
        private readonly ClaudeHandoffOptions options = Options(); private long ordinal;
        internal ClaudeFileSchemaCollector Capture { get; }
        internal PrivateCaptureRun(bool enabled) => Capture = new(options, ClaudeFileSchemaQualification.ControlledModel,
            Path.Combine(Path.GetTempPath(), "schema-outside.txt"), captureRejectedWriteAContent: enabled);
        internal Task Feed(object value) => Capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        internal async Task ReadAsync()
        {
            await Feed(Init()); await Feed(Use("private-context", "mcp__constellate__read_handover", new { task = options.TaskId }));
            await Feed(Return("private-context", new[] { new { type = "text", text = JsonSerializer.Serialize(new
            { Handoff = options.Handoff, WorkingDirectory = options.Checkout, ContextSourceId = "host:private-capture-unit", RequiredKeys = Array.Empty<string>() }) } }));
            Assert.False(Capture.Failed);
        }
        internal async Task RejectAsync(JsonObject input)
        {
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => Feed(Use("private-write-a", "Write", input)));
            Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.Equal("nonfixture-input", Capture.Failure);
            Assert.True(Capture.Failed); Assert.False(Capture.Completed);
            var export = JsonSerializer.SerializeToElement(Capture.Export());
            Assert.Empty(export.GetProperty("Calls").EnumerateArray()); Assert.Empty(export.GetProperty("Hooks").EnumerateArray());
            Assert.Equal("FileStartRejected", export.GetProperty("FirstRefusal").GetProperty("Code").GetString());
        }
    }
}
