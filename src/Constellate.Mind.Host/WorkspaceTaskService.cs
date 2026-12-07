using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>
/// The original user request and its retained identity across receipt retries: a new task with its brief, or a session that
/// continues an existing task with the person's own instruction for it (the task's brief stays as it was).
/// </summary>
public sealed class WorkspaceTaskAttempt
{
    internal WorkspaceTaskAttempt(SceneEvent observed, string taskId, string brief, string sessionId, bool continues)
    { Event = observed; TaskId = taskId; Brief = brief; SessionId = sessionId; Continues = continues; }

    internal SceneEvent Event { get; }
    public string TaskId { get; }
    /// <summary>What the session is told, exactly as typed: the new task's brief, or this session's own instruction.</summary>
    public string Brief { get; }
    /// <summary>The session the host starts for this request: the task's first session, or the one the continuation names.</summary>
    public string SessionId { get; }
    /// <summary>The request continues a task that already exists.</summary>
    public bool Continues { get; }
}

public sealed class WorkspaceTaskLifecycleAttempt
{
    internal WorkspaceTaskLifecycleAttempt(SceneEvent observed) => Event = observed;
    internal SceneEvent Event { get; }
    public string TaskId => Event.Payload.GetProperty("Task").GetProperty("id").GetString()!;
    public string SourceId => Event.SourceId;
}

public sealed class WorkspaceSessionCommandAttempt
{
    internal WorkspaceSessionCommandAttempt(SceneEvent observed, Guid id, string session, string? text, Guid? target, string? revision, OverseerRuleRead? overseer)
    {
        Event = observed;
        Id = id;
        SessionId = session;
        Text = text;
        Target = target;
        Revision = revision;
        Overseer = overseer;
    }

    internal SceneEvent Event { get; }
    public Guid Id { get; }
    public string SessionId { get; }
    public string? Text { get; }
    public Guid? Target { get; }
    public string? Revision { get; }
    public OverseerRuleRead? Overseer { get; }
    /// <summary>The Overseer's drafted plan follow-up, sent with the owner's permission (W3).</summary>
    public OverseerPlanFollowUp? OverseerPlan { get; internal init; }
}

/// <summary>Workspace task commands for the in-process app owner.</summary>
public sealed class WorkspaceTaskService(IMindStore store, string workspace)
{
    public WorkspaceTaskAttempt Capture(string brief)
    {
        if (string.IsNullOrWhiteSpace(brief) || brief.Length > ContractLimits.MaxTaskBriefLength)
            throw new MindStoreException(MindStoreError.InvalidInput, "A nonblank task brief within the character limit is required.");
        var task = "task:" + Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.SerializeToElement(new { Task = new { id = task, goal = brief } });
        if (payload.GetProperty("Task").GetProperty("goal").GetString() != brief)
            throw new MindStoreException(MindStoreError.InvalidInput, "The task brief must contain valid Unicode text.");
        var observed = new SceneEvent(0, TaskCreationEvent.Identity(workspace, task),
            DateTimeOffset.UtcNow, workspace, null, HarnessId.None, SceneKind.TaskCreated, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        // A task's first session has the task's own identity, as every owned session had before a task could be continued.
        return new(observed, task, brief, "session:" + task["task:".Length..], continues: false);
    }

    /// <summary>
    /// A new session on an owned task that already exists: the person's instruction for it, kept beside the task's brief. The
    /// store admits it only for a task the owner created that has no recorded outcome and is not archived.
    /// </summary>
    public WorkspaceTaskAttempt CaptureContinuation(string task, string instruction)
    {
        SceneEventValidation.Identifier(task);
        if (!task.StartsWith("task:", StringComparison.Ordinal))
            throw new MindStoreException(MindStoreError.InvalidInput, "An owned task is required.");
        if (string.IsNullOrWhiteSpace(instruction) || instruction.Length > ContractLimits.MaxTaskBriefLength)
            throw new MindStoreException(MindStoreError.InvalidInput, "A nonblank instruction within the character limit is required.");
        var session = "session:" + Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.SerializeToElement(new { Task = new { id = task }, Session = new { id = session }, instruction });
        if (payload.GetProperty("instruction").GetString() != instruction)
            throw new MindStoreException(MindStoreError.InvalidInput, "The instruction must contain valid Unicode text.");
        var observed = new SceneEvent(0, TaskContinuationEvent.Identity(workspace, session),
            DateTimeOffset.UtcNow, workspace, null, HarnessId.None, SceneKind.TaskContinued, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, task, instruction, session, continues: true);
    }

    public WorkspaceTaskLifecycleAttempt CaptureFinish(string task, string outcome, IReadOnlyList<TaskEvidenceReference> evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        if (string.IsNullOrWhiteSpace(outcome) || outcome.Length > ContractLimits.MaxTaskBriefLength ||
            evidence.Count > ContractLimits.MaxEvidenceReferences)
            throw new MindStoreException(MindStoreError.InvalidInput, "A nonblank outcome and bounded evidence are required.");
        SceneEventValidation.Identifier(task);
        var payload = JsonSerializer.SerializeToElement(new
        {
            Task = new { id = task }, outcome, Evidence = evidence.Select(item => new { kind = item.Kind, id = item.Id }).ToArray()
        });
        if (payload.GetProperty("outcome").GetString() != outcome)
            throw new MindStoreException(MindStoreError.InvalidInput, "The task outcome must contain valid Unicode text.");
        return CaptureLifecycle(SceneKind.TaskFinished, MindDispatcher.StableIdentity("task-finished", workspace, task), payload);
    }

    public WorkspaceTaskLifecycleAttempt CaptureEndRequest(string task, string session)
    {
        SceneEventValidation.Identifier(task);
        SceneEventValidation.Identifier(session);
        var payload = JsonSerializer.SerializeToElement(new { Task = new { id = task }, Session = new { id = session }, reason = "user-request" });
        return CaptureLifecycle(SceneKind.SessionEndRequested, MindDispatcher.StableIdentity("session-end-requested", workspace, session), payload);
    }

    public WorkspaceTaskLifecycleAttempt CaptureArchive(string task, bool archived, string? previous)
    {
        SceneEventValidation.Identifier(task);
        var payload = JsonSerializer.SerializeToElement(new { Task = new { id = task }, archived, previous });
        return CaptureLifecycle(SceneKind.TaskArchiveChanged,
            MindDispatcher.StableIdentity("task-archive", workspace, task, Guid.NewGuid().ToString("N")), payload);
    }

    private WorkspaceTaskLifecycleAttempt CaptureLifecycle(SceneKind kind, string source, JsonElement payload)
    {
        var observed = new SceneEvent(0, source, DateTimeOffset.UtcNow, workspace, null, HarnessId.None, kind, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return new(observed);
    }

    public Task<RecordedEvent> SaveAsync(WorkspaceTaskAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        return SaveAsync(attempt.Event, EventCapabilities.TaskCreation, ct);
    }

    public Task<RecordedEvent> SaveLifecycleAsync(WorkspaceTaskLifecycleAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        return SaveAsync(attempt.Event, EventCapabilities.TaskLifecycle, ct);
    }

    public WorkspaceSessionCommandAttempt CaptureFollowUp(string task, string session, string text) =>
        CaptureFollowUp(task, session, text, null);

    public WorkspaceSessionCommandAttempt CaptureRuleDelivery(string task, string session, string revision, string exactWords)
    {
        SceneEventValidation.Identifier(revision);
        return CaptureFollowUp(task, session, exactWords, revision);
    }

    private WorkspaceSessionCommandAttempt CaptureFollowUp(string task, string session, string text, string? revision)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > ContractLimits.MaxTaskBriefLength)
            throw new MindStoreException(MindStoreError.InvalidInput, "A nonblank follow-up within the character limit is required.");
        return CaptureSessionCommand(task, session, text, null, revision);
    }

