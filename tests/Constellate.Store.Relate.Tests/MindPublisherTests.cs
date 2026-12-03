using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.Versioning;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class MindPublisherTests(ITestOutputHelper output)
{
    [Fact]
    public async Task RetractionProposalRequiresSeparateApprovalAndPublicationLeavesTheRuleDeliverable()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var ct = deadline.Token;
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("The original shared rule.");
        await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var options = new RelateStoreOptions("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source);
        var id = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        const string reason = "  The new workflow applies. 🔎\r\nKeep the history.  ";
        var at = DateTimeOffset.UtcNow;
        var context = new EventContext(options.Workspace, null, HarnessId.None, RuleRetractionEvent.Owner,
            Observed.Observed, EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity);
        var proposal = Propose(id, "r1", reason);
        var approval = Approve(id);
        await using (var store = await RelateMindStore.OpenAsync(fixture.Driver, options, ct))
        {
            var snapshot = await source.CaptureAsync(ct);
            await store.ReconcileMindAsync(snapshot, new(source.Identity, 0), ct);
            await StartAsync(store);
            await Refused(() => store.RetryRetractionPublicationAsync(id, ct), MindStoreError.NotFound);
            await Refused(() => store.RecordAsync(approval, context, ct), MindStoreError.NotFound);
            await Refused(() => store.RecordAsync(Propose(Guid.NewGuid(), "absent", reason), context, ct), MindStoreError.NotFound);
            var saved = await store.RecordAsync(proposal, context, ct);
            Assert.Equal(saved.Receipt, (await store.RecordAsync(proposal, context, ct)).Receipt);
            Assert.Equal(ExportStatus.NotApplicable, saved.Metadata.Export);
            Assert.Null((await source.CaptureAsync(ct)).Observed.Retractions);
            await Refused(() => store.RecordAsync(Propose(id, "r1", "Another reason."), context, ct), MindStoreError.Conflict);
            await store.RecordAsync(Propose(secondId, "r1", "A competing draft."), context, ct);

            var ignore = Path.Combine(source.MindDirectory, ".gitignore");
            var originalIgnore = await File.ReadAllBytesAsync(ignore, ct);
            await File.AppendAllTextAsync(ignore, "\n# fixture source changed\n", ct);
            var conflicted = await store.RecordAsync(approval, context, ct);
            Assert.Equal(ExportStatus.Conflict, conflicted.Metadata.Export);
            await File.WriteAllBytesAsync(ignore, originalIgnore, ct);
            var approved = await store.RetryRetractionPublicationAsync(id, ct);
            Assert.Equal(ExportStatus.Succeeded, approved.Metadata.Export);
            Assert.Equal(conflicted.Receipt, approved.Receipt);
            Assert.Equal(approved.Receipt, (await store.RecordAsync(approval, context, ct)).Receipt);
            await Refused(() => store.RecordAsync(Approve(secondId), context, ct), MindStoreError.Conflict);
            var activate = Action(id, RuleRetractionEvent.Activate, new
            {
                Retraction = new { id }, action = RuleRetractionEvent.Activate,
                Review = new
                {
                    commit = new string('a', 40), tree = new string('b', 40), noteDigest = "sha256:" + new string('c', 64),
                    PullRequest = new { repository = "fixture/repo", repositoryId = 75L, branch = "main", number = 7, head = new string('d', 40), reviewId = 100L }
                }
            });
            await Refused(() => store.RecordAsync(activate, context, ct), MindStoreError.Forbidden);
            var claim = Assert.Single((await source.CaptureAsync(ct)).Observed.Retractions!);
            Assert.Equal(new MindRetractionClaim(id, "r1", reason, approval.At), claim);
            Assert.True(claim.ApprovedAt.EqualsExact(approval.At));
            Assert.Equal("The original shared rule.", Assert.Single((await store.ReadDecisionAsync(new(options.Workspace, "publisher-session"), "rule", ct)).Includes).Text);
            Assert.Equal(3, (await store.ReadEventsAsync(0, 100, ct)).Items.Count(item => item.Event.Kind == SceneKind.RuleRetractionChanged));
        }

        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver, options, ct);
        var published = await source.CaptureAsync(ct);
        var version = Assert.Single((await reopened.ReadSharedMindStateAsync(ct)).Sources).Version;
        Assert.Empty((await reopened.ReconcileMindAsync(published, new(source.Identity, version), ct)).CandidateIds);
        Assert.Equal("r1", Assert.Single(await reopened.ListDecisionsAsync(null, ct)).Head.Id);
        Assert.Equal(reason, Assert.Single(published.Observed.Retractions!).Reason);

        SceneEvent Propose(Guid key, string revision, string words) => Action(key, RuleRetractionEvent.Propose, new
        { Retraction = new { id = key }, action = RuleRetractionEvent.Propose, Revision = new { id = revision }, reason = words });
        SceneEvent Approve(Guid key) => Action(key, RuleRetractionEvent.Approve, new { Retraction = new { id = key }, action = RuleRetractionEvent.Approve });
        SceneEvent Action(Guid key, string action, object data) => new(0, RuleRetractionEvent.Source(key, action), at,
            options.Workspace, null, HarnessId.None, SceneKind.RuleRetractionChanged, Observed.Observed, JsonSerializer.SerializeToElement(data));
        static async Task Refused(Func<Task> send, MindStoreError error) =>
            Assert.Equal(error, (await Assert.ThrowsAsync<MindStoreException>(send)).Error);
    }

    [Fact]
    public async Task ReviewedRetractionWithholdsOnlyNewDeliveriesAndKeepsEarlierReceipts()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: new("Checkpoint Lab", [new("resume-import", "Recover rows")],
            [new(HarnessId.Copilot, "GitHub Copilot"), new(HarnessId.ClaudeCode, "Claude Code")]));
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        const string original = "Keep the measured result.";
        await repo.WriteMindAsync(original);
        await repo.CommitAsync();
        await repo.GitAsync("remote", "add", "origin", "https://github.com/fixture/repo.git");
        var baseCommit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var options = new RelateStoreOptions("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source);
        var session = new SessionRef(options.Workspace, "publisher-session");
        var id = Guid.NewGuid();
        var context = new EventContext(options.Workspace, null, HarnessId.None, RuleRetractionEvent.Owner,
            Observed.Observed, EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity);
        const string ownedTask = "task:retraction-recipient";
        const string ownedSession = "session:retraction-recipient";
        const EventCapabilities commandCapabilities = EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity;
        var commandId = Guid.NewGuid();
        var commandContext = new EventContext(options.Workspace, null, HarnessId.None, SessionCommandEvent.Owner, Observed.Observed, commandCapabilities);
        string activationSource;
        string earlierPacket;
        await using (var store = await RelateMindStore.OpenAsync(fixture.Driver, options, ct))
        {
            await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, 0), ct);
            await StartAsync(store);
            await store.RecordAsync(ReviewAction(RuleRetractionEvent.Propose, new
            {
                Retraction = new { id }, action = RuleRetractionEvent.Propose, Revision = new { id = "r1" }, reason = "The policy was withdrawn."
            }), context, ct);
            var approval = await store.RecordAsync(ReviewAction(RuleRetractionEvent.Approve,
                new { Retraction = new { id }, action = RuleRetractionEvent.Approve }), context, ct);
            Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
            var note = Assert.Single((await source.CaptureAsync(ct)).Observed.Notes, item => item.Label == "Retraction");
            var path = ".mind/" + note.RelativePath;
            await repo.GitAsync("switch", "-c", "review");
            await repo.CommitAsync();
            var head = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
            var blob = (await repo.GitAsync("rev-parse", "HEAD:" + path)).Trim();
            await repo.GitAsync("switch", "main");
            await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "merge", "--no-ff", "--no-edit", "review");
            var merge = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
            var mergedAt = DateTimeOffset.UtcNow;
            using var github = new RetractionGitHubFixture(path, head, merge, blob, baseCommit, mergedAt);
            using var client = new HttpClient(github);
            var destination = await store.GetRetractionReviewDestinationAsync(id, client, ct);
            Assert.Equal(new(new("fixture/repo", "main"), 75L), destination);

            var staleReview = await Assert.ThrowsAsync<MindStoreException>(() => store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct));
            Assert.Equal(MindStoreError.Conflict, staleReview.Error);
            github.ReviewCommit = head;
            github.Permission = "read";
            var unauthorizedReview = await Assert.ThrowsAsync<MindStoreException>(() => store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct));
            Assert.Equal(MindStoreError.Conflict, unauthorizedReview.Error);
            github.Permission = "write";
            github.RepositoryId = 76L;
            var differentRepository = await Assert.ThrowsAsync<MindStoreException>(() => store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct));
            Assert.Equal(MindStoreError.Conflict, differentRepository.Error);
            github.RepositoryId = 75L;
            github.LaterAdverseReview = true;
            var laterAdverseReview = await Assert.ThrowsAsync<MindStoreException>(() => store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct));
            Assert.Equal(MindStoreError.Conflict, laterAdverseReview.Error);
            github.LaterAdverseReview = false;

            var earlier = await store.ReadDecisionAsync(session, "rule", ct);
            Assert.Equal(original, Assert.Single(earlier.Includes).Text);
            earlierPacket = earlier.Id;
            var evidence = await ControlledEvidenceAsync(store, repo.Checkout);
            var creation = Event(SceneKind.TaskCreated, new { Task = new { id = ownedTask, goal = "Controlled delivery recipient" } }) with
                { SourceId = TaskCreationEvent.Identity(options.Workspace, ownedTask), Harness = HarnessId.None };
            await store.RecordAsync(creation, new(options.Workspace, null, HarnessId.None, TaskCreationEvent.Owner,
                Observed.Observed, EventCapabilities.TaskCreation | EventCapabilities.HostIdentity), ct);
            var start = Event(SceneKind.SessionStarted, new { Task = new { id = ownedTask } }, ownedSession) with
                { SourceId = $"task-run:{ownedSession}:{SceneKind.SessionStarted}", Harness = HarnessId.ClaudeCode };
            await store.RecordAsync(start, new(options.Workspace, ownedSession, HarnessId.ClaudeCode, "workspace-task:retraction-recipient",
                Observed.Observed, EventCapabilities.Lifecycle), ct);
            var requested = await store.RecordAsync(Give(commandId), commandContext, ct);

            var grafts = Path.Combine(repo.Checkout, ".git", "info", "grafts");
            Directory.CreateDirectory(Path.GetDirectoryName(grafts)!);
            await File.WriteAllTextAsync(grafts, merge + "\n", ct);
            try
            {
                var graftRejection = await Assert.ThrowsAsync<MindStoreException>(() =>
                    store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct));
                Assert.Equal(MindStoreError.Conflict, graftRejection.Error);
            }
            finally { File.Delete(grafts); }
            var activation = await store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct);
            Assert.Equal(ProjectionDisposition.Applied, activation.Metadata.Projection);
            Assert.Equal(merge, activation.Event.Payload.GetProperty("Review").GetProperty("commit").GetString());
            activationSource = activation.Event.SourceId;
            var requestCount = github.RequestCount;
            Assert.Equal(activation.Receipt, (await store.ActivateReviewedRetractionAsync(id, destination, 7, client, ct)).Receipt);
            Assert.Equal(requestCount, github.RequestCount);
            Assert.Empty(await store.ListDecisionsAsync(null, ct));
            Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() => store.ReadDecisionAsync(session, "rule", ct))).Error);
            var recall = Event(SceneKind.ToolReturned, new
            {
                tool = "recall", Packet = new { id = "blocked-recall" }, Revision = new[] { new { id = "r1" } }, basis = "hook returned"
            }, session.Session);
            Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
                store.RecordAsync(recall, Context(recall, EventCapabilities.HookDelivery), ct))).Error);
            Assert.Equal(earlierPacket, Assert.Single(await store.FindRecipientsAsync("r1", ct)).Packet);
            Assert.Equal(requested.Receipt, (await store.RecordAsync(Give(commandId) with { At = requested.Event.At }, commandContext, ct)).Receipt);
            var nativeContext = commandContext with { Session = ownedSession, Harness = HarnessId.ClaudeCode };
            await store.RecordAsync(GiveFact(SessionCommandEvent.InputEcho, 2), nativeContext, ct);
            await store.RecordAsync(GiveFact(SessionCommandEvent.TurnSucceeded, 3), nativeContext, ct);
            Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
                store.RecordAsync(Give(Guid.NewGuid()), commandContext, ct))).Error);
            var (admitted, _, _) = await fixture.Driver.ExecutableQuery("MATCH (:Packet {id:$id})-[:INCLUDES]->(r:Revision) RETURN r.id AS id")
                .WithParameters(new { id = SessionCommandEvent.RulePacket(commandId) }).ExecuteAsync(ct);
            Assert.Equal("r1", Assert.Single(admitted)["id"].As<string>());

            var candidate = await store.ProposeRevisionAsync(session, "rule", "Successor proposal.", [new(evidence)], ct);
            var successor = await ApproveAsync(store, candidate.Id, "publisher-successor", "A separate successor rule.", ct);
            Assert.Equal(successor.Id, Assert.Single(await store.ListDecisionsAsync(null, ct)).Head.Id);
            Assert.Equal(successor.Text, Assert.Single((await store.ReadDecisionAsync(session, "rule", ct)).Includes).Text);
        }
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver, options, ct);
        var records = (await reopened.ReadEventsAsync(0, 100, ct)).Items;
        Assert.Single(records, row => row.Event.SourceId == activationSource);
        Assert.Equal(earlierPacket, Assert.Single(await reopened.FindRecipientsAsync("r1", ct)).Packet);
        Assert.Equal(original, (await source.CaptureAsync(ct)).Observed.Revisions.Single(item => item.Id == "r1").Text);

        SceneEvent ReviewAction(string action, object data) => new(0, RuleRetractionEvent.Source(id, action), DateTimeOffset.UtcNow,
            options.Workspace, null, HarnessId.None, SceneKind.RuleRetractionChanged, Observed.Observed, JsonSerializer.SerializeToElement(data));
        SceneEvent Give(Guid command) => Event(SceneKind.SessionCommandRequested, new
        {
            Task = new { id = ownedTask }, Session = new { id = ownedSession },
            Command = new { id = command, action = SessionCommandEvent.FollowUp, text = original, revision = "r1" }
        }) with { SourceId = SessionCommandEvent.RequestSource(command), Harness = HarnessId.None };
        SceneEvent GiveFact(string fact, long ordinal) => Event(SceneKind.SessionCommandObserved, new
        {
            Command = new { id = commandId, fact },
            Native = new { session = "review-fixture-native", ordinal, digest = "sha256:" + new string('a', 64) }
        }, ownedSession) with { SourceId = SessionCommandEvent.ObservationSource(commandId, fact), Harness = HarnessId.ClaudeCode };
    }

    private sealed class RetractionGitHubFixture(string path, string head, string merge, string blob, string baseCommit, DateTimeOffset mergedAt) : HttpMessageHandler
    {
        public string ReviewCommit { get; set; } = baseCommit;
        public string Permission { get; set; } = "write";
        public long RepositoryId { get; set; } = 75L;
        public bool LaterAdverseReview { get; set; }
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Null(request.Headers.Authorization);
            var uri = request.RequestUri!;
            Assert.Equal("https://api.github.com", uri.GetLeftPart(UriPartial.Authority));
            var body = uri.AbsolutePath switch
            {
                "/repos/fixture/repo" => (object)new { id = RepositoryId, full_name = "fixture/repo" },
                "/repos/fixture/repo/pulls/7" => (object)new
                {
                    number = 7, merged = true, merged_at = mergedAt, merge_commit_sha = merge,
                    @base = new { @ref = "main", repo = new { id = RepositoryId, full_name = "fixture/repo", owner = new { id = 20L, type = "Organization" } } },
                    head = new { sha = head }, user = new { id = 30L }
                },
                "/repos/fixture/repo/pulls/7/files" => new[] { new { filename = path, status = "added", sha = blob } },
                "/repos/fixture/repo/pulls/7/reviews" => LaterAdverseReview
                    ? new[] { Review(100, "APPROVED", -1), Review(101, "CHANGES_REQUESTED", 1) }
                    : new[] { Review(100, "APPROVED", -1) },
                "/repos/fixture/repo/collaborators/reviewer/permission" => new { permission = Permission, user = new { id = 40L } },
                _ when uri.AbsolutePath == "/repos/fixture/repo/contents/" + path && uri.Query == "?ref=" + head => new { type = "file", path, sha = blob },
                _ => throw new InvalidOperationException("Unexpected fixture request")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });

            object Review(long id, string state, int seconds) => new
            { id, state, commit_id = ReviewCommit, submitted_at = mergedAt.AddSeconds(seconds), user = new { id = 40L, type = "User", login = "reviewer" } };
        }
    }

    [Fact]
    public async Task CommittedRetractionClaimRoundTripsThroughPublicationWithoutWithholdingTheRule()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var ct = deadline.Token;
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        const string original = "Keep the measured result.";
        const string reason = "  Only the new workflow applies. 🔎\r\nPreserve older receipts.  ";
        var draft = Guid.Parse("6b24a68f-84c7-4be5-9fa5-8eb0e584ea02");
        await repo.WriteMindAsync(original);
        await repo.WriteRetractionAsync(draft, reason);
        await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var snapshot = await source.CaptureAsync(ct);
        var claim = Assert.Single(snapshot.Baseline.Retractions!);
        Assert.Equal(new MindRetractionClaim(draft, "r1", reason,
            new DateTimeOffset(2026, 11, 16, 12, 0, 0, TimeSpan.FromHours(2))), claim);
        Assert.Equal(claim, Assert.Single(snapshot.Observed.Retractions!));
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source), ct);
        var malformed = snapshot with { Baseline = snapshot.Baseline with { Retractions = [claim with { Revision = null! }] } };
        var invalid = await Assert.ThrowsAsync<MindStoreException>(() =>
            store.ReconcileMindAsync(malformed, new(source.Identity, 0), ct));
        Assert.Equal(MindStoreError.InvalidInput, invalid.Error);
        await store.ReconcileMindAsync(snapshot, new(source.Identity, 0), ct);
        var imported = Assert.Single((await store.ReadSharedMindStateAsync(ct)).ImportedClaims);
        Assert.Equal(claim, Assert.Single(imported.Claims.Retractions!));
        var collision = new SceneEvent(0, RuleRetractionEvent.Source(draft, RuleRetractionEvent.Propose), DateTimeOffset.UtcNow,
            "checkpoint-lab", null, HarnessId.None, SceneKind.RuleRetractionChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new
            {
                Retraction = new { id = draft }, action = RuleRetractionEvent.Propose, Revision = new { id = "r1" },
                reason = "A different local reason."
            }));
        var collisionError = await Assert.ThrowsAsync<MindStoreException>(() => store.RecordAsync(collision,
            new("checkpoint-lab", null, HarnessId.None, RuleRetractionEvent.Owner, Observed.Observed,
                EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity), ct));
        Assert.Equal(MindStoreError.Conflict, collisionError.Error);
        await StartAsync(store);
        var session = new SessionRef("checkpoint-lab", "publisher-session");
        Assert.Equal(original, Assert.Single((await store.ReadDecisionAsync(session, "rule", ct)).Includes).Text);
        Assert.DoesNotContain((await store.ReadEventsAsync(0, 100, ct)).Items, item => item.Event.Kind == SceneKind.RuleRetractionChanged);

        var evidence = await ControlledEvidenceAsync(store, repo.Checkout);
        var proposal = await store.ProposeRevisionAsync(session, "rule", "A later rule.", [new(evidence)], ct);
        await ApproveAsync(store, proposal.Id, "controlled-later-approval", "A later rule, with exact approved words.");
        Assert.Equal(ExportStatus.Succeeded, (await store.ReadEventsAsync(0, 100, ct)).Items.Last().Metadata.Export);
        var published = await source.CaptureAsync(ct);
        Assert.Equal(claim, Assert.Single(published.Observed.Retractions!));
        Assert.Equal(original, published.Observed.Revisions.Single(item => item.Id == claim.Revision).Text);
        var version = Assert.Single((await store.ReadSharedMindStateAsync(ct)).Sources).Version;
        Assert.Empty((await store.ReconcileMindAsync(published, new(source.Identity, version), ct)).CandidateIds);

        await repo.WriteRetractionAsync(Guid.NewGuid(), "A dirty unrelated note.");
        var edited = await source.CaptureAsync(ct);
        var error = await Assert.ThrowsAsync<MindStoreException>(() =>
            store.ReconcileMindAsync(edited, new(source.Identity, version), ct));
        Assert.Equal(MindStoreError.Conflict, error.Error);
    }

    [Fact]
    public async Task AValidatedNestedNotePublishesWithoutEscapingItsExistingAncestorPolicy()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Nested historical words.");
        var previous = Path.Combine(repo.Checkout, ".mind", "Revision", "revision.md");
        var nested = Path.Combine(repo.Checkout, ".mind", "Revision", "private", "revision.md");
        Directory.CreateDirectory(Path.GetDirectoryName(nested)!);
        string? policy = null;
        if (OperatingSystem.IsWindows())
        {
            var access = new DirectorySecurity(); access.SetAccessRuleProtection(true, false);
            access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(Path.GetDirectoryName(nested)!).SetAccessControl(access);
            policy = new DirectoryInfo(Path.GetDirectoryName(nested)!).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            File.SetUnixFileMode(Path.GetDirectoryName(nested)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        await File.WriteAllTextAsync(nested, (await File.ReadAllTextAsync(previous)).Replace("name: revision", "name: private/revision", StringComparison.Ordinal));
        File.Delete(previous);
        var decision = Path.Combine(repo.Checkout, ".mind", "Decision", "rule.md");
        await File.WriteAllTextAsync(decision, (await File.ReadAllTextAsync(decision)).Replace("Revision/revision", "Revision/private/revision", StringComparison.Ordinal));
        await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var snapshot = await source.CaptureAsync();
        Assert.Contains(snapshot.Observed.Notes, n => n.RelativePath == "Revision/private/revision.md");
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        await store.ReconcileMindAsync(snapshot, new(source.Identity, 0), default);
        await StartAsync(store);
        var evidence = await ControlledEvidenceAsync(store, repo.Checkout);
        var proposal = await store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Proposed successor.", [new(evidence)], default);
        var approved = await ApproveAsync(store, proposal.Id, "nested-words", "New actual approval does not widen historical ancestor access.");
        Assert.Equal(ExportStatus.Succeeded, (await store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        var published = await source.CaptureAsync();
        Assert.Contains(published.Observed.Notes, n => n.Identity == "r1" && n.RelativePath == "Revision/private/revision.md");
        Assert.Contains(published.Observed.Notes, n => n.Identity == approved.Id && n.RelativePath.StartsWith("Revision/private/", StringComparison.Ordinal));
        Assert.Equal("Nested historical words.", published.Observed.Revisions.Single(r => r.Id == "r1").Text);
        Assert.Equal(approved.Text, published.Observed.Revisions.Single(r => r.Id == approved.Id).Text);
        if (OperatingSystem.IsWindows())
            Assert.True(policy == new DirectoryInfo(Path.GetDirectoryName(nested)!).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "nested_directory_access_changed");
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Path.GetDirectoryName(nested)!));
        var checkpoint = Assert.Single((await store.ReadSharedMindStateAsync(default)).Sources);
        Assert.Empty((await store.ReconcileMindAsync(published, new(source.Identity, checkpoint.Version), default)).CandidateIds);
    }
    [Theory]
    [InlineData("IntentCommitted")]
    [InlineData("BeforeRename")]
    [InlineData("BeforeAcknowledgement")]
    public Task SameCheckoutSameBytesBranchSwitchCannotRetargetAnOriginalPublication(string boundary) => ProcessFailureOutput.ObserveAsync(async () =>
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Original checked-in history."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
        var original = SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(source.MindDirectory, default));
        await StartAsync(store);
        var proposed = await store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "new-rule", "Assumption.", [], default);
        var switched = false;
        var requestedProbeEntered = false;
        store.PublicationProbe = async phase =>
        {
            if (phase.ToString() != boundary) return;
            requestedProbeEntered = true;
            var before = SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(source.MindDirectory, default));
            await repo.GitAsync("checkout", "--quiet", "-b", "other");
            Assert.Equal(before, SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(source.MindDirectory, default)));
            switched = true;
        };
        var bodyPhase = "approve";
        try
        {
            await ApproveAsync(store, proposed.Id, "branch-words", "Approved only for the originally bound source.");
            bodyPhase = "branch-and-export-assertions";
            Assert.True(switched);
            var approval = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
            Assert.Equal(ExportStatus.Conflict, approval.Metadata.Export);
            if (boundary != "BeforeAcknowledgement")
                Assert.Equal(original, SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(source.MindDirectory, default)));
            store.PublicationProbe = null;
            bodyPhase = "return-original-branch";
            await repo.GitAsync("checkout", "--quiet", "main");
            bodyPhase = "recover-original-export";
            await store.RecoverExportsAsync();
            var recovered = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
            Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
            Assert.Equal(approval.Receipt, recovered.Receipt);
        }
        catch (Exception error)
        {
            try
            {
                output.WriteLine($"Publisher failure diagnostic v1 phase={bodyPhase} requested-boundary={boundary} requested-probe-entered={requestedProbeEntered} branch-switch-check-completed={switched} error-category={error.GetType().Name}");
                if (LocalProcessFailureObservation.TryRead(error) is { } observation) output.WriteLine(ProcessFailureOutput.Format(observation));
            }
            catch { /* Failure output never replaces the original body exception. */ }
            throw;
        }
    }, output);
    [Fact]
    public async Task PublicationPreservesExistingConceptDirectoryAccessForNewVersionFiles()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        var concept = Path.Combine(source.MindDirectory, "Revision"); Directory.CreateDirectory(concept);
        await File.WriteAllTextAsync(Path.Combine(source.MindDirectory, ".gitignore"), "# controlled inherited-policy fixture\n");
        string? policy = null;
        if (OperatingSystem.IsWindows())
        {
            var access = new DirectorySecurity(); access.SetAccessRuleProtection(true, false);
            access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(concept).SetAccessControl(access);
            policy = new DirectoryInfo(concept).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            File.SetUnixFileMode(source.MindDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            File.SetUnixFileMode(concept, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        await ApproveAsync(fixture.Store, candidate.Id, "concept-access", "New version retains its concept directory privacy.");
        Assert.Equal(ExportStatus.Succeeded, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.NotEmpty(Directory.GetFiles(concept, "*.md"));
        if (OperatingSystem.IsWindows())
        {
            Assert.True(policy == new DirectoryInfo(concept).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access), "concept_directory_access_broadened");
            foreach (var path in Directory.GetFiles(concept, "*.md"))
                foreach (FileSystemAccessRule rule in new FileInfo(path).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier)))
                    Assert.True(rule.AccessControlType != AccessControlType.Allow || rule.IdentityReference.Equals(WindowsIdentity.GetCurrent().User!), "new_file_inherited_unrelated_access");
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(concept));
    }
    [Fact]
    public Task FinalCheckToRenameEditIsRetainedInItsActualDisplacedDirectory() => ProcessFailureOutput.ObserveAsync(async () =>
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        var ignore = Path.Combine(source.MindDirectory, ".gitignore"); const string initial = "# original config\n";
        await File.WriteAllTextAsync(ignore, initial);
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        const string later = "# installed after final check\n";
        fixture.Store.PublicationProbe = async phase => { if (phase == RelateMindStore.PublicationBoundary.BeforeRename) await File.WriteAllTextAsync(ignore, later); };
        await ApproveAsync(fixture.Store, candidate.Id, "race-words", "Actual approved words survive a race.");
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Conflict, before.Last().Metadata.Export);
        Assert.Equal(later, await File.ReadAllTextAsync(ignore));
        fixture.Store.PublicationProbe = null;
        await File.WriteAllTextAsync(ignore, initial);
        await fixture.Store.RecoverExportsAsync();
        var after = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Succeeded, after.Last().Metadata.Export);
        Assert.Equal(before.Last().Receipt, after.Last().Receipt);
    }, output);

    [Fact]
    public async Task CanonicalAdvanceAfterStagingCannotPublishItsOlderSnapshot()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        fixture.Store.PublicationProbe = async phase =>
        {
            if (phase != RelateMindStore.PublicationBoundary.IntentCommitted) return;
            var observed = Event(SceneKind.UsageRead, new { controlled = true });
            await fixture.Store.RecordAsync(observed, Context(observed, EventCapabilities.None), default);
        };
        await ApproveAsync(fixture.Store, candidate.Id, "fence-words", "Approved before a later canonical observation.");
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        var approval = Assert.Single(before, e => e.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Pending, approval.Metadata.Export);
        Assert.False(Directory.Exists(fixture.Binding!.MindDirectory));
        fixture.Store.PublicationProbe = null; await fixture.Store.RecoverExportsAsync();
        var after = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        var recovered = Assert.Single(after, e => e.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
        Assert.Equal(approval.Receipt, recovered.Receipt); Assert.Equal(before.Count, after.Count);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PublicationPreservesDirectoryAndExistingConfigurationAccessWithoutAPostInstallSetter(bool protectedPolicy)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var directory = fixture.Binding!.MindDirectory;
        if (OperatingSystem.IsWindows() && !protectedPolicy)
        {
            var template = Path.Combine(fixture.Directory, "owned-access-template"); Directory.CreateDirectory(template);
            var legacy = new RawSecurityDescriptor(new DirectoryInfo(template).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0);
            legacy.SetFlags(legacy.ControlFlags & ~ControlFlags.DiscretionaryAclAutoInherited);
            var policy = new DirectorySecurity(); policy.SetSecurityDescriptorBinaryForm(DescriptorBytes(legacy), AccessControlSections.Access);
            new DirectoryInfo(directory).Create(policy);
            Assert.False(new RawSecurityDescriptor(new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), 0)
                .ControlFlags.HasFlag(ControlFlags.DiscretionaryAclAutoInherited), "controlled_directory_was_not_legacy");
        }
        else Directory.CreateDirectory(directory);
        var ignore = Path.Combine(directory, ".gitignore"); await File.WriteAllTextAsync(ignore, "# private controlled config\r\n");
        byte[]? expectedDirectory = null, expectedFile = null, stagedDirectory = null, stagedFile = null; UnixFileMode? expectedMode = null;
        var displacedChecked = false;
        var configurationBytes = await File.ReadAllBytesAsync(ignore);
        if (OperatingSystem.IsWindows())
        {
            if (protectedPolicy)
            {
                var policy = new DirectorySecurity(); policy.SetAccessRuleProtection(true, false);
                policy.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                new DirectoryInfo(directory).SetAccessControl(policy);
            }
            expectedDirectory = new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            expectedFile = new FileInfo(ignore).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            fixture.Store.PublicationProbe = async boundary =>
            {
                if (boundary is not (RelateMindStore.PublicationBoundary.BeforeRename or RelateMindStore.PublicationBoundary.OriginalMoved)) return;
                if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("windows_test_only");
                await using var session = fixture.Driver.AsyncSession();
                var rows = await (await session.RunAsync("MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.publication AS intent",
                    new { workspace = "checkpoint-lab", source = fixture.Binding.Identity.SourceId })).ToListAsync();
                using var intent = JsonDocument.Parse(Assert.Single(rows)["intent"].As<string>());
                var ownedPath = intent.RootElement.GetProperty(boundary == RelateMindStore.PublicationBoundary.BeforeRename ? "Stage" : "Backup").GetString()!;
                Assert.True(GitWorkspaceDiscovery.Inside(ownedPath, Path.Combine(fixture.Directory, ".relate", "mind-exports")), "controlled_access_path_unbound");
                if (boundary == RelateMindStore.PublicationBoundary.BeforeRename)
                {
                    stagedDirectory = new DirectoryInfo(ownedPath).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
                    stagedFile = new FileInfo(Path.Combine(ownedPath, ".gitignore")).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
                    AssertExactAccess(expectedDirectory, new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), "source_directory_changed");
                    AssertExactAccess(expectedFile, new FileInfo(ignore).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), "source_configuration_changed");
                }
                else
                {
                    AssertExactAccess(expectedDirectory, new DirectoryInfo(ownedPath).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), "displaced_directory_changed");
                    AssertExactAccess(expectedFile, new FileInfo(Path.Combine(ownedPath, ".gitignore")).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(), "displaced_configuration_changed");
                    displacedChecked = true;
                }
            };
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        { expectedMode = protectedPolicy ? UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute : UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute;
            File.SetUnixFileMode(directory, expectedMode.Value); File.SetUnixFileMode(ignore, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
        await fixture.Store.ReconcileMindAsync(await fixture.Binding.CaptureAsync(), new(fixture.Binding.Identity, 1), default);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        await ApproveAsync(fixture.Store, candidate.Id, "access-words", "Actual publication with preserved access.");
        Assert.Equal(ExportStatus.Succeeded, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        if (OperatingSystem.IsWindows())
        {
            var actualDirectory = new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            var actualFile = new FileInfo(ignore).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            Assert.NotNull(stagedDirectory); Assert.NotNull(stagedFile); Assert.True(displacedChecked, "displaced_access_not_observed");
            AssertExactAccess(stagedDirectory, actualDirectory, "installed_directory_drifted_from_stage");
            AssertExactAccess(stagedFile, actualFile, "installed_configuration_drifted_from_stage");
            AssertMeasuredStageAccess(expectedDirectory!, stagedDirectory, "directory_stage_access_changed");
            AssertMeasuredStageAccess(expectedFile!, stagedFile, "configuration_stage_access_changed");
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        { Assert.Equal(expectedMode, File.GetUnixFileMode(directory)); Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(ignore)); }
        var publishedConfiguration = await File.ReadAllBytesAsync(ignore);
        Assert.True(configurationBytes.AsSpan().SequenceEqual(publishedConfiguration), "configuration_bytes_changed");
    }
    [Theory]
    [InlineData("IntentCommitted")]
    [InlineData("OriginalMoved")]
    [InlineData("TargetMoved")]
    [InlineData("BeforeAcknowledgement")]
    public async Task OriginalSourceIntentRecoversAcrossActualChildRestart(string boundaryName)
    {
        var boundary = Enum.Parse<RelateMindStore.PublicationBoundary>(boundaryName);
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!; Directory.CreateDirectory(source.MindDirectory);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        var reached = false;
        fixture.Store.PublicationProbe = phase =>
        { if (phase == boundary) { reached = true; throw new IOException("controlled_publication_interruption"); } return Task.CompletedTask; };
        const string words = "Durable exact words after interrupted publication.";
        await ApproveAsync(fixture.Store, candidate.Id, "restart-words", words);
        Assert.True(reached);
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Pending, before.Last().Metadata.Export);
        await fixture.Store.DisposeAsync(); await fixture.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(fixture.BinaryPath, Path.Combine(fixture.Directory, ".relate", "store")));
        await using var recovered = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var after = (await recovered.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Succeeded, after.Last().Metadata.Export);
        Assert.Equal(before.Last().Receipt, after.Last().Receipt); Assert.Equal(before.Count, after.Count);
        Assert.Equal(words, Assert.Single(await recovered.ListDecisionsAsync(null, default)).Head.Text);
        var state = Assert.Single((await recovered.ReadSharedMindStateAsync(default)).Sources);
        Assert.Equal(state.PublishedDigest, (await source.CaptureAsync()).ObservedDigest);
    }

    [Theory]
    [InlineData(".cypherlite-secret.md")]
    [InlineData(".cypherlite-secret.txt")]
    [InlineData("Revision/.cypherlite/unknown.txt")]
    public Task UnobservedPrefixedFilesBlockWithoutLossAndOriginalConflictRemainsRetryable(string relative) => ProcessFailureOutput.ObserveAsync(async () =>
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var source = fixture.Binding!;
        Directory.CreateDirectory(source.MindDirectory);
        var ignore = Path.Combine(source.MindDirectory, ".gitignore");
        var config = new byte[] { 0xef, 0xbb, 0xbf }.Concat(System.Text.Encoding.UTF8.GetBytes("# exact config\r\n.cypherlite/\r\n")).ToArray();
        await File.WriteAllBytesAsync(ignore, config);
        await fixture.Store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        var path = Path.Combine(source.MindDirectory, relative.Replace('/', Path.DirectorySeparatorChar));
        const string retained = "Unobserved controlled source must survive.";
        fixture.Store.PublicationProbe = async phase =>
        { if (phase == RelateMindStore.PublicationBoundary.IntentCommitted) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); await File.WriteAllTextAsync(path, retained); } };
        await ApproveAsync(fixture.Store, candidate.Id, "late-words", "Exact authorized sentence.");
        Assert.Equal(retained, await File.ReadAllTextAsync(path));
        Assert.Equal(config, await File.ReadAllBytesAsync(ignore));
        Assert.Equal(ExportStatus.Conflict, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        fixture.Store.PublicationProbe = null;
        File.Delete(path);
        await fixture.Store.RecoverExportsAsync();
        Assert.Equal(ExportStatus.Succeeded, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Equal(config, await File.ReadAllBytesAsync(ignore));
    }, output);

    [Fact]
    public async Task CancellationAfterDurableIntentKeepsCommittedApprovalAndCanRecoverWithoutResending()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        using var cancellation = new CancellationTokenSource();
        fixture.Store.PublicationProbe = phase => { if (phase == RelateMindStore.PublicationBoundary.IntentCommitted) cancellation.Cancel(); return Task.CompletedTask; };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ApproveAsync(fixture.Store, candidate.Id, "cancel-words", "Committed before cancellation.", cancellation.Token));
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Pending, before.Last().Metadata.Export);
        Assert.Equal("Committed before cancellation.", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Text);
        fixture.Store.PublicationProbe = null;
        await fixture.Store.RecoverExportsAsync();
        var after = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Succeeded, after.Last().Metadata.Export);
        Assert.Equal(before.Last().Receipt, after.Last().Receipt); Assert.Equal(before.Count, after.Count);
    }

    [Theory]
    [InlineData("TargetMoved")]
    [InlineData("BeforeAcknowledgement")]
    public async Task AnUnobservedEditAfterRenameNeverGetsAnExportSuccessAcknowledgement(string boundary)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartAsync(fixture.Store);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Assumption.", [], default);
        var extra = Path.Combine(fixture.Binding!.MindDirectory, ".cypherlite-later.md");
        fixture.Store.PublicationProbe = async phase =>
        { if (phase.ToString() == boundary) await File.WriteAllTextAsync(extra, "Later controlled bytes must not be overwritten."); };
        await ApproveAsync(fixture.Store, candidate.Id, "after-rename", "Committed words remain exact.");
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Conflict, before.Last().Metadata.Export);
        Assert.Equal("Later controlled bytes must not be overwritten.", await File.ReadAllTextAsync(extra));
        fixture.Store.PublicationProbe = null;
        File.Delete(extra);
        await fixture.Store.RecoverExportsAsync();
        var after = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Succeeded, after.Last().Metadata.Export);
        Assert.Equal(before.Last().Receipt, after.Last().Receipt); Assert.Equal(before.Count, after.Count);
    }

    [Fact]
    public async Task PendingSourceCannotBeRepointedToALinkedCheckout()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Original imported rule."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
        await StartAsync(store);
        var proposal = await store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "unrelated", "Assumption.", [], default);
        await ApproveAsync(store, proposal.Id, "source-bound", "Bound only to the original source.");
        var original = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Pending, original.Metadata.Export);
        var linked = Path.Combine(repo.Root, "linked"); await repo.GitAsync("worktree", "add", "--quiet", "--detach", linked);
        var other = await SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked, repo.PrivateRoot, fixture.BinaryPath);
        var note = Path.Combine(other.MindDirectory, "Revision", "revision.md"); var retained = await File.ReadAllBytesAsync(note);
        await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: other.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: other)));
        Assert.Equal(retained, await File.ReadAllBytesAsync(note));
        await using var recovered = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        Assert.Equal(ExportStatus.Succeeded, (await recovered.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Equal(original.Receipt, (await recovered.ReadEventsAsync(0, 100, default)).Items.Last().Receipt);
        Assert.Equal(retained, await File.ReadAllBytesAsync(note));
    }
    [Fact]
    public async Task PublishedGraphIsKnownOnCaptureReconcileAndReopenWithoutAdvancingThePinnedBaseline()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var store = fixture.Store; var source = fixture.Binding!;
        await StartAsync(store);
        var candidate = await store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Initial assumption.", [], default);
        const string words = "  Actual approved é 🌟.\r\nExact outer space.  ";
        var approved = await ApproveAsync(store, candidate.Id, "publisher-words", words);
        var approval = (await store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
        var state = await store.ReadSharedMindStateAsync(default);
        var checkpoint = Assert.Single(state.Sources);
        Assert.Equal(checkpoint.PublishedDigest, checkpoint.ObservedDigest);
        var snapshot = await source.CaptureAsync();
        Assert.Equal(snapshot.ObservedDigest, checkpoint.PublishedDigest);
        Assert.Equal(words, Assert.Single(snapshot.Observed.Revisions, r => r.Id == approved.Id).Text);
        Assert.Empty(snapshot.Baseline.Revisions); Assert.Null(checkpoint.Identity.BaselineCommit);
        var result = await store.ReconcileMindAsync(snapshot, new(source.Identity, checkpoint.Version), default);
        Assert.Empty(result.CandidateIds);
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        Assert.Equal(approved, Assert.Single(await reopened.ListDecisionsAsync(null, default)).Head);
        Assert.Equal(approval.Receipt, (await reopened.ReadEventsAsync(0, 100, default)).Items.Last().Receipt);
        Assert.Empty((await reopened.ReadSharedMindStateAsync(default)).FileCandidates);
    }

    [Fact]
    public async Task ApprovalWhileAnotherNoteIsDirtyPreservesItAndTheOriginalConflictCanRetryAfterRevert()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Imported A.");
        var decision = Path.Combine(repo.Checkout, ".mind", "Decision", "rule.md");
        var original = Path.Combine(repo.Checkout, ".mind", "Revision", "revision.md");
        var second = Path.Combine(repo.Checkout, ".mind", "Revision", "second.md");
        await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".mind", "Decision", "second.md"),
            (await File.ReadAllTextAsync(decision)).Replace("name: rule", "name: second", StringComparison.Ordinal)
                .Replace("key: rule", "key: second", StringComparison.Ordinal).Replace("Revision/revision", "Revision/second", StringComparison.Ordinal));
        await File.WriteAllTextAsync(second, (await File.ReadAllTextAsync(original)).Replace("name: revision", "name: second", StringComparison.Ordinal)
            .Replace("id: r1", "id: r2", StringComparison.Ordinal).Replace("Imported A.", "Imported B.", StringComparison.Ordinal));
        await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath); var baseline = await source.CaptureAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
            RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        await store.ReconcileMindAsync(baseline, new(source.Identity, 0), default);
        var clean = await File.ReadAllBytesAsync(second);
        await File.WriteAllTextAsync(second, (await File.ReadAllTextAsync(second)).Replace("Imported B.", "Unapproved edit B.", StringComparison.Ordinal));
        var dirty = await File.ReadAllBytesAsync(second);
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 1), default);
        await StartAsync(store);
        var evidence = await ControlledEvidenceAsync(store, repo.Checkout);
        var proposed = await store.ProposeRevisionAsync(new("checkpoint-lab", "publisher-session"), "rule", "Proposal A.", [new(evidence)], default);
        const string words = "Actual A approval while B remains unapproved.";
        var approved = await ApproveAsync(store, proposed.Id, "approval-a", words);
        var before = (await store.ReadEventsAsync(0, 100, default)).Items;
        var approval = before.Last();
        Assert.Equal(ExportStatus.Conflict, approval.Metadata.Export);
        Assert.Equal(dirty, await File.ReadAllBytesAsync(second));
        Assert.Equal(words, (await store.ListDecisionsAsync(null, default)).Single(d => d.Key == "rule").Head.Text);
        Assert.True(Assert.Single((await store.ReadSharedMindStateAsync(default)).Sources).PublicationBlocked);

        await File.WriteAllBytesAsync(second, clean);
        var version = Assert.Single((await store.ReadSharedMindStateAsync(default)).Sources).Version;
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, version), default);
        await store.RecoverExportsAsync();
        var after = (await store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(ExportStatus.Succeeded, after.Last().Metadata.Export);
        Assert.Equal(approval.Receipt, after.Last().Receipt); Assert.Equal(before.Count, after.Count);
        Assert.Equal(SceneEventJson.Serialize(approval.Event), SceneEventJson.Serialize(after.Last().Event));
        var state = await store.ReadSharedMindStateAsync(default);
        var checkpoint = Assert.Single(state.Sources);
        Assert.False(checkpoint.PublicationBlocked);
        Assert.Equal(checkpoint.PublishedDigest, checkpoint.ObservedDigest);
        Assert.Equal("approved", Assert.Single(state.ImportedClaims).Claims.Revisions.Single(r => r.Id == "r1").State);
        var published = await source.CaptureAsync();
        Assert.Equal(words, published.Observed.Revisions.Single(r => r.Id == approved.Id).Text);
        Assert.Equal("Imported B.", published.Observed.Revisions.Single(r => r.Id == "r2").Text);
        Assert.Equal(baseline.BaselineDigest, published.BaselineDigest);
        Assert.Empty((await store.ReconcileMindAsync(published, new(source.Identity, checkpoint.Version), default)).CandidateIds);
    }

    private static Task<RecordedEvent> StartAsync(RelateMindStore store)
    {
        var e = Event(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, "publisher-session");
        return store.RecordAsync(e, Context(e, EventCapabilities.Lifecycle), default);
    }

    private static async Task<string> ControlledEvidenceAsync(RelateMindStore store, string directory)
    {
        var path = Path.Combine(directory, "controlled-evidence.cs");
        await File.WriteAllTextAsync(path, "// Controlled test evidence; no model or recovery measurement.\n");
        var digest = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path)));
        var file = Event(SceneKind.FileWritten, new { Artifact = new { id = "publisher-artifact", path, digest } }, "publisher-session");
        await store.RecordAsync(file, Context(file, EventCapabilities.Files), default);
        var at = DateTimeOffset.UtcNow;
        var check = Event(SceneKind.CheckRecorded, new { Check = new { id = "publisher-check", passed = false, at }, Artifact = new { id = "publisher-artifact" } }, at: at);
        await store.RecordAsync(check, Context(check, EventCapabilities.Checks), default);
        return "publisher-check";
    }

    private static async Task<Revision> ApproveAsync(RelateMindStore store, string candidate, string id, string words, CancellationToken ct = default)
    {
        var at = DateTimeOffset.UtcNow;
        var e = Event(SceneKind.TurnEnded, new { Interaction = new { id, author = "you", text = words, at } }, at: at);
        await store.RecordAsync(e, Context(e, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), ct);
        return await store.ApproveRevisionAsync(candidate, new(id), ct);
    }

    private static SceneEvent Event(SceneKind kind, object payload, string? session = null, DateTimeOffset? at = null) =>
        new(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.Copilot,
            kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    private static EventContext Context(SceneEvent e, EventCapabilities capabilities) =>
        new(e.Workspace, e.Session, e.Harness, "publisher-tests", e.How, capabilities);

    [SupportedOSPlatform("windows")]
    private static void AssertMeasuredStageAccess(byte[] expected, byte[] staged, string label)
    {
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(staged, 0);
        var facts = label + ":" + JsonSerializer.Serialize(AccessFacts(expected, staged));
        Assert.True(before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
            AclBytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(AclBytes(after.DiscretionaryAcl)), facts);
        if (before.ControlFlags == after.ControlFlags) return;
        Assert.True((before.ControlFlags ^ after.ControlFlags) == ControlFlags.DiscretionaryAclAutoInherited, facts);
        Assert.False((before.ControlFlags & (ControlFlags.DiscretionaryAclAutoInherited | ControlFlags.DiscretionaryAclProtected |
            ControlFlags.DiscretionaryAclAutoInheritRequired)) != 0, facts);
    }
    [SupportedOSPlatform("windows")]
    private static void AssertExactAccess(byte[] expected, byte[] actual, string label)
    {
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        Assert.True(before.ControlFlags == after.ControlFlags && before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
            AclBytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(AclBytes(after.DiscretionaryAcl)), label + ":" + JsonSerializer.Serialize(AccessFacts(expected, actual)));
    }
    [SupportedOSPlatform("windows")]
    private static object AccessFacts(byte[] expected, byte[] actual)
    {
        var before = new RawSecurityDescriptor(expected, 0); var after = new RawSecurityDescriptor(actual, 0);
        return new { ExpectedControl = (int)before.ControlFlags, ActualControl = (int)after.ControlFlags,
            ExpectedAceCount = before.DiscretionaryAcl?.Count, ActualAceCount = after.DiscretionaryAcl?.Count,
            RawAclEqual = before.DiscretionaryAcl is not null && after.DiscretionaryAcl is not null &&
                AclBytes(before.DiscretionaryAcl).AsSpan().SequenceEqual(AclBytes(after.DiscretionaryAcl)) };
    }
    [SupportedOSPlatform("windows")]
    private static byte[] DescriptorBytes(RawSecurityDescriptor descriptor)
    { var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0); return bytes; }
    [SupportedOSPlatform("windows")]
    private static byte[] AclBytes(RawAcl acl)
    { var bytes = new byte[acl.BinaryLength]; acl.GetBinaryForm(bytes, 0); return bytes; }
}
