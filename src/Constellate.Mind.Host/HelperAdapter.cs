using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>The inspected three-call helper subset. No extraction, approval or second persistence layer.</summary>
internal sealed class HelperAdapter(IMindStore store, MindDispatcher dispatcher, string workspace)
{
    // AgentMemory.McpHost 2.3.1's measured default leaves 5904 UTF-16 characters for inner JSON.
    // Bounding the full compact default-STJ response is conservative, including its extra outer keys.
    private const int DefaultHelperResponseCharacters = 5904;
    private readonly SemaphoreSlim _remember = new(1, 1);

    public async Task<object> ProfileAsync(string project, JsonElement input, CancellationToken ct)
    {
        Project(project); WireInput.Object(input);
        var rules = await store.ListDecisionsAsync(null, ct);
        var selected = Select(rules, text => new { profile = new { text } });
        return selected.Text.Length == 0 ? new { profile = (object?)null } : new { profile = (object?)new { text = selected.Text } };
    }

    public async Task<object> RecallAsync(SourceRegistration caller, string project, JsonElement input, CancellationToken ct)
    {
        Project(project); WireInput.Object(input, "session", "query", "anchors");
        Session(caller, input);
        WireInput.Text(input, "query", ContractLimits.MaxRevisionTextLength);
        if (input.TryGetProperty("anchors", out var anchors))
        {
            if (anchors.ValueKind != JsonValueKind.Array || anchors.GetArrayLength() > 256) WireInput.Invalid();
            foreach (var anchor in anchors.EnumerateArray())
            {
                WireInput.Object(anchor, "kind", "value");
                var kind = WireInput.Text(anchor, "kind");
                if (kind is not ("path" or "symbol")) WireInput.Invalid();
                WireInput.Text(anchor, "value", 512);
            }
        }
        var rules = await store.ListDecisionsAsync(null, ct);
        var selected = Select(rules, text => new { context = new { workingMemory = text } });
        if (selected.Revisions.Count > 0)
        {
            var packet = "packet-" + Guid.NewGuid().ToString("N");
            var observed = new SceneEvent(0, "host:recall:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow,
                workspace, caller.Session, caller.Harness, SceneKind.ToolReturned, Observed.Observed,
                JsonSerializer.SerializeToElement(new
                {
                    tool = "recall", Packet = new { id = packet }, Revision = selected.Revisions.Select(r => new { id = r.Id }).ToArray(), basis = "hook returned"
                }));
            await dispatcher.RecordAsync(observed, InternalContext(caller, EventCapabilities.HookDelivery, Observed.Observed), ct);
        }
        return new { context = new { workingMemory = selected.Text } };
    }

    public async Task<object> RememberAsync(SourceRegistration caller, string project, JsonElement input, CancellationToken ct)
    {
        Project(project); WireInput.Object(input, "session", "turnId", "userText", "assistantText", "commit", "source");
        var session = Session(caller, input);
        var turn = WireInput.Text(input, "turnId");
        var words = WireInput.Text(input, "userText", ContractLimits.MaxRevisionTextLength);
        var assistant = OptionalText(input, "assistantText", ContractLimits.MaxRevisionTextLength);
        var commit = OptionalText(input, "commit", 64);
        if (commit is not null && (commit.Length is not (40 or 64) || !commit.All(Uri.IsHexDigit))) WireInput.Invalid();
        var source = OptionalText(input, "source", 512);
        if (source is not null && (source.Any(char.IsControl) || source.Contains("://", StringComparison.Ordinal) ||
            Uri.TryCreate(source, UriKind.Absolute, out _))) WireInput.Invalid();
        var payload = JsonSerializer.SerializeToElement(new { session, turnId = turn, userText = words, assistantText = assistant, commit, source });
        var identity = MindDispatcher.StableIdentity("remember", workspace, session, turn);
        await _remember.WaitAsync(ct);
        try
        {
            // The canonical ledger is the durable receipt index. No cache becomes another source of truth.
            var previous = await FindAsync(identity, ct);
            var observed = new SceneEvent(0, identity, previous?.Event.At ?? DateTimeOffset.UtcNow, workspace,
                session, caller.Harness, SceneKind.TurnEnded, Observed.Reported, payload);
            await dispatcher.RecordAsync(observed, InternalContext(caller, EventCapabilities.None, Observed.Reported), ct);
            var jobId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)).AsSpan(0, 16));
            return new { jobId };
        }
        finally { _remember.Release(); }
    }

    private async Task<RecordedEvent?> FindAsync(string sourceId, CancellationToken ct)
    {
        long after = 0;
        while (true)
        {
            var page = await store.ReadEventsAsync(after, ContractLimits.MaxEventPageSize, ct);
            var found = page.Items.FirstOrDefault(e => e.Event.SourceId == sourceId);
            if (found is not null) return found;
            if (page.NextAfterSeq is not { } next) return null;
            if (next <= after) throw new MindStoreException(MindStoreError.DataIntegrityError, "Event page did not advance.");
            after = next;
        }
    }

    private EventContext InternalContext(SourceRegistration caller, EventCapabilities capability, Observed how) =>
        new(workspace, caller.Session, caller.Harness,
            // Helper identities belong to the application. Session authorization precedes every lookup;
            // registered tool callers of one logical session share its helper receipt authority.
            "constellate-helper",
            how, capability | EventCapabilities.HostIdentity);

    private static string Session(SourceRegistration caller, JsonElement input)
    {
        var session = WireInput.Text(input, "session");
        if (!caller.CanUseTools || caller.Session != session)
            throw new MindStoreException(MindStoreError.Forbidden, "Session does not match the registered helper.");
        return session;
    }

    private void Project(string project)
    {
        if (project != workspace) throw new MindStoreException(MindStoreError.Forbidden, "Project is unavailable.");
    }

    private static string? OptionalText(JsonElement input, string name, int maximum) =>
        !input.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null ? null : WireInput.Text(input, name, maximum);

    private static (string Text, IReadOnlyList<Revision> Revisions) Select(IReadOnlyList<DecisionSummary> rules, Func<string, object> response)
    {
        var text = new StringBuilder(); var revisions = new List<Revision>();
        foreach (var rule in rules.Where(r => r.Head.State == "approved" && r.Head.Basis == "user-stated").OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            if (revisions.Count == ContractLimits.MaxPacketRevisions) break;
            var item = $"[{rule.Key} | {rule.Head.Id} | {rule.Head.Basis}]\n{rule.Head.Text}\n";
            var candidate = text.ToString() + item;
            var json = JsonSerializer.Serialize(response(candidate));
            if (json.Length > DefaultHelperResponseCharacters || Encoding.UTF8.GetByteCount(json) > ContractLimits.MaxIngressBytes) continue;
            text.Append(item); revisions.Add(rule.Head);
        }
        return (text.ToString(), revisions);
    }
}
