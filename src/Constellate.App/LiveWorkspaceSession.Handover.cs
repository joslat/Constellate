using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;
using Constellate.Store.Relate;

namespace Constellate.App;

internal sealed record HandoverPreview(string Checkout, string Task, string Goal, HandoffGitStamp? Git,
    IReadOnlyList<DecisionSummary> Rules, string? Unavailable);
internal sealed record AppHandoverStatus(string Stage, string Message, bool Pending = false, bool Confirmed = false,
    bool CanRetry = false, bool Cancelled = false, HandoffAttempt? Attempt = null, ClaudeHandoffResult? Recipient = null);
internal sealed record HandoverRecipientInputs(ClaudeHandoffOptions Options, HandoffService Service,
    HandoffAttempt Attempt, Uri Address, StandardCliBinding Binding, string Checkout, string Token)
{ public override string ToString() => "One private hand-over recipient association"; }
internal interface IHandoverRecipient : IAsyncDisposable
{ Task<ClaudeHandoffResult> ExecuteAsync(CancellationToken ct); }

public sealed partial class LiveWorkspaceSession
{
    private readonly string? handoverExecutable;
    private readonly bool handoverFileTools;
    private string? handoverHostDll;
    private SourceRegistration? handoverRegistration;
    private string? handoverSecret;
    private Func<HandoverRecipientInputs, CancellationToken, Task<IHandoverRecipient>> handoverFactory = null!;
    private Func<HandoffService, HandoffAttempt, CancellationToken, Task<RecordedEvent>>? handoverAuthorizer;
    private Func<HandoffService, HandoffAttempt, string, IReadOnlyList<HandoffPacket>, CancellationToken, Task<RecordedEvent>>? handoverConfirmer;
    private Func<HandoffService, string, string, bool, CancellationToken, Task<HandoffAttempt>>? handoverCapture;
    private readonly List<Task> handoverTasks = [];
    private Task<HandoverPreview>? handoverPreviewTask;
    private HandoffGitStamp? handoverPreviewGit, handoverReviewedGit;
    private Task<AppHandoverStatus>? handoverTask;
    private IHandoverRecipient? handoverRecipient;
    private Task<ClaudeHandoffResult>? handoverExecution;
    private HandoffAttempt? handoverAttempt;
    private bool handoverReserved, handoverAuthorized, handoverAdmitted;
    private (string Source, string Note, bool Dirty)? handoverInput;
    private AppHandoverStatus handoverStatus = new("Not started", "Nothing moves without your explicit Start.");
    internal AppHandoverStatus HandoverStatus { get { lock (sync) return handoverStatus; } }
    internal bool HandoverConfigured => handoverExecutable is not null && Harness == HarnessId.Copilot;
    internal bool HandoverOffersFileTools => handoverFileTools;
    internal HandoffGitObservationStatus? HandoverGitObservations
    {
        get { HandoffService? service; lock (sync) service = host?.Handoffs; return service?.GitObservationStatus; }
    }
    private Task? handoverGitRetry;

    internal Task RetryHandoverGitObservationsAsync(CancellationToken ct = default)
    {
        lock (sync)
        {
            RequireHandoverLive(); ct.ThrowIfCancellationRequested();
            if (handoverGitRetry is { IsCompleted: false }) return handoverGitRetry;
            var service = host?.Handoffs ?? throw new InvalidOperationException("No owned Git observer is available.");
            var attempt = handoverAttempt ?? throw new InvalidOperationException("No original hand-over is available.");
            if (service.GitObservationStatus is not { Unavailable: true, Watching: false })
                throw new InvalidOperationException("The original Git observer is not ready for an explicit retry.");
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var original = Task.Run(async () =>
            {
                await gate.Task.ConfigureAwait(false);
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                await service.RetryGitObservationsAsync(attempt, cancellation.Token).ConfigureAwait(false);
            });
            handoverGitRetry = original; handoverTasks.Add(original); gate.SetResult(); return original;
        }
    }
    internal bool? HandoverTaskUnfinished => FixedCheckStatus.Recovery is { MeasurementAvailable: true, Passed: true } ? false :
        baselineCheckStatus is { MeasurementAvailable: true, Passed: false } ? true : null;
    internal IReadOnlyList<string> HandoverSourceSessions => codingSessions.Values.ToArray();

