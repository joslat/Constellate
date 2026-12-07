using System.Runtime.Versioning;
using System.Security.Principal;

namespace Constellate.Shared;

/// <summary>Which owner a private file made by this process may have on Windows.
/// An ordinary token gives each new file the user as its owner, and only the user is accepted. A process whose token has
/// the Administrators group enabled (an elevated process, as on GitHub's Windows runners) gives each new file the token's
/// default owner instead, which Windows sets to BUILTIN\Administrators (S-1-5-32-544). That owner is accepted only when
/// the process really is elevated and the file's owner is exactly that default owner; an ordinary process never accepts
/// it, and an elevated one accepts no other group. Access rules are checked by the callers as before.</summary>
[SupportedOSPlatform("windows")]
internal static class WindowsOwnership
{
    /// <summary>The facts of one token that decide the accepted owners: a seam, so both cases are tested without elevation.</summary>
    internal readonly record struct Token(SecurityIdentifier User, SecurityIdentifier? DefaultOwner, bool Elevated);

    private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

    internal static Token Of(WindowsIdentity identity) => new(
        identity.User ?? throw new InvalidOperationException("The current Windows token has no user."),
        identity.Owner,
        new WindowsPrincipal(identity).IsInRole(Administrators));

    internal static bool AcceptsForCurrentProcess(SecurityIdentifier actual)
    {
        using var identity = WindowsIdentity.GetCurrent();
        return Accepts(actual, Of(identity));
    }

    internal static bool Accepts(SecurityIdentifier actual, Token token) =>
        actual == token.User ||
        token.Elevated && token.DefaultOwner is { } owner && owner == Administrators && actual == owner;
}
