using Constellate.Contracts;
using Constellate.Memory;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderSelectedTurns(string? id, HarnessId? harness = null)
    {
        var scopeTitle = harness ?? (id is null ? _controller.HarnessFilter : null);
        Section(scopeTitle is { } owner ? "RECORDED TURNS · " + HarnessPresentation.Name(owner) : "RECORDED TURNS");
        var scene = _controller.Scene;
        if (harness is { } scope)
        {
            var scoped = MemorySearchPresentation.Sources(_controller.Document, scene.Seq)
                .Where(source => MemorySearchPresentation.SessionHarness(scene, source) == scope).TakeLast(6).ToArray();
            foreach (var turn in scoped) ShowTurn(turn);
            if (scoped.Length == 0) Detail("No conversation was recorded for this harness at this clock position.");
            return;
        }
        if (_controller.SelectionKind == ReplaySelectionKind.RecordedTurn && id is not null)
        {
            RenderRecordedTurn();
            return;
        }

        if (id is null)
        {
            var hidden = _controller.HarnessFilter is { } filter ? MemorySearchPresentation.WordsOutsideHarness(_controller.Document, scene, filter) : null;
            var recent = scene.Words.Values.Where(words => hidden?.Contains(words.Id) != true).OrderBy(words => words.At).TakeLast(6).ToArray();
            if (recent.Length == 0) Detail("No conversation was recorded at this clock position.");
            foreach (var words in recent) ShowWords(words);
            return;
        }

        var observation = _controller.SelectedLedgerObservation;
        var rule = observation is null ? scene.Rules.GetValueOrDefault(id) : null;
        if (_controller.LedgerSelection == id && rule?.ImportedOrigins is { Count: > 0 })
            Detail(ImportedRuleBasis, name: "RuleBasisCaption");
        var quote = observation is null ? scene.Words.GetValueOrDefault(id) : null;
        if (rule?.WordsId is { } wordsId) quote = scene.Words.GetValueOrDefault(wordsId);
        if (observation is null or SceneKind.CheckRecorded && scene.Checks.GetValueOrDefault(id) is { } check) quote = HumanSentence(check);
        var brief = observation is null ? scene.TaskBriefs.GetValueOrDefault(id) : null;
        if (brief is not null) { DetailTitle("Task request"); Detail(brief); }
        if (quote is not null) ShowWords(quote);

        var sessions = ContextSessions(id);
        var turns = sessions.Count == 0 ? [] : MemorySearchPresentation.Sources(_controller.Document, scene.Seq)
            .Where(source => source.Session is { } session && sessions.Contains(session) && source.InteractionId != quote?.Id)
            .TakeLast(6).ToArray();
        foreach (var turn in turns) ShowTurn(turn);
        if (quote is null && brief is null && turns.Length == 0)
            Detail("No recorded messages are available for this selection at this time. Select a session in Timeline, or open pending input when it appears.");

        void ShowWords(WordsNode words)
        {
            Detail(RecordedAuthorPrefix + words.Author + " · " + ReplayTime.Format(words.At));
            Detail(words.Text);
        }

        void ShowTurn(MemoryTurn turn)
        {
            Detail(RecordedAuthorPrefix + turn.Author + " · " + ReplayTime.Format(turn.InteractionAt));
            Detail(turn.Text);
        }
    }

    private void RenderContextMemory(string? id, HarnessId? harness = null)
    {
        var scene = _controller.Scene;
        Section(harness is { } owner ? "RULES FOR " + HarnessPresentation.Name(owner) : id is null ? "WORKSPACE RULES" : "LINKED RULES");
        var key = id is null ? null : _controller.SelectedFileCandidate?.Key ?? MemoryProjection.SelectedKey(scene, id);
        var sessions = id is null ? null : ContextSessions(id);
        var artifact = id is null ? null : ContextArtifact(id, _controller.SelectedLedgerObservation);
        var isPacket = id is not null && scene.Deliveries.Any(delivery => delivery.Packet == id);
        var received = scene.Deliveries.Where(delivery => (isPacket ? delivery.Packet == id : harness is { } scope
            ? HarnessPresentation.IncludesSession(scene, scope, delivery.Session) : sessions?.Contains(delivery.Session) == true) &&
            (artifact is null || delivery.CanAssociate(artifact))).Select(delivery => delivery.Revision).ToHashSet(StringComparer.Ordinal);
        var revisions = scene.Rules.Values.Where(rule => isPacket || harness.HasValue ? received.Contains(rule.Id)
            : id is null ? scene.Heads.GetValueOrDefault(rule.Key) == rule.Id
            : (key is not null && rule.Key == key) || rule.WordsId == id || received.Contains(rule.Id))
            .OrderBy(rule => rule.Key, StringComparer.Ordinal).ThenByDescending(rule => rule.At).ToArray();
        foreach (var rule in revisions)
        {
            DetailTitle(ReplayLabels.Rule(rule.Key));
            var state = scene.RuleRetractionFor(rule.Id)?.Review is not null ? "Retracted for future delivery" :
                scene.Heads.GetValueOrDefault(rule.Key) == rule.Id ? "Current at this clock" :
                scene.PendingProposals.Any(proposal => proposal.Id == rule.Id) ? "Pending proposal" : "Earlier revision";
            Detail(state + " · " + MemoryProjection.Basis(rule, PackagedRecording));
            Link(rule.Text ?? "Rule wording not reported", rule.Id);
        }
        if (revisions.Length == 0) Detail(id is null && harness is null ? "No workspace rules were recorded at this clock position."
            : "No linked rules were recorded for this selection at this clock position.");
        var open = ActionButton("Open Memory Navigator", () =>
        {
            if (harness is not null) _controller.SetHarnessFilter(harness);
            _controller.SetView(ReplayView.Memory);
        });
        open.Name = "OpenContextMemoryNavigator";
        _details.Children.Add(open);
    }

    private ArtifactNode? ContextArtifact(string id, SceneKind? observation)
    {
        var scene = _controller.Scene;
        if (observation is null or SceneKind.FileWritten && scene.Artifacts.GetValueOrDefault(id) is { } artifact) return artifact;
        return observation is null or SceneKind.CheckRecorded && scene.Checks.GetValueOrDefault(id) is { } check
            ? scene.Artifacts.GetValueOrDefault(check.Artifact) : null;
    }

    private HashSet<string> ContextSessions(string id)
    {
        var scene = _controller.Scene;
        var artifact = ContextArtifact(id, _controller.SelectedLedgerObservation);
        if (_controller.SelectedLedgerObservation is { } observation)
        {
            var session = observation == SceneKind.SessionStarted ? id : artifact?.Session;
            return session is not null && HarnessPresentation.IncludesSession(scene, _controller.HarnessFilter, session) ? [session] : [];
        }
        var task = scene.TaskBriefs.ContainsKey(id);
        var recipients = scene.Deliveries.Where(delivery => delivery.Packet == id).Select(delivery => delivery.Session).ToHashSet(StringComparer.Ordinal);
        return scene.Sessions.Values.Where(session => (session.Id == id || session.Id == artifact?.Session ||
            (task && session.Task == id) || recipients.Contains(session.Id)) &&
            HarnessPresentation.IncludesSession(scene, _controller.HarnessFilter, session.Id))
            .Select(session => session.Id).ToHashSet(StringComparer.Ordinal);
    }
}
