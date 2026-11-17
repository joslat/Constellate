using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Text.Json;
using Xunit;

namespace Constellate.Mind.Host.Tests;

/// <summary>Evidence only. No production permission decision uses this comparison or its generic mapping.</summary>
public sealed class WindowsAccessDiagnosticsTests
{
    [Fact]
    public async Task DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await File.WriteAllTextAsync(repo.PathFor("AGENTS.md"), "Synthetic default-inherited instructions.\n");
        var error = await Record.ExceptionAsync(async () => await (await WorkspaceInitialization.PlanAsync(repo.Workspace)).ApplyAsync());
        if (error is null)
        {
            Assert.Contains("<!-- constellate:begin -->", File.ReadAllText(repo.PathFor("AGENTS.md")));
            return;
        }
        // Inspect only this owned repository's already-private buffers before its normal cleanup.
        // No raw descriptor, SID, path, exception message or opaque ACE data enters the test result.
        var runs = Runs(repo.PathFor(".relate/init"));
        var expected = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.windows-expected-access")) : null;
        var observed = runs.Length == 1 ? ReadSnapshot(Path.Combine(runs[0], "2.replaced.access")) : null;
        var failure = error switch
        {
            InvalidDataException => Failure.Conflict,
            UnauthorizedAccessException => Failure.Access,
            IOException => Failure.Io,
            OperationCanceledException => Failure.Cancelled,
            _ => Failure.Other
        };
        Assert.Fail("default_inherited_access:" + JsonSerializer.Serialize(new
        {
            Failure = failure, ExpectedSnapshot = expected is not null, ObservedSnapshot = observed is not null,
            Comparison = Describe(expected, observed)
        }));
    }

    [Theory]
    [InlineData("control")]
    [InlineData("generic")]
    [InlineData("sid")]
    [InlineData("deny")]
    public void ClassifierSeparatesRepresentationalAndMaterialDifferencesWithoutGrantingAnything(string change)
    {
        if (!OperatingSystem.IsWindows()) return;
        var expected = Bytes("D:(A;;GR;;;WD)");
        var observed = Bytes(change switch
        {
            "control" => "D:AI(A;;GR;;;WD)", "generic" => "D:(A;;FR;;;WD)",
            "sid" => "D:(A;;GR;;;AN)", "deny" => "D:(D;;GR;;;WD)",
            _ => throw new InvalidOperationException("Unknown controlled case.")
        });
        var comparison = Describe(expected, observed);
        Assert.Equal(Availability.Available, comparison.State);
        Assert.False(comparison.ExactAccessSddlEqual);
        Assert.Equal(change != "sid", comparison.OrderedSidsEqual);
        Assert.Equal(change != "deny", comparison.OrderedTypesEqual);
        Assert.Equal(change != "generic", comparison.OrderedMasksEqual);
        Assert.True(comparison.OrderedFileMappedMasksEqual);
        Assert.Equal(change == "control", comparison.ExpectedControl != comparison.ObservedControl);
        var json = JsonSerializer.Serialize(comparison);
        Assert.DoesNotContain("S-1-", json, StringComparison.Ordinal);
        Assert.DoesNotContain("GR;", json, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidOrMissingBuffersRemainUnavailableWithoutLeakingTheirContents()
    {
        if (!OperatingSystem.IsWindows()) return;
        var secret = System.Text.Encoding.UTF8.GetBytes("synthetic-secret-not-a-descriptor");
        var invalid = Describe(secret, secret);
        Assert.Equal(Availability.Invalid, invalid.State);
        Assert.Null(invalid.ExpectedControl);
        Assert.Null(invalid.OrderedSidsEqual);
        Assert.DoesNotContain("synthetic-secret", JsonSerializer.Serialize(invalid), StringComparison.Ordinal);
        Assert.Equal(Availability.Missing, Describe(null, secret).State);
    }

    private enum Availability { Missing, Invalid, TooLarge, Available }
    private enum Failure { Conflict, Access, Io, Cancelled, Other }
    private sealed record Comparison
    {
        public Availability State { get; init; }
        public int? ExpectedControl { get; init; }
        public int? ObservedControl { get; init; }
        public bool? ExpectedNull { get; init; }
        public bool? ObservedNull { get; init; }
        public bool? ExpectedProtected { get; init; }
        public bool? ObservedProtected { get; init; }
        public int? ExpectedRevision { get; init; }
        public int? ObservedRevision { get; init; }
        public int? ExpectedCount { get; init; }
        public int? ObservedCount { get; init; }
        public int? ExpectedInheritedCount { get; init; }
        public int? ObservedInheritedCount { get; init; }
        public bool? OrderedTypesEqual { get; init; }
        public bool? OrderedFlagsEqual { get; init; }
        public bool? OrderedSidsEqual { get; init; }
        public bool? OrderedMasksEqual { get; init; }
        public bool? OrderedFileMappedMasksEqual { get; init; }
        public bool? OrderedOtherPayloadEqual { get; init; }
        public bool? SupportedAceShapes { get; init; }
        public bool? ExactAccessSddlEqual { get; init; }
    }

    private static string[] Runs(string path)
    {
        try { return Directory.Exists(path) ? Directory.GetDirectories(path) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    private static byte[]? ReadSnapshot(string path)
    {
        try { return File.Exists(path) && new FileInfo(path).Length <= 65536 ? File.ReadAllBytes(path) : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Bytes(string sddl)
    {
        var descriptor = new RawSecurityDescriptor(sddl);
        var bytes = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(bytes, 0);
        return bytes;
    }

    [SupportedOSPlatform("windows")]
    private static Comparison Describe(byte[]? expected, byte[]? observed)
    {
        if (expected is null || observed is null) return new() { State = Availability.Missing };
        if (expected.Length > 65536 || observed.Length > 65536) return new() { State = Availability.TooLarge };
        try
        {
            var left = new RawSecurityDescriptor(expected, 0);
            var right = new RawSecurityDescriptor(observed, 0);
            var a = left.DiscretionaryAcl;
            var b = right.DiscretionaryAcl;
            if (a?.Count > 64 || b?.Count > 64) return new() { State = Availability.TooLarge };
            var paired = a is not null && b is not null;
            var equalCount = paired && a!.Count == b!.Count;
            var types = equalCount; var flags = equalCount; var sids = equalCount;
            var masks = equalCount; var mapped = equalCount; var other = equalCount; var supported = equalCount;
            if (equalCount)
            {
                for (var index = 0; index < a!.Count; index++)
                {
                    types &= a[index].AceType == b![index].AceType;
                    flags &= a[index].AceFlags == b[index].AceFlags;
                    if (a[index] is not QualifiedAce x || b[index] is not QualifiedAce y) { supported = false; continue; }
                    sids &= x.SecurityIdentifier.Equals(y.SecurityIdentifier);
                    masks &= x.AccessMask == y.AccessMask;
                    mapped &= FileMask(unchecked((uint)x.AccessMask)) == FileMask(unchecked((uint)y.AccessMask));
                    other &= x.AceQualifier == y.AceQualifier && x.IsCallback == y.IsCallback && (x.GetOpaque() ?? []).AsSpan().SequenceEqual(y.GetOpaque() ?? []);
                    if (x is ObjectAce u && y is ObjectAce v)
                        other &= u.ObjectAceFlags == v.ObjectAceFlags && u.ObjectAceType == v.ObjectAceType && u.InheritedObjectAceType == v.InheritedObjectAceType;
                    else if (x is not CommonAce || y is not CommonAce) supported = false;
                }
            }
            var first = new FileSecurity(); first.SetSecurityDescriptorBinaryForm(expected, AccessControlSections.Access);
            var second = new FileSecurity(); second.SetSecurityDescriptorBinaryForm(observed, AccessControlSections.Access);
            return new()
            {
                State = Availability.Available, ExpectedControl = (int)left.ControlFlags, ObservedControl = (int)right.ControlFlags,
                ExpectedNull = a is null, ObservedNull = b is null, ExpectedRevision = a?.Revision, ObservedRevision = b?.Revision,
                ExpectedProtected = (left.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0,
                ObservedProtected = (right.ControlFlags & ControlFlags.DiscretionaryAclProtected) != 0,
                ExpectedCount = a?.Count, ObservedCount = b?.Count,
                ExpectedInheritedCount = a?.Cast<GenericAce>().Count(ace => (ace.AceFlags & AceFlags.Inherited) != 0),
                ObservedInheritedCount = b?.Cast<GenericAce>().Count(ace => (ace.AceFlags & AceFlags.Inherited) != 0),
                OrderedTypesEqual = paired ? types : null, OrderedFlagsEqual = paired ? flags : null,
                OrderedSidsEqual = supported ? sids : null, OrderedMasksEqual = supported ? masks : null,
                OrderedFileMappedMasksEqual = supported ? mapped : null, OrderedOtherPayloadEqual = supported ? other : null,
                SupportedAceShapes = equalCount ? supported : null,
                ExactAccessSddlEqual = first.GetSecurityDescriptorSddlForm(AccessControlSections.Access) == second.GetSecurityDescriptorSddlForm(AccessControlSections.Access)
            };
        }
        catch (ArgumentException) { return new() { State = Availability.Invalid }; }
        catch (InvalidOperationException) { return new() { State = Availability.Invalid }; }
        catch (NotSupportedException) { return new() { State = Availability.Invalid }; }
    }

    // Diagnostic-only documented FILE_GENERIC_* mapping, never used by authorization/equality.
    private static uint FileMask(uint mask) => (mask & 0x0fffffff) |
        ((mask & 0x80000000) != 0 ? 0x00120089u : 0) |
        ((mask & 0x40000000) != 0 ? 0x00120116u : 0) |
        ((mask & 0x20000000) != 0 ? 0x001200a0u : 0) |
        ((mask & 0x10000000) != 0 ? 0x001f01ffu : 0);
}