    private HandoffConfiguration? ConfigureHandover(string hostDll, IReadOnlyList<string> sources)
    {
        if (!HandoverConfigured) return null;
        handoverHostDll = hostDll;
        handoverSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        handoverRegistration = new(handoverSecret, "handover:" + Guid.NewGuid().ToString("N"),
            "session:" + Guid.NewGuid().ToString("N"), HarnessId.ClaudeCode, EventCapabilities.None, canUseTools: true);
        return new(storage.Checkout, TaskId, ConfiguredTaskGoal, handoverRegistration.Owner, sources, IsHandoverSourceQuiescent)
        {
            AllowFileObservations = handoverFileTools,
            AllowGitObservations = handoverFileTools,
            GitObservationCancellation = baselineLifetime.Token,
            AllowToolObservations = true,
            AllowRootHookObservations = true
        };
    }

    internal bool IsHandoverSourceQuiescent(string source)
    {
        lock (sync)
        {
            if (closed || !codingSessions.Values.Contains(source, StringComparer.Ordinal) ||
                new Task?[] { baselineTask, baselineCheckTask, baselineProposalTask, fixedSourceTask, fixedCheckTask }.Any(task => task is { IsCompleted: false })) return false;
            if (coding is null || coding.Status is not { Created: true, WasUncertain: false, ObservationOverflowed: false, ShutdownReturned: false } ||
                coding.RecordingStatus is not { AcceptedObservationsDrained: true, ReceiptsConfirmed: true, Unavailable: false }) return false;
            return new[] { coding.ImporterExecution, coding.ControlExecution, coding.ProposerExecution, coding.FixerExecution }
                .All(facts => facts is null || facts.State == CodingExecutionState.Closed);
        }
    }

    private void RequireHandoverLive()
    {
        ObjectDisposedException.ThrowIf(closed, this);
        if (!Controller.IsConnected || !Controller.FollowingLive || !Controller.FeedAvailable)
            throw new InvalidOperationException("Hand-over is available only in the owned current live workspace.");
    }
    private void RequireSourceWorkflowAdmission()
    { if (handoverReserved) throw new InvalidOperationException("The source is reserved by its original hand-over action."); }

