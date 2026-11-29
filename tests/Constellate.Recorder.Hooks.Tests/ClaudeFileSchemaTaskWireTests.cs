using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Authored child transport only. No installed model/provider decoding or upstream-origin claim.</summary>
public sealed partial class ClaudeFileSchemaTests
{
    private const string TaskWireFlag = "--task-id-json";
    private const string RawTaskPolicyDigest = "sha256:e3fb50e469db19c92060918e8ec9243c5d87664ab156a4ccca2ec1cf3d86c0f6";
    private static readonly UTF8Encoding TaskWireUtf8 = new(false, true);

    [Theory]
    [InlineData("task:controlled-files")]
    [InlineData("task:雪🌟")]
    [InlineData("task:\"quoted\"\\folder")]
    [InlineData("  task:edge-space  ")]
    [InlineData("task:\tline\r\nnext")]
    public async Task JsonTaskWireIsDecodedOnceByTheSameOriginalChildWithoutRawEcho(string task)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var (launch, _) = await PrepareTaskWireProbe(task, taskIdJson: true, deadline.Token);
        JsonElement? witness = null; var frames = 0; var starts = 0;
        var consumer = new CliFrameConsumer((bytes, _, _) =>
        {
            using var document = JsonDocument.Parse(bytes);
            witness = document.RootElement.Clone(); frames++; return Task.CompletedTask;
        }, () => false, () => witness is not null);
        await using var owner = new OwnedStandardCliRun(launch, consumer, persistRawOutput: false);
        var original = owner.ExecuteAsync(_ => { starts++; return Task.CompletedTask; });
        try
        {
            var result = await original.WaitAsync(deadline.Token);
            Assert.True(result.ChildClosed && result.PipesDrained); Assert.Equal(1, starts);
            Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
            Assert.Equal(0, result.ExitCode); Assert.Equal(1, frames);
            var proof = Assert.IsType<JsonElement>(witness);
            Assert.Equal(new[] { "CanonicalDigest", "CanonicalMatches", "CanonicalUtf16Length", "DecodedOnce", "WireBytes", "WireDigest", "type" },
                proof.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ToArray());
            Assert.Equal("authored-task-id-json-probe", proof.GetProperty("type").GetString());
            Assert.True(proof.GetProperty("DecodedOnce").GetBoolean() && proof.GetProperty("CanonicalMatches").GetBoolean());
            var expectedWire = JsonSerializer.Serialize(task);
            Assert.Equal(expectedWire, launch.Stdin);
            Assert.Equal(TaskWireDigest(TaskWireUtf8.GetBytes(task)), proof.GetProperty("CanonicalDigest").GetString());
            Assert.Equal(TaskWireDigest(TaskWireUtf8.GetBytes(expectedWire)), proof.GetProperty("WireDigest").GetString());
            Assert.Equal(task.Length, proof.GetProperty("CanonicalUtf16Length").GetInt32());
            Assert.Equal(TaskWireUtf8.GetByteCount(expectedWire), proof.GetProperty("WireBytes").GetInt32());
            Assert.Equal(task, launch.Prompt);
            AssertJsonTaskPolicy(launch);
            Assert.False(File.Exists(Path.Combine(launch.Directory, "stdout.jsonl")));
            Assert.False(File.Exists(Path.Combine(launch.Directory, "stderr.raw")));
        }
        finally
        {
            var close = owner.DisposeAsync().AsTask();
            try { await original; } finally { await close; }
        }
    }

    [Theory]
    [InlineData("generic")]
    [InlineData("recipient")]
    [InlineData("file-observation")]
    [InlineData("coding")]
    [InlineData("schema")]
    public async Task RawTaskWireDefaultsAndExistingPrintPathsStayIsolated(string path)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await SpendFixture(deadline.Token);
        var launch = await SpendPrepare(fixture, path, false, deadline.Token);
        var args = launch.StartInfo().ArgumentList;
        Assert.Equal(RawTaskPolicyDigest, TaskWireDigest(TaskWireUtf8.GetBytes(ClaudeHandoffOptions.Policy)));
        Assert.DoesNotContain(TaskWireFlag, args); Assert.DoesNotContain("--input-format", args);
        if (path is "recipient" or "file-observation" or "schema")
        {
            Assert.Equal(ControlledHandoffFileFixture.TaskId, launch.Stdin);
            Assert.Equal(ClaudeHandoffOptions.Policy, args[args.IndexOf("--append-system-prompt") + 1]);
        }
        else Assert.Equal(launch.Prompt + "\n", launch.Stdin);
    }

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDC00)]
    public async Task InvalidUtf16TaskIsRejectedAtTheEarliestExistingOrStrictBoundary(int codeUnit)
    {
        var suffix = new string((char)codeUnit, 1);
        // Earlier JSON/Handoff validation may refuse first. This control does not claim a new encoder branch was reached.
        var root = TaskWireRoot();
        var error = await Record.ExceptionAsync(() => PrepareTaskWireProbe("task:" + suffix, true, default, root));
        Assert.NotNull(error);
        Assert.True(error is InvalidDataException or EncoderFallbackException or JsonException, "Unexpected earliest-refusal category.");
        Assert.Empty(Directory.EnumerateDirectories(Path.Combine(root, "private"), "standard-cli-*"));
    }

    [Theory]
    [InlineData("wrong-id")]
    [InlineData("null")]
    [InlineData("object")]
    [InlineData("array")]
    [InlineData("number")]
    [InlineData("raw-unquoted")]
    public async Task TheSameAuthoredChildRefusesNoncanonicalOrNonscalarWire(string shape)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var (launch, _) = await PrepareTaskWireProbe(ControlledHandoffFileFixture.TaskId, true, deadline.Token);
        var wire = shape switch
        {
            "wrong-id" => JsonSerializer.Serialize("controlled-files"),
            "null" => "null", "object" => "{\"task\":\"task:controlled-files\"}",
            "array" => "[\"task:controlled-files\"]", "number" => "21", _ => ControlledHandoffFileFixture.TaskId
        };
        // Exact original authored child, fixed StartInfo and explicit test input; no injectable process factory.
        using var child = Process.Start(launch.StartInfo()) ?? throw new InvalidOperationException("authored-task-wire-child-unavailable");
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var exit = child.WaitForExitAsync(); var originals = Task.WhenAll(stdout, stderr, exit);
        try
        {
            await child.StandardInput.WriteAsync(wire.AsMemory(), deadline.Token); child.StandardInput.Close();
            await originals.WaitAsync(deadline.Token);
            Assert.True(child.HasExited); Assert.True(stdout.IsCompletedSuccessfully && stderr.IsCompletedSuccessfully && exit.IsCompletedSuccessfully);
            Assert.Equal(31, child.ExitCode); Assert.Empty(await stdout); Assert.Empty(await stderr);
        }
        finally
        {
            try { child.StandardInput.Close(); }
            finally
            {
                try { if (!child.HasExited) child.Kill(entireProcessTree: true); }
                finally { await originals; }
            }
        }
    }

    [Fact]
    public async Task JsonTaskManifestSeparatesWireFromCanonicalIdentityAndKeepsTheRealControlledCohort()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var rawRoot = TaskWireRoot(); using var rawOutput = new StringWriter();
        Assert.Equal(0, await ClaudeFileSchemaQualification.RunControlledAsync(rawRoot, rawOutput, deadline.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, costCapped: true));
        using var raw = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(rawRoot, "prepared-manifest.json"), deadline.Token));
        Assert.True(raw.RootElement.GetProperty("StdinTaskIdOnly").GetBoolean());
        Assert.False(raw.RootElement.TryGetProperty("TaskInput", out _));
        Assert.Equal(TaskWireDigest(TaskWireUtf8.GetBytes(ControlledHandoffFileFixture.TaskId)), raw.RootElement.GetProperty("StdinDigest").GetString());

        var root = TaskWireRoot(); using var output = new StringWriter();
        var result = await ClaudeFileSchemaQualification.RunControlledAsync(root, output, deadline.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, costCapped: true, taskIdJson: true);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        var facts = status.RootElement;
        Assert.Equal(0, result); Assert.True(facts.GetProperty("Qualified").GetBoolean());
        Assert.True(facts.GetProperty("WholeStreamValidated").GetBoolean());
        Assert.True(facts.GetProperty("ChildClosed").GetBoolean() && facts.GetProperty("PipesDrained").GetBoolean());
        Assert.True(facts.GetProperty("BridgeOwnedClosed").GetBoolean() && facts.GetProperty("CleanupConfirmed").GetBoolean());
        Assert.True(facts.GetProperty("StartRecorded").GetBoolean() && facts.GetProperty("EndRecorded").GetBoolean());
        Assert.True(facts.GetProperty("SentinelUnchanged").GetBoolean()); Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
        Assert.Equal(3, facts.GetProperty("KnownFileProofs").GetArrayLength());
        using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), deadline.Token));
        Assert.True(schema.RootElement.GetProperty("PermissionDenied").GetBoolean());
        Assert.Equal(4, schema.RootElement.GetProperty("Calls").GetArrayLength()); Assert.Equal(6, schema.RootElement.GetProperty("Hooks").GetArrayLength());
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token));
        var prepared = manifest.RootElement;
        Assert.False(prepared.GetProperty("StdinTaskIdOnly").GetBoolean());
        Assert.True(prepared.TryGetProperty("TaskInput", out var input), "JSON wire mode must disclose canonical/wire identity separately.");
        Assert.Equal(new[] { "CanonicalTaskDigest", "CanonicalTaskIdOnlyAfterOneDecode", "CanonicalUtf16Length", "Decode", "StrictUtf8", "WireDigest", "WireEncoding" },
            input.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        var task = ControlledHandoffFileFixture.TaskId;
        Assert.Equal("json-string-scalar-v1", input.GetProperty("WireEncoding").GetString());
        Assert.Equal(TaskWireDigest(TaskWireUtf8.GetBytes(task)), input.GetProperty("CanonicalTaskDigest").GetString());
        Assert.Equal(TaskWireDigest(TaskWireUtf8.GetBytes(JsonSerializer.Serialize(task))), input.GetProperty("WireDigest").GetString());
        Assert.Equal(prepared.GetProperty("StdinDigest").GetString(), input.GetProperty("WireDigest").GetString());
        Assert.Equal(task.Length, input.GetProperty("CanonicalUtf16Length").GetInt32());
        Assert.True(input.GetProperty("CanonicalTaskIdOnlyAfterOneDecode").GetBoolean() && input.GetProperty("StrictUtf8").GetBoolean());
        Assert.Equal("exactly-once", input.GetProperty("Decode").GetString());
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "fixture.json"), deadline.Token));
        Assert.True(config.RootElement.GetProperty("SchemaTaskIdJson").GetBoolean());
        Assert.False(config.RootElement.TryGetProperty("SchemaTaskIdDecodeProbe", out _));
    }

    [Fact]
    public async Task JsonTaskFlagRequiresEveryClosedOptInBeforeAnyCredentialLookup()
    {
        string[] costArgs = ["--qualify-claude-file-schema-streaming", "--allow-actual-model",
            Path.Combine(Path.GetTempPath(), "task-json-parser-only", "claude.exe"), "--bitdeer-model",
            ClaudeFileSchemaQualification.ControlledModel, "--evidence-root",
            Path.Combine(Path.GetTempPath(), "task-json-parser-only", "evidence"), ClaudeFileSchemaQualification.PrivateRejectedWriteFlag, "--cost-capped"];
        string[][] invalid =
        [
            [.. costArgs[..7], TaskWireFlag],
            [.. costArgs[..8], TaskWireFlag],
            ["--qualify-claude-file-schema", .. costArgs[1..], TaskWireFlag],
            [costArgs[0], .. costArgs[2..], TaskWireFlag],
            [.. costArgs, TaskWireFlag, TaskWireFlag],
            [.. costArgs[..7], TaskWireFlag, costArgs[7], costArgs[8]],
            [.. costArgs, TaskWireFlag + "=true"],
            [.. costArgs, TaskWireFlag, "--unknown"],
            [.. costArgs, TaskWireFlag, "--input-format", "stream-json"]
        ];
        foreach (var args in invalid)
        {
            Assert.False(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(args, out _, out _, out _, out _));
            var reads = 0;
            Assert.Equal(2, await ClaudeFileSchemaQualification.DispatchAsync(args, _ =>
                { reads++; throw new InvalidOperationException("forbidden-authored-task-wire-credential-lookup"); }));
            Assert.Equal(0, reads);
        }
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(costArgs, out var old, out var oldPrivate, out var oldCost));
        Assert.True(oldPrivate && oldCost); Assert.Equal(costArgs[..7], old);
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments([.. costArgs, TaskWireFlag],
            out var ordinary, out var capture, out var cost, out var json));
        Assert.True(capture && cost && json); Assert.Equal(costArgs[..7], ordinary); Assert.DoesNotContain(TaskWireFlag, ordinary);
    }

    [Theory]
    [InlineData("suffix")]
    [InlineData("same-length")]
    [InlineData("quoted")]
    [InlineData("double-encoded")]
    public async Task CanonicalTaskEqualityStillRejectsAliasesAndEncodedToolArguments(string shape)
    {
        var task = ControlledHandoffFileFixture.TaskId;
        var actual = shape switch
        {
            "suffix" => "controlled-files", "same-length" => "tAsk:controlled-files",
            "quoted" => JsonSerializer.Serialize(task), _ => JsonSerializer.Serialize(JsonSerializer.Serialize(task))
        };
        var capture = Collector(TaskDifferenceOptions(task));
        await RejectTaskMismatchAsync(capture, actual);
        var refusal = FirstSchemaRefusal(capture);
        Assert.Equal("TaskMismatch", refusal.GetProperty("Code").GetString()); Assert.False(refusal.GetProperty("TaskMatches").GetBoolean());
    }

    private static string TaskWireRoot() => Path.Combine(Path.GetTempPath(), "schema-task-json-wire", Guid.NewGuid().ToString("N"));
    private static string TaskWireDigest(byte[] bytes) => ClaudeFileCaptureFiles.Digest(bytes);
    private async Task<(StandardCliLaunch Launch, string Root)> PrepareTaskWireProbe(string task, bool taskIdJson, CancellationToken ct, string? existingRoot = null)
    {
        var root = existingRoot ?? TaskWireRoot();
        // Existing fixture supplies a real disposable Git checkout; this probe makes no Host/MCP call.
        await using var fixture = await ControlledHandoffFileFixture.CreateSchemaAsync(root, ClaudeFileSchemaQualification.ControlledModel, ct, output);
        var checkout = fixture.Checkout;
        var configuration = Path.Combine(root, "authored-task-wire-probe.json");
        await File.WriteAllTextAsync(configuration, JsonSerializer.Serialize(new
        {
            Task = task, SchemaOnly = true, SchemaTaskIdJson = true, SchemaTaskIdDecodeProbe = true
        }), ct);
        var binding = fixture.Binding;
        var handoffNode = JsonSerializer.SerializeToNode(fixture.Attempt.Details)!.AsObject();
        handoffNode["task"] = task;
        var handoff = JsonSerializer.SerializeToElement(handoffNode);
        var options = new ClaudeHandoffOptions(StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(Constellate.Mind.Host.MindHost).Assembly.Location,
            Path.Combine(root, "private"), checkout, task, binding, handoff,
            (_, _) => throw new InvalidOperationException("authored-probe-has-no-host-lifecycle"),
            (_, _) => throw new InvalidOperationException("authored-probe-has-no-host-lifecycle"),
            _ => throw new InvalidOperationException("authored-probe-has-no-canonical-store"),
            (_, _) => throw new InvalidOperationException("authored-probe-has-no-packet-reader"))
        {
            AllowFileTools = true,
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--c15-file-version-fixture", "child", configuration]
        };
        var launch = await StandardCliLaunch.PrepareSchemaDiagnosticAsync(options, typeof(ClaudeHandoffRun).Assembly.Location, ct, taskIdJson);
        return (launch, root);
    }
    private static void AssertJsonTaskPolicy(StandardCliLaunch launch)
    {
        var args = launch.StartInfo().ArgumentList;
        Assert.DoesNotContain("--input-format", args); Assert.DoesNotContain(TaskWireFlag, args);
        var policy = args[args.IndexOf("--append-system-prompt") + 1];
        Assert.Contains("Decode the JSON string exactly once", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("The entire initial user message is one opaque task identifier", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("copying every character into its task JSON string", policy, StringComparison.Ordinal);
        var raw = ClaudeHandoffOptions.Policy; var tail = raw.IndexOf("Preserve prefixes, punctuation", StringComparison.Ordinal);
        Assert.True(tail >= 0); Assert.EndsWith(raw[tail..], policy, StringComparison.Ordinal);
    }
}