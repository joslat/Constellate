using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal sealed record OwnedBriefRequest(WorkspaceTaskAttempt Task, ClaudeBriefModel Model, bool RuleReadOnly = false);
internal sealed record OwnedBriefOutcome(string TaskId, string SessionId, ClaudeBriefResult Facts);

public sealed partial class LiveWorkspaceSession
{
    private readonly string? briefExecutable;
    private readonly ClaudeBitdeerRoute? briefRoute;
    private readonly Dictionary<string, Task<OwnedBriefOutcome>> briefAttempts = new(StringComparer.Ordinal);
    private Task<OwnedBriefOutcome>? latestBrief;
    private bool briefCleanupUnconfirmed;
    private string? activeBriefTask;
    private string? activeBriefSession;
    private CancellationTokenSource? briefStop;
    private ClaudeBriefSession? activeBriefInteraction;
    internal event Action? OwnedBriefActivityChanged;

    internal bool SupportsBriefs => briefExecutable is not null;

    internal Task<byte[]?> ReadOwnedFileSourceAsync(RecordedEvent observation, string artifact, CancellationToken ct) =>
        ClaudeBriefSource.ReadAsync(Path.GetDirectoryName(RunDirectory)!, storage.Checkout, observation, artifact, ct);

    internal string? OwnedBriefLiveStatus
    {
        get
        {
            lock (sync)
            {
                if (latestBrief?.IsCompleted != false || activeBriefSession is null ||
                    ledger?.Controller.Scene.Sessions.ContainsKey(activeBriefSession) != true) return null;
                var activity = activeBriefInteraction!.Activity;
                return activity.CanFollowUp ? "Claude Code is ready for a follow-up."
                    : activity.CanInterrupt ? "Claude Code is working on the current turn."
                    : "Claude Code session is open.";
            }
        }
    }
    internal bool CanStartBrief
    {
        get
        {
            lock (sync) return SupportsBriefs && !closed && !briefCleanupUnconfirmed && latestBrief?.IsCompleted != false &&
                briefEnd?.IsCompleted != false &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true };
        }
    }

    internal OwnedBriefRequest CaptureBrief(string text, ClaudeBriefModel model, bool ruleReadOnly = false)
    {
        if (!CanStartBrief || !Enum.IsDefined(model) || (briefRoute is not null && model != ClaudeBriefModel.Sonnet))
            throw new InvalidOperationException("Starting an owned Claude Code session is unavailable.");
        return new(host!.WorkspaceTasks.Capture(text), model, ruleReadOnly);
    }

    internal Task<OwnedBriefOutcome> StartBriefAsync(OwnedBriefRequest request, CancellationToken ct)
    {
        lock (sync)
        {
            if (briefAttempts.TryGetValue(request.Task.TaskId, out var original)) return original;
            if (!CanStartBrief) throw new InvalidOperationException("An owned task session cannot start at this position.");
            ct.ThrowIfCancellationRequested();
            briefStop?.Dispose();
            var stop = new CancellationTokenSource();
            briefStop = stop;
            activeBriefTask = request.Task.TaskId;
            activeBriefSession = null;
            var interaction = new ClaudeBriefSession();
            activeBriefInteraction = interaction;
            pendingSessionCommand = null;
            pendingEnd = null;
            endDispatched = false;
            var started = Task.Run(() => RunBriefAsync(request, interaction, stop.Token, ct), CancellationToken.None);
            briefAttempts.Add(request.Task.TaskId, started);
            return latestBrief = started;
        }
    }

    private async Task<OwnedBriefOutcome> RunBriefAsync(OwnedBriefRequest request, ClaudeBriefSession interaction, CancellationToken stop, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, stop, baselineLifetime.Token);
        var token = cancellation.Token;
        var selection = await WorkspaceSelection.OpenAsync(storage.Checkout, token).ConfigureAwait(false);
        if (!await storage.MatchesAsync(selection, token).ConfigureAwait(false))
            throw new InvalidDataException("The selected workspace identity changed before launch.");
        using var scope = await host!.OpenTaskSessionAsync(request.Task, token, ruleReadOnly: request.RuleReadOnly).ConfigureAwait(false);
        lock (sync) activeBriefSession = scope.SessionId;
        var binding = new StandardCliBinding(new Uri(host.Address, "mcp"), Workspace, scope.SessionId, scope.GrantId, scope.Token);
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, briefExecutable!, dotnetPath, typeof(MindHost).Assembly.Location,
            Path.Combine(RunDirectory, "owned-briefs"), request.Task.TaskId, binding)
        { BitdeerRoute = briefRoute, Timeout = TimeSpan.FromMinutes(3) };
        var options = new ClaudeBriefOptions(launch, storage.Checkout, request.Task.Brief, request.Model)
        {
            FileCaptureAssembly = request.RuleReadOnly ? null : typeof(ClaudeBriefRun).Assembly.Location,
            Interaction = interaction, RuleReadOnly = request.RuleReadOnly, CaptureReplies = true
        };
        interaction.ActivityChanged += OnOwnedBriefActivityChanged;
        ClaudeBriefResult facts;
        try { facts = await ClaudeBriefRun.ExecuteAsync(options, scope.RecordAsync, token).ConfigureAwait(false); }
        finally { interaction.ActivityChanged -= OnOwnedBriefActivityChanged; }
        if (!facts.CleanupConfirmed) lock (sync) briefCleanupUnconfirmed = true;
        return new(request.Task.TaskId, scope.SessionId, facts);
    }

    private void OnOwnedBriefActivityChanged() => OwnedBriefActivityChanged?.Invoke();
}