    internal Task<HandoverPreview> PreviewHandoverAsync(CancellationToken ct = default)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<HandoverPreview> original;
        lock (sync)
        {
            RequireHandoverLive(); ct.ThrowIfCancellationRequested();
            if (handoverPreviewTask is { IsCompleted: false }) return handoverPreviewTask;
            original = Task.Run(async () =>
            {
                await gate.Task.ConfigureAwait(false);
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                var rules = await store!.ListDecisionsAsync(TaskId, cancellation.Token).ConfigureAwait(false);
                HandoffGitStamp? git = null; string? unavailable = null;
                try { git = await HandoffGitStamp.CaptureAsync(storage.Checkout, allowDirty: true, cancellation.Token).ConfigureAwait(false); }
                catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
                { unavailable = "A committed named branch in a supported selected repository is required. Detached, unborn or unsupported Git state cannot start."; }
                lock (sync) { RequireHandoverLive(); cancellation.Token.ThrowIfCancellationRequested(); handoverPreviewGit = git; }
                return new HandoverPreview(storage.Checkout, TaskId, ConfiguredTaskGoal, git, Array.AsReadOnly(rules.ToArray()), unavailable);
            });
            handoverPreviewTask = original; handoverTasks.Add(original);
        }
        gate.SetResult(); return original;
    }

    internal Task<AppHandoverStatus> StartHandoverAsync(string source, string exactNote, bool allowDirty, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(exactNote);
        lock (sync)
        {
            RequireHandoverLive(); ct.ThrowIfCancellationRequested();
            if (!HandoverConfigured) throw new InvalidOperationException("A separate supported Claude coding executable is not configured.");
            if (handoverInput is { } prior)
            {
                if (prior != (source, exactNote, allowDirty)) throw new InvalidOperationException("The original hand-over action is immutable; a new draft cannot replace it.");
                return handoverTask!;
            }
            if (!IsHandoverSourceQuiescent(source)) throw new InvalidOperationException("The owned source must be quiescent with confirmed drained observations.");
            handoverReviewedGit = handoverPreviewGit ?? throw new InvalidOperationException("Review a supported committed named-branch Git preview before Start.");
            handoverInput = (source, exactNote, allowDirty); handoverReserved = true;
            return PublishHandoverTask(ct);
        }
    }
    internal Task<AppHandoverStatus> RetryHandoverAcknowledgementAsync(CancellationToken ct = default)
    {
        lock (sync)
        {
            RequireHandoverLive(); ct.ThrowIfCancellationRequested();
            if (handoverTask is { IsCompleted: false }) return handoverTask;
            if (!handoverStatus.CanRetry || handoverAttempt is null) throw new InvalidOperationException("No original acknowledgement retry is available.");
            return PublishHandoverTask(ct);
        }
    }
    private Task<AppHandoverStatus> PublishHandoverTask(CancellationToken ct)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = Task.Run(async () => { await gate.Task.ConfigureAwait(false); return await CompleteHandoverAsync(ct).ConfigureAwait(false); });
        handoverTask = original; handoverTasks.Add(original);
        handoverStatus = handoverStatus with { Pending = true, CanRetry = false, Cancelled = false };
        gate.SetResult(); return original;
    }
    private async Task<AppHandoverStatus> CompleteHandoverAsync(CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        var token = cancellation.Token;
        var stage = "Capturing";
        var service = host!.Handoffs!;
        try
        {
            token.ThrowIfCancellationRequested();
            if (handoverAttempt is null)
            {
                stage = "Reviewing";
                await handoverReviewedGit!.RevalidateAsync(token).ConfigureAwait(false);
                stage = "Capturing";
                var input = handoverInput!.Value;
                handoverAttempt = await (handoverCapture is { } capture ? capture(service, input.Source, input.Note, input.Dirty, token) :
                    service.CaptureAsync(input.Source, input.Note, input.Dirty, token)).ConfigureAwait(false);
                PublishGuard(token);
                await handoverReviewedGit.RevalidateAsync(token).ConfigureAwait(false);
                PublishGuard(token);
                var capturedGit = handoverAttempt.Details.GetProperty("Git");
                if (capturedGit.GetProperty("repository").GetString() != handoverReviewedGit.Repository ||
                    capturedGit.GetProperty("folder").GetString() != handoverReviewedGit.Folder ||
                    capturedGit.GetProperty("branch").GetString() != handoverReviewedGit.Branch ||
                    capturedGit.GetProperty("commit").GetString() != handoverReviewedGit.Commit ||
                    capturedGit.GetProperty("dirty").GetBoolean() != handoverReviewedGit.Dirty)
                    throw new InvalidDataException("The captured Git context differs from the reviewed preview.");
            }
            if (handoverRecipient is null)
            {
                stage = "Preparing";
                var registration = handoverRegistration!;
                var binding = new StandardCliBinding(new Uri(host.Address, "mcp"), Workspace, registration.Session!, registration.Owner, handoverSecret!);
                var options = new ClaudeHandoffOptions(handoverExecutable!, dotnetPath, handoverHostDll!, RunDirectory,
                    storage.Checkout, TaskId, binding, handoverAttempt.Details,
                    (at, cancellation) => service.ObserveStartedAsync(handoverAttempt, at, cancellation),
                    (at, cancellation) => service.ObserveEndedAsync(handoverAttempt, at, cancellation),
                    cancellation => ReplaySession.ReadCanonicalAsync(store!, cancellation), service.ReadIssuedPacketAsync)
                {
                    AllowFileTools = handoverFileTools,
                    PersistRawOutput = true,
                    FileObservations = handoverFileTools ? new(typeof(ClaudeHandoffRun).Assembly.Location,
                        (observed, cancellation) => service.ObserveFileAsync(handoverAttempt, observed, cancellation)) : null,
                    ToolObservations = (observed, cancellation) => service.ObserveToolAsync(handoverAttempt, observed, cancellation),
                    RootHookObservations = new(typeof(ClaudeHandoffRun).Assembly.Location,
                        (observed, cancellation) => service.ObserveRootHookAsync(handoverAttempt, observed, cancellation))
                };
                handoverRecipient = await handoverFactory(new(options, service, handoverAttempt, host.Address, binding, storage.Checkout, handoverSecret!), token).ConfigureAwait(false);
            }
            PublishGuard(token);
            if (!handoverAuthorized)
            {
                stage = "Authorizing";
                var saved = await (handoverAuthorizer is { } controlled ? controlled(service, handoverAttempt, token) : service.AuthorizeAsync(handoverAttempt, token)).ConfigureAwait(false);
                PublishGuard(token);
                if (!MatchesHandover(saved, SceneKind.HandoffRequested) ||
                    !JsonElement.DeepEquals(saved.Event.Payload.GetProperty("Handoff"), handoverAttempt.Details)) throw new InvalidDataException("Hand-over authorization was not confirmed.");
                handoverAuthorized = true;
            }
            if (handoverExecution is null)
            {
                stage = "Admitting";
                await service.AdmitLaunchAsync(handoverAttempt, token).ConfigureAwait(false);
                handoverAdmitted = true; PublishGuard(token);
                stage = "Receiving";
                handoverExecution = handoverRecipient.ExecuteAsync(token);
            }
            stage = "Receiving";
            var result = await handoverExecution.ConfigureAwait(false);
            PublishGuard(token);
            if (!result.ReadsCorrelated || result.Observation is not { } observed || !result.StartRecorded)
                throw new InvalidDataException("Recipient context and rule receipts are not confirmed.");
            var packets = observed.RequiredKeys.Select(key => new HandoffPacket(key, observed.Reads.First(read => read.Key == key).Packet.Id)).ToArray();
            stage = "Confirming";
            var confirmed = await (handoverConfirmer is { } confirmer ? confirmer(service, handoverAttempt, observed.ContextSourceId, packets, token) :
                service.ConfirmNativeReadsAsync(handoverAttempt, observed.ContextSourceId, packets, token)).ConfigureAwait(false);
            PublishGuard(token);
            if (!MatchesHandover(confirmed, SceneKind.SessionContinued)) throw new InvalidDataException("The hand-over link was not confirmed.");
            if (!await ledger!.RefreshAsync(token).ConfigureAwait(false)) throw new IOException("The canonical ledger refresh is unavailable.");
            lock (sync)
            {
                PublishGuard(token);
                return handoverStatus = new("Confirmed", "Recipient context and current rule receipts confirmed. Task success is not reported.",
                    Confirmed: true, Attempt: handoverAttempt, Recipient: result);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            lock (sync)
            {
                var cancelled = closed || token.IsCancellationRequested || ct.IsCancellationRequested;
                handoverStatus = new(stage, cancelled ? "Hand-over cancelled or owner closed; retained facts do not imply success." :
                    "Hand-over unconfirmed at " + stage + ". The original action is retained; no new native attempt is started.",
                    CanRetry: !cancelled && handoverAttempt is not null && (stage == "Authorizing" && !handoverAdmitted || stage == "Confirming"),
                    Cancelled: cancelled, Attempt: handoverAttempt, Recipient: handoverExecution is { IsCompletedSuccessfully: true } ? handoverExecution.Result : null);
                if (cancelled) throw new OperationCanceledException(ct.IsCancellationRequested ? ct : baselineLifetime.Token);
                return handoverStatus;
            }
        }
    }
    private void PublishGuard(CancellationToken token)
    { lock (sync) { ObjectDisposedException.ThrowIf(closed, this); token.ThrowIfCancellationRequested(); } }
    private bool MatchesHandover(RecordedEvent record, SceneKind kind) => record.Event.Workspace == Workspace && record.Event.Kind == kind &&
        record.Event.Seq > 0 && record.Metadata.Projection == ProjectionDisposition.Applied && !string.IsNullOrWhiteSpace(record.Receipt.Id) &&
        record.Receipt.Seq == record.Event.Seq && record.Receipt.Workspace == Workspace && record.Receipt.SourceId == record.Event.SourceId &&
        record.Event.Payload.TryGetProperty("Handoff", out var handoff) && handoff.GetProperty("id").GetString() == handoverAttempt!.Id;
    private Task[] HandoverTasks() { lock (sync) return handoverTasks.ToArray(); }
    private static async Task<IHandoverRecipient> PrepareHandoverRecipientAsync(HandoverRecipientInputs input, CancellationToken ct) =>
        new NativeHandoverRecipient(await ClaudeHandoffRun.PrepareAsync(input.Options, ct).ConfigureAwait(false));
    private sealed class NativeHandoverRecipient(ClaudeHandoffRun run) : IHandoverRecipient
    {
        public Task<ClaudeHandoffResult> ExecuteAsync(CancellationToken ct) => run.ExecuteAsync(ct);
        public ValueTask DisposeAsync() => run.DisposeAsync();
    }
}
