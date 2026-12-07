using System.Reflection;
using Xunit;
using Xunit.Sdk;
using Constellate.Shared;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Tests whose fixture makes a real symbolic link, and the one reason they may be skipped: the system refuses this
/// account links. Windows allows them only to an elevated process or with Developer Mode on, so an ordinary Windows account
/// cannot make the fixture; GitHub's runners (Linux, macOS, the elevated Windows runner) can, and run these tests. The
/// probe creates a real link (Platform.Current.CanCreateSymbolicLinks, docs/cross-platform/rules.md rule 15). Where
/// links can be made, a failure to make one still fails the test.</summary>
internal static class SymbolicLinkFixtures
{
    internal const string Refused =
        "This system refuses this account symbolic links (Windows: not elevated and Developer Mode off), so the link fixture cannot be made.";

    internal static string? SkipReason => Platform.Current.CanCreateSymbolicLinks ? null : Refused;
}

/// <summary>A fact whose fixture makes a symbolic link: skipped, with the reason, where the system refuses links.</summary>
public sealed class SymbolicLinkFactAttribute : FactAttribute
{
    public SymbolicLinkFactAttribute()
    {
        if (SymbolicLinkFixtures.SkipReason is { } reason) Skip = reason;
    }
}

/// <summary>One theory row whose fixture makes a symbolic link: skipped, with the reason, where the system refuses links.
/// The other rows of the theory run everywhere.</summary>
[DataDiscoverer("Xunit.Sdk.DataDiscoverer", "xunit.core")]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class SymbolicLinkInlineDataAttribute : DataAttribute
{
    private readonly object[] data;

    public SymbolicLinkInlineDataAttribute(params object[] data)
    {
        this.data = data;
        if (SymbolicLinkFixtures.SkipReason is { } reason) Skip = reason;
    }

    public override IEnumerable<object[]> GetData(MethodInfo testMethod) => [data];
}
