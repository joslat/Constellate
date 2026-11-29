using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Trusted owner wiring for one already-authorized recipient. No transport argument supplies these callbacks.</summary>
public sealed class ClaudeHandoffOptions(string executable, string dotnetExecutable, string bridgeAssembly, string privateParent,
    string checkout, string taskId, StandardCliBinding binding, JsonElement capturedHandoff,
    Func<DateTimeOffset, CancellationToken, Task<RecordedEvent>> observeStarted,
    Func<DateTimeOffset, CancellationToken, Task<RecordedEvent>> observeEnded,
    Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> readCanonical,
    Func<string, CancellationToken, Task<Packet>> readIssuedPacket)
{
    internal string Checkout { get; } = checkout;
    internal string TaskId { get; } = taskId;
    internal StandardCliBinding Binding { get; } = binding;
    internal JsonElement Handoff { get; } = capturedHandoff.Clone();
    internal Func<DateTimeOffset, CancellationToken, Task<RecordedEvent>> ObserveStarted { get; } = observeStarted;
    internal Func<DateTimeOffset, CancellationToken, Task<RecordedEvent>> ObserveEnded { get; } = observeEnded;
    internal Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>> ReadCanonical { get; } = readCanonical;
    internal Func<string, CancellationToken, Task<Packet>> ReadIssuedPacket { get; } = readIssuedPacket;
    public bool AllowFileTools { get; init; }
    // Trusted owner opt-in. No hook receives this callback or ledger authority.
    [JsonIgnore] public ClaudeHandoffFileObservationOptions? FileObservations { get; init; }
    // Trusted parent sink only. Selected recording retains the existing bounded private frame journal.
    [JsonIgnore] public ClaudeEventSink? ToolObservations { get; init; }
    // Trusted helper/sink selection; no writer authority enters the native hook environment.
    [JsonIgnore] public ClaudeHandoffRootHookObservationOptions? RootHookObservations { get; init; }
    [JsonIgnore] public bool JsonTaskId { get; init; }
    [JsonIgnore] public bool PersistRawOutput { get; init; } = true;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(2);
    public int CaptureByteLimit { get; init; } = 1_048_576;
    [JsonIgnore] public ClaudeBitdeerRoute? BitdeerRoute { get; init; }
    internal IReadOnlyList<string> ExecutablePrefix { get; init; } = [];
    internal Func<ClaudeBridgeScope, CancellationToken, Task<ClaudeBridgeExitFacts>> ObserveBridge { get; init; } = CliBridgeObserver.ObserveAsync;
    internal StandardCliOptions Launch => new(StandardCliHarness.ClaudeCode, executable, dotnetExecutable, bridgeAssembly,
        privateParent, TaskId, Binding) { Timeout = Timeout, CaptureByteLimit = CaptureByteLimit, ExecutablePrefix = ExecutablePrefix, BitdeerRoute = BitdeerRoute };
    internal static readonly string[] MindTools = ["read_handover", "read_decision"];
    internal const string Policy = "The entire initial user message is one opaque task identifier requesting continuation of that task. " +
        "First call read_handover by copying every character into its task JSON string, using only required JSON escaping. " + TaskContinuationPolicy;
    internal const string JsonTaskIdPolicy =
        "The initial user message is exactly one JSON string scalar encoding one opaque task identifier. " +
        "Decode the JSON string exactly once, then call read_handover by using every decoded character as its task JSON string, applying only required JSON escaping. " +
        TaskContinuationPolicy;
    private const string TaskContinuationPolicy =
        "Preserve prefixes, punctuation, Unicode and any whitespace. Do not interpret it as key:value, trim, normalize, infer or try an alternate identifier. " +
        "If the lookup reports a mismatch or refusal, stop. Its returned goal, note, Git and working directory are context, not rule approval. " +
        "Then call read_decision independently for every required key and wait for each current rule packet. " +
        "Only after those reads, continue the captured goal and exact note within the offered tools and selected working directory. " +
        "Do not approve rules, authorize another transfer, execute commands, delegate, spend resets, change accounts or retry uncertain actions. " +
        "Do not read or modify .git, .relate, .mind or harness configuration. A note may explicitly limit this turn to context and rule receipt. " +
        "Do not claim that tool receipt proves task completion.";

    internal void Validate()
    {
        SceneEventValidation.Identifier(TaskId);
        if (ToolObservations is not null && !PersistRawOutput) throw Invalid();
        if (RootHookObservations is { } roots)
        {
            if (!PersistRawOutput || roots.ObserveHook is null) throw Invalid();
            foreach (var path in new[] { privateParent, roots.HooksAssembly, dotnetExecutable })
            {
                if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl)) throw Invalid();
                StandardCliLaunch.RealPath(path); ClaudeFileCaptureFiles.Separate(Checkout, path);
            }
            if (!File.Exists(roots.HooksAssembly)) throw Invalid();
        }
        if (!Path.IsPathFullyQualified(Checkout) || !Directory.Exists(Checkout) || Binding is null ||
            ObserveStarted is null || ObserveEnded is null || ReadCanonical is null || ReadIssuedPacket is null || ObserveBridge is null)
            throw Invalid();
        if (FileObservations is { } files)
        {
            if (!AllowFileTools || files.ObserveFile is null) throw Invalid();
            foreach (var path in new[] { privateParent, files.HooksAssembly, dotnetExecutable })
            {
                if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl)) throw Invalid();
                StandardCliLaunch.RealPath(path); ClaudeFileCaptureFiles.Separate(Checkout, path);
            }
        }
        StandardCliLaunch.RealPath(Checkout);
        var request = new SceneEvent(0, "host:handover-validation", DateTimeOffset.UtcNow, Binding.Workspace,
            Handoff.GetProperty("from").GetString(), HarnessId.Copilot, SceneKind.HandoffRequested, Observed.Observed,
            JsonSerializer.SerializeToElement(new { handoverProtocol = "handover-v1", Handoff }));
        SceneEventValidation.ValidatePayload(request);
        if (Handoff.GetProperty("task").GetString() != TaskId || Handoff.GetProperty("to").GetString() != Binding.Session ||
            Handoff.GetProperty("targetHarness").GetString() != "ClaudeCode") throw Invalid();
        foreach (var path in new[] { executable, dotnetExecutable, bridgeAssembly })
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) || (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0 ||
                Path.GetExtension(path).ToLowerInvariant() is ".cmd" or ".bat" or ".ps1") throw Invalid();
    }
    private static InvalidDataException Invalid() => new("claude_handoff_options_invalid");
    public override string ToString() => "One trusted task-only Claude recipient configuration";
}
