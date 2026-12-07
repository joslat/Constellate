using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>The one place that names Claude Code's persistence and resume flags, and the private record of a kept chat.</summary>
public sealed class ClaudeChatRetentionTests
{
    private const string Native = "0f0c5a52-6a1e-4c57-9d7b-3d6f2f1f6b11";

    [Fact]
    public void WithoutTheOptInTheOneFlagIsUnchangedAndWithItTheFlagIsLeftOutOrResumeNamesTheSavedSession()
    {
        Assert.Equal(new[] { "--no-session-persistence" }, ClaudeChatRetention.Arguments(null));
        Assert.Empty(ClaudeChatRetention.Arguments(Retention(null)));
        Assert.Equal(new[] { "--resume", Native }, ClaudeChatRetention.Arguments(Retention(Native)));
    }

    [Theory]
    [InlineData(Native, true)]
    [InlineData("controlled-native-session", true)]
    [InlineData("", false)]
    [InlineData("-resume-me", false)]
    [InlineData("--fork-session", false)]
    [InlineData("two words", false)]
    [InlineData("quote\"d", false)]
    public void ANativeSessionIdIsOneBoundedPrintableArgumentThatCannotBeReadAsAFlag(string value, bool accepted) =>
        Assert.Equal(accepted, ClaudeChatRetention.IsNativeSessionId(value));

    [Fact]
    public void AContinuedConversationNeedsASavedNativeSession()
    {
        Assert.True(ClaudeBriefSession.Continue(Native).Continued);
        Assert.False(new ClaudeBriefSession().Continued);
        Assert.Throws<ArgumentException>(() => ClaudeBriefSession.Continue("--resume"));
    }

    [Fact]
    public async Task TheRecordIsReadOnlyForItsOwnWorkspaceAndCheckoutAndIsNeverWrittenInsideTheRepository()
    {
        var root = Directory.CreateTempSubdirectory("constellate-chat-resume-");
        try
        {
            var ct = CancellationToken.None;
            var runs = root.CreateSubdirectory("runs").FullName;
            var checkout = root.CreateSubdirectory("checkout").FullName;
            var other = root.CreateSubdirectory("other-checkout").FullName;
            var identity = Guid.NewGuid().ToString("N");
            var record = new ClaudeChatResumeRecord(1, "live:" + Guid.NewGuid().ToString("N"), "session:" + identity, "task:" + identity,
                ClaudeChatResumeRecords.HarnessName, Native, checkout, "sonnet", true);

            await ClaudeChatResumeRecords.WriteAsync(runs, record, ct);
            var path = ClaudeChatResumeRecords.PathFor(runs, record.Workspace, record.Session);
            Assert.Equal(new[] { path }, Directory.GetFiles(Path.Combine(runs, ClaudeChatResumeRecords.Folder)));
            Assert.Equal(record, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));
            Assert.Empty(ClaudeChatResumeRecords.Read(runs, "live:" + Guid.NewGuid().ToString("N"), checkout));
            Assert.Empty(ClaudeChatResumeRecords.Read(runs, record.Workspace, other));

            // The held exit of the last process is written over the same file.
            var held = record with { LastExitAt = DateTimeOffset.UtcNow, LastExitCode = 0 };
            await ClaudeChatResumeRecords.WriteAsync(runs, held, ct);
            Assert.Equal(held, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));

