using Constellate.Contracts;
using System.Text.Json;

namespace Constellate.Mind.Host;

/// <summary>One owned process's rule-reader grant and its separate in-process observation authority.</summary>
public sealed class WorkspaceTaskSession : IDisposable
{
    private readonly SourceRegistration source;
    private readonly MindDispatcher receipts;
    private readonly Action release;
    private OwnedTaskInitialization? initialFrame;
    private OwnedTaskInitialization? confirmedInitialization;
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
            // A tool call and its return, as recorded native frames only: they never project and never deliver.
            SceneKind.ToolCalled or SceneKind.ToolReturned => projected || !observation.Payload.TryGetProperty("Cli", out _),
            SceneKind.FileWritten => source.RuleReadOnly || !projected || !IsCapturedFile(observation),
            // That the process's file recording stopped (issue 2), under the identity its run folder gives it.
            SceneKind.FileCaptureStopped => source.RuleReadOnly || !projected || !FileCaptureStopEvent.IsIdentity(observation.SourceId),
            SceneKind.SessionCommandObserved => !projected,
            SceneKind.TurnEnded => !projected || !IsCapturedReply(observation) || Volatile.Read(ref confirmedInitialization) is null,
            // What Claude Code wrote while it worked, one text block at a time, under the recorder's own identity for it.
            SceneKind.InterimWordsObserved => !projected || !IsCapturedWords(observation) || Volatile.Read(ref confirmedInitialization) is null,
            _ => true
        })) throw new MindStoreException(MindStoreError.Forbidden, "This is outside the task session observation scope.");
        var command = observation.Kind == SceneKind.SessionCommandObserved;
        // That a process ended is the owner's own observation of its exit, with no native frame (8 December). It may come from a
        // process that never reported its session, or from the owner after that process is gone, when a kept chat is resumed.
        if (command && !IsProcessEnded(observation) && !(Volatile.Read(ref confirmedInitialization)?.Precedes(observation) ?? false))
            throw new MindStoreException(MindStoreError.Forbidden, "The command requires the original observed native session.");
        var context = command
            ? new EventContext(Workspace, SessionId, HarnessId.ClaudeCode, SessionCommandEvent.Owner, Observed.Observed,
                EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity)
            : new EventContext(Workspace, SessionId, HarnessId.ClaudeCode, source.Owner, Observed.Observed,
                EventCapabilities.Lifecycle | EventCapabilities.Files |
                    (observation.Kind is SceneKind.TurnEnded or SceneKind.InterimWordsObserved ? EventCapabilities.Words : EventCapabilities.None));
        var initialized = OwnedTaskInitialization.From(observation);
        if (initialized is not null)
        {
            context.ValidateScope(observation);
            if (initialized.RuleReadOnly && !source.RuleReadOnly)
                throw new MindStoreException(MindStoreError.Forbidden, "The owned session was launched with file tools.");
            var reserved = Interlocked.CompareExchange(ref initialFrame, initialized, null);
            if (reserved is not null && initialized.Session != reserved.Session)
                throw new MindStoreException(MindStoreError.Conflict, "The owned process reported a different native session.");
        }
        var saved = await receipts.RecordAsync(observation, context, ct).ConfigureAwait(false);
        if (saved.Metadata.Projection != (projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly) ||
            saved.Metadata.Export != ExportStatus.NotApplicable || saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq ||
            saved.Receipt.Workspace != Workspace || saved.Receipt.SourceId != observation.SourceId || saved.Event.SourceId != observation.SourceId ||
            !saved.Event.At.EqualsExact(observation.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(observation, observation.How))
            throw new InvalidDataException("The task session observation did not return its original receipt.");
        if (initialized is not null && initialized == Volatile.Read(ref initialFrame))
            Volatile.Write(ref confirmedInitialization, initialized);
        return saved;
    }

    private static bool IsProcessEnded(SceneEvent observation) =>
        observation.Payload.TryGetProperty("Command", out var command) && command.TryGetProperty("fact", out var fact) &&
        fact.ValueKind == JsonValueKind.String && fact.GetString() == SessionCommandEvent.ProcessEnded &&
        !observation.Payload.TryGetProperty("Native", out _);

    private static bool IsCapturedFile(SceneEvent observation)
    {
        const string prefix = "cli:file:";
        if (observation.At == default || !observation.SourceId.StartsWith(prefix, StringComparison.Ordinal) ||
            observation.SourceId.Length != prefix.Length + 64 || !observation.Payload.TryGetProperty("Artifact", out var artifact) ||
            artifact.ValueKind != JsonValueKind.Object) return false;
        var identity = observation.SourceId[prefix.Length..];
        var digest = artifact.GetProperty("digest").GetString()!;
        const string hex = "0123456789abcdef";
        return !identity.AsSpan().ContainsAnyExcept(hex) && SceneEventValidation.IsFullSha256Digest(digest) &&
            artifact.GetProperty("id").GetString() == "claude:" + identity + ":" + digest;
    }

    private static bool IsCapturedReply(SceneEvent observation)
    {
        const string prefix = "claude-reply:";
        var identity = observation.SourceId;
        var interaction = observation.Payload.GetProperty("Interaction");
        return identity.StartsWith(prefix, StringComparison.Ordinal) &&
            Guid.TryParseExact(identity.AsSpan(prefix.Length), "N", out _) &&
            interaction.GetProperty("id").GetString() == identity &&
            interaction.GetProperty("author").GetString() == "claude-code";
    }

    private static bool IsCapturedWords(SceneEvent observation)
    {
        var interaction = observation.Payload.GetProperty("Interaction");
        return InterimWordsEvent.IsIdentity(observation.SourceId) && interaction.GetProperty("id").GetString() == observation.SourceId &&
            interaction.GetProperty("author").GetString() == "claude-code";
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 0) release();
    }

    public override string ToString() => "One owned task session grant";
}

internal sealed record OwnedTaskInitialization(string Session, long Ordinal, string Source, bool RuleReadOnly)
{
    internal static OwnedTaskInitialization? From(SceneEvent observation)
    {
        if (observation.Kind != SceneKind.HarnessObserved || observation.How != Observed.Observed ||
            !observation.Payload.TryGetProperty("Cli", out var cli) ||
            cli.GetProperty("type").GetString() != "system" ||
            !cli.TryGetProperty("subtype", out var subtype) || subtype.GetString() != "init" ||
            !cli.TryGetProperty("nativeSessionId", out var session) ||
            SceneEventValidation.ReadCliSettingLabel(session) is not { } nativeSession)
            return null;
        var ordinal = cli.GetProperty("ordinal").GetInt64();
        return observation.SourceId == SceneEventValidation.CliFrameSourceId(cli.GetProperty("run").GetString()!, ordinal, observation.Kind)
            ? new(nativeSession, ordinal, observation.SourceId, cli.TryGetProperty("settings", out var settings) &&
                settings.TryGetProperty("ruleReadOnly", out var observedReadOnly) && observedReadOnly.ValueKind == JsonValueKind.True) : null;
    }

    internal bool Precedes(SceneEvent command) => !command.Payload.TryGetProperty("Native", out var native) ||
        native.GetProperty("session").GetString() == Session && native.GetProperty("ordinal").GetInt64() > Ordinal;
}
