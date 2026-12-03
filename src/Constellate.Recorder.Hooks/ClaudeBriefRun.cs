using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public enum ClaudeBriefModel { Sonnet, Haiku }

public sealed class ClaudeBriefOptions(StandardCliOptions launch, string checkout, string brief, ClaudeBriefModel model)
{
    internal StandardCliOptions Launch { get; } = launch;
    internal string Checkout { get; } = checkout;
    internal string Brief { get; } = brief;
    internal ClaudeBriefModel Model { get; } = model;
    internal string Policy => "Work only in the selected checkout, using the offered tools. Before changing files, list workspace rules for task " +
        JsonSerializer.Serialize(Launch.Key) + " and read any applicable rules. Keep protected configuration and ledger files untouched. " +
        "Finish with a concise report. Only the human can approve a rule.";

    internal void Validate()
    {
        if (Launch.Harness != StandardCliHarness.ClaudeCode || !Enum.IsDefined(Model) ||
            (Launch.BitdeerRoute is not null && Model != ClaudeBriefModel.Sonnet) ||
            !Path.IsPathFullyQualified(Checkout) || !Directory.Exists(Checkout) ||
            string.IsNullOrWhiteSpace(Brief) || Brief.Length > ContractLimits.MaxTaskBriefLength ||
            Path.GetExtension(Launch.Executable).ToLowerInvariant() is ".cmd" or ".bat" or ".ps1")
            throw new InvalidDataException("The Claude task launch is invalid.");
        _ = new UTF8Encoding(false, true).GetByteCount(Brief);
        StandardCliLaunch.RealPath(Checkout);
        StandardCliLaunch.RealPath(Launch.Executable);
        ClaudeFileCaptureFiles.Separate(Checkout, Launch.PrivateParent);
    }
}

public sealed record ClaudeBriefResult(StandardCliOutcome ProcessOutcome, bool StartRecorded, bool EndRecorded,
    int? ExitCode, string? ReportedModel, bool? ResultSucceeded, decimal? ClientCostUsd, bool CleanupConfirmed);

/// <summary>Records one original Claude process and bounded native metadata without retaining its transcript.</summary>
public static class ClaudeBriefRun
{
    public static async Task<ClaudeBriefResult> ExecuteAsync(ClaudeBriefOptions options, ClaudeEventSink sink, CancellationToken ct)
    {
        var launch = await StandardCliLaunch.PrepareBriefAsync(options, ct).ConfigureAwait(false);
        var binding = options.Launch.Binding;
        var run = Path.GetFileName(launch.Directory);
        var startRecorded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bridge = CliBridgeObserver.ObserveAsync(new(launch.Directory, run, settled.Task), CancellationToken.None);
        string? nativeSession = null;
        string? model = null;
        bool? succeeded = null;
        decimal? cost = null;
        var consumer = new CliFrameConsumer(AcceptAsync, () => false, () => succeeded.HasValue);
        var owner = new OwnedStandardCliRun(launch, consumer, persistRawOutput: false);
        var ownerClosed = false;
        StandardCliResult process;
        try
        {
            process = await owner.ExecuteAsync(async token =>
            {
                try
                {
                    await sink(Lifecycle(SceneKind.SessionStarted, DateTimeOffset.UtcNow,
                        new { role = "Coding", Task = new { id = options.Launch.Key } }), token).ConfigureAwait(false);
                    startRecorded.TrySetResult(true);
                }
                finally { startRecorded.TrySetResult(false); }
            }, ct).ConfigureAwait(false);
        }
        finally
        {
            startRecorded.TrySetResult(false);
            try { await owner.DisposeAsync().ConfigureAwait(false); settled.TrySetResult(); ownerClosed = true; }
            catch { settled.TrySetException(new IOException("The Claude task owner did not confirm closure.")); }
        }

        var bridgeClosed = false;
        try { bridgeClosed = (await bridge.ConfigureAwait(false)).OwnedClosed; }
        catch (Exception error) when (error is not OutOfMemoryException) { }
        var cleanupConfirmed = ownerClosed && process.ChildClosed && process.PipesDrained && (owner.ProcessId is null || bridgeClosed);
        var ended = false;
        if (cleanupConfirmed && startRecorded.Task.Result && owner.ExitObservedAt is { } exit && process.ExitCode is { } code)
        {
            try
            {
                await sink(Lifecycle(SceneKind.SessionEnded, exit, new { origin = "owned-cli-exit", exitCode = code }), CancellationToken.None).ConfigureAwait(false);
                ended = true;
            }
            catch (Exception error) when (error is not OutOfMemoryException) { }
        }
        return new(process.Outcome, startRecorded.Task.Result, ended, process.ExitCode, model, succeeded, cost, cleanupConfirmed);

        SceneEvent Lifecycle(SceneKind kind, DateTimeOffset at, object payload) => new(0, "task-run:" + binding.Session + ":" + kind,
            at, binding.Workspace, binding.Session, HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

        async Task AcceptAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset received)
        {
            using var document = JsonDocument.Parse(bytes);
            var item = document.RootElement;
            if (item.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Invalid Claude task frame.");
            var type = Label(item, "type");
            var subtype = Label(item, "subtype");
            if (!(type == "system" && subtype == "init") && type != "result") return;
            CliJson.RejectDuplicates(item);
            if (!await startRecorded.Task.ConfigureAwait(false)) return;
            var session = Label(item, "session_id") ?? throw new InvalidDataException("Missing Claude task session.");
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = ordinal, ["receivedAt"] = received,
                ["frameDigest"] = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes.Span)), ["frameBytes"] = bytes.Length,
                ["type"] = type, ["subtype"] = subtype, ["nativeSessionId"] = session
            };
            if (type == "system")
            {
                if (nativeSession is not null) throw new InvalidDataException("Repeated Claude task initialization.");
                var reportedModel = Label(item, "model");
                if (reportedModel is not null) cli["settings"] = new { model = reportedModel };
                await RecordFrameAsync(cli, ordinal, received).ConfigureAwait(false);
                nativeSession = session;
                model = reportedModel;
            }
            else
            {
                if (nativeSession != session || succeeded.HasValue) throw new InvalidDataException("Unbound Claude task result.");
                await RecordFrameAsync(cli, ordinal, received).ConfigureAwait(false);
                succeeded = subtype == "success" && item.TryGetProperty("is_error", out var error) && error.ValueKind == JsonValueKind.False;
                if (item.TryGetProperty("total_cost_usd", out var total) && total.ValueKind == JsonValueKind.Number &&
                    total.TryGetDecimal(out var amount) && amount >= 0) cost = amount;
            }
        }

        Task<RecordedEvent> RecordFrameAsync(Dictionary<string, object?> cli, long ordinal, DateTimeOffset received) => sink(new(0,
            SceneEventValidation.CliFrameSourceId(run, ordinal, SceneKind.HarnessObserved), received, binding.Workspace, binding.Session,
            HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new { Cli = cli })), ct);
    }

    private static string? Label(JsonElement item, string name) => item.TryGetProperty(name, out var value)
        ? SceneEventValidation.ReadCliSettingLabel(value) : null;
}
