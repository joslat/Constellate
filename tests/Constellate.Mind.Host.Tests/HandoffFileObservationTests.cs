using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

/// <summary>Prospective owner API requirements. Actual Host/configuration and controlled ledger/Git; not native/Relate acceptance.</summary>
public sealed partial class HandoffHostTests
{
    private static SceneEvent FileFact(string source = "cli:file:controlled-1", string id = "file-1",
        string path = "notes.md", string content = "Version one.\n", string? supersedes = null)
    {
        var artifact = new { id, path, digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))) };
        var payload = supersedes is null ? JsonSerializer.SerializeToElement(new { Artifact = artifact }) :
            JsonSerializer.SerializeToElement(new { Artifact = artifact, SUPERSEDES = supersedes });
        return new(0, source, DateTimeOffset.UtcNow, "checkpoint-lab", "recipient", HarnessId.ClaudeCode,
            SceneKind.FileWritten, Observed.Observed, payload);
    }

    private static async Task<HandoffAttempt> StartFileRecipient(Fixture f)
    {
        var attempt = await f.Service.CaptureAsync("donor", "Observe actual project files.");
        await f.Service.AuthorizeAsync(attempt);
        await f.Service.AdmitLaunchAsync(attempt);
        await f.Service.ObserveStartedAsync(attempt, DateTimeOffset.UtcNow);
        return attempt;
    }

    [Fact]
    public async Task FileObservationOptInRecordsLiteralVersionsAndSamePathLineage()
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var first = FileFact();
        var savedFirst = await f.Service.ObserveFileAsync(attempt, first);
        var second = FileFact("cli:file:controlled-2", "file-2", content: "Version two.\n", supersedes: "file-1");
        var savedSecond = await f.Service.ObserveFileAsync(attempt, second);
        var control = FileFact("cli:file:controlled-3", "file-3", "control.txt", "Independent.\n");
        var savedControl = await f.Service.ObserveFileAsync(attempt, control);
        foreach (var pair in new[] { (first, savedFirst), (second, savedSecond), (control, savedControl) })
        {
            Assert.Equal(pair.Item1.SourceId, pair.Item2.Receipt.SourceId);
            Assert.True(pair.Item1.At.EqualsExact(pair.Item2.Event.At));
            Assert.Equal(SceneEventJson.CanonicalContent(pair.Item1, Observed.Observed),
                SceneEventJson.CanonicalContent(pair.Item2.Event, Observed.Observed));
            Assert.Equal(ProjectionDisposition.Applied, pair.Item2.Metadata.Projection);
        }
        Assert.Equal(3, f.Ledger.Events.Count(saved => saved.Event.Kind == SceneKind.FileWritten));
        Assert.Equal("file-1", savedSecond.Event.Payload.GetProperty("SUPERSEDES").GetString());
        Assert.False(savedControl.Event.Payload.TryGetProperty("SUPERSEDES", out _));
        Assert.False(savedFirst.Event.Payload.GetProperty("Artifact").TryGetProperty("commit", out _));
    }

    [Fact]
    public async Task FileObservationExactAdmittedRetryRecoversLostReplyAfterRecipientExit()
    {
        var lost = false;
        var port = new InterceptLedger
        {
            AfterRecord = (observed, _) =>
            {
                if (observed.Kind == SceneKind.FileWritten && !lost) { lost = true; throw new IOException("Controlled lost acknowledgement."); }
                return Task.CompletedTask;
            }
        };
        await using var f = await Fixture.StartAsync(port, allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var observed = FileFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveFileAsync(attempt, observed));
        var committed = Assert.Single(f.Ledger.Events, saved => saved.Event.Kind == SceneKind.FileWritten);
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        var retry = await f.Service.ObserveFileAsync(attempt, observed);
        Assert.Equal(committed.Receipt, retry.Receipt);
        Assert.Single(f.Ledger.Events, saved => saved.Event.Kind == SceneKind.FileWritten);
        var calls = f.Ledger.Calls;
        var duplicate = await f.Service.ObserveFileAsync(attempt, observed);
        Assert.Equal(retry.Receipt, duplicate.Receipt);
        Assert.Equal(calls, f.Ledger.Calls);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt,
            observed with { Payload = FileFact(content: "Changed later.\n").Payload }));
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, FileFact("cli:file:new-after-exit", "new-after-exit")));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task FileObservationAdmittedBeforeFailedEndCanRetryButNewIntentCannot()
    {
        var failFile = true;
        var failEnd = true;
        var port = new InterceptLedger
        {
            BeforeRecord = (observed, _) =>
            {
                if (observed.Kind == SceneKind.FileWritten && failFile) { failFile = false; throw new IOException("Controlled pre-append failure."); }
                if (observed.Kind == SceneKind.SessionEnded && failEnd) { failEnd = false; throw new IOException("Controlled end append failure."); }
                return Task.CompletedTask;
            }
        };
        await using var f = await Fixture.StartAsync(port, allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var observed = FileFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveFileAsync(attempt, observed));
        Assert.DoesNotContain(f.Ledger.Events, saved => saved.Event.Kind == SceneKind.FileWritten);
        var endAt = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveEndedAsync(attempt, endAt));
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, FileFact("cli:file:late-new", "late-new")));
        Assert.Equal(calls, f.Ledger.Calls);
        var retry = await f.Service.ObserveFileAsync(attempt, observed);
        Assert.Equal(observed.SourceId, retry.Receipt.SourceId);
        await f.Service.ObserveEndedAsync(attempt, endAt);
        Assert.True(f.Service.Status.RecipientEnded);
    }

    [Fact]
    public async Task FileObservationDefaultDeniesEvenForAnAuthorizedStartedRecipient()
    {
        await using var f = await Fixture.StartAsync();
        var attempt = await StartFileRecipient(f);
        var calls = f.Ledger.Calls;
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, FileFact()));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("session")]
    [InlineData("harness")]
    [InlineData("kind")]
    [InlineData("basis")]
    [InlineData("sequence")]
    [InlineData("timestamp")]
    [InlineData("approval")]
    [InlineData("reserved-path")]
    public async Task FileObservationCannotWidenItsKindScopeOrAuthority(string change)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var fact = FileFact();
        fact = change switch
        {
            "workspace" => fact with { Workspace = "another-workspace" },
            "session" => fact with { Session = "donor" },
            "harness" => fact with { Harness = HarnessId.Codex },
            "kind" => fact with { Kind = SceneKind.InputAnswered },
            "basis" => fact with { How = Observed.Reported },
            "sequence" => fact with { Seq = 2 },
            "timestamp" => fact with { At = default },
            "approval" => fact with { Payload = JsonSerializer.SerializeToElement(new { Artifact = fact.Payload.GetProperty("Artifact"), Interaction = new { id = "forged", text = "forged", author = "you" } }) },
            "reserved-path" => FileFact(path: ".mind/rule.md"),
            _ => throw new InvalidOperationException()
        };
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, fact));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task FileObservationRejectsForeignAttemptAndClosedOwner()
    {
        await using var first = await Fixture.StartAsync(allowFileObservations: true);
        await using var second = await Fixture.StartAsync(allowFileObservations: true);
        var original = await StartFileRecipient(first);
        var foreign = await StartFileRecipient(second);
        await Assert.ThrowsAsync<MindStoreException>(() => first.Service.ObserveFileAsync(foreign, FileFact()));
        await first.Service.ObserveFileAsync(original, FileFact());
        await first.Service.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => first.Service.ObserveFileAsync(original, FileFact()));
    }

    [Fact]
    public async Task FileObservationRejectsCrossPathSupersessionBeforeAppend()
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        await f.Service.ObserveFileAsync(attempt, FileFact());
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt,
            FileFact("cli:file:other-path", "other-file", "other.txt", supersedes: "file-1")));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task FileObservationDisposalJoinsAdmittedOriginalWithoutLateSuccess()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var port = new InterceptLedger
        {
            AfterRecord = async (observed, _) =>
            {
                if (observed.Kind == SceneKind.FileWritten) { entered.TrySetResult(); await release.Task; }
            }
        };
        await using var f = await Fixture.StartAsync(port, allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var original = f.Service.ObserveFileAsync(attempt, FileFact());
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            var disposal = f.Service.DisposeAsync().AsTask();
            Assert.False(disposal.IsCompleted);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => f.Service.ObserveFileAsync(attempt, FileFact()));
            release.TrySetResult();
            // No late success. Disposal marks the service closed at once and cancels its operations a moment later, so the original
            // fails as cancelled or, on a slow machine (GitHub's macOS runner), as disposed; either way nothing late is saved.
            var failure = await Record.ExceptionAsync(() => original);
            Assert.True(failure is OperationCanceledException or ObjectDisposedException, "The original ended with " + (failure?.GetType().Name ?? "success") + ".");
            await disposal.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Single(f.Ledger.Events, saved => saved.Event.Kind == SceneKind.FileWritten);
        }
        finally { release.TrySetResult(); try { await original; } catch (Exception) { } }
    }

    [Theory]
    [InlineData("captured")]
    [InlineData("authorized")]
    [InlineData("admitted")]
    public async Task FileObservationCannotPrecedeThePositiveRecipientStart(string phase)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await f.Service.CaptureAsync("donor", "Controlled observation prerequisites.");
        if (phase is "authorized" or "admitted") await f.Service.AuthorizeAsync(attempt);
        if (phase == "admitted") await f.Service.AdmitLaunchAsync(attempt);
        var calls = f.Ledger.Calls;
        var rejected = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, FileFact()));
        Assert.Equal(MindStoreError.Forbidden, rejected.Error);
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("time")]
    [InlineData("offset")]
    [InlineData("artifact")]
    [InlineData("path")]
    [InlineData("digest")]
    [InlineData("lineage")]
    public async Task FileObservationChangedDuplicateCannotReplaceAnAdmittedIntent(string change)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var captured = FileFact();
        var receipt = await f.Service.ObserveFileAsync(attempt, captured);
        var changed = change switch
        {
            "time" => captured with { At = captured.At.AddTicks(1) },
            "offset" => captured with { At = captured.At.ToOffset(TimeSpan.FromHours(1)) },
            "artifact" => captured with { Payload = FileFact(id: "different-artifact").Payload },
            "path" => captured with { Payload = FileFact(path: "another.txt").Payload },
            "digest" => captured with { Payload = FileFact(content: "Different version.\n").Payload },
            "lineage" => captured with { Payload = FileFact(supersedes: "unconfirmed-predecessor").Payload },
            _ => throw new InvalidOperationException()
        };
        var calls = f.Ledger.Calls;
        var rejected = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, changed));
        Assert.Equal(MindStoreError.Conflict, rejected.Error);
        Assert.Equal(calls, f.Ledger.Calls);
        Assert.Equal(receipt.Receipt, (await f.Service.ObserveFileAsync(attempt, captured)).Receipt);
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task FileObservationCancelledBeforeAdmissionCannotBecomeAnAfterExitRetry()
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var captured = FileFact();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            f.Service.ObserveFileAsync(attempt, captured, cancelled.Token));
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        var calls = f.Ledger.Calls;
        var rejected = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, captured));
        Assert.Equal(MindStoreError.Forbidden, rejected.Error);
        Assert.Equal(calls, f.Ledger.Calls);
        Assert.DoesNotContain(f.Ledger.Events, saved => saved.Event.Kind == SceneKind.FileWritten);
    }

    [Fact]
    public async Task FileObservationFreezesCallerPayloadBeforeWaitingForSerializedAdmission()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var port = new InterceptLedger
        {
            BeforeRecord = async (observed, _) =>
            {
                if (observed.Kind == SceneKind.SessionStarted) { entered.TrySetResult(); await release.Task; }
            }
        };
        await using var f = await Fixture.StartAsync(port, allowFileObservations: true);
        var attempt = await f.Service.CaptureAsync("donor", "Controlled immutable caller capture.");
        await f.Service.AuthorizeAsync(attempt);
        await f.Service.AdmitLaunchAsync(attempt);
        var started = f.Service.ObserveStartedAsync(attempt, DateTimeOffset.UtcNow);
        Task<RecordedEvent>? file = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            var fact = FileFact();
            using (var document = JsonDocument.Parse(fact.Payload.GetRawText()))
                file = f.Service.ObserveFileAsync(attempt, fact with { Payload = document.RootElement });
            release.TrySetResult();
            await started;
            var saved = await file;
            Assert.Equal(SceneEventJson.CanonicalContent(fact, Observed.Observed),
                SceneEventJson.CanonicalContent(saved.Event, Observed.Observed));
        }
        finally
        {
            release.TrySetResult();
            var originals = file is null ? new Task[] { started } : new Task[] { started, file };
            try { await Task.WhenAll(originals); }
            catch (Exception) { /* Preserve the original assertion/operation outcome after joining both. */ }
        }
    }

    [Theory]
    [InlineData("../outside.cs")]
    [InlineData("notes/../../outside.cs")]
    [InlineData("/absolute.cs")]
    [InlineData("C:/outside.cs")]
    [InlineData("dir\\..\\outside.cs")]
    [InlineData(".git/config")]
    [InlineData(".relate/state")]
    [InlineData(".mind/rule.md")]
    [InlineData(".claude/settings.json")]
    [InlineData(".codex/config.toml")]
    [InlineData("nested/AGENTS.md")]
    [InlineData("notes.md:metadata")]
    public async Task FileObservationRejectsEscapedOrReservedProjectPaths(string path)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, FileFact(path: path)));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("array")]
    [InlineData("source-host")]
    [InlineData("null-source")]
    [InlineData("digest")]
    [InlineData("commit")]
    [InlineData("extra-payload")]
    [InlineData("unknown-predecessor")]
    public async Task FileObservationRejectsUnconfirmedOrMalformedLiteralArtifacts(string change)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        var fact = FileFact();
        var artifact = fact.Payload.GetProperty("Artifact");
        fact = change switch
        {
            "array" => fact with { Payload = JsonSerializer.SerializeToElement(new { Artifact = new[] { artifact } }) },
            "source-host" => fact with { SourceId = "host:forged-file" },
            "null-source" => fact with { SourceId = null! },
            "digest" => fact with { Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "file-1", path = "notes.md", digest = "unverified" } }) },
            "commit" => fact with { Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "file-1", path = "notes.md", digest = artifact.GetProperty("digest").GetString(), commit = "unverified" } }) },
            "extra-payload" => fact with { Payload = JsonSerializer.SerializeToElement(new { Artifact = artifact, basis = "tool returned" }) },
            "unknown-predecessor" => FileFact(supersedes: "not-observed"),
            _ => throw new InvalidOperationException()
        };
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt, fact));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("versions", 64)]
    [InlineData("paths", 16)]
    public async Task FileObservationBoundsNewIntentsWithoutBreakingExactRetries(string dimension, int count)
    {
        await using var f = await Fixture.StartAsync(allowFileObservations: true);
        var attempt = await StartFileRecipient(f);
        SceneEvent? first = null;
        RecordedEvent? receipt = null;
        for (var i = 0; i < count; i++)
        {
            var fact = FileFact($"cli:file:bounded-{i}", $"bounded-{i}", dimension == "paths" ? $"file-{i}.txt" : "file.txt");
            var saved = await f.Service.ObserveFileAsync(attempt, fact);
            if (i == 0) { first = fact; receipt = saved; }
        }
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(attempt,
            FileFact("cli:file:over-limit", "over-limit", dimension == "paths" ? "another.txt" : "file.txt")));
        Assert.Equal(calls, f.Ledger.Calls);
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        calls = f.Ledger.Calls;
        Assert.Equal(receipt!.Receipt, (await f.Service.ObserveFileAsync(attempt, first!)).Receipt);
        Assert.Equal(calls, f.Ledger.Calls);
    }
}