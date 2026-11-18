using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;

namespace Constellate.Mind.Host.Tests;

/// <summary>Test ledger only. Workflow choices delegate to the same pure policy consumed by A.</summary>
internal sealed class LedgerDouble : IMindStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, Revision> _heads = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Revision> _revisions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Key, string? Expected, string By, string? Evidence)> _proposals = [];
    private readonly HashSet<string> _everHead = [];
    private readonly HashSet<string> _everIssued = [];
    private readonly Dictionary<(string Candidate, string Words), Revision> _approvals = [];
    private readonly Dictionary<string, (string Text, bool Composer)> _words = [];
    private readonly Dictionary<string, Artifact> _artifacts = [];
    private readonly Dictionary<string, string> _producers = [];
    private readonly Dictionary<string, Evidence> _checks = [];
    private readonly List<(string Session, Packet Packet, string Basis)> _deliveries = [];
    private readonly Dictionary<string, (string Owner, string Content, RecordedEvent Recorded)> _events = [];
    private int _nextId;
    public int Calls { get; private set; }
    public HashSet<string> Sessions { get; } = [];
    public IReadOnlyList<(string Session, Packet Packet, string Basis)> Deliveries => _deliveries;
    public IReadOnlyList<RecordedEvent> Events => _events.Values.Select(v => v.Recorded).OrderBy(v => v.Event.Seq).ToArray();

    private T Run<T>(CancellationToken ct, Func<T> action)
    {
        lock (_sync) { ct.ThrowIfCancellationRequested(); Calls++; return action(); }
    }

    private static MindStoreException Error(MindStoreError error = MindStoreError.NotFound) => new(error, "Test ledger rejected the operation.");
    private void Session(SessionRef session)
    {
        if (session.Workspace != "checkpoint-lab" || !Sessions.Contains(session.Session)) throw Error();
    }

    public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => Task.FromResult(Run(ct, () =>
    {
        Session(session);
        if (!_heads.TryGetValue(key, out var head)) throw Error();
        var packet = new Packet($"packet-{++_nextId}", [head]);
        _deliveries.Add((session.Session, packet, "tool returned")); _everIssued.Add(head.Id);
        return packet;
    }));

    public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => Task.FromResult(Run(ct, () =>
    {
        Session(by); MindPolicy.ValidateText(text);
        var hasHead = _heads.TryGetValue(key, out var head);
        MindPolicy.ValidateProposal(hasHead, evidence.Length);
        if (evidence.Any(e => !_checks.ContainsKey(e.Check))) throw Error();
        var proposed = new Revision($"revision-{++_nextId}", text, "agent-inferred", "proposed", DateTimeOffset.UtcNow, !hasHead);
        _revisions.Add(proposed.Id, proposed);
        _proposals.Add(proposed.Id, (key, hasHead ? head!.Id : proposed.Id, by.Session, evidence.FirstOrDefault()?.Check));
        if (!hasHead) { _heads[key] = proposed; _everHead.Add(proposed.Id); }
        return proposed;
    }));

    public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => Task.FromResult(Run(ct, () =>
    {
        if (!_words.TryGetValue(yourWords.Id, out var words) || !words.Composer) throw Error(MindStoreError.Forbidden);
        if (_approvals.TryGetValue((revisionId, yourWords.Id), out var prior)) return prior;
        if (!_proposals.TryGetValue(revisionId, out var proposal)) throw Error();
        if (_heads.GetValueOrDefault(proposal.Key)?.Id != proposal.Expected) throw Error(MindStoreError.Conflict);
        var candidate = _revisions[revisionId];
        var fresh = MindPolicy.ShouldCreateApprovalRevision(_everHead.Contains(revisionId), _everIssued.Contains(revisionId));
        var approved = candidate with { Id = fresh ? $"revision-{++_nextId}" : candidate.Id, Text = words.Text,
            Basis = "user-stated", State = "approved", At = DateTimeOffset.UtcNow, IsHead = true };
        _revisions[approved.Id] = approved; _heads[proposal.Key] = approved; _everHead.Add(approved.Id);
        _proposals[approved.Id] = proposal;
        _approvals.Add((revisionId, yourWords.Id), approved);
        return approved;
    }));

    public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => Task.FromResult(Run(ct, () =>
    {
        context.ValidateScope(observed);
        var canProject = context.CanProject(observed);
        var canonical = SceneEventJson.CanonicalContent(observed, context.NormalizedHow);
        if (_events.TryGetValue(observed.SourceId, out var prior))
        {
            if (prior.Owner != context.SourceOwner || (prior.Recorded.Metadata.Projection == ProjectionDisposition.Applied && !canProject))
                throw Error(MindStoreError.Forbidden);
            if (prior.Content != canonical) throw Error(MindStoreError.Conflict);
            return prior.Recorded;
        }
        if (canProject) Project(observed, context);
        var canonicalEvent = observed with { Seq = _events.Count + 1, How = context.NormalizedHow };
        var recorded = new RecordedEvent(canonicalEvent,
            new EventReceipt(Guid.NewGuid().ToString("N"), observed.Workspace, observed.SourceId, canonicalEvent.Seq),
            new EventMetadata(canProject ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false));
        _events.Add(observed.SourceId, (context.SourceOwner, canonical, recorded));
        return recorded;
    }));

    private void Project(SceneEvent observed, EventContext context)
    {
        var payload = observed.Payload;
        switch (observed.Kind)
        {
            case SceneKind.SessionStarted: Sessions.Add(observed.Session!); break;
            case SceneKind.FileWritten:
                var artifact = payload.GetProperty("Artifact");
                var version = new Artifact(artifact.GetProperty("id").GetString()!, artifact.GetProperty("path").GetString(), artifact.GetProperty("digest").GetString());
                _artifacts[version.Id] = version; _producers[version.Id] = observed.Session!;
                break;
            case SceneKind.CheckRecorded:
                var result = payload.GetProperty("Check"); var id = result.GetProperty("id").GetString()!;
                var target = payload.GetProperty("Artifact").GetProperty("id").GetString()!;
                if (!_artifacts.TryGetValue(target, out var checkedArtifact)) throw Error();
                var check = new Check(id, result.GetProperty("passed").GetBoolean(),
                    result.TryGetProperty("faultRow", out var row) ? row.GetInt32() : null,
                    result.TryGetProperty("boundary", out var boundary) ? boundary.GetString() : null,
                    result.TryGetProperty("rowCount", out var count) ? count.GetInt64() : null,
                    result.TryGetProperty("missing", out var missing) ? missing.EnumerateArray().Select(v => v.GetInt32()).ToArray() : null,
                    result.GetProperty("at").GetDateTimeOffset());
                var evidence = new Evidence(check, checkedArtifact);
                if (_checks.TryGetValue(id, out var previous) && JsonSerializer.Serialize(previous) != JsonSerializer.Serialize(evidence)) throw Error(MindStoreError.Conflict);
                _checks[id] = evidence;
                break;
            case SceneKind.TurnEnded:
                var interaction = payload.GetProperty("Interaction");
                var interactionId = interaction.GetProperty("id").GetString()!;
                var text = interaction.GetProperty("text").GetString()!;
                if (_words.TryGetValue(interactionId, out var old) && old.Text != text) throw Error(MindStoreError.Conflict);
                _words.TryAdd(interactionId, (text, context.Capabilities.HasFlag(EventCapabilities.ComposerWords)));
                break;
            case SceneKind.ToolReturned when payload.TryGetProperty("Packet", out _):
                var included = payload.GetProperty("Revision");
                var ids = included.ValueKind == JsonValueKind.Array ? included.EnumerateArray().Select(v => v.GetProperty("id").GetString()!).ToArray()
                    : [included.GetProperty("id").GetString()!];
                var packet = new Packet(payload.GetProperty("Packet").GetProperty("id").GetString()!, ids.Select(i => _revisions[i]).ToArray());
                _deliveries.Add((observed.Session!, packet, payload.GetProperty("basis").GetString()!));
                foreach (var revision in packet.Includes) _everIssued.Add(revision.Id);
                break;
        }
    }

    public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => Task.FromResult(Run<IReadOnlyList<DecisionSummary>>(ct, () =>
    {
        if (taskId is not (null or "task-import")) throw Error();
        return _heads.OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => MindPolicy.Summarize(h.Key, h.Value)).ToArray();
    }));

    public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => Task.FromResult(Run(ct, () => _checks.GetValueOrDefault(checkId) ?? throw Error()));

    public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => Task.FromResult(Run<IReadOnlyList<StaleHolder>>(ct, () =>
    {
        var head = _heads[key];
        return _deliveries.Where(d => d.Packet.Includes.Any(r => _proposals[r.Id].Key == key && r.Id != head.Id) &&
                !_deliveries.Any(newer => newer.Session == d.Session && newer.Packet.Includes.Any(r => r.Id == head.Id)))
            .Select(d => new StaleHolder(d.Session, null, d.Packet.Includes.Single(r => _proposals[r.Id].Key == key).Id, d.Packet.Id,
                _producers.Where(p => p.Value == d.Session).Select(p => p.Key).ToArray(),
                _checks.Values.Where(c => _producers[c.Artifact.Id] == d.Session).Select(c => c.Check.Passed!.Value).ToArray())).ToArray();
    }));

    public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => Task.FromResult(Run<IReadOnlyList<Provenance>>(ct, () =>
    {
        var evidence = _checks[checkId]; var session = _producers[evidence.Artifact.Id];
        return _deliveries.Where(d => d.Session == session).SelectMany(d => d.Packet.Includes.Where(r => r.Basis == "user-stated")
            .Select(r => new Provenance(evidence.Check.Passed!.Value, evidence.Artifact.Id, session, d.Packet.Id, r.Id,
                "you", r.Text, _proposals[r.Id].By, _proposals[r.Id].Evidence))).ToArray();
    }));

    public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => Task.FromResult(Run<IReadOnlyList<RevisionRecipient>>(ct, () =>
        _deliveries.Where(d => d.Packet.Includes.Any(r => r.Id == revisionId)).SelectMany(d => _producers.Where(p => p.Value == d.Session)
            .Select(p => new RevisionRecipient(d.Session, d.Packet.Id, revisionId, p.Key))).ToArray()));

    public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => Task.FromResult(Run(ct, () =>
    {
        SceneEventValidation.ValidateEventPage(afterSeq, pageSize);
        var items = Events.Where(e => e.Event.Seq > afterSeq).Take(pageSize).ToArray();
        return new EventPage(items, items.Length == pageSize ? items[^1].Event.Seq : null);
    }));
}
