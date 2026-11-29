using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class HandoverTests
{
    [AvaloniaFact]
    public async Task GitObservationsUseNormalAppConsentAndRealHostLedgerThenRenderSeparateFencedMemberships()
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Ct); deadline.CancelAfter(TimeSpan.FromSeconds(60));
        var token = deadline.Token;
        string? firstCommit = null; Exception? observationFailure = null;
        await using var fixture = await Fixture.Open(fileTools: true, dispatch: action => Dispatcher.UIThread.Post(action),
            observeBeforeEnd: async (input, ct) =>
            {
                try {
                using var observationDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct, token);
                var observedToken = observationDeadline.Token;
                Assert.NotNull(input.Options.FileObservations);
                Assert.True(input.Service.GitObservationStatus.Enabled);
                await WriteObserved(input, "app-git-v1", "A1", observedToken);
                firstCommit = await CommitObserved(input.Checkout);
                await WaitGit(() => input.Service.GitObservationStatus.ConfirmedCount == 1, observedToken);
                await WriteObserved(input, "app-git-same-head", "A1", observedToken, "app-git-v1");
                await WaitGit(() => input.Service.GitObservationStatus.ConfirmedCount == 2, observedToken);
                Assert.Equal(firstCommit, input.Service.GitObservationStatus.LastObservedCommit);
                await WriteObserved(input, "app-git-v2", "A2", observedToken, "app-git-same-head");
                await WriteObserved(input, "app-git-uncommitted", "CONTROL", observedToken, path: "uncommitted.txt");
                } catch (Exception error) { observationFailure = error; throw; }
            });
        var window = new MainWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Click(window, "ReviewHandover"); await window.ActionCompletion.WaitAsync(token); Settle();
            Assert.Contains(Labels(window), text => text.Contains("including after the recipient exits", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text.Contains("1,024", StringComparison.Ordinal));
            Assert.Equal(0, fixture.Preparations);
            Find<TextBox>(window, "HandoverNote").Text = ExactNote;
            Click(window, "StartHandover"); await window.ActionCompletion.WaitAsync(token); Settle();
            if (observationFailure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(observationFailure).Throw();
            Assert.True(fixture.Owner.HandoverStatus.Confirmed, fixture.Owner.HandoverStatus.Message);
            Assert.Equal(1, fixture.Preparations); Assert.Equal(1, fixture.Recipient!.Executions);
            var secondCommit = await CommitObserved(fixture.Repo);
            await File.WriteAllTextAsync(Path.Combine(fixture.Repo, "observed.txt"), "NEWER USER EDIT", new UTF8Encoding(false), token);
            await WaitGit(() => fixture.Owner.HandoverGitObservations?.ConfirmedCount == 3, token);
            Assert.True(await fixture.Owner.RefreshAsync(token)); Settle();
            var document = fixture.Owner.Controller.Document; var scene = fixture.Owner.Controller.Scene;
            Assert.Equal(3, scene.ArtifactCommits.Values.Sum(values => values.Count));
            Assert.Equal(firstCommit, Assert.Single(scene.ArtifactCommits["app-git-v1"]).Commit);
            Assert.Equal(firstCommit, Assert.Single(scene.ArtifactCommits["app-git-same-head"]).Commit);
            var late = Assert.Single(scene.ArtifactCommits["app-git-v2"]); Assert.Equal(secondCommit, late.Commit);
            Assert.False(scene.ArtifactCommits.ContainsKey("app-git-uncommitted"));
            Assert.Null(scene.Artifacts["app-git-v1"].Commit); Assert.Null(scene.Artifacts["app-git-v2"].Commit);
            var producer = scene.Artifacts["app-git-v2"].Session; Assert.NotNull(scene.Sessions[producer].Ended);
            var ended = Assert.Single(document.Records, row => row.Event.Session == producer && row.Event.Kind == SceneKind.SessionEnded);
            Assert.True(late.Sequence > ended.Event.Seq);
            var file = Assert.Single(document.Records, row => row.Event.SourceId == "controlled-app:app-git-v2");
            Assert.Equal("app-git-same-head", file.Event.Payload.GetProperty("SUPERSEDES").GetString());
            Assert.False(document.At(late.Sequence - 1).ArtifactCommits.ContainsKey("app-git-v2"));
            Assert.Equal("NEWER USER EDIT", await File.ReadAllTextAsync(Path.Combine(fixture.Repo, "observed.txt"), token));
            Assert.Contains(Labels(window), text => text.Contains("3 confirmed", StringComparison.Ordinal));
            SaveFrame(window, "git-app-controlled-observer-status.png");
            Click(window, "CloseHandover"); fixture.Owner.Controller.Select("app-git-v2", InspectorTab.Inspector); Settle();
            Assert.Contains(Labels(window), text => text == "Commit: not reported");
            Assert.Contains(Labels(window), text => text == "Observed in commit: " + secondCommit);
            Assert.Contains(Labels(window), text => text == "Blob: " + late.Blob);
            SaveFrame(window, "git-app-controlled-artifact-membership.png");
            fixture.Owner.Controller.Seek(late.Sequence - 1); Settle();
            Assert.DoesNotContain(Labels(window), text => text == "Observed in commit: " + secondCommit);
            fixture.Owner.Controller.ReturnToLive(); Settle();

            // Actual unavailable HEAD exercises the App's owner-only retry without a recipient relaunch.
            await SelectedWorkspaceTests.GitAsync(fixture.Repo, "symbolic-ref", "HEAD", "refs/heads/owned-git-observer-unborn");
            try
            {
                await WaitGit(() => fixture.Owner.HandoverGitObservations is { Unavailable: true, Watching: false }, token);
                Assert.True(await fixture.Owner.RefreshAsync(token)); Settle();
                Click(window, "ReviewHandover"); await window.ActionCompletion.WaitAsync(token); Settle();
                var staleGitRetry = Find<Button>(window, "RetryGitObservations");
                Assert.True(staleGitRetry.IsVisible);
                Assert.Contains(Labels(window), text => text.Contains("3 confirmed · unavailable", StringComparison.Ordinal));
                Click(window, "RetryGitObservations"); await window.ActionCompletion.WaitAsync(token);
                await WaitGit(() => fixture.Owner.HandoverGitObservations is { Unavailable: true, Watching: false }, token);
                Settle(); Assert.Equal(1, fixture.Preparations); Assert.Equal(1, fixture.Recipient.Executions);
                Assert.Equal(3, fixture.Owner.HandoverGitObservations!.ConfirmedCount);
                Assert.True(fixture.Owner.HandoverStatus.Confirmed);
                await SelectedWorkspaceTests.GitAsync(fixture.Repo, "symbolic-ref", "HEAD", "refs/heads/main");
                await fixture.Owner.RetryHandoverGitObservationsAsync(token);
                await WaitGit(() => fixture.Owner.HandoverGitObservations is { Watching: true, Unavailable: false }, token);
                // A stale visible button can race a settled/restarted observer. Its refusal is a Git notice, not a revoked hand-over.
                staleGitRetry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await window.ActionCompletion.WaitAsync(token); Settle();
                Assert.Contains(Labels(window), text => text.Contains("Git observations not confirmed", StringComparison.Ordinal));
                Assert.DoesNotContain(Labels(window), text => text.Contains("Hand-over not confirmed", StringComparison.Ordinal));
                Assert.True(fixture.Owner.HandoverStatus.Confirmed); Assert.Equal(1, fixture.Preparations); Assert.Equal(1, fixture.Recipient.Executions);
            }
            finally { await SelectedWorkspaceTests.GitAsync(fixture.Repo, "symbolic-ref", "HEAD", "refs/heads/main"); }
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    private static async Task WriteObserved(HandoverRecipientInputs input, string id, string content, CancellationToken ct,
        string? previous = null, string path = "observed.txt")
    {
        var bytes = Encoding.UTF8.GetBytes(content); await File.WriteAllBytesAsync(Path.Combine(input.Checkout, path), bytes, ct);
        var artifact = new { id, path, digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)) };
        var payload = previous is null ? JsonSerializer.SerializeToElement(new { Artifact = artifact }) :
            JsonSerializer.SerializeToElement(new { Artifact = artifact, SUPERSEDES = previous });
        var observed = new SceneEvent(0, "controlled-app:" + id, DateTimeOffset.UtcNow, input.Binding.Workspace, input.Binding.Session,
            HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed, payload);
        Assert.Equal(ProjectionDisposition.Applied, (await input.Service.ObserveFileAsync(input.Attempt, observed, ct)).Metadata.Projection);
    }
    private static async Task<string> CommitObserved(string checkout)
    {
        await SelectedWorkspaceTests.GitAsync(checkout, "add", "--", "observed.txt");
        await SelectedWorkspaceTests.GitAsync(checkout, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false",
            "commit", "--quiet", "--no-verify", "-m", "Controlled App Git observation");
        return (await GitWorkspaceDiscovery.ReadHeadAsync(checkout, Ct)).Commit;
    }
    private static async Task WaitGit(Func<bool> ready, CancellationToken ct)
    { while (!ready()) { if (Dispatcher.UIThread.CheckAccess()) Settle(); await Task.Delay(50, ct); } }
}