            // A file that does not say what its name says, or that names a flag as its session, is not offered.
            var copy = Path.Combine(Path.GetDirectoryName(path)!, new string('0', 64) + ".json");
            File.Copy(path, copy);
            Assert.Equal(held, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));
            File.Delete(copy);
            await File.WriteAllTextAsync(path, (await File.ReadAllTextAsync(path, ct)).Replace(Native, "--fork-session", StringComparison.Ordinal), ct);
            Assert.Empty(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout));

            ClaudeChatResumeRecords.Delete(runs, record.Workspace, record.Session);
            Assert.False(File.Exists(path));
            ClaudeChatResumeRecords.Delete(runs, record.Workspace, record.Session);

            // Another session on the same task (one that continued it) keeps its chat in its own record.
            var continuing = record with { Session = "session:" + Guid.NewGuid().ToString("N") };
            await ClaudeChatResumeRecords.WriteAsync(runs, continuing, ct);
            Assert.Equal(continuing, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));
            ClaudeChatResumeRecords.Delete(runs, continuing.Workspace, continuing.Session);

            // A run root inside the repository, or around it, is refused before anything is written.
            var inside = Path.Combine(checkout, "runs");
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(inside, record, ct));
            Assert.False(Directory.Exists(inside));
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(runs,
                record with { Checkout = Path.Combine(runs, ClaudeChatResumeRecords.Folder, "checkout") }, ct));
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(runs,
                record with { Session = "session:not-an-owned-id" }, ct));
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(runs,
                record with { Session = "chat-" + Guid.NewGuid().ToString("N") }, ct));
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(runs, record with { NativeSession = "-x" }, ct));
            Assert.Empty(Directory.GetFiles(Path.Combine(runs, ClaudeChatResumeRecords.Folder)));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task TheRecordHoldsNoWordsAndNoCredential()
    {
        var root = Directory.CreateTempSubdirectory("constellate-chat-resume-");
        try
        {
            var runs = root.CreateSubdirectory("runs").FullName;
            var identity = Guid.NewGuid().ToString("N");
            var record = new ClaudeChatResumeRecord(1, "live:" + identity, "session:" + identity, "task:" + identity,
                ClaudeChatResumeRecords.HarnessName, Native, root.CreateSubdirectory("checkout").FullName, "haiku", false);
            await ClaudeChatResumeRecords.WriteAsync(runs, record, CancellationToken.None);
            using var written = JsonDocument.Parse(await File.ReadAllTextAsync(
                ClaudeChatResumeRecords.PathFor(runs, record.Workspace, record.Session), CancellationToken.None));
            Assert.Equal(new[]
            {
                "version", "workspace", "session", "task", "harness", "nativeSession", "checkout", "model", "ruleReadOnly", "lastExitAt", "lastExitCode",
                "lastExitUnsettled", "resumeRefused"
            }, written.RootElement.EnumerateObject().Select(property => property.Name));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task TheRecordKeepsAnUnsettledExitAndARefusalAndARecordWithoutThoseMarksReadsAsSettledAndNotRefused()
    {
        var root = Directory.CreateTempSubdirectory("constellate-chat-resume-");
        try
        {
            var ct = CancellationToken.None;
            var runs = root.CreateSubdirectory("runs").FullName;
            var checkout = root.CreateSubdirectory("checkout").FullName;
            var identity = Guid.NewGuid().ToString("N");
            var record = new ClaudeChatResumeRecord(1, "live:" + identity, "session:" + identity, "task:" + identity,
                ClaudeChatResumeRecords.HarnessName, Native, checkout, "sonnet", true);
            var path = ClaudeChatResumeRecords.PathFor(runs, record.Workspace, record.Session);

            // What is known when a continued process was refused and its cleanup was not confirmed.
            var refused = record with { LastExitAt = DateTimeOffset.UtcNow, LastExitCode = 1, LastExitUnsettled = true, ResumeRefused = true };
            await ClaudeChatResumeRecords.WriteAsync(runs, refused, ct);
            Assert.Equal(refused, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));

            // An unsettled exit is an exit that was seen. Without one the mark says nothing, and the record is refused.
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeChatResumeRecords.WriteAsync(runs, record with { LastExitUnsettled = true }, ct));
            Assert.Equal(refused, Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout)));

            // A record written before these marks existed held only settled exits and no refusal, and reads as that.
            var held = record with { LastExitAt = DateTimeOffset.UtcNow, LastExitCode = 0 };
            await ClaudeChatResumeRecords.WriteAsync(runs, held, ct);
            using (var written = JsonDocument.Parse(await File.ReadAllTextAsync(path, ct)))
            {
                var earlier = written.RootElement.EnumerateObject().Where(property => property.Name is not ("lastExitUnsettled" or "resumeRefused"))
                    .ToDictionary(property => property.Name, property => property.Value.Clone());
                await File.WriteAllTextAsync(path, JsonSerializer.Serialize(earlier), ct);
            }
            var read = Assert.Single(ClaudeChatResumeRecords.Read(runs, record.Workspace, checkout));
            Assert.Equal(held, read);
            Assert.False(read.LastExitUnsettled || read.ResumeRefused);
        }
        finally { root.Delete(recursive: true); }
    }

    private static ClaudeChatRetention Retention(string? resume) => new()
    {
        ResumeNativeSession = resume, NativeSessionObserved = (_, _) => Task.CompletedTask, EndRequested = () => false
    };
}