    public WorkspaceSessionCommandAttempt CaptureInterrupt(string task, string session, Guid? target) =>
        CaptureSessionCommand(task, session, null, target, null);

    public WorkspaceSessionCommandAttempt CaptureOverseerRuleRead(string task, string session, OverseerRuleRead approved) =>
        CaptureSessionCommand(task, session, approved.Prompt, null, null, approved);

    /// <summary>The Overseer's drafted plan follow-up, with the permission the owner gave for it (W3).</summary>
    public WorkspaceSessionCommandAttempt CaptureOverseerPlanFollowUp(string task, string session, OverseerPlanFollowUp drafted) =>
        CaptureSessionCommand(task, session, drafted.Prompt, null, null, plan: drafted);

    public Task<RecordedEvent> SaveSessionCommandAsync(WorkspaceSessionCommandAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        return SaveAsync(attempt.Event, EventCapabilities.TaskLifecycle, ct, SessionCommandEvent.Owner);
    }

    private WorkspaceSessionCommandAttempt CaptureSessionCommand(string task, string session, string? text, Guid? target, string? revision,
        OverseerRuleRead? overseer = null, OverseerPlanFollowUp? plan = null)
    {
        var id = Guid.NewGuid();
        object command;
        if (plan is not null) command = new { id, action = SessionCommandEvent.FollowUp, text, OverseerPlan = plan.ToPayload() };
        else if (overseer is not null) command = new
        {
            id, action = SessionCommandEvent.FollowUp, text,
            Overseer = new { key = overseer.Key, revision = overseer.Revision, earlierPacket = overseer.EarlierPacket, initialization = overseer.Initialization }
        };
        else if (revision is not null) command = new { id, action = SessionCommandEvent.FollowUp, text, revision };
        else if (text is not null) command = new { id, action = SessionCommandEvent.FollowUp, text };
        else command = new { id, action = SessionCommandEvent.Interrupt, target };
        var payload = JsonSerializer.SerializeToElement(new { Task = new { id = task }, Session = new { id = session }, Command = command });
        if (text is not null && payload.GetProperty("Command").GetProperty("text").GetString() != text)
            throw new MindStoreException(MindStoreError.InvalidInput, "The follow-up must contain valid Unicode text.");
        var observed = new SceneEvent(0, SessionCommandEvent.RequestSource(id), DateTimeOffset.UtcNow, workspace, null,
            HarnessId.None, SceneKind.SessionCommandRequested, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, id, session, text, target, revision, overseer) { OverseerPlan = plan };
    }

    private async Task<RecordedEvent> SaveAsync(SceneEvent original, EventCapabilities capability, CancellationToken ct,
        string owner = TaskCreationEvent.Owner)
    {
        if (original.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "The task belongs to another workspace.");
        var saved = await store.RecordAsync(original, new(workspace, null, HarnessId.None, owner,
            Observed.Observed, capability | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq || saved.Receipt.SourceId != original.SourceId ||
            saved.Receipt.Workspace != workspace || saved.Event.SourceId != original.SourceId ||
            !saved.Event.At.EqualsExact(original.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(original, original.How))
            throw new InvalidDataException("The task receipt does not identify the original action.");
        return saved;
    }
}
