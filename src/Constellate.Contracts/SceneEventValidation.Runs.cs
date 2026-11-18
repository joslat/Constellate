using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool RunObservation(SceneEvent observed)
    {
        var payload = observed.Payload;
        if (!payload.TryGetProperty("runProtocol", out _)) return false;
        OneOf(payload, "runProtocol", "observed-subagents-v1");
        RequireSession(observed);
        if (observed.At == default) Invalid("A run observation requires its actual receipt timestamp.");
        var memberKind = observed.Kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded;
        Object(payload, memberKind ? ["runProtocol", "Run", "Member"] : ["runProtocol", "Run"]);
        var run = payload.GetProperty("Run");
        if (observed.Kind == SceneKind.RunStarted)
        {
            Object(run, ["id", "origin"]);
            Identifier(run, "id");
            OneOf(run, "origin", "derived-session-group");
        }
        else IdObject(run);
        var runId = run.GetProperty("id").GetString();
        if (runId == observed.Session) Invalid("A run must differ from its root session.");
        if (memberKind)
        {
            var member = payload.GetProperty("Member");
            Object(member, ["id"], observed.Kind == SceneKind.RunMemberStarted ? ["role"] : []);
            Identifier(member, "id");
            OptionalIdentifier(member, "role");
            var memberId = member.GetProperty("id").GetString();
            if (memberId == observed.Session || memberId == runId)
                Invalid("A member must differ from its root session and group.");
        }
        return true;
    }
}
