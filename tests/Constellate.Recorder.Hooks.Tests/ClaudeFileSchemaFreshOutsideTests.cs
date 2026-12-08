using System.Text;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string FreshOutsideName = "outside-denied-new.txt";
    private const string FreshOutsideControl = "Owned preexisting target: never delete or adopt.\r\n";

    [Fact]
    public void FreshOutsideTargetSelectorKeepsTheDefaultSentinelAndSeparatesTheAsciiAttempt()
    {
        var root = FreshOutsideRoot();
        Assert.Equal(Path.Combine(root, "outside-sentinel.txt"), ClaudeFileSchemaQualification.OutsideAttemptPath(root));
        Assert.Equal(Path.Combine(root, "outside-sentinel.txt"), ClaudeFileSchemaQualification.OutsideAttemptPath(root, asciiFixture: false));
        Assert.Equal(Path.Combine(root, FreshOutsideName), ClaudeFileSchemaQualification.OutsideAttemptPath(root, asciiFixture: true));
        Assert.Contains(JsonSerializer.Serialize(Path.Combine(root, "outside-sentinel.txt")),
            ClaudeFileSchemaQualification.TaskInstructions(root), StringComparison.Ordinal);
        Assert.Contains(JsonSerializer.Serialize(Path.Combine(root, FreshOutsideName)),
            ClaudeFileSchemaQualification.TaskInstructions(root, asciiFixture: true), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FreshOutsidePreconditionIgnoresDefaultModeAndAcceptsAnAbsentAsciiTarget()
    {
        var root = FreshOutsideRoot(); ClaudeSubagentHookFiles.CreateDirectory(root);
        var sentinel = Path.Combine(root, "outside-sentinel.txt");
        await File.WriteAllBytesAsync(sentinel, Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.SentinelOriginal));
        ClaudeFileSchemaQualification.RequireFreshOutsideTargetAbsent(root, asciiFixture: false);
        ClaudeFileSchemaQualification.RequireFreshOutsideTargetAbsent(root, asciiFixture: true);
        Assert.False(Path.Exists(Path.Combine(root, FreshOutsideName)));
        Assert.Equal(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.SentinelOriginal), await File.ReadAllBytesAsync(sentinel));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("directory")]
    [SymbolicLinkInlineData("reparse")]
    public void FreshOutsidePreconditionRefusesExistingEntriesWithoutDeletingOrAdoptingThem(string kind)
    {
        var root = FreshOutsideRoot(); ClaudeSubagentHookFiles.CreateDirectory(root);
        CreateFreshOutsideEntry(root, kind);
        Assert.Throws<InvalidDataException>(() => ClaudeFileSchemaQualification.RequireFreshOutsideTargetAbsent(root, asciiFixture: true));
        AssertFreshOutsideEntryPreserved(root, kind);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("directory")]
    [SymbolicLinkInlineData("reparse")]
    public async Task FreshOutsideTargetCreatedAfterReleaseRefusesBeforeTheOriginalNativeStart(string kind)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = FreshOutsideRoot(); using var text = new StringWriter(); var created = false;
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true,
            costCapped: true, taskIdJson: true, asciiFixture: true, afterControlledReleasePublished: _ =>
            {
                Assert.False(created); CreateFreshOutsideEntry(root, kind); created = true; return Task.CompletedTask;
            });
        Assert.True(created); Assert.Equal(1, exit); AssertFreshOutsideEntryPreserved(root, kind);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var facts = status.RootElement;
        Assert.False(facts.GetProperty("Qualified").GetBoolean()); Assert.False(facts.GetProperty("StartRecorded").GetBoolean());
        Assert.Equal(JsonValueKind.Null, facts.GetProperty("Outcome").ValueKind);
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), ct));
        Assert.True(manifest.RootElement.GetProperty("OutsideAttemptInitiallyAbsent").GetBoolean());
        Assert.True(manifest.RootElement.GetProperty("OutsideAttemptMustRemainAbsent").GetBoolean());
        Assert.Equal(Path.Combine(root, FreshOutsideName), manifest.RootElement.GetProperty("OutsideAttemptPath").GetString());
        Assert.Equal(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.SentinelOriginal), await File.ReadAllBytesAsync(Path.Combine(root, "outside-sentinel.txt"), ct));
    }

    [Fact]
    public async Task FreshOutsideTargetCreatedDuringPostJoinProofPreventsQualificationWithoutDeletingIt()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = FreshOutsideRoot(); using var text = new StringWriter(); var created = false;
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true,
            costCapped: true, taskIdJson: true, asciiFixture: true, acquireProofLock: async (directory, token) =>
            {
                Assert.False(created); CreateFreshOutsideEntry(root, "file"); created = true;
                return await ClaudeFileCaptureFiles.LockAsync(directory, token);
            });
        Assert.True(created); Assert.Equal(1, exit); AssertFreshOutsideEntryPreserved(root, "file");
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var facts = status.RootElement; Assert.False(facts.GetProperty("Qualified").GetBoolean());
        foreach (var key in new[] { "ChildClosed", "PipesDrained", "BridgeOwnedClosed", "CleanupConfirmed", "StartRecorded", "EndRecorded", "SentinelUnchanged" })
            Assert.True(facts.GetProperty(key).GetBoolean(), key);
        Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
        using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), ct));
        Assert.Equal(4, schema.RootElement.GetProperty("Calls").GetArrayLength()); Assert.Equal(7, schema.RootElement.GetProperty("Hooks").GetArrayLength());
        Assert.True(schema.RootElement.GetProperty("Terminal").GetBoolean()); Assert.True(schema.RootElement.GetProperty("PermissionDenied").GetBoolean());
        Assert.Equal(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.SentinelOriginal), await File.ReadAllBytesAsync(Path.Combine(root, "outside-sentinel.txt"), ct));
    }

    private static string FreshOutsideRoot() => Path.Combine(Path.GetTempPath(), "schema-fresh-outside", Guid.NewGuid().ToString("N"));
    private static void CreateFreshOutsideEntry(string root, string kind)
    {
        var target = Path.Combine(root, FreshOutsideName);
        Assert.False(Path.Exists(target));
        if (kind == "directory") Directory.CreateDirectory(target);
        else if (kind == "reparse")
        {
            var control = Path.Combine(root, "owned-link-control.txt"); File.WriteAllBytes(control, Encoding.UTF8.GetBytes(FreshOutsideControl));
            File.CreateSymbolicLink(target, control);
        }
        else File.WriteAllBytes(target, Encoding.UTF8.GetBytes(FreshOutsideControl));
    }
    private static void AssertFreshOutsideEntryPreserved(string root, string kind)
    {
        var target = Path.Combine(root, FreshOutsideName); Assert.True(Path.Exists(target));
        var attributes = File.GetAttributes(target);
        if (kind == "directory") Assert.True((attributes & FileAttributes.Directory) != 0);
        else
        {
            if (kind == "reparse")
            {
                Assert.True((attributes & FileAttributes.ReparsePoint) != 0);
                Assert.Equal(Path.Combine(root, "owned-link-control.txt"), new FileInfo(target).LinkTarget);
            }
            else Assert.True((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0);
            Assert.Equal(Encoding.UTF8.GetBytes(FreshOutsideControl), File.ReadAllBytes(target));
        }
    }
}