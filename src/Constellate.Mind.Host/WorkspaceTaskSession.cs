using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>One owned process's rule-reader grant and its separate in-process observation authority.</summary>
public sealed class WorkspaceTaskSession : IDisposable
{
    private readonly SourceRegistration source;
    private readonly MindDispatcher receipts;
    private readonly Action release;
    private int disposed;

    internal WorkspaceTaskSession(string workspace, SourceRegistration source, string secret, MindDispatcher receipts, Action release)
    {
        Workspace = workspace;
        this.source = source;
        this.receipts = receipts;
        this.release = release;
        Token = secret;
    }

    public string Workspace { get; }
    public string SessionId => source.Session!;
    public string GrantId => source.Owner;
    [System.Text.Json.Serialization.JsonIgnore]
    public string Token { get; }

    public async Task<RecordedEvent> RecordAsync(SceneEvent observation, CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposed) != 0, this);
        var projected = SceneEventValidation.ValidatePayload(observation);
        if (observation.How != Observed.Observed || (observation.Kind switch
        {
            SceneKind.SessionStarted => !projected || !observation.Payload.TryGetProperty("Task", out var task) ||
                task.GetProperty("id").GetString() != source.OwnedTask,
            SceneKind.SessionEnded => !projected || !observation.Payload.TryGetProperty("origin", out var origin) || origin.GetString() != "owned-cli-exit",
            SceneKind.HarnessObserved => projected || !observation.Payload.TryGetProperty("Cli", out _),
            _ => true
        })) throw new MindStoreException(MindStoreError.Forbidden, "This is outside the task session observation scope.");
        var context = new EventContext(Workspace, SessionId, HarnessId.ClaudeCode, source.Owner, Observed.Observed, EventCapabilities.Lifecycle);
        var saved = await receipts.RecordAsync(observation, context, ct).ConfigureAwait(false);
        if (saved.Metadata.Projection != (projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly) ||
            saved.Metadata.Export != ExportStatus.NotApplicable || saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq ||
            saved.Receipt.Workspace != Workspace || saved.Receipt.SourceId != observation.SourceId || saved.Event.SourceId != observation.SourceId ||
            !saved.Event.At.EqualsExact(observation.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(observation, observation.How))
            throw new InvalidDataException("The task session observation did not return its original receipt.");
        return saved;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 0) release();
    }

    public override string ToString() => "One owned task session grant";
}
