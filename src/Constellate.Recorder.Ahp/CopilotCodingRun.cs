using GitHub.Copilot;
using Constellate.Contracts;
using System.Threading.Channels;

#pragma warning disable GHCP001 // Install only the pinned private HTTP execution gate.

namespace Constellate.Recorder.Ahp;

public sealed record CodingRunStatus(bool Created, bool ObservationOverflowed, bool WasUncertain, bool ShutdownReturned)
{
    public int UnscopedPermissionDenials { get; init; }
}

/// <summary>Four fresh role contexts in one owned workspace. This phase exposes no send/inference API.</summary>
public sealed partial class CopilotCodingRun : IAsyncDisposable
{
    public CodingRecordingStatus RecordingStatus
    { get { lock (state) { var status = recorder?.Status ?? new(false, 0, 0, 0, false, false, false);
        return status with { Unavailable = status.Unavailable || recordingClosed || Volatile.Read(ref overflow) != 0 }; } } }
    public async Task StartRecordingAsync(IReadOnlyList<CodingRecordingBinding> bindings, CodingEventSink sink, CancellationToken ct = default)
    {
        ThrowIfStopping(); using var deadline = Deadline(ct, limits.Sessions.OperationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            Check(deadline.Token); RequireObservations();
            if (!created || recordingReserved || observerReserved || bindings is null || sink is null || bindings.Count != 4 ||
                bindings.Any(binding => binding?.Context is null || binding.Launch is null))
                throw new InvalidOperationException("One fixed four-context recording association is required.");
            var validated = bindings.Select(binding => (Slot: RequireHandle(binding.Context), Binding: binding)).ToArray();
            if (validated.Select(pair => pair.Slot).Distinct().Count() != 4 ||
                bindings.Select(binding => binding.Launch.Workspace).Distinct(StringComparer.Ordinal).Count() != 1 ||
                bindings.Select(binding => binding.Launch.Session).Distinct(StringComparer.Ordinal).Count() != 4 ||
                bindings.Select(binding => binding.Launch.GrantId).Distinct(StringComparer.Ordinal).Count() != 4 ||
                bindings.Select(binding => binding.Launch.Token).Distinct(StringComparer.Ordinal).Count() != 4)
                throw new InvalidOperationException("Recording registrations must bind distinct roles in one workspace.");
            foreach (var pair in validated) if (pair.Binding.TaskId is not null) SceneEventValidation.Identifier(pair.Binding.TaskId);
            lock (state)
            {
                Check(deadline.Token);
                if (recordingReserved || observerReserved) throw new InvalidOperationException("The observation queue has one consumer.");
                recordingReserved = true; foreach (var pair in validated) pair.Slot.Recording = pair.Binding;
            }
            try { recorder = new(files!.State, observations.Reader, bindings, sink, limits.Sessions.OperationTimeout, () => Interlocked.Read(ref accepted), () => Volatile.Read(ref activeAttempt)?.Fail()); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { lock (state) recordingClosed = true; MarkUncertain(); throw new IOException("The owned recording outbox was not established."); }
        }
        finally { operations.Release(); }
        try
        {
            await recorder.WaitForStartsAsync(deadline.Token);
            await recorder.FlushAsync(deadline.Token);
            lock (state) { Check(deadline.Token); RequireObservations(); if (!recorder.Healthy) throw new IOException("Recording is unavailable."); recordingReady = true; }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        { lock (state) recordingClosed = true; recorder.CloseStartup(); MarkUncertain(); throw; }
    }
    public async Task FlushRecordingAsync(CancellationToken ct = default)
    {
        CodingRecorder current; lock (state) current = recorder ?? throw new InvalidOperationException("Recording has not started.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(limits.Sessions.OperationTimeout);
        try
        {
            await current.FlushAsync(deadline.Token); deadline.Token.ThrowIfCancellationRequested();
            lock (state) { deadline.Token.ThrowIfCancellationRequested(); if (!stopping.IsCancellationRequested && !recordingClosed && current.Healthy) recordingReady = true; }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        { lock (state) recordingClosed = true; current.CloseStartup(); throw; }
    }
    private readonly string privateParent;
    private readonly CodingArtifactSink sink;
    private readonly Func<CopilotClientOptions, ICodingRunRuntime> factory;
    private readonly CodingRunLimits limits;
    private readonly object state = new();
    private readonly SemaphoreSlim operations = new(1, 1);
    private readonly CancellationTokenSource stopping = new();
    private readonly Channel<CodingNativeObservation> observations;
    private readonly Slot[] slots = Enum.GetValues<CodingRole>().Select(role => new Slot(role)).ToArray();
    private ICodingRunRuntime? runtime;
    private CodingSourceWorkspace? source;
    private CopilotSdkSandbox? files;
    private CodingRecorder? recorder;
    private bool recordingReserved, recordingClosed, recordingReady, observerReserved;
    private long accepted;
    private Task? disposal;
    private bool reserved, created, uncertain, shutdownReturned;
    private int overflow;
    public CopilotCodingRun(string privateParent, CodingArtifactSink sink, CodingRunLimits? limits = null)
        : this(privateParent, sink, options => new SdkCodingRunRuntime(options, limits?.ModelRoute ?? CodingModelRoute.Default), limits) { }
    internal CopilotCodingRun(string privateParent, CodingArtifactSink sink,
        Func<CopilotClientOptions, ICodingRunRuntime> factory, CodingRunLimits? limits = null)
    {
        if (!Path.IsPathFullyQualified(privateParent) || !Directory.Exists(privateParent))
            throw new ArgumentException("An existing absolute private coding parent is required.");
        this.privateParent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(privateParent));
        this.sink = sink ?? throw new ArgumentNullException(nameof(sink)); this.factory = factory;
        this.limits = limits ?? new(); this.limits.Validate();
        observations = Channel.CreateBounded<CodingNativeObservation>(new BoundedChannelOptions(this.limits.EventQueueCapacity)
        { FullMode = BoundedChannelFullMode.Wait, SingleReader = true, SingleWriter = false });
    }
    public CodingRunStatus Status
    {
        get { lock (state) return new(created, Volatile.Read(ref overflow) != 0, uncertain, shutdownReturned)
            { UnscopedPermissionDenials = inference.UnscopedPermissionDenials }; }
    }
    public async Task<IReadOnlyList<OwnedCodingContext>> CreateAsync(CancellationToken ct = default)
    {
        ThrowIfStopping(); using var deadline = Deadline(ct, limits.Sessions.CreationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            Check(deadline.Token);
            if (reserved) throw new InvalidOperationException("A coding run permits one fresh four-context creation attempt.");
            reserved = true;
            try
            {
                var files = await CopilotSdkSandbox.CreateAsync(privateParent, deadline.Token);
                this.files = files;
                source = new(files, sink, limits.Sessions.OperationTimeout);
                var options = SdkEmptyCopilotRuntime.ClientOptions(files); options.UseLoggedInUser = true;
                options.RequestHandler = inference;
                runtime = factory(options);
                await runtime.StartAsync(deadline.Token).WaitAsync(deadline.Token); Check(deadline.Token);
                foreach (var slot in slots)
                {
                    var contextState = Path.Combine(files.State, slot.Role.ToString()); Directory.CreateDirectory(contextState);
                    slot.Runtime = runtime.Context(slot.Role, value => Capture(slot.Role, value), native =>
                        slot.Tools = new CodingSourceTools(source, slot.Role, native, () => CanUseSource(slot)));
                    // Reuse the reviewed ACK/proof/bridge/close owner. The run alone owns runtime shutdown.
                    slot.Owner = new(privateParent, _ => slot.Runtime, limits.Sessions, files, ownsRuntime: false,
                        bridgeStateDirectory: contextState, onDeleted: at => Enqueue(new(slot.Role, null, at, "owned-delete-ack", null, null, null, null, null)));
                    slot.Owned = await slot.Owner.CreateAsync(deadline.Token);
                    var binding = await slot.Owned.ObserveBindingAsync(deadline.Token); Check(deadline.Token);
                    slot.Handle = new(this, slot.Role, binding);
                }
                lock (state) { Check(deadline.Token); RequireObservations(); created = true; }
                return Array.AsReadOnly(slots.Select(slot => slot.Handle!).ToArray());
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested) { MarkUncertain(); throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { MarkUncertain(); throw new IOException("The fresh coding contexts were not established."); }
        }
        finally { operations.Release(); }
    }
    internal async Task<CodingContextStatus> PrepareAsync(OwnedCodingContext context, CopilotMindBridgeLaunch launch, CancellationToken ct)
    {
        ThrowIfStopping(); using var deadline = Deadline(ct, limits.Sessions.OperationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            var slot = RequireHandle(context); Check(deadline.Token); RequireObservations();
            ArgumentNullException.ThrowIfNull(launch);
            if (!recordingReady || recorder?.Healthy != true || slot.Recording is null || !SameLaunch(slot.Recording.Launch, launch))
                throw new InvalidOperationException("Four committed starts and the fixed healthy recording scope are required.");
            if (!created || slot.PrepareReserved) throw new InvalidOperationException("The coding context cannot be prepared or retried.");
            if (slots.Any(other => other != slot && other.Registration is { } existing &&
                (existing.Workspace != launch.Workspace || existing.Session == launch.Session || existing.GrantId == launch.GrantId || existing.Token == launch.Token)))
                throw new InvalidOperationException("Each coding context requires its own fixed registration in this workspace.");
            slot.PrepareReserved = true; slot.Registration = launch;
            try
            {
                EnterStage(slot, CodingReadinessStage.ClientAuthentication);
                if (!await runtime!.ClientAuthenticatedAsync(deadline.Token).WaitAsync(deadline.Token))
                    throw new IOException("Existing SDK authentication is unavailable.");
                Check(deadline.Token);
                EnterStage(slot, CodingReadinessStage.SessionAuthentication);
                if (!await slot.Runtime!.SessionAuthenticatedAsync(deadline.Token).WaitAsync(deadline.Token))
                    throw new IOException("Session SDK authentication is unavailable.");
                lock (state) { Check(deadline.Token); slot.Authenticated = true; }
                if (CodingRunLimits.ModelIdentifier(limits.ModelRoute) is { } expectedModel)
                {
                    EnterStage(slot, CodingReadinessStage.ModelReadback);
                    var reportedModel = await slot.Runtime.ReadModelAsync(deadline.Token).WaitAsync(deadline.Token);
                    Check(deadline.Token); RequireObservations();
                    if (!string.Equals(reportedModel, expectedModel, StringComparison.Ordinal))
                        throw new IOException("The configured coding model was not confirmed.");
                }
                slot.Tools!.BindRegistration(launch);
                EnterStage(slot, CodingReadinessStage.BridgeAttachment);
                await slot.Owned!.AttachMindBridgeAsync(launch, deadline.Token); Check(deadline.Token);
                EnterStage(slot, CodingReadinessStage.DiscoveryOfferUpdate);
                if (!await slot.Runtime.SetOfferAsync(CodingToolOffer.DiscoveryFilter(), deadline.Token).WaitAsync(deadline.Token))
                    throw new IOException("The SDK discovery tool offer update was not acknowledged.");
                Check(deadline.Token); RequireObservations();
                EnterStage(slot, CodingReadinessStage.InitialMetadata);
                var initial = await slot.Runtime.ReadToolsAsync(deadline.Token).WaitAsync(deadline.Token);
                lock (state) slot.InitialMetadata = CodingToolOffer.Describe(initial);
                Check(deadline.Token); RequireObservations();
                var names = CodingToolOffer.Select(initial);
                EnterStage(slot, CodingReadinessStage.OfferUpdate);
                if (!await slot.Runtime.SetOfferAsync(CodingToolOffer.NarrowFilter(names), deadline.Token).WaitAsync(deadline.Token))
                    throw new IOException("The SDK tool offer update was not acknowledged.");
                Check(deadline.Token); RequireObservations();
                EnterStage(slot, CodingReadinessStage.FinalMetadata);
                var final = await slot.Runtime.ReadToolsAsync(deadline.Token).WaitAsync(deadline.Token);
                lock (state) slot.FinalMetadata = CodingToolOffer.Describe(final);
                Check(deadline.Token);
                if (!names.SequenceEqual(CodingToolOffer.Select(final), StringComparer.Ordinal))
                    throw new IOException("The SDK tool identities changed during preparation.");
                lock (state)
                {
                    Check(deadline.Token); RequireObservations(); if (!recordingReady || recorder?.Healthy != true) throw new IOException("Recording is unavailable."); slot.Prepared = true;
                    slot.PreparedMcpModelNames = Array.AsReadOnly(names.Take(MindBridgeProtocol.Tools.Length).ToArray());
                    slot.Stage = CodingReadinessStage.Complete; slot.Outcome = CodingReadinessOutcome.Succeeded;
                }
                return ContextStatus(context);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested)
            { lock (state) slot.Outcome = CodingReadinessOutcome.Cancelled; MarkUncertain(); throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { lock (state) slot.Outcome = CodingReadinessOutcome.Failed; MarkUncertain(); throw new IOException("The coding context readiness was not verified."); }
        }
        finally { operations.Release(); }
    }
    internal CodingContextStatus ContextStatus(OwnedCodingContext context)
    {
        lock (state)
        {
            var slot = RequireHandle(context);
            return new(slot.Owner!.Status.BindingVerified, slot.Authenticated, slot.Prepared, IsPrepared(slot)) { InferenceEnabled = CanUseSource(slot) };
        }
    }
    internal CodingReadinessDiagnostics ContextDiagnostics(OwnedCodingContext context)
    {
        lock (state)
        {
            var slot = RequireHandle(context);
            return new(slot.Stage, slot.Outcome, slot.InitialMetadata, slot.FinalMetadata,
                slot.Owner!.Status, slot.Owned!.BridgeStatus);
        }
    }
    private void EnterStage(Slot slot, CodingReadinessStage stage)
    { lock (state) { slot.Stage = stage; slot.Outcome = CodingReadinessOutcome.InProgress; } }
    private bool IsPrepared(Slot slot)
    { lock (state) return slot.Prepared && created && recordingReady && recorder?.Healthy == true && !slot.Owner!.Status.Deleted && !stopping.IsCancellationRequested && Volatile.Read(ref overflow) == 0; }
    private Slot RequireHandle(OwnedCodingContext context) => slots.SingleOrDefault(slot => ReferenceEquals(slot.Handle, context))
        ?? throw new InvalidOperationException("This coding context does not belong to this run.");
    private void Capture(CodingRole role, SessionEvent value)
        => Enqueue(value is null ? new(role, null, null, "unsupported", null, null, null, null, null) : CodingNativeCapture.Capture(role, value));
    private void Enqueue(CodingNativeObservation observed)
    {
        Interlocked.Increment(ref accepted);
        if (!observations.Writer.TryWrite(observed))
        { Interlocked.Decrement(ref accepted); Interlocked.Exchange(ref overflow, 1); recorder?.Fail(); }
        else ObserveExecution(observed);
    }
    private async Task EnqueueSnapshotAsync(CodingNativeObservation observed, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await observations.Writer.WriteAsync(observed, ct);
        Interlocked.Increment(ref accepted);
        ObserveExecution(observed);
        ct.ThrowIfCancellationRequested();
    }
    internal IAsyncEnumerable<CodingNativeObservation> ReadObservationsAsync(CancellationToken ct)
    { lock (state) { if (recordingReserved || observerReserved) throw new InvalidOperationException("The observation queue has one consumer."); observerReserved = true; return observations.Reader.ReadAllAsync(ct); } }
    private static bool SameLaunch(CopilotMindBridgeLaunch left, CopilotMindBridgeLaunch right) => left.Workspace == right.Workspace &&
        left.Session == right.Session && left.GrantId == right.GrantId && left.Token == right.Token && left.Endpoint == right.Endpoint &&
        left.DotnetPath == right.DotnetPath && left.HostDllPath == right.HostDllPath;
    internal static MessageOptions ControllerInstruction(string text, string turnId) => new()
    { Prompt = text, ClientTurnId = turnId, Source = MessageSource.System };
    private void RequireObservations()
    { if (Volatile.Read(ref overflow) != 0) throw new IOException("The bounded coding observation queue overflowed."); }
    private void Check(CancellationToken ct) { ct.ThrowIfCancellationRequested(); ThrowIfStopping(); }
    private void ThrowIfStopping() => ObjectDisposedException.ThrowIf(stopping.IsCancellationRequested, this);
    private void MarkUncertain() { lock (state) uncertain = true; }
    private CancellationTokenSource Deadline(CancellationToken ct, TimeSpan timeout)
    { var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct, stopping.Token); deadline.CancelAfter(timeout); return deadline; }
    public ValueTask DisposeAsync()
    {
        lock (state)
        {
            if (disposal is not null) return new(disposal);
            stopping.Cancel(); activeAttempt?.Fail(); source?.StopWaiting(); return new(disposal = DisposeCoreAsync());
        }
    }
    private async Task DisposeCoreAsync()
    {
        using var deadline = new CancellationTokenSource(limits.Sessions.ShutdownTimeout);
        var entered = false;
        try
        {
            await operations.WaitAsync(deadline.Token); entered = true;
            if (source is not null)
                try { await source.DrainAsync(deadline.Token); } catch (Exception error) when (error is not OutOfMemoryException) { MarkUncertain(); }
            foreach (var slot in slots)
                if (slot.Owner is not null)
                    await CloseSlotAsync(slot, deadline.Token);

        }
        catch (Exception error) when (error is not OutOfMemoryException) { MarkUncertain(); }
        finally
        {
            try
            {
                if (runtime is not null)
                { await runtime.StopAsync(deadline.Token); deadline.Token.ThrowIfCancellationRequested(); lock (state) shutdownReturned = true; }
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { MarkUncertain(); throw new IOException("The owned coding runtime shutdown was not confirmed."); }
            finally
            {
                if (entered) operations.Release(); observations.Writer.TryComplete();
                if (recorder is not null)
                    try { await recorder.Consumer.WaitAsync(deadline.Token); await recorder.FlushAsync(deadline.Token); }
                    catch (Exception error) when (error is not OutOfMemoryException) { MarkUncertain(); }
            }
        }
    }

    private async Task CloseSlotAsync(Slot slot, CancellationToken ct)
    {
        if (slot.Owner is null || slot.Owner.Status.Deleted) return;
        if (recorder is not null && slot.Owner.Status.Acknowledged)
            try
            {
                var snapshot = await slot.Runtime!.ReadObservationSnapshotAsync(ct).WaitAsync(ct);
                ct.ThrowIfCancellationRequested();
                if (snapshot.Count > 4096 || snapshot.Any(observed => observed.Role != slot.Role)) throw new IOException("The owned snapshot scope or size was invalid.");
                foreach (var observed in snapshot) await EnqueueSnapshotAsync(observed, ct);
                // Drain this app-fed prefix before the owner's immediate ACK notification needs queue space.
                await recorder.FlushAsync(ct);
            }
            catch (Exception error) when (error is not OutOfMemoryException) { recorder.Fail(); MarkUncertain(); }
        try
        {
            await slot.Owner.DisposeAsync().AsTask().WaitAsync(ct);
            if (slot.Owner.Status.WasUncertain) MarkUncertain();
        }
        catch (Exception error) when (error is not OutOfMemoryException) { MarkUncertain(); }
    }

    public override string ToString() => "One private four-context coding run";
    private sealed class Slot(CodingRole role)
    {
        internal CodingRole Role { get; } = role;
        internal ICodingContextRuntime? Runtime;
        internal CopilotSdkEmptySessionLauncher? Owner;
        internal OwnedCopilotSdkEmptySession? Owned;
        internal OwnedCodingContext? Handle;
        internal CodingSourceTools? Tools;
        internal CopilotMindBridgeLaunch? Registration;
        internal CodingRecordingBinding? Recording;
        internal Attempt? Execution;
        internal CodingEvidenceBinding? EvidenceBinding;
        internal IReadOnlyList<string>? PreparedMcpModelNames;
        internal bool PrepareReserved, Authenticated, Prepared;
        internal CodingReadinessStage Stage = CodingReadinessStage.NotStarted;
        internal CodingReadinessOutcome Outcome = CodingReadinessOutcome.NotStarted;
        internal CodingMetadataDiagnostics InitialMetadata = CodingMetadataDiagnostics.NotReported;
        internal CodingMetadataDiagnostics FinalMetadata = CodingMetadataDiagnostics.NotReported;
    }
}

public sealed class OwnedCodingContext
{
    private readonly CopilotCodingRun run;
    public CodingRole Role { get; }
    public CopilotSdkEmptyBinding Binding { get; }
    internal OwnedCodingContext(CopilotCodingRun run, CodingRole role, CopilotSdkEmptyBinding binding)
    { this.run = run; Role = role; Binding = binding; }
    public CodingContextStatus Status => run.ContextStatus(this);
    public CodingReadinessDiagnostics Diagnostics => run.ContextDiagnostics(this);
    public CodingExecutionFacts ExecutionStatus => run.ExecutionFacts(this);
    public Task<CodingContextStatus> PrepareMindAsync(CopilotMindBridgeLaunch launch, CancellationToken ct = default) => run.PrepareAsync(this, launch, ct);
    public override string ToString() => "One private owned coding role context";
}

internal interface ICodingRunRuntime
{
    Task StartAsync(CancellationToken ct);
    ICodingContextRuntime Context(CodingRole role, Action<SessionEvent> onEvent, Func<string, CodingSourceTools> sourceTools);
    Task<bool> ClientAuthenticatedAsync(CancellationToken ct);
    Task StopAsync(CancellationToken ct);
}
internal interface ICodingContextRuntime : IEmptyCopilotRuntime
{
    Task<bool> SessionAuthenticatedAsync(CancellationToken ct);
    Task<string?> ReadModelAsync(CancellationToken ct);
    Task<IReadOnlyList<CodingToolMetadata>?> ReadToolsAsync(CancellationToken ct);
    Task<bool> SetOfferAsync(IReadOnlyList<string> names, CancellationToken ct);
    Task<IReadOnlyList<CodingNativeObservation>> ReadObservationSnapshotAsync(CancellationToken ct);
    Task<string> SendControllerAsync(string instruction, string clientTurnId, CancellationToken ct);
    Task AbortControllerAsync(CancellationToken ct);
}

internal sealed record CodingNativeObservation(CodingRole Role, Guid? Id, DateTimeOffset? At, string Kind,
    string? TurnId, string? ToolCallId, string? ToolName, string? McpServerName, string? McpToolName,
    Guid? PreviousEventId = null, string? AgentId = null, string? MessageId = null, string? OriginatingMessageId = null,
    string? ClientTurnId = null, string? ParentToolCallId = null, string? ReportedSessionId = null)
{
    internal CodingSessionErrorFacts? Error { get; init; }
    internal CodingEvidenceNative? Evidence { get; init; }
    public override string ToString() => "One bounded private coding observation";
}
