using Constellate.Contracts;

namespace Constellate.Recorder.Ahp;

public sealed partial class CopilotCodingRun
{
    private readonly CodingHttpInferenceGate inference = new();
    private Attempt? activeAttempt;
    private bool executionPoisoned;
    /// <summary>Trusted application association only. Grants no authority, performs no send and cannot change an admitted attempt.</summary>
    public void BindProposerEvidence(OwnedCodingContext context, string checkId, string artifactId)
    {
        lock (state)
        {
            ThrowIfStopping(); var slot = RequireHandle(context);
            if (slot.Role != CodingRole.Proposer || slot.Execution is not null || slot.Owner!.Status.Deleted)
                throw new InvalidOperationException("Only the untouched original Proposer can bind its evidence.");
            if (!CodingEvidenceRead.Identifier(checkId) || !CodingEvidenceRead.Identifier(artifactId))
                throw new ArgumentException("Bounded nonblank evidence identities are required.");
            var binding = new CodingEvidenceBinding(checkId, artifactId);
            if (slot.EvidenceBinding is not null && slot.EvidenceBinding != binding)
                throw new InvalidOperationException("The original evidence association cannot change.");
            slot.EvidenceBinding = binding;
        }
    }
    public async Task<CodingExecutionFacts> ExecuteOnceAsync(OwnedCodingContext context, string instruction, CancellationToken ct = default)
    {
        ThrowIfStopping(); using var deadline = Deadline(ct, limits.ExecutionTimeout);
        await operations.WaitAsync(deadline.Token);
        Slot slot; Attempt attempt; Attempt? reserved = null;
        try
        {
            slot = RequireHandle(context);
            lock (state)
            {
                if (slot.Execution is not null || activeAttempt is not null || executionPoisoned)
                    throw new InvalidOperationException("One original execution attempt per role is permitted.");
                attempt = new(slot.Role, deadline.Token, slot.EvidenceBinding); slot.Execution = reserved = attempt;
                if (!IsPrepared(slot) || slot.Owner!.Status.Deleted || string.IsNullOrWhiteSpace(instruction) || instruction.Length > ContractLimits.MaxRevisionTextLength)
                { attempt.Fail(); executionPoisoned = true; throw new InvalidOperationException("The original context is not ready for execution."); }
                Check(deadline.Token); activeAttempt = attempt;
                attempt.Lease = new(context.Binding.SessionId, () => CanUseSource(slot), attempt.Fail, slot.PreparedMcpModelNames);
                inference.Set(attempt.Lease);
            }
        }
        catch
        {
            if (reserved is not null) { reserved.Fail(); reserved.StopObservingCancellation(); lock (state) executionPoisoned = true; }
            operations.Release(); throw;
        }
        try
        {
            await recorder!.FlushAsync(deadline.Token); Check(deadline.Token);
            attempt.BeginSend();
            attempt.Send = slot.Runtime!.SendControllerAsync(instruction, attempt.ClientTurnId, CancellationToken.None);
            var submitted = await attempt.Send.WaitAsync(deadline.Token); Check(deadline.Token);
            attempt.Acknowledge(submitted);
            await attempt.WaitForQuiescenceAsync(deadline.Token); Check(deadline.Token);
            attempt.Revoke();
            await attempt.Lease.DrainAsync(deadline.Token); Check(deadline.Token);
            await source!.DrainAsync(deadline.Token); attempt.SourceDrained = true; Check(deadline.Token);
            await CloseSlotAsync(slot, deadline.Token);
            await recorder.FlushAsync(deadline.Token); Check(deadline.Token);
            lock (state)
            {
                Check(deadline.Token);
                if (attempt.Uncertain || slot.Owner.Status.WasUncertain || !slot.Owner.Status.Deleted || !recorder.Status.ReceiptsConfirmed)
                    throw new IOException("The original execution did not close with confirmed work.");
                attempt.RecordingConfirmed = true; attempt.SessionDeleted = true; attempt.Closed = true;
            }
            return attempt.Facts;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            attempt.Fail(); lock (state) executionPoisoned = true; MarkUncertain();
            await AbortDrainCloseAsync(slot, attempt);
            if (error is OperationCanceledException && deadline.IsCancellationRequested) throw;
            throw new IOException("The retained coding execution is unconfirmed.");
        }
        finally { attempt.Revoke(); attempt.StopObservingCancellation(); inference.Set(null); lock (state) { if (attempt.Uncertain) executionPoisoned = true; activeAttempt = null; } operations.Release(); }
    }
    internal CodingExecutionFacts ExecutionFacts(OwnedCodingContext context)
    {
        lock (state)
        {
            var slot = RequireHandle(context);
            var facts = slot.Execution?.Facts ?? new(CodingExecutionState.NotStarted, false, false, false, false, false, false, false, false, false)
                { EvidenceRead = slot.EvidenceBinding is null ? null : CodingEvidenceReadState.NotReported };
            return slot.EvidenceBinding is not null && Volatile.Read(ref overflow) != 0
                ? facts with { EvidenceRead = CodingEvidenceReadState.Unavailable } : facts;
        }
    }
    private bool CanUseSource(Slot slot)
    { lock (state) return IsPrepared(slot) && !slot.Owner!.Status.Deleted && ReferenceEquals(activeAttempt, slot.Execution) && slot.Execution?.Admitting == true; }
    private async Task AbortDrainCloseAsync(Slot slot, Attempt attempt)
    {
        using var cleanup = new CancellationTokenSource(limits.ExecutionDrainTimeout);
        if (attempt.Send is not null)
        {
            try { attempt.Abort ??= slot.Runtime!.AbortControllerAsync(CancellationToken.None); }
            catch (Exception error) when (error is not OutOfMemoryException) { attempt.Abort = Task.FromException(error); }
            try { await attempt.Abort.WaitAsync(cleanup.Token); cleanup.Token.ThrowIfCancellationRequested(); attempt.AbortAcknowledged = true; } catch (Exception e) when (e is not OutOfMemoryException) { }
            try { attempt.Acknowledge(await attempt.Send.WaitAsync(cleanup.Token)); } catch (Exception e) when (e is not OutOfMemoryException) { }
        }
        try { await attempt.Lease!.DrainAsync(cleanup.Token); } catch (Exception e) when (e is not OutOfMemoryException) { }
        try { await source!.DrainAsync(cleanup.Token); cleanup.Token.ThrowIfCancellationRequested(); attempt.SourceDrained = true; } catch (Exception e) when (e is not OutOfMemoryException) { }
        await CloseSlotAsync(slot, cleanup.Token);
        attempt.SessionDeleted = slot.Owner!.Status.Deleted;
        try { await recorder!.FlushAsync(cleanup.Token); attempt.RecordingConfirmed = recorder.Status.ReceiptsConfirmed; } catch (Exception e) when (e is not OutOfMemoryException) { }
    }
    private void ObserveExecution(CodingNativeObservation value) => Volatile.Read(ref activeAttempt)?.Observe(value);
    private sealed class Attempt
    {
        private readonly CodingRole role;
        private readonly CancellationToken token;
        private readonly CancellationTokenRegistration cancelled;
        private readonly object sync = new();
        private DateTimeOffset started = DateTimeOffset.MaxValue;
        private readonly List<CodingNativeObservation> observed = [];
        private readonly HashSet<Guid> ids = [];
        private TaskCompletionSource changed = NewPulse();
        private string? submitted;
        private int nativeErrorCount;
        private CodingNativeObservation? firstNativeError;
        private bool revoked, uncertain;
        private readonly CodingEvidenceBinding? evidenceBinding;
        private bool evidenceUnavailable;
        internal Attempt(CodingRole role, CancellationToken token, CodingEvidenceBinding? evidenceBinding)
        { this.role = role; this.token = token; this.evidenceBinding = evidenceBinding; cancelled = token.Register(Fail); }
        internal void BeginSend() { lock (sync) { token.ThrowIfCancellationRequested(); started = DateTimeOffset.UtcNow; } }
        internal void StopObservingCancellation() => cancelled.Dispose();
        internal string ClientTurnId { get; } = Guid.NewGuid().ToString("N");
        internal CodingHttpLease? Lease;
        internal Task<string>? Send;
        internal Task? Abort;
        internal bool SourceDrained, RecordingConfirmed, SessionDeleted, Closed, AbortAcknowledged;
        internal bool Admitting { get { lock (sync) return started != DateTimeOffset.MaxValue && !revoked && !uncertain && !token.IsCancellationRequested; } }
        internal bool Uncertain { get { lock (sync) return uncertain; } }
        internal CodingExecutionFacts Facts
        { get { lock (sync) { var correlation = Correlations(); return new(uncertain ? CodingExecutionState.Unconfirmed : Closed ? CodingExecutionState.Closed : CodingExecutionState.Running,
            submitted is not null, correlation.Message, correlation.Response, correlation.Idle, AbortAcknowledged, SourceDrained, RecordingConfirmed, SessionDeleted, uncertain)
            { Inference = Lease?.Facts ?? new(0, 0, 0, null, null, null, null), NativeErrorCount = nativeErrorCount,
                FirstNativeError = firstNativeError?.Error is { } error ? error with
                { SubmittedMessageMatches = submitted is null || firstNativeError.OriginatingMessageId is null ? null : firstNativeError.OriginatingMessageId == submitted } : null,
                EvidenceRead = evidenceBinding is null ? null : CodingEvidenceRead.Evaluate(evidenceBinding, observed, submitted, ClientTurnId, evidenceUnavailable) }; } } }
        internal void Acknowledge(string value)
        {
            lock (sync)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length > 256 || value.Any(char.IsControl) || submitted is not null && submitted != value)
                    throw new IOException("The submitted message identity was not reported consistently.");
                submitted = value; Pulse();
            }
        }
        internal void Observe(CodingNativeObservation value)
        {
            bool revoke;
            lock (sync)
            {
                if (value.Role != role || value.Kind == "owned-delete-ack" || value.At < started) return;
                Lease?.Observe(value);
                if (value.Id is null || value.At is null) { uncertain = true; evidenceUnavailable = true; }
                else
                {
                    if (ids.Contains(value.Id.Value))
                    {
                        if (evidenceBinding is not null && observed.First(item => item.Id == value.Id) != value) evidenceUnavailable = true;
                        return;
                    }
                    if (observed.Count >= 4096) { uncertain = true; evidenceUnavailable = true; }
                    else
                    {
                        ids.Add(value.Id.Value); observed.Add(value);
                        if (value.Kind == "session.error") { nativeErrorCount++; firstNativeError ??= value; }
                    }
                }
                if (!revoked && value.Kind is "session.error" or "abort" or "session.shutdown") uncertain = true;
                revoke = uncertain; Pulse();
            }
            if (revoke) Revoke();
        }
        internal async Task WaitForQuiescenceAsync(CancellationToken ct)
        {
            while (true)
            {
                Task wait;
                lock (sync)
                {
                    if (uncertain) throw new IOException("Execution observations are unconfirmed.");
                    if (Correlations().Idle) return; wait = changed.Task;
                }
                await wait.WaitAsync(ct); ct.ThrowIfCancellationRequested();
            }
        }
        private (bool Message, bool Response, bool Idle) Correlations()
        {
            if (submitted is null) return (false, false, false);
            var user = observed.FindIndex(value => value.Kind == "user.message" && string.IsNullOrEmpty(value.AgentId) && value.MessageId == submitted && value.ClientTurnId == ClientTurnId);
            if (user < 0) return (false, false, false);
            var response = observed.FindIndex(user + 1, value => value.Kind == "assistant.message" && string.IsNullOrEmpty(value.AgentId) && string.IsNullOrEmpty(value.ParentToolCallId) && value.OriginatingMessageId == submitted);
            if (response < 0) return (true, false, false);
            var idle = observed.Skip(response + 1).Any(value => value.Kind == "session.idle" && string.IsNullOrEmpty(value.AgentId) && value.At >= observed[response].At);
            return (true, true, idle);
        }
        internal void Fail() { lock (sync) { uncertain = true; Pulse(); } Revoke(); }
        internal void Revoke() { lock (sync) revoked = true; Lease?.Revoke(); }
        private void Pulse() { var previous = changed; changed = NewPulse(); previous.TrySetResult(); }
        private static TaskCompletionSource NewPulse() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
