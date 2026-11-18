using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

internal sealed record ResetBalanceSaveResult(bool Saved, string Message);
internal sealed record ResetBalanceMutation(bool Pending, bool Cancelled, string? Message, ClaudeResetBalanceAttempt? Unconfirmed);

public sealed partial class LiveWorkspaceSession
{
    private readonly List<Task<ResetBalanceSaveResult>> resetBalanceTasks = [];
    private Task<ResetBalanceSaveResult>? resetBalanceTask;
    private ClaudeResetBalanceAttempt? resetBalanceAttempt;
    private bool resetBalanceCancelled;
    private string? resetBalanceMessage;
    private Func<EnteredResetBalanceService, ClaudeResetBalanceAttempt, CancellationToken, Task<RecordedEvent>>? resetBalanceSaver;

    internal ResetBalanceMutation ResetBalanceMutation
    {
        get { lock (sync) return new(resetBalanceTask is { IsCompleted: false }, resetBalanceCancelled, resetBalanceMessage, resetBalanceAttempt); }
    }

    internal Task<ResetBalanceSaveResult> SaveResetBalanceAsync(ClaudeResetBalanceInput input, CancellationToken ct = default) =>
        StartResetBalanceSave(input, retry: false, ct);

    internal Task<ResetBalanceSaveResult> RetryResetBalanceAsync(CancellationToken ct = default) =>
        StartResetBalanceSave(null, retry: true, ct);

    private Task<ResetBalanceSaveResult> StartResetBalanceSave(ClaudeResetBalanceInput? input, bool retry, CancellationToken ct)
    {
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<ResetBalanceSaveResult> original;
        ClaudeResetBalanceAttempt attempt;
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            ct.ThrowIfCancellationRequested();
            if (!Controller.IsConnected || !Controller.FollowingLive || !Controller.FeedAvailable)
                throw new InvalidOperationException("Entered balances can be saved only in the owned current live workspace.");
            if (resetBalanceTask is { IsCompleted: false })
                throw new InvalidOperationException("The original balance save is still being settled.");
            if (!retry && resetBalanceAttempt is not null)
                throw new InvalidOperationException("Retry the original unconfirmed entry before saving or clearing another balance.");
            attempt = retry ? resetBalanceAttempt ?? throw new InvalidOperationException("No unconfirmed entry is retained.") :
                host!.ResetBalances.Capture(input!);
            resetBalanceAttempt = attempt; resetBalanceCancelled = false; resetBalanceMessage = "Saving your entered balance…";
            original = Task.Run(async () =>
            {
                await admitted.Task.ConfigureAwait(false);
                return await CompleteResetBalanceSaveAsync(attempt, ct).ConfigureAwait(false);
            });
            resetBalanceTask = original; resetBalanceTasks.Add(original);
        }
        admitted.SetResult();
        return original;
    }

    private async Task<ResetBalanceSaveResult> CompleteResetBalanceSaveAsync(ClaudeResetBalanceAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try
        {
            cancellation.Token.ThrowIfCancellationRequested();
            var service = host!.ResetBalances;
            var saved = await (resetBalanceSaver is { } controlled ? controlled(service, attempt, cancellation.Token) :
                service.SaveAsync(attempt, cancellation.Token)).ConfigureAwait(false);
            cancellation.Token.ThrowIfCancellationRequested();
            if (!MatchesResetBalanceReceipt(saved, attempt)) throw new InvalidDataException("The entered balance receipt does not match its captured action.");
            var refreshed = await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false);
            lock (sync)
            {
                if (closed) throw new OperationCanceledException(baselineLifetime.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                resetBalanceAttempt = null;
                resetBalanceMessage = refreshed ? "Your entered balance was saved." : "Your entered balance was saved; ledger refresh is unavailable.";
                return new(true, resetBalanceMessage);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            lock (sync)
            {
                if (closed || ct.IsCancellationRequested || baselineLifetime.IsCancellationRequested)
                {
                    resetBalanceCancelled = true;
                    resetBalanceMessage = "Saving was interrupted. Its outcome is unconfirmed; the original entry is retained.";
                    throw new OperationCanceledException(ct.IsCancellationRequested ? ct : baselineLifetime.Token);
                }
                else
                {
                    resetBalanceMessage = "Saving was not confirmed. Retry keeps the same entered fields, identity and date.";
                    return new(false, resetBalanceMessage);
                }
            }
        }
    }

    private Task<ResetBalanceSaveResult>[] ResetBalanceTasks()
    { lock (sync) return resetBalanceTasks.ToArray(); }

    private bool MatchesResetBalanceReceipt(RecordedEvent saved, ClaudeResetBalanceAttempt attempt)
    {
        var observed = saved.Event;
        if (saved.Metadata.Projection != ProjectionDisposition.Applied || observed.Workspace != Workspace || observed.SourceId != attempt.SourceId ||
            !observed.At.EqualsExact(attempt.EnteredAt) || observed.Seq <= 0 || saved.Receipt.Seq != observed.Seq ||
            saved.Receipt.SourceId != attempt.SourceId || saved.Receipt.Workspace != Workspace || string.IsNullOrWhiteSpace(saved.Receipt.Id) ||
            observed.Kind != SceneKind.SettingsChanged || !observed.Payload.TryGetProperty("resetBalanceProtocol", out var protocol) ||
            protocol.GetString() != "claude-user-reset-v1" || !SceneEventValidation.ValidatePayload(observed)) return false;
        var balance = observed.Payload.GetProperty("ResetBalance"); var input = attempt.Input;
        return balance.GetProperty("kind").GetString() == input.Kind && balance.GetProperty("expiry").GetString() == input.Expiry &&
            (balance.GetProperty("count").ValueKind == System.Text.Json.JsonValueKind.Null ? input.Count is null : balance.GetProperty("count").GetInt64() == input.Count) &&
            (balance.GetProperty("expiresAt").ValueKind == System.Text.Json.JsonValueKind.Null ? input.ExpiresAt is null :
                input.ExpiresAt is { } expiry && balance.GetProperty("expiresAt").GetDateTimeOffset().EqualsExact(expiry));
    }
}
