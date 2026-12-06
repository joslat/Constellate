using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private readonly SemaphoreSlim exporter = new(1, 1);
    internal enum PublicationBoundary { IntentCommitted, BeforeRename, OriginalMoved, TargetMoved, BeforeAcknowledgement }
    internal Func<PublicationBoundary, Task>? PublicationProbe { get; set; }
    internal enum PublicationGuardPhase { NotReported, Binding, Recover, Prepare, Build, Readback, CaptureAccess, SaveIntent,
        ValidateIntent, SourceContent, SourceAccess, ApplyAccess, BeforeMove, MoveOriginal, DisplacedContent, DisplacedAccess, MoveTarget, Acknowledge, BackupParent }
    internal enum PublicationFailureCategory { Conflict, InvalidInput, Io, Access, AccessMismatch, CheckpointVersion,
        ObservedDigest, CanonicalFence, PendingCandidate, MissingStage, StageDigest, SourceDigest, ExistenceChanged }
    internal sealed record PublicationGuardFailure(PublicationGuardPhase Phase, PublicationFailureCategory Category, PublicationAccessDifference? Access);
    internal PublicationGuardPhase LastPublicationPhase { get; private set; }
    internal PublicationGuardFailure? FirstPublicationFailure { get; private set; }
    private sealed record PublicationIntent(string Id, MindSourceIdentity Source, long SourceVersion, string ExpectedDigest,
        long CanonicalSeq, string Stage, string Backup, string TargetDigest, MindGraph Target, PublicationAccess Access, int? LayoutVersion = null);
    private sealed record PublicationPlan(SourceData Source, long Seq, object Data, byte[] Ignore);

    public async Task RecoverExportsAsync(CancellationToken ct = default)
    {
        if (options.MindDirectory is null || options.RelateBinaryPath is null) return;
        if (sharedMind is null) throw GitWorkspaceDiscovery.Conflict();
        await sharedMind.ValidateAsync(ct);
        var source = await ReadAsync("MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.identity AS identity,s.directory AS directory",
            new { workspace = options.Workspace, source = sharedMind.Identity.SourceId }, ct);
        var rows = await ReadAsync("MATCH (e:SceneEvent {workspace:$workspace}) WHERE e.export IN ['pending','conflict'] RETURN e ORDER BY e.seq", new { workspace = options.Workspace }, ct);
        if (rows.Count != 0 && (source.Count != 1 || source[0]["identity"].As<string>() != SharedMindValidation.Json(sharedMind.Identity) ||
            !GitWorkspaceDiscovery.SamePath(source[0]["directory"].As<string>(), options.MindDirectory) ||
            rows.Any(row => !row["e"].As<INode>().Properties.TryGetValue("exportSource", out var bound) || bound?.ToString() != sharedMind.Identity.SourceId)))
            throw GitWorkspaceDiscovery.Conflict();
        foreach (var row in rows) await TryExportAsync(Recorded(row["e"].As<INode>()), ct);
    }

    private async Task TryExportAsync(RecordedEvent recorded, CancellationToken ct)
    {
        if (options.MindDirectory is null || options.RelateBinaryPath is null) return;
        await exporter.WaitAsync(ct);
        try
        {
            LastPublicationPhase = PublicationGuardPhase.NotReported;
            FirstPublicationFailure = null;
            FirstPublicationAccessDifference = null;
            if (sharedMind is null) throw Conflict();
            LastPublicationPhase = PublicationGuardPhase.Binding;
            await sharedMind.ValidateAsync(ct);
            LastPublicationPhase = PublicationGuardPhase.Recover;
            if (await WriteAsync(tx => RecoverPublicationAsync(tx, recorded, ct), ct)) return;
            LastPublicationPhase = PublicationGuardPhase.Prepare;
            var plan = await WriteAsync(tx => PreparePublicationAsync(tx, recorded, ct), ct);
            if (plan is null) return;
            var root = Path.Combine(Path.GetDirectoryName(sharedMind.MindDirectory)!, ".relate", "mind-exports");
            GitWorkspaceDiscovery.RequireRealPath(root);
            var owned = Path.Combine(root, "publication-" + Guid.NewGuid().ToString("N"));
            SharedMindSourceBinding.CreatePrivate(owned);
            var stageParent = Path.Combine(owned, "target");
            Directory.CreateDirectory(stageParent);
            var stage = Path.Combine(stageParent, "stage");
            LastPublicationPhase = PublicationGuardPhase.Build;
            if (!await WriteMarkdownAsync(stage, plan.Data, Path.Combine(owned, "parameters.json"), ct)) return;
            await File.WriteAllBytesAsync(Path.Combine(stage, ".gitignore"), plan.Ignore, ct);
            LastPublicationPhase = PublicationGuardPhase.Readback;
            var files = await SharedMindSourceBinding.PublicationFilesAsync(stage, ct);
            var graph = await sharedMind.PublicationGraphAsync(files, ct);
            if (SharedMindValidation.Json(graph with { Notes = [] }) != SharedMindValidation.Json(ExpectedPublicationGraph(plan.Data))) throw Conflict();
            LastPublicationPhase = PublicationGuardPhase.CaptureAccess;
            var intent = new PublicationIntent(NewId("publication:"), sharedMind.Identity, plan.Source.Version, plan.Source.ObservedDigest,
                plan.Seq, stage, Path.Combine(owned, "displaced", "backup"), SharedMindSourceBinding.Digest(files), graph,
                CapturePublicationAccess(sharedMind.MindDirectory, plan.Source.Observed, graph), 2);
            if (Encoding.UTF8.GetByteCount(SharedMindValidation.Json(intent)) > SharedMindLimits.MaxMaterializedBytes) throw Conflict();
            LastPublicationPhase = PublicationGuardPhase.SaveIntent;
            var saved = await WriteAsync(async tx =>
            {
                await sharedMind.ValidateAsync(ct);
                var current = await BoundPublicationSourceAsync(tx);
                if (!PublicationCheck(current.Version == intent.SourceVersion, PublicationFailureCategory.CheckpointVersion) ||
                    !PublicationCheck(current.ObservedDigest == intent.ExpectedDigest, PublicationFailureCategory.ObservedDigest) ||
                    !PublicationCheck(await CanonicalSeqAsync(tx) == intent.CanonicalSeq, PublicationFailureCategory.CanonicalFence) ||
                    !PublicationCheck(await MindHashAsync(sharedMind.MindDirectory, ct) == intent.ExpectedDigest, PublicationFailureCategory.SourceDigest))
                { await PublicationConflictAsync(tx, recorded.Event.SourceId, current); return false; }
                await Run(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) SET s.publication=$intent",
                    new { workspace = options.Workspace, source = intent.Source.SourceId, intent = SharedMindValidation.Json(intent) });
                await BumpLifecycleAsync(tx);
                return true;
            }, ct);
            if (!saved) return;
            await ProbeAsync(PublicationBoundary.IntentCommitted, ct);
            await WriteAsync(tx => RecoverPublicationAsync(tx, recorded, ct), ct);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            FirstPublicationFailure ??= new(LastPublicationPhase, error is UnauthorizedAccessException ? PublicationFailureCategory.Access : PublicationFailureCategory.Io, null);
            /* Approval is committed; pending intent and untouched backup permit recovery. */
        }
        catch (MindStoreException error) when (error.Error is MindStoreError.Conflict or MindStoreError.InvalidInput)
        {
            FirstPublicationFailure ??= new(LastPublicationPhase, error.Error == MindStoreError.InvalidInput ? PublicationFailureCategory.InvalidInput : PublicationFailureCategory.Conflict, null);
            await WriteAsync(async tx => { await PublicationConflictAsync(tx, recorded.Event.SourceId, await SourceAsync(tx, sharedMind!.Identity.SourceId)); return true; }, ct);
        }
        finally { exporter.Release(); }
    }

    private async Task<SourceData> BoundPublicationSourceAsync(IAsyncQueryRunner tx)
    {
        var source = await SourceAsync(tx, sharedMind!.Identity.SourceId) ?? throw Conflict();
        var rows = await Rows(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.directory AS directory,s.identity AS identity",
            new { workspace = options.Workspace, source = sharedMind.Identity.SourceId });
        if (source.Identity != sharedMind.Identity || rows.Count != 1 || rows[0]["identity"].As<string>() != SharedMindValidation.Json(source.Identity) ||
            !GitWorkspaceDiscovery.SamePath(rows[0]["directory"].As<string>(), sharedMind.MindDirectory)) throw Conflict();
        return source;
    }

    private async Task<PublicationPlan?> PreparePublicationAsync(IAsyncQueryRunner tx, RecordedEvent recorded, CancellationToken ct)
    {
        var source = await BoundPublicationSourceAsync(tx);
        var row = (await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$id}) RETURN e.export AS status,e.exportSource AS source",
            new { workspace = options.Workspace, id = recorded.Event.SourceId })).Single();
        if (row["status"].As<string>() == "succeeded") return null;
        if (row["source"]?.ToString() != source.Identity.SourceId) throw Conflict();
        var files = await SharedMindSourceBinding.PublicationFilesAsync(sharedMind!.MindDirectory, ct);
        if (!PublicationCheck(SharedMindSourceBinding.Digest(files) == source.ObservedDigest, PublicationFailureCategory.SourceDigest) ||
            !PublicationCheck(!(await CandidatesAsync(tx, source.Identity.SourceId)).Any(c => c.State == MindFileCandidateState.Pending), PublicationFailureCategory.PendingCandidate))
        { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return null; }
        return new(source, await CanonicalSeqAsync(tx), await ExportSnapshotAsync(tx, source), files.GetValueOrDefault(".gitignore") ?? ".cypherlite/\n*.lock\n.cypherlite.writer\n"u8.ToArray());
    }

    private async Task<bool> RecoverPublicationAsync(IAsyncQueryRunner tx, RecordedEvent recorded, CancellationToken ct)
    {
        await sharedMind!.ValidateAsync(ct);
        var source = await BoundPublicationSourceAsync(tx);
        var rows = await Rows(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.publication AS intent",
            new { workspace = options.Workspace, source = source.Identity.SourceId });
        if (rows.Single()["intent"] is null) return false;
        LastPublicationPhase = PublicationGuardPhase.ValidateIntent;
        var intent = SharedMindValidation.Parse<PublicationIntent>(rows[0]["intent"].As<string>());
        ValidatePublicationIntent(intent);
        var directory = sharedMind!.MindDirectory;
        LastPublicationPhase = PublicationGuardPhase.SourceContent;
        var actual = await MindHashAsync(directory, ct);
        if (!PublicationCheck(source.Version == intent.SourceVersion, PublicationFailureCategory.CheckpointVersion) ||
            !PublicationCheck(source.ObservedDigest == intent.ExpectedDigest, PublicationFailureCategory.ObservedDigest)) return await AbandonOrBlockAsync();
        if (actual == intent.TargetDigest)
        { var complete = await CompletePublicationAsync(tx, source, intent, recorded.Event.SourceId, ct); return !complete || recorded.Event.Seq <= intent.CanonicalSeq; }
        if (!PublicationCheck(await CanonicalSeqAsync(tx) == intent.CanonicalSeq, PublicationFailureCategory.CanonicalFence) ||
            !PublicationCheck(Directory.Exists(intent.Stage), PublicationFailureCategory.MissingStage)) return await AbandonOrBlockAsync();
        if ((await CandidatesAsync(tx, source.Identity.SourceId)).Any(c => c.State == MindFileCandidateState.Pending))
        { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true; }
        if (!PublicationCheck(await MindHashAsync(intent.Stage, ct) == intent.TargetDigest, PublicationFailureCategory.StageDigest)) throw Conflict();
        var metadataDirectory = !Directory.Exists(directory) && Directory.Exists(intent.Backup) ? intent.Backup : directory;
        LastPublicationPhase = PublicationGuardPhase.SourceAccess;
        if (!PublicationAccessMatches(metadataDirectory, intent.Access, parent: Path.GetDirectoryName(directory)))
        {
            if (actual == source.ObservedDigest && !Directory.Exists(intent.Backup)) await ForgetPreparedIntentAsync(tx, source);
            await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true;
        }
        if (LegacyPublicationBackup(intent) && Directory.Exists(directory) && !Directory.Exists(intent.Backup) && actual == intent.ExpectedDigest)
        {
            // A positively rechecked, still-unmoved legacy intent can prepare the new topology.
            // Its private bytes remain; already displaced/installed legacy intents keep their paths.
            await ForgetPreparedIntentAsync(tx, source);
            return false;
        }
        if (!LegacyPublicationBackup(intent))
        {
            LastPublicationPhase = PublicationGuardPhase.BackupParent;
            if (Directory.Exists(Path.GetDirectoryName(intent.Backup)) && !PublicationBackupParentMatches(Path.GetDirectoryName(intent.Backup)!, intent.Access))
            {
                if (actual == source.ObservedDigest && Directory.Exists(directory) && !Directory.Exists(intent.Backup)) await ForgetPreparedIntentAsync(tx, source);
                await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true;
            }
            PreparePublicationBackupParent(Path.GetDirectoryName(intent.Backup)!, intent.Access);
        }
        LastPublicationPhase = PublicationGuardPhase.ApplyAccess;
        ApplyPublicationAccess(intent.Stage, intent.Access, intent.Target); // Only the owned stage is modified, never an installed target.
        if (Directory.Exists(directory))
        {
            if (actual != intent.ExpectedDigest || Directory.Exists(intent.Backup)) return await AbandonOrBlockAsync();
            LastPublicationPhase = PublicationGuardPhase.BeforeMove;
            if (!PublicationCheck(await MindHashAsync(directory, ct) == intent.ExpectedDigest, PublicationFailureCategory.SourceDigest) || !PublicationAccessMatches(directory, intent.Access)) throw Conflict();
            await ProbeAsync(PublicationBoundary.BeforeRename, ct);
            await sharedMind.ValidateAsync(ct);
            if (!PublicationParentsMatch(intent))
            {
                if (await MindHashAsync(directory, ct) == source.ObservedDigest && !Directory.Exists(intent.Backup)) await ForgetPreparedIntentAsync(tx, source);
                await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true;
            }
            ct.ThrowIfCancellationRequested();
            LastPublicationPhase = PublicationGuardPhase.MoveOriginal;
            Directory.Move(directory, intent.Backup);
            LastPublicationPhase = PublicationGuardPhase.DisplacedContent;
            var displacedDigest = await MindHashAsync(intent.Backup, ct);
            if (displacedDigest == intent.ExpectedDigest) LastPublicationPhase = PublicationGuardPhase.DisplacedAccess;
            if (!PublicationCheck(displacedDigest == intent.ExpectedDigest, PublicationFailureCategory.SourceDigest) || !PublicationAccessMatches(intent.Backup, intent.Access, checkParent: false))
            {
                if (!Directory.Exists(directory))
                {
                    await sharedMind.ValidateAsync(ct);
                    if (!PublicationParentsMatch(intent)) { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true; }
                    Directory.Move(intent.Backup, directory);
                }
                if (Directory.Exists(directory)) await ForgetPreparedIntentAsync(tx, source);
                await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true;
            }
            await ProbeAsync(PublicationBoundary.OriginalMoved, ct);
        }
        else if (Directory.Exists(intent.Backup) && await MindHashAsync(intent.Backup, ct) != intent.ExpectedDigest) throw Conflict();
        else if (!Directory.Exists(intent.Backup) && intent.ExpectedDigest != SharedMindSourceBinding.Digest(new Dictionary<string, byte[]>())) throw Conflict();
        ct.ThrowIfCancellationRequested();
        await sharedMind.ValidateAsync(ct);
        LastPublicationPhase = PublicationGuardPhase.MoveTarget;
        if (!PublicationParentsMatch(intent)) { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true; }
        Directory.Move(intent.Stage, directory);
        await ProbeAsync(PublicationBoundary.TargetMoved, ct);
        await ProbeAsync(PublicationBoundary.BeforeAcknowledgement, ct);
        if (await MindHashAsync(directory, ct) != intent.TargetDigest)
        { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true; }
        var completed = await CompletePublicationAsync(tx, source, intent, recorded.Event.SourceId, ct);
        return !completed || recorded.Event.Seq <= intent.CanonicalSeq;

        async Task<bool> AbandonOrBlockAsync()
        {
            if (!Directory.Exists(directory) && Directory.Exists(intent.Backup) && await MindHashAsync(intent.Backup, ct) == source.ObservedDigest)
            {
                LastPublicationPhase = PublicationGuardPhase.BeforeMove;
                await sharedMind.ValidateAsync(ct);
                if (!PublicationParentsMatch(intent) || !PublicationAccessMatches(intent.Backup, intent.Access, checkParent: false))
                { await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true; }
                ct.ThrowIfCancellationRequested(); Directory.Move(intent.Backup, directory); actual = source.ObservedDigest;
            }
            if (actual == source.ObservedDigest)
            {
                await ForgetPreparedIntentAsync(tx, source);
                return false; // Retain old private stage/backup bytes; prepare against the current checkpoint.
            }
            await PublicationConflictAsync(tx, recorded.Event.SourceId, source); return true;
        }
    }

    private async Task ForgetPreparedIntentAsync(IAsyncQueryRunner tx, SourceData source)
    {
        await Run(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) REMOVE s.publication",
            new { workspace = options.Workspace, source = source.Identity.SourceId });
        await BumpLifecycleAsync(tx);
    }

    private void ValidatePublicationIntent(PublicationIntent intent)
    {
        if (intent.Source != sharedMind!.Identity || intent.SourceVersion < 1 || intent.CanonicalSeq < 1 ||
            string.IsNullOrWhiteSpace(intent.Stage) || string.IsNullOrWhiteSpace(intent.Backup) ||
            !Path.IsPathFullyQualified(intent.Stage) || !Path.IsPathFullyQualified(intent.Backup)) throw Conflict();
        SharedMindValidation.Digest(intent.ExpectedDigest); SharedMindValidation.Digest(intent.TargetDigest);
        _ = SharedMindValidation.Graph(intent.Target, requireWordLinks: true);
        if (intent.Access?.Files is null || intent.Access.Directories is null) throw Conflict();
        foreach (var directory in intent.Access.Directories)
        { SharedMindSourceBinding.RequireNotePath(directory.Source + "/.publication.md"); SharedMindSourceBinding.RequireNotePath(directory.Target + "/.publication.md"); }
        foreach (var file in intent.Access.Files)
        { SharedMindSourceBinding.RequireNotePath(file.Source); SharedMindSourceBinding.RequireNotePath(file.Target); }
        var root = Path.Combine(Path.GetDirectoryName(sharedMind.MindDirectory)!, ".relate", "mind-exports");
        var stageParent = Path.GetDirectoryName(intent.Stage)!;
        var owned = Path.GetDirectoryName(stageParent)!;
        if (Path.GetFileName(stageParent) != "target" || !GitWorkspaceDiscovery.SamePath(Path.GetDirectoryName(owned)!, root) || !Path.GetFileName(owned).StartsWith("publication-", StringComparison.Ordinal) ||
            !Guid.TryParseExact(Path.GetFileName(owned)[12..], "N", out _) || Path.GetFileName(intent.Stage) != "stage" ||
            !(intent.LayoutVersion is null && GitWorkspaceDiscovery.SamePath(intent.Backup, Path.Combine(owned, "backup")) ||
              intent.LayoutVersion == 2 && GitWorkspaceDiscovery.SamePath(intent.Backup, Path.Combine(owned, "displaced", "backup")))) throw Conflict();
        GitWorkspaceDiscovery.RequireRealPath(root);
        GitWorkspaceDiscovery.RequireRealPath(intent.Stage); GitWorkspaceDiscovery.RequireRealPath(intent.Backup);
    }

    private static bool LegacyPublicationBackup(PublicationIntent intent) => intent.LayoutVersion is null;

    private async Task<bool> CompletePublicationAsync(IAsyncQueryRunner tx, SourceData source, PublicationIntent intent, string eventId, CancellationToken ct)
    {
        LastPublicationPhase = PublicationGuardPhase.Acknowledge;
        await sharedMind!.ValidateAsync(ct);
        if (!PublicationParentsMatch(intent)) { await PublicationConflictAsync(tx, eventId, source); return false; }
        if (await MindHashAsync(sharedMind.MindDirectory, ct) != intent.TargetDigest)
        { await PublicationConflictAsync(tx, eventId, source); return false; }
        var old = await NotesAsync(tx, source.Identity.SourceId);
        await Run(tx, "MATCH (n:SharedMindNote {workspace:$workspace,source:$source}) DELETE n", new { workspace = options.Workspace, source = source.Identity.SourceId });
        foreach (var note in intent.Target.Notes)
        {
            var id = SharedMindValidation.NoteId(note); var prior = old.SingleOrDefault(n => n.NoteIdentity == id);
            var generation = prior is null ? 0 : prior.Generation + (prior.ObservedContentDigest == note.ContentDigest ? 0 : 1);
            var checkpoint = new MindNoteCheckpoint(id, generation, note.ContentDigest, note.ContentDigest, null, null);
            await Run(tx, "CREATE (:SharedMindNote {id:$id,workspace:$workspace,source:$source,payload:$payload})",
                new { id = SharedMindValidation.Key(options.Workspace, source.Identity.SourceId, id), workspace = options.Workspace, source = source.Identity.SourceId, payload = SharedMindValidation.Json(checkpoint) });
        }
        await SaveSourceAsync(tx, source with { Version = checked(source.Version + 1), PublishedDigest = intent.TargetDigest, ObservedDigest = intent.TargetDigest,
            Published = intent.Target, Observed = intent.Target, Blocked = false });
        await Run(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) REMOVE s.publication", new { workspace = options.Workspace, source = source.Identity.SourceId });
        await Run(tx, "MATCH (e:SceneEvent {workspace:$workspace,exportSource:$source}) WHERE e.seq <= $seq AND e.export IN ['pending','conflict'] SET e.export='succeeded'",
            new { workspace = options.Workspace, source = source.Identity.SourceId, seq = intent.CanonicalSeq });
        await BumpLifecycleAsync(tx);
        return true;
    }

    private async Task PublicationConflictAsync(IAsyncQueryRunner tx, string id, SourceData? source)
    {
        FirstPublicationFailure ??= new(LastPublicationPhase, PublicationFailureCategory.Conflict, null);
        await Run(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$id}) SET e.export='conflict'", new { workspace = options.Workspace, id });
        if (source is not null && !source.Blocked) { await SaveSourceAsync(tx, source with { Blocked = true }); await BumpLifecycleAsync(tx); }
    }

    private bool PublicationCheck(bool matches, PublicationFailureCategory category)
    {
        if (!matches) FirstPublicationFailure ??= new(LastPublicationPhase, category, null);
        return matches;
    }
    private static async Task<long> CanonicalSeqAsync(IAsyncQueryRunner tx) =>
        (await Rows(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.lastSeq AS seq")).Single()["seq"].As<long>();
    private async Task ProbeAsync(PublicationBoundary boundary, CancellationToken ct)
    { if (PublicationProbe is { } probe) await probe(boundary); ct.ThrowIfCancellationRequested(); }

    private static MindGraph ExpectedPublicationGraph(object data)
    {
        var json = JsonSerializer.SerializeToElement(data);
        static string Text(JsonElement value, string key) => value.GetProperty(key).GetString() ?? throw Conflict();
        return SharedMindValidation.Canonical(new(
            json.GetProperty("decisions").EnumerateArray().Select(r => new MindDecisionClaim(Text(r, "key"), Text(r, "scope"), Text(r, "head"))).ToArray(),
            json.GetProperty("revisions").EnumerateArray().Select(r => new MindRevisionClaim(Text(r, "id"), Text(r, "text"), Text(r, "basis"), Text(r, "state"), SharedMindSourceBinding.ParseTimestamp(Text(r, "at")))).ToArray(),
            json.GetProperty("interactions").EnumerateArray().Select(r => new MindInteractionClaim(Text(r, "id"), Text(r, "author"), Text(r, "text"), SharedMindSourceBinding.ParseTimestamp(Text(r, "at")))).ToArray(),
            json.GetProperty("supersedes").EnumerateArray().Select(r => new MindSupersedes(Text(r, "newer"), Text(r, "older"))).ToArray(),
            json.GetProperty("derives").EnumerateArray().Select(r => new MindDerivation(Text(r, "revision"), Text(r, "interaction"))).ToArray(), [])
        {
            Retractions = json.GetProperty("retractions").EnumerateArray().Select(r => new MindRetractionClaim(
                Guid.ParseExact(Text(r, "id"), "D"), Text(r, "revision"), Text(r, "reason"), SharedMindSourceBinding.ParseTimestamp(Text(r, "at")))).ToArray()
        });
    }

    private async Task<object> ExportSnapshotAsync(IAsyncQueryRunner tx, SourceData source)
    {
        var known = source.Observed;
        // A single read transaction serialized with ledger writes prevents mixed-head snapshots.
        var nodes = new { max = SharedMindLimits.MaxNodes + 1 };
        var edges = new { max = SharedMindLimits.MaxEdges + 1 };
        // Only the workspace's own items are shared (W5): a revision with a scope is a task item's or a personal copy, and it
        // stays in the working store. Nothing personal and nothing kept for one task is written to .mind/.
        var revisions = await Rows(tx, "MATCH (r:Revision) WHERE r.state IN ['approved','superseded'] AND r.scope IS NULL RETURN r.id AS id,r.text AS text,r.basis AS basis,r.state AS state,toString(r.at) AS at ORDER BY id LIMIT $max", nodes);
        var decisions = await Rows(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(r:Revision) WHERE r.state='approved' RETURN d.key AS key,d.scope AS scope,r.id AS head ORDER BY key LIMIT $max", new { workspace = options.Workspace, nodes.max });
        var interactions = await Rows(tx, "MATCH (r:Revision)-[:DERIVED_FROM]->(i:Interaction) WHERE r.scope IS NULL RETURN DISTINCT i.id AS id,i.author AS author,i.text AS text,toString(i.at) AS at ORDER BY id LIMIT $max", nodes);
        var supersedes = await Rows(tx, "MATCH (r:Revision)-[:SUPERSEDES]->(old:Revision) WHERE r.scope IS NULL AND old.scope IS NULL RETURN r.id AS newer,old.id AS older LIMIT $max", edges);
        var derives = await Rows(tx, "MATCH (r:Revision)-[:DERIVED_FROM]->(i:Interaction) WHERE r.scope IS NULL RETURN r.id AS revision,i.id AS interaction LIMIT $max", edges);
        var retractions = (known.Retractions ?? []).ToDictionary(claim => claim.Id);
        var approved = await Rows(tx, """
            MATCH (r:RuleRetraction {workspace:$workspace,source:$source})
            WHERE r.approvedAt IS NOT NULL RETURN r.id AS id,r.revision AS revision,r.reason AS reason,r.approvedAt AS at
            ORDER BY id LIMIT $max
            """, new { workspace = options.Workspace, source = source.Identity.SourceId, nodes.max });
        foreach (var row in approved)
        {
            var claim = new MindRetractionClaim(Guid.ParseExact(row["id"].As<string>(), "D"), row["revision"].As<string>(),
                row["reason"].As<string>(), Date(row["at"]));
            if (!retractions.TryAdd(claim.Id, claim) &&
                (retractions[claim.Id] != claim || !retractions[claim.Id].ApprovedAt.EqualsExact(claim.ApprovedAt))) throw Conflict();
        }
        if (revisions.Count + decisions.Count + interactions.Count + retractions.Count > SharedMindLimits.MaxNodes ||
            decisions.Count + supersedes.Count + derives.Count + retractions.Count > SharedMindLimits.MaxEdges) throw Conflict();
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        var ancestry = supersedes.ToLookup(row => row["newer"].As<string>(), row => row["older"].As<string>(), StringComparer.Ordinal);
        foreach (var decision in decisions)
        {
            var key = decision["key"].As<string>(); var pending = new Stack<string>(); pending.Push(decision["head"].As<string>());
            while (pending.TryPop(out var id))
            {
                if (owners.TryGetValue(id, out var previous)) { if (previous != key) throw Conflict(); continue; }
                owners.Add(id, key); foreach (var older in ancestry[id]) pending.Push(older);
            }
        }
        string ProjectionName(string label, string id)
        {
            var note = known.Notes.SingleOrDefault(n => n.Label == label && n.Identity == id);
            if (note is not null) return note.RelativePath[(label.Length + 1)..^3];
            if (label == "Revision" && owners.TryGetValue(id, out var key))
            {
                var oldHead = known.Decisions.SingleOrDefault(d => d.Key == key)?.Head;
                var prior = known.Notes.SingleOrDefault(n => n.Label == "Revision" && n.Identity == oldHead);
                if (prior is not null)
                {
                    var relative = prior.RelativePath[("Revision".Length + 1)..^3];
                    var slash = relative.LastIndexOf('/');
                    if (slash >= 0) return relative[..(slash + 1)] + NoteName(id);
                }
            }
            return NoteName(id);
        }
        object[] Values(IEnumerable<IRecord> rows, string? label = null, string? identity = null) => rows.Select(row =>
        {
            var value = row.Values.ToDictionary(pair => pair.Key, pair => pair.Value);
            if (identity is not null) value["name"] = ProjectionName(label!, row[identity].As<string>());
            return (object)value;
        }).ToArray();
        return new
        {
            revisions = Values(revisions, "Revision", "id"), decisions = Values(decisions, "Decision", "key"),
            interactions = Values(interactions, "Interaction", "id"), supersedes = Values(supersedes), derives = Values(derives),
            retractions = retractions.Values.OrderBy(claim => claim.Id).Select(claim =>
            {
                var id = claim.Id.ToString("D");
                return new { name = ProjectionName("Retraction", id), id, revision = claim.Revision, reason = claim.Reason, at = claim.ApprovedAt.ToString("O") };
            }).ToArray()
        };
    }

    private async Task<bool> WriteMarkdownAsync(string stage, object data, string parameterFile, CancellationToken ct)
    {
        await RelateProcess.VerifyBinaryAsync(options.RelateBinaryPath!, ct);
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data);
            if (bytes.Length > SharedMindLimits.MaxMaterializedBytes) throw Conflict();
            await File.WriteAllBytesAsync(parameterFile, bytes, ct);
            var start = new ProcessStartInfo(Path.GetFullPath(options.RelateBinaryPath!))
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var arg in new[] { "query", "--database", stage, "--snapshot-format", "markdown", "--markdown-body-properties", "Revision=text;Interaction=text;Retraction=reason", "--fetch-params", "data=" + parameterFile, "--jsonl", "--no-agent-mode" }) start.ArgumentList.Add(arg);
            foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("RELATE_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
            start.Environment["DO_NOT_TRACK"] = "1";
            // Fixed executable text; exact user words and identifiers travel only as fetched parameters.
            var result = await GitWorkspaceDiscovery.ProcessAsync(start, """
                    UNWIND $data.revisions AS row CREATE (:Revision {name:row.name,id:row.id,text:row.text,basis:row.basis,state:row.state,at:datetime(row.at)});
                    UNWIND $data.interactions AS row CREATE (:Interaction {name:row.name,id:row.id,author:row.author,text:row.text,at:datetime(row.at)});
                    UNWIND $data.decisions AS row CREATE (:Decision {name:row.name,key:row.key,scope:row.scope});
                    UNWIND $data.decisions AS row MATCH (d:Decision {key:row.key}), (r:Revision {id:row.head}) CREATE (d)-[:HEAD]->(r);
                    UNWIND $data.supersedes AS row MATCH (r:Revision {id:row.newer}), (old:Revision {id:row.older}) CREATE (r)-[:SUPERSEDES]->(old);
                    UNWIND $data.derives AS row MATCH (r:Revision {id:row.revision}), (i:Interaction {id:row.interaction}) CREATE (r)-[:DERIVED_FROM]->(i);
                    UNWIND $data.retractions AS row MATCH (r:Revision {id:row.revision}) CREATE (:Retraction {name:row.name,id:row.id,reason:row.reason,at:datetime(row.at)})-[:RETRACTS]->(r);
                    """, 8192, TimeSpan.FromSeconds(20), ct);
            return result.Exit == 0;
        }
        finally { if (File.Exists(parameterFile)) File.Delete(parameterFile); }
    }

    private static string NoteName(string identity)
    {
        var readable = new string(identity.Take(24).Select(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'
            ? char.ToLowerInvariant(character) : '_').ToArray());
        // name controls a portable filename; id/key retains the exact logical identity. The full hash
        // distinguishes Windows case/sanitization aliases without relying on Relate's filename rewrite.
        return "n-" + readable + "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }
    private static async Task<string> MindHashAsync(string directory, CancellationToken ct)
        => SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(directory, ct));
}
