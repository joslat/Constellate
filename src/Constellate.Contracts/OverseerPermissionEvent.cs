namespace Constellate.Contracts;

/// <summary>
/// The owner's standing permission for the Overseer (7 December 2026; see docs/contract-decisions-overseer-standing.md):
/// "Let the Overseer keep sessions going in this workspace". The host records each grant and each revocation in the
/// workspace's ledger, after an act of the owner in the window, never on a session's request. A grant names its origin
/// (<see cref="Here"/> or <see cref="General"/>) and the cap of messages per session; a revocation takes back the grant in
/// force; a session stop keeps one session stopped under the grant in force. <c>previous</c> names the workspace's latest
/// workspace-level fact, or null when it has none, so that a grant from the general settings is recorded at most once and
/// never after the owner gave or took back a permission in this workspace. No agent tool, HTTP route or MCP tool reaches it.
/// </summary>
public static class OverseerPermissionEvent
{
    public const string Protocol = "overseer-permission-v1";
    public const string Owner = "constellate-overseer-permission";
    public const string SourcePrefix = "host:overseer-permission:";

    /// <summary>Every session Constellate starts in this workspace, each with its own cap.</summary>
    public const string Workspace = "workspace";
    /// <summary>One session, stopped by the owner under the workspace permission in force: the narrowest word wins.</summary>
    public const string Session = "session";

    /// <summary>Given in this workspace, in Settings or on the Overseer card.</summary>
    public const string Here = "here";
    /// <summary>Applied once when the workspace opened, from the owner's general settings.</summary>
    public const string General = "general";

    public const int MinCap = 1;
    public const int MaxCap = 10;
    /// <summary>Messages per session when the owner has not chosen: the cap of the per-session permission of 6 December.</summary>
    public const int DefaultCap = OverseerPlanFollowUp.StandingCap;

    /// <summary>A fresh source for one recorded act of the owner.</summary>
    public static string NewSource() => SourcePrefix + Guid.NewGuid().ToString("N");
}
