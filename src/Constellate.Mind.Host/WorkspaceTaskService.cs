using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>The original user request and its retained identity across receipt retries.</summary>
public sealed class WorkspaceTaskAttempt
{
    internal WorkspaceTaskAttempt(SceneEvent observed, string taskId, string brief)
    { Event = observed; TaskId = taskId; Brief = brief; }

    internal SceneEvent Event { get; }
    public string TaskId { get; }
    public string Brief { get; }
}

/// <summary>Workspace task creation for the in-process app owner.</summary>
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
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity("task-created", workspace, task),
            DateTimeOffset.UtcNow, workspace, null, HarnessId.None, SceneKind.TaskCreated, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, task, brief);
    }

    public async Task<RecordedEvent> SaveAsync(WorkspaceTaskAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        var original = attempt.Event;
        if (original.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "The task belongs to another workspace.");
        var saved = await store.RecordAsync(original, new(workspace, null, HarnessId.None, TaskCreationEvent.Owner,
            Observed.Observed, EventCapabilities.TaskCreation | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq || saved.Receipt.SourceId != original.SourceId ||
            saved.Receipt.Workspace != workspace || saved.Event.SourceId != original.SourceId ||
            !saved.Event.At.EqualsExact(original.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(original, original.How))
            throw new InvalidDataException("The task receipt does not identify the original brief.");
        return saved;
    }
}
