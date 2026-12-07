using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class StandardCliRealPathTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("file")]
    [InlineData("directory")]
    [InlineData("missing-tail")]
    public void OrdinaryExistingAndMissingCreationPathsRemainAcceptedWithoutChanges(string kind)
    {
        var root = CreateRoot("ordinary:" + kind);
        var anchor = Path.Combine(root, "anchor.txt"); File.WriteAllText(anchor, "retained ordinary fixture");
        var path = Path.Combine(root, "ordinary");
        if (kind == "file") File.WriteAllText(path, "ordinary file");
        else if (kind == "directory") Directory.CreateDirectory(path);
        else path = Path.Combine(path, "missing", "nested", "file.txt");
        var bytes = File.ReadAllBytes(anchor); var permissions = PermissionFingerprint(root, true);
        var entries = Directory.EnumerateFileSystemEntries(root).Order().ToArray();

        StandardCliLaunch.RealPath(path);

        Assert.Equal(bytes, File.ReadAllBytes(anchor));
        Assert.Equal(permissions, PermissionFingerprint(root, true));
        Assert.Equal(entries, Directory.EnumerateFileSystemEntries(root).Order().ToArray());
        if (kind == "missing-tail") Assert.False(Path.Exists(Path.Combine(root, "ordinary")));
    }

    [Theory]
    [SymbolicLinkInlineData(false, false)]
    [SymbolicLinkInlineData(false, true)]
    [SymbolicLinkInlineData(true, false)]
    [SymbolicLinkInlineData(true, true)]
    public void ExistingAndDanglingFileAndDirectorySymlinkLeavesAreRejected(bool directory, bool missingTarget)
    {
        var root = CreateRoot("link-leaf:" + directory + ":" + missingTarget);
        var target = Path.Combine(root, directory ? "target-directory" : "target-file.txt");
        TargetSnapshot? before = null;
        if (!missingTarget) { CreateTarget(target, directory); before = CaptureTarget(target, directory); }
        else Assert.False(Path.Exists(target));
        var link = Path.Combine(root, "link");
        var linkTarget = CreateLink(link, target, directory);
        var attributes = File.GetAttributes(link);

        RejectReparse(link);

        Assert.Equal(linkTarget, LinkTarget(link, directory));
        Assert.Equal(attributes, File.GetAttributes(link));
        if (before is not null) AssertTargetUnchanged(target, directory, before);
        else Assert.False(Path.Exists(target));
    }

    [Theory]
    [SymbolicLinkInlineData(false)]
    [SymbolicLinkInlineData(true)]
    public void MissingDescendantBelowExistingOrDanglingDirectorySymlinkIsRejected(bool missingTarget)
    {
        var root = CreateRoot("link-ancestor:" + missingTarget);
        var target = Path.Combine(root, "target-directory");
        TargetSnapshot? before = null;
        if (!missingTarget) { CreateTarget(target, true); before = CaptureTarget(target, true); }
        else Assert.False(Path.Exists(target));
        var link = Path.Combine(root, "linked-directory");
        var linkTarget = CreateLink(link, target, true);
        var attributes = File.GetAttributes(link);
        var descendant = Path.Combine(link, "absent", "nested", "file.txt");

        RejectReparse(descendant);

        Assert.Equal(linkTarget, LinkTarget(link, true));
        Assert.Equal(attributes, File.GetAttributes(link));
        if (before is not null)
        {
            AssertTargetUnchanged(target, true, before);
            Assert.False(Path.Exists(Path.Combine(target, "absent")));
        }
        else Assert.False(Path.Exists(target));
    }

    [Theory]
    [SymbolicLinkInlineData(false)]
    [SymbolicLinkInlineData(true)]
    public void NewlyIntroducedFileOrDirectoryLinkAfterAcceptedMissingTailIsRejectedWithoutRepair(bool directory)
    {
        var root = CreateRoot("new-link:" + directory);
        var target = Path.Combine(root, directory ? "target-directory" : "target-file.txt");
        CreateTarget(target, directory); var before = CaptureTarget(target, directory);
        var segment = Path.Combine(root, "initially-missing");
        var path = Path.Combine(segment, "absent", "file.txt");
        StandardCliLaunch.RealPath(path);
        Assert.False(Path.Exists(segment));
        var linkTarget = CreateLink(segment, target, directory);
        var attributes = File.GetAttributes(segment);

        RejectReparse(path);

        Assert.Equal(linkTarget, LinkTarget(segment, directory));
        Assert.Equal(attributes, File.GetAttributes(segment));
        AssertTargetUnchanged(target, directory, before);
        if (directory) Assert.False(Path.Exists(Path.Combine(target, "absent")));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("embedded-null")]
    public void InvalidInputsFailClosedWithoutCreatingOrRewritingFiles(string kind)
    {
        var root = CreateRoot("invalid:" + kind);
        var anchor = Path.Combine(root, "anchor.txt"); File.WriteAllText(anchor, "retained invalid-input fixture");
        var bytes = File.ReadAllBytes(anchor); var permissions = PermissionFingerprint(root, true);
        var entries = Directory.EnumerateFileSystemEntries(root).Order().ToArray();
        var path = kind == "null" ? null : Path.Combine(root, "invalid\0segment");

        Assert.ThrowsAny<ArgumentException>(() => StandardCliLaunch.RealPath(path!));

        Assert.Equal(bytes, File.ReadAllBytes(anchor));
        Assert.Equal(permissions, PermissionFingerprint(root, true));
        Assert.Equal(entries, Directory.EnumerateFileSystemEntries(root).Order().ToArray());
    }

    private string CreateRoot(string caseId)
    {
        var id = Guid.NewGuid().ToString("N");
        var root = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "standard-cli-real-path", id);
        Directory.CreateDirectory(root);
        var descriptor = new { CaseId = caseId, FixtureId = id, NativeWindows = OperatingSystem.IsWindows() };
        File.WriteAllText(Path.Combine(root, "fixture.json"), JsonSerializer.Serialize(descriptor));
        output.WriteLine(JsonSerializer.Serialize(new { Diagnostic = "real filesystem path protection; no model or harness", descriptor.CaseId, descriptor.FixtureId, descriptor.NativeWindows }));
        return root; // Owned fixtures and links are retained; no recursive cleanup.
    }

    private static string CreateLink(string link, string target, bool directory)
    {
        // Where the system allows links (SymbolicLinkFixtures), failing to create one is a failure, never a skip or fallback.
        if (directory) Directory.CreateSymbolicLink(link, target);
        else File.CreateSymbolicLink(link, target);
        Assert.True((File.GetAttributes(link) & FileAttributes.ReparsePoint) != 0, "fixture:actual-native-reparse-point-required");
        Assert.Equal(target, LinkTarget(link, directory));
        return target;
    }

    private static string? LinkTarget(string link, bool directory) =>
        directory ? new DirectoryInfo(link).LinkTarget : new FileInfo(link).LinkTarget;

    private static void RejectReparse(string path)
    {
        var error = Assert.Throws<InvalidDataException>(() => StandardCliLaunch.RealPath(path));
        Assert.Equal("standard_cli_launch_invalid", error.Message);
    }

    private static void CreateTarget(string target, bool directory)
    {
        if (directory) Directory.CreateDirectory(target);
        File.WriteAllText(TargetFile(target, directory), "retained target bytes");
    }

    private static string TargetFile(string target, bool directory) => directory ? Path.Combine(target, "retained.txt") : target;
    private sealed record TargetSnapshot(byte[] Bytes, string Permissions);
    private static TargetSnapshot CaptureTarget(string target, bool directory) =>
        new(File.ReadAllBytes(TargetFile(target, directory)), PermissionFingerprint(target, directory));

    private static void AssertTargetUnchanged(string target, bool directory, TargetSnapshot before)
    {
        Assert.Equal(before.Bytes, File.ReadAllBytes(TargetFile(target, directory)));
        Assert.Equal(before.Permissions, PermissionFingerprint(target, directory));
    }

    private static string PermissionFingerprint(string path, bool directory)
    {
        if (OperatingSystem.IsWindows())
        {
            FileSystemSecurity acl = directory ? new DirectoryInfo(path).GetAccessControl() : new FileInfo(path).GetAccessControl();
            return Convert.ToHexString(SHA256.HashData(acl.GetSecurityDescriptorBinaryForm()));
        }
        return ((int)File.GetUnixFileMode(path)).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
