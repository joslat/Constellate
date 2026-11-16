using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>A host-built MCP response, not a client receipt, delivery or proof of model use.</summary>
public sealed record EvidenceReadObservation(long Ordinal, string Workspace, string Session,
    string RequestedCheckId, string ReturnedCheckId, string ArtifactId, bool? Passed, DateTimeOffset At)
{
    public bool ResponseBuilt => true;
}

/// <summary>Available describes bounded observation coverage, not evidence that any read occurred.</summary>
public sealed record EvidenceReadSnapshot(bool Available, bool Overflowed, IReadOnlyList<EvidenceReadObservation> Items);

internal sealed class EvidenceReadObservations
{
    internal const int Capacity = 128;
    private readonly object sync = new();
    private readonly List<EvidenceReadObservation> items = [];
    private bool overflowed;

    internal EvidenceReadSnapshot Snapshot()
    {
        lock (sync) return new(!overflowed, overflowed, Array.AsReadOnly(items.ToArray()));
    }

    // Called only after the authenticated MCP handler has built its successful response.
    // Invalid returned identity is not verification evidence, and does not change the tool result.
    internal void Record(string workspace, SourceRegistration caller, string requestedCheck, object result, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (caller.Session is null || !caller.CanUseTools || result is not Evidence { Check: not null, Artifact: not null } evidence ||
            evidence.Check.Id != requestedCheck) return;
        try
        {
            SceneEventValidation.Identifier(workspace); SceneEventValidation.Identifier(caller.Session);
            SceneEventValidation.Identifier(requestedCheck); SceneEventValidation.Identifier(evidence.Artifact.Id);
        }
        catch (MindStoreException) { return; }
        lock (sync)
        {
            ct.ThrowIfCancellationRequested();
            if (overflowed) return;
            if (items.Count == Capacity) { overflowed = true; return; }
            items.Add(new(items.Count + 1, workspace, caller.Session, requestedCheck, evidence.Check.Id,
                evidence.Artifact.Id, evidence.Check.Passed, DateTimeOffset.UtcNow));
        }
    }
}
