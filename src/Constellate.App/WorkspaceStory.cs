using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

// Read-only explanation: task facts when reported, otherwise explicitly workspace/rule-scoped evidence.
internal sealed record WorkspaceStory(RuleNode? Instruction, RuleNode? EarlierInstruction, CheckNode? Latest,
    CheckNode? EarlierFailure, WordsNode? HumanSentence, IReadOnlyList<SessionNode> EarlierHolders, IReadOnlyList<CheckNode> ObservedChecks, bool CurrentInstructionChecked, string Notice)
{
    internal static WorkspaceStory Read(ReplayDocument document, ReplayScene scene) => Read(document, scene, null);

    internal static WorkspaceStory Read(ReplayDocument document, ReplayScene scene, HarnessId? filter)
    {
        var instruction = scene.Heads.GetValueOrDefault("import.checkpoint") is { } head ? scene.Rules.GetValueOrDefault(head) : null;
        var predecessors = instruction is null ? [] : scene.Predecessors(instruction.Id).ToArray();
        var earlier = predecessors.Length == 1 ? scene.Rules.GetValueOrDefault(predecessors[0]) : null;
        bool FitsTask(string sessionId) => scene.Sessions.TryGetValue(sessionId, out var session) &&
            (scene.Task is null || session.Task is null || session.Task == scene.Task);
        bool Importer(CheckNode check) => !check.IsFileDigest && scene.Artifacts.TryGetValue(check.Artifact, out var file) &&
            Path.GetFileName(file.Path.Replace('\\', '/')) == "ImportBatch.cs" && FitsTask(file.Session);
        var holders = scene.StaleHolders("import.checkpoint").Where(item => FitsTask(item.Id)).ToArray();
        static string? CheckId(SceneEvent item) => item.Payload.ValueKind == JsonValueKind.Object && item.Payload.TryGetProperty("Check", out var check) &&
            check.ValueKind == JsonValueKind.Object && check.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
        var order = document.ProjectedEvents.Where(item => item.Seq <= scene.Seq && item.Kind == SceneKind.CheckRecorded)
            .Select(item => (Id: CheckId(item), item.Seq)).Where(item => item.Id is not null).GroupBy(item => item.Id!)
            .Where(group => group.Count() == 1).ToDictionary(group => group.Key, group => group.Single().Seq, StringComparer.Ordinal);
        var related = scene.Checks.Values.Where(check => order.ContainsKey(check.Id) && Importer(check)).OrderBy(check => order[check.Id]).ToArray();
        string? ImporterRevision(CheckNode check)
        {
            var file = scene.Artifacts[check.Artifact];
            var packets = scene.Deliveries.Where(item => item.CanAssociate(file) &&
                scene.Rules.GetValueOrDefault(item.Revision)?.Key == "import.checkpoint").Select(item => (item.Packet, item.Revision)).Distinct().ToArray();
            return packets.Length == 1 ? packets[0].Revision : null;
        }
        var candidates = related.Where(check => ImporterRevision(check) is not null).ToArray();
        var current = candidates.Where(check => ImporterRevision(check) == instruction?.Id).ToArray();
        var pool = current.Length > 0 ? current : candidates;
        // Multiple checked artifacts at the same rule are separate branches, never an arbitrary winner.
        var files = pool.Select(check => check.Artifact).Distinct(StringComparer.Ordinal).ToArray();
        var latest = files.Length == 1 ? pool.MaxBy(check => order[check.Id]) : null;
        CheckNode? before = null; WordsNode? words = null;
        var linkedToHead = false;
        if (latest is not null)
        {
            var path = scene.Trace(latest.Id); linkedToHead = ImporterRevision(latest) == instruction?.Id;
            if (linkedToHead)
            {
                if (path.Count > 4 && path[4] == instruction!.Id && scene.Words.TryGetValue(path[^1], out var human) && human.Author == "you" && instruction!.Basis == "user-stated" && human.Text == instruction.Text) words = human;
                if (instruction!.Evidence is { } evidence && scene.Checks.TryGetValue(evidence, out var failed) && !failed.Passed && Importer(failed) &&
                    order.TryGetValue(failed.Id, out var failedOrder) && failedOrder < order[latest.Id])
                {
                    var oldTask = scene.Sessions[scene.Artifacts[failed.Artifact].Session].Task;
                    var newTask = scene.Sessions[scene.Artifacts[latest.Artifact].Session].Task;
                    if (oldTask is null || newTask is null || oldTask == newTask) before = failed;
                }
            }
        }
        var taskKnown = latest is not null && scene.Task is not null && scene.Sessions[scene.Artifacts[latest.Artifact].Session].Task == scene.Task;
        var notice = latest is null ? related.Length > 0 ? "These are recorded file checks; a unique current instruction/file chain is not established."
            : "A linked importer check is not reported. Missing or competing evidence is not treated as success."
            : !linkedToHead ? "This file check used an earlier instruction. A check of the current instruction is not reported."
            : "Checks measure the linked file; rule receipts do not prove model use or causality.";
        if (!taskKnown) notice += " Task association is not fully reported; this view uses workspace/rule scope, not current configuration.";
        if (filter is null) return new(instruction, earlier, latest, before, words, holders, related, linkedToHead, notice);

        // Keep the workspace-wide decision about chain uniqueness. Hiding a competing
        // branch is not evidence that the remaining branch is canonical.
        var shown = related.Where(check => HarnessPresentation.IncludesCheck(scene, filter, check)).ToArray();
        if (latest is not null && !shown.Contains(latest)) { latest = null; before = null; words = null; linkedToHead = false; }
        if (before is not null && !shown.Contains(before)) before = null;
        if (latest is null) notice = shown.Length == 0 ? "No importer checks are shown for this harness at the selected time."
            : "Shown checks are recorded file results. Review All harnesses for the workspace-wide result and evidence.";
        return new(instruction, earlier, latest, before, words, holders.Where(item => item.Harness == filter).ToArray(), shown,
            linkedToHead, notice);
    }
}
