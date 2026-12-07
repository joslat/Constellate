using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    /// <summary>
    /// The owner's standing permission for the Overseer (7 December 2026): a workspace grant with its origin and cap, a
    /// workspace revocation, or a stop for one session under the grant in force. Closed objects; see
    /// <see cref="OverseerPermissionEvent"/>.
    /// </summary>
    private static bool OverseerPermission(SceneEvent observed)
    {
        if (observed.Kind != SceneKind.OverseerPermissionChanged || observed.Session is not null || observed.Harness != HarnessId.None ||
            observed.At == default || observed.How != Observed.Observed ||
            !observed.SourceId.StartsWith(OverseerPermissionEvent.SourcePrefix, StringComparison.Ordinal))
            Invalid("An Overseer permission requires an observed sessionless host action.");
        var payload = observed.Payload;
        OneOf(payload, "overseerPermissionProtocol", OverseerPermissionEvent.Protocol);
        OneOf(payload, "level", OverseerPermissionEvent.Workspace, OverseerPermissionEvent.Session);
        Boolean(payload, "granted");
        var level = payload.GetProperty("level").GetString();
        var granted = payload.GetProperty("granted").GetBoolean();
        if (level == OverseerPermissionEvent.Session)
        {
            // Only a stop: the narrowest word is the owner's "not this session". A session is never granted on its own here.
            Object(payload, ["overseerPermissionProtocol", "level", "granted", "Session", "previous"]);
            if (granted) Invalid("A session-level Overseer permission records a stop only.");
            IdObject(payload.GetProperty("Session"));
        }
        else if (granted)
        {
            Object(payload, ["overseerPermissionProtocol", "level", "granted", "origin", "cap", "previous"]);
            OneOf(payload, "origin", OverseerPermissionEvent.Here, OverseerPermissionEvent.General);
            Integer(payload.GetProperty("cap"), OverseerPermissionEvent.MinCap, OverseerPermissionEvent.MaxCap);
        }
        else Object(payload, ["overseerPermissionProtocol", "level", "granted", "previous"]);

        var previous = payload.GetProperty("previous");
        if (previous.ValueKind == JsonValueKind.Null)
        {
            // Only a grant can be a workspace's first permission fact; a revocation or a stop names the grant it ends.
            if (!granted) Invalid("A revocation or a stop names the permission in force.");
            return true;
        }
        Identifier(payload, "previous");
        if (!previous.GetString()!.StartsWith(OverseerPermissionEvent.SourcePrefix, StringComparison.Ordinal) ||
            previous.GetString() == observed.SourceId)
            Invalid("An Overseer permission's history must identify a previous permission fact.");
        // The general settings are applied to a workspace once, before it has any permission fact of its own.
        if (granted && payload.GetProperty("origin").GetString() == OverseerPermissionEvent.General)
            Invalid("A permission from the general settings is a workspace's first permission fact.");
        return true;
    }
}
