using System.Text.Json;

namespace Constellate.Contracts;

/// <summary>
/// Shared structural validation for the recorded-loop contract. A recognized payload grants no
/// projection capability: host authorization and the store's trusted application context decide effects.
/// </summary>
public static partial class SceneEventValidation
{
    public static void ValidateEnvelope(SceneEvent observed)
    {
        if (observed.Seq < 0) Invalid("Sequence cannot be negative.");
        Identifier(observed.SourceId);
        Identifier(observed.Workspace);
        if (observed.Session is not null) Identifier(observed.Session);
        if (!Enum.IsDefined(observed.Harness) || !Enum.IsDefined(observed.Kind) || !Enum.IsDefined(observed.How))
            Invalid("Event contains an unknown enum value.");
        if (observed.Payload.ValueKind != JsonValueKind.Object) Invalid("Payload must be an object.");
        SceneEventJson.RejectDuplicateProperties(observed.Payload);
        if (observed.Harness == HarnessId.None && (observed.Session is not null ||
            observed.Kind is not (SceneKind.TurnEnded or SceneKind.InputAnswered or SceneKind.RuleRetentionChanged or SceneKind.TaskCreated or
                SceneKind.TaskFinished or SceneKind.SessionEndRequested or SceneKind.TaskArchiveChanged or SceneKind.SessionCommandRequested or
                SceneKind.RuleRetractionChanged or SceneKind.PersonalItemOverlaid or SceneKind.TaskContinued or
                SceneKind.OverseerPermissionChanged)))
            Invalid("No-harness observations are limited to sessionless human actions.");
    }

    /// <returns>True for a defined loop payload; false for a retained raw-only payload.</returns>
    public static bool ValidatePayload(SceneEvent observed)
    {
        ValidateEnvelope(observed);
        var payload = observed.Payload;
        if (observed.Kind == SceneKind.TaskCreated)
        {
            if (observed.Session is not null || observed.Harness != HarnessId.None || observed.At == default ||
                observed.How != Observed.Observed || !observed.SourceId.StartsWith(TaskCreationEvent.SourcePrefix, StringComparison.Ordinal))
                Invalid("Task creation requires an observed sessionless host action.");
            Object(payload, ["Task"]);
            var task = payload.GetProperty("Task");
            Object(task, ["id", "goal"]);
            Identifier(task, "id");
            Text(task, "goal", ContractLimits.MaxTaskBriefLength);
            return true;
        }
        if (observed.Kind == SceneKind.TaskContinued)
        {
            if (observed.Session is not null || observed.Harness != HarnessId.None || observed.At == default ||
                observed.How != Observed.Observed || !observed.SourceId.StartsWith(TaskContinuationEvent.SourcePrefix, StringComparison.Ordinal))
                Invalid("A task continuation requires an observed sessionless host action.");
            Object(payload, ["Task", "Session", "instruction"]);
            IdObject(payload.GetProperty("Task"));
            IdObject(payload.GetProperty("Session"));
            Text(payload, "instruction", ContractLimits.MaxTaskBriefLength);
            return true;
        }
        if (observed.Kind == SceneKind.InterimWordsObserved)
        {
            // An agent's words during a turn: one text block, as written, by the session's own harness (see InterimWordsEvent).
            if (observed.Session is null || observed.Harness == HarnessId.None || observed.At == default)
                Invalid("Words written during a turn need their session and observation time.");
            Object(payload, ["Interaction"]);
            var words = payload.GetProperty("Interaction");
            Interaction(words);
            PrimaryTimestamp(words, "at", observed.At);
            if (IsString(words, "author", "you")) Invalid("Words written during a turn are the agent's, never the person's.");
            if (words.GetProperty("id").GetString() != observed.SourceId)
                Invalid("Words written during a turn are recorded under their own identity.");
            return true;
        }
        if (observed.Kind is SceneKind.TaskFinished or SceneKind.SessionEndRequested or SceneKind.TaskArchiveChanged)
            return TaskLifecycle(observed);
        if (observed.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved)
            return SessionCommand(observed);
        if (observed.Kind == SceneKind.RuleRetractionChanged)
            return RuleRetraction(observed);
        if (observed.Kind == SceneKind.OverseerPermissionChanged || payload.TryGetProperty("overseerPermissionProtocol", out _))
            return OverseerPermission(observed);
        if (observed.Kind == SceneKind.FileCaptureStopped) return CaptureStop(observed);
        if (observed.Kind == SceneKind.PersonalItemOverlaid || payload.TryGetProperty("personalOverlayProtocol", out _))
            return PersonalOverlay(observed);
        if (observed.Kind == SceneKind.RuleRetentionChanged || payload.TryGetProperty("ruleRetentionProtocol", out _))
        {
            if (observed.Kind != SceneKind.RuleRetentionChanged || observed.Session is not null || observed.Harness != HarnessId.None ||
                observed.At == default || observed.How != Observed.Observed || !observed.SourceId.StartsWith(RuleRetentionEvent.SourcePrefix, StringComparison.Ordinal))
                Invalid("Rule retention requires an observed sessionless host action.");
            Object(payload, ["ruleRetentionProtocol", "Revision", "pinned"]);
            OneOf(payload, "ruleRetentionProtocol", RuleRetentionEvent.Protocol);
            IdObject(payload.GetProperty("Revision"));
            if (payload.GetProperty("pinned").ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                Invalid("Rule retention requires an explicit pinned value.");
            return true;
        }
        if (observed.Kind == SceneKind.ArtifactCommitObserved || payload.TryGetProperty("artifactCommitProtocol", out _))
            return ArtifactCommitObservation(observed);
        if (payload.TryGetProperty("handoverProtocol", out _)) return Handover(observed);
        if (payload.TryGetProperty("resetBalanceProtocol", out _)) return EnteredResetBalance(observed);
        if (payload.TryGetProperty("Hook", out var hook))
        {
            RootHookObservation(observed, hook);
            return false; // A literal callback is neither turn completion nor domain authority.
        }
        if (payload.TryGetProperty("Cli", out var cli))
        {
            CliObservation(observed, cli);
            return false; // Received CLI frames never select a domain projection or authority grammar.
        }
        if (observed.Harness == HarnessId.None)
        {
            if (payload.TryGetProperty("Native", out _) || !payload.TryGetProperty("Interaction", out var human) ||
                human.ValueKind != JsonValueKind.Object || !IsString(human, "author", "you"))
                Invalid("A no-harness observation requires recognized human composer words.");
            if (observed.Kind == SceneKind.InputAnswered &&
                (!payload.TryGetProperty("Decision", out _) || !payload.TryGetProperty("Revision", out _) ||
                 !payload.TryGetProperty("Candidate", out _) || payload.TryGetProperty("PROPOSED_BY", out _) ||
                 payload.TryGetProperty("SUPPORTED_BY", out _)))
                Invalid("A no-harness approval requires a file candidate without session/evidence assertions.");
        }
        // Native observations never select the legacy tool-delivery or composer-word grammar.
        if (payload.TryGetProperty("Native", out var native))
        {
            RequireSession(observed);
            if (observed.At == default) Invalid("A native observation requires its actual timestamp.");
            string[] kinds = observed.Kind switch
            {
                SceneKind.SessionStarted => ["session.start"],
                SceneKind.TurnStarted => ["assistant.turn_start"],
                SceneKind.TurnEnded => ["assistant.turn_end"],
                SceneKind.ToolCalled => ["tool.execution_start"],
                SceneKind.ToolReturned => ["tool.execution_complete"],
                SceneKind.HarnessObserved => ["user.message", "assistant.message", "session.idle", "session.error", "abort", "session.shutdown", "unsupported"],
                _ => []
            };
            if (kinds.Length == 0) Invalid("Native references are not defined for this scene kind.");
            NativeReference(native, kinds);
            if (observed.Kind != SceneKind.SessionStarted)
            {
                Object(payload, ["Native"]);
                return false;
            }
        }
        else if (observed.Kind == SceneKind.HarnessObserved)
            Invalid("A harness observation requires its native reference.");
        switch (observed.Kind)
        {
            case SceneKind.WorktreeObserved:
                return WorktreeObservation(observed);

            case SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded:
                return RunObservation(observed);

            case SceneKind.SettingsChanged when HasAny(payload, "Workspace", "Task", "Harness", "Decision", "Revision"):
                Object(payload, [], ["Workspace", "Task", "Harness", "Decision", "Revision"]);
                if (payload.TryGetProperty("Workspace", out var workspace))
                {
                    Object(workspace, ["id", "name"]);
                    Identifier(workspace, "id"); Text(workspace, "name", ContractLimits.MaxIdentifierLength);
                    if (workspace.GetProperty("id").GetString() != observed.Workspace)
                        Invalid("Bootstrap workspace must match the envelope.");
                }
                if (payload.TryGetProperty("Task", out var task))
                {
                    Object(task, ["id", "goal"]);
                    Identifier(task, "id"); Text(task, "goal", ContractLimits.MaxRevisionTextLength);
                }
                if (payload.TryGetProperty("Harness", out var harness))
                {
                    Object(harness, ["id", "name"]);
                    Identifier(harness, "id"); Text(harness, "name", ContractLimits.MaxIdentifierLength);
                }
                var hasDecision = payload.TryGetProperty("Decision", out var decision);
                var hasRevision = payload.TryGetProperty("Revision", out var revision);
                if (hasDecision != hasRevision) Invalid("Bootstrap decision and revision must occur together.");
                if (hasDecision)
                {
                    Decision(decision);
                    Revision(revision, requireText: true, requireState: !IsString(revision, "basis", "agent-inferred"));
                    if (IsString(revision, "basis", "user-stated")) OneOf(revision, "state", "approved");
                    PrimaryTimestamp(revision, "at", observed.At);
                }
                return true;

            case SceneKind.SessionStarted:
                RequireSession(observed);
                Object(payload, [], ["role", "Task", "Native"]);
                if (payload.TryGetProperty("role", out var role) && role.ValueKind != JsonValueKind.Null)
                    Identifier(payload, "role");
                if (payload.TryGetProperty("Task", out var sessionTask)) IdObject(sessionTask);
                return true;

            case SceneKind.SessionEnded:
                RequireSession(observed);
                Object(payload, [], ["origin", "exitCode"]);
                if (payload.TryGetProperty("origin", out _))
                {
                    OneOf(payload, "origin", "owned-delete-ack", "owned-cli-exit");
                    if (observed.At == default) Invalid("A lifecycle acknowledgement requires its observed timestamp.");
                    if (IsString(payload, "origin", "owned-cli-exit"))
                    {
                        Object(payload, ["origin", "exitCode"]);
                        Integer(payload.GetProperty("exitCode"), int.MinValue, int.MaxValue);
                    }
                    else if (payload.TryGetProperty("exitCode", out _)) Invalid("Only an owned CLI exit reports an exit code.");
                }
                else if (payload.TryGetProperty("exitCode", out _)) Invalid("An exit code requires owned CLI exit provenance.");
                return true;

            case SceneKind.ToolReturned when IsString(payload, "tool", "read_decision"):
                RequireSession(observed);
                Object(payload, ["tool", "key", "Packet", "Revision", "basis"], ["OverseerCommand"]);
                Identifier(payload, "key"); IdObject(payload.GetProperty("Packet")); IdObject(payload.GetProperty("Revision"));
                OneOf(payload, "basis", "tool returned");
                if (payload.TryGetProperty("OverseerCommand", out _))
                {
                    if (observed.Harness != HarnessId.ClaudeCode || observed.How != Observed.Observed ||
                        !observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
                        Invalid("A linked Overseer read requires an owned Claude tool receipt.");
                    _ = CanonicalActionId(payload, "OverseerCommand");
                }
                return true;

            case SceneKind.ToolReturned when IsString(payload, "tool", "recall"):
                RequireSession(observed);
                Object(payload, ["tool", "Packet", "Revision", "basis"]);
                IdObject(payload.GetProperty("Packet"));
                var recalled = payload.GetProperty("Revision");
                if (recalled.ValueKind != JsonValueKind.Array || recalled.GetArrayLength() < 1 ||
                    recalled.GetArrayLength() > ContractLimits.MaxPacketRevisions)
                    Invalid("Recall must identify a bounded, nonempty set of revisions.");
                foreach (var included in recalled.EnumerateArray()) IdObject(included);
                OneOf(payload, "basis", "hook returned");
                return true;

            case SceneKind.FileWritten:
                RequireSession(observed);
                Object(payload, ["Artifact"], ["SUPERSEDES"]);
                var artifacts = payload.GetProperty("Artifact");
                if (artifacts.ValueKind == JsonValueKind.Array)
                {
                    if (artifacts.GetArrayLength() == 0) Invalid("A file-write array cannot be empty.");
                    foreach (var artifact in artifacts.EnumerateArray()) FileArtifact(artifact);
                    if (payload.TryGetProperty("SUPERSEDES", out _) && artifacts.GetArrayLength() != 1)
                        Invalid("Supersession must identify one new artifact.");
                }
                else FileArtifact(artifacts);
                OptionalIdentifier(payload, "SUPERSEDES");
                return true;

            case SceneKind.CheckRecorded:
                Object(payload, ["Check", "Artifact"]);
                var check = payload.GetProperty("Check");
                Object(check, ["id", "passed", "at"], ["faultRow", "boundary", "rowCount", "missing", "kind", "observedDigest"]);
                Identifier(check, "id"); Boolean(check, "passed"); PrimaryTimestamp(check, "at", observed.At);
                if (HasAny(check, "kind", "observedDigest"))
                {
                    Object(check, ["id", "passed", "at", "kind", "observedDigest"]);
                    OneOf(check, "kind", Constellate.Contracts.Check.FileDigestKind);
                    Text(check, "observedDigest", 71);
                    if (observed.At == default || !IsFullSha256Digest(check.GetProperty("observedDigest").GetString()))
                        Invalid("A file check requires its observation time and a full lowercase SHA-256 digest.");
                }
                OptionalInteger(check, "faultRow", minimum: 1, maximum: int.MaxValue);
                OptionalInteger(check, "rowCount", minimum: 0);
                if (check.TryGetProperty("boundary", out _)) OneOf(check, "boundary", "before", "after");
                if (check.TryGetProperty("missing", out var missing))
                {
                    if (missing.ValueKind != JsonValueKind.Array) Invalid("Missing rows must be an array.");
                    foreach (var row in missing.EnumerateArray()) Integer(row, 1, int.MaxValue);
                }
                IdObject(payload.GetProperty("Artifact"));
                return true;

            case SceneKind.InputNeeded when payload.TryGetProperty("Revision", out _):
                RequireSession(observed);
                Object(payload, ["Decision", "Revision", "PROPOSED_BY"], ["SUPPORTED_BY"]);
                Decision(payload.GetProperty("Decision"), proposal: true);
                var proposed = payload.GetProperty("Revision");
                Revision(proposed, requireText: false, requireState: true);
                OneOf(proposed, "state", "proposed");
                if (proposed.TryGetProperty("at", out _)) PrimaryTimestamp(proposed, "at", observed.At);
                Identifier(payload, "PROPOSED_BY");
                EvidenceIds(payload);
                return true;

            case SceneKind.InputAnswered when payload.TryGetProperty("Decision", out _):
                Object(payload, ["Decision", "Revision", "Interaction"], ["Candidate", "SUPERSEDES", "PROPOSED_BY", "SUPPORTED_BY"]);
                Decision(payload.GetProperty("Decision"));
                if (payload.TryGetProperty("Candidate", out var candidate)) IdObject(candidate);
                var approved = payload.GetProperty("Revision");
                Revision(approved, requireText: true, requireState: true);
                OneOf(approved, "state", "approved"); OneOf(approved, "basis", "user-stated");
                PrimaryTimestamp(approved, "at", observed.At);
                var words = payload.GetProperty("Interaction");
                Interaction(words);
                // Approval can reference words captured by an earlier TurnEnded event.
                if (Timestamp(words, "at") > observed.At) Invalid("Approval cannot reference future composer words.");
                if (!string.Equals(approved.GetProperty("text").GetString(), words.GetProperty("text").GetString(), StringComparison.Ordinal))
                    Invalid("Approved revision text must equal the exact recorded interaction text.");
                OptionalIdentifier(payload, "SUPERSEDES"); OptionalIdentifier(payload, "PROPOSED_BY"); EvidenceIds(payload);
                return true;

            case SceneKind.InputAnswered when payload.TryGetProperty("Packet", out _):
                RequireSession(observed);
                Object(payload, ["Packet", "Revision", "basis"]);
                IdObject(payload.GetProperty("Packet")); IdObject(payload.GetProperty("Revision"));
                OneOf(payload, "basis", "sent by you");
                return true;

            case SceneKind.TurnEnded when payload.TryGetProperty("Interaction", out _):
                Object(payload, ["Interaction"]);
                Interaction(payload.GetProperty("Interaction"));
                PrimaryTimestamp(payload.GetProperty("Interaction"), "at", observed.At);
                return true;

            default:
                return false;
        }
    }

    public static void ValidateEventPage(long afterSeq, int pageSize)
    {
        if (afterSeq < 0 || pageSize < 1 || pageSize > ContractLimits.MaxEventPageSize)
            Invalid("Event page bounds are invalid.");
    }

    private static void RequireSession(SceneEvent observed)
    {
        if (observed.Session is null) Invalid("This event payload requires a session.");
    }

    private static void NativeReference(JsonElement value, string[] kinds)
    {
        string[] correlations = ["agentId", "messageId", "originatingMessageId", "clientTurnId", "nativeTurnId",
            "toolCallId", "parentToolCallId", "toolName", "mcpServerName", "mcpToolName"];
        Object(value, ["eventId", "nativeSessionId", "kind"], ["previousEventId", .. correlations]);
        GuidReference(value, "eventId");
        Identifier(value, "nativeSessionId");
        OneOf(value, "kind", kinds);
        if (value.TryGetProperty("previousEventId", out var previous) && previous.ValueKind != JsonValueKind.Null)
            GuidReference(value, "previousEventId");
        foreach (var name in correlations)
            if (value.TryGetProperty(name, out var field) && field.ValueKind != JsonValueKind.Null)
                Identifier(value, name);
    }

    private static void GuidReference(JsonElement value, string name)
    {
        Identifier(value, name);
        if (!Guid.TryParse(value.GetProperty(name).GetString(), out var id) || id == Guid.Empty)
            Invalid("A native event reference requires a nonempty GUID.");
    }

    private static void Decision(JsonElement value, bool proposal = false)
    {
        // Only a proposal may name a kind (W4); it is kept only when that proposal creates its key. Only a proposal may keep a
        // new key for its session's own task (W5): scope task names that task.
        Object(value, ["key"], proposal ? ["scope", "kind", "task"] : ["scope"]);
        Identifier(value, "key");
        if (value.TryGetProperty("scope", out _))
        {
            if (proposal) OneOf(value, "scope", DecisionScope.Workspace, DecisionScope.Task);
            else OneOf(value, "scope", DecisionScope.Workspace);
        }
        if (IsString(value, "scope", DecisionScope.Task) != value.TryGetProperty("task", out _))
            Invalid("A task item names its task, and only a task item does.");
        if (value.TryGetProperty("task", out _)) Identifier(value, "task");
        if (value.TryGetProperty("kind", out _)) OneOf(value, "kind", DecisionKind.Rule, DecisionKind.Preference, DecisionKind.Practice);
    }

    private static void Revision(JsonElement value, bool requireText, bool requireState)
    {
        Object(value, ["id"], ["text", "basis", "state", "at"]);
        Identifier(value, "id");
        if (requireText || value.TryGetProperty("text", out _))
            Text(value, "text", ContractLimits.MaxRevisionTextLength);
        if (requireText || value.TryGetProperty("basis", out _))
            OneOf(value, "basis", "user-stated", "agent-inferred", "tool-observed");
        if (requireText || value.TryGetProperty("at", out _)) Timestamp(value, "at");
        if (requireState || value.TryGetProperty("state", out _))
            OneOf(value, "state", "proposed", "approved", "superseded");
    }

    private static void Interaction(JsonElement value)
    {
        Object(value, ["id", "author", "text", "at"]);
        Identifier(value, "id"); Identifier(value, "author");
        Text(value, "text", ContractLimits.MaxRevisionTextLength); Timestamp(value, "at");
    }

    private static void FileArtifact(JsonElement value)
    {
        Object(value, ["id", "path", "digest"], ["commit"]);
        Identifier(value, "id");
        Text(value, "path", ContractLimits.MaxRevisionTextLength); Text(value, "digest", ContractLimits.MaxIdentifierLength);
        OptionalIdentifier(value, "commit");
    }

    private static void IdObject(JsonElement value)
    {
        Object(value, ["id"]);
        Identifier(value, "id");
    }

    private static bool TaskLifecycle(SceneEvent observed)
    {
        var prefix = observed.Kind switch
        {
            SceneKind.TaskFinished => TaskLifecycleEvent.FinishSourcePrefix,
            SceneKind.SessionEndRequested => TaskLifecycleEvent.EndRequestSourcePrefix,
            _ => TaskLifecycleEvent.ArchiveSourcePrefix
        };
        if (observed.Session is not null || observed.Harness != HarnessId.None || observed.At == default ||
            observed.How != Observed.Observed || !observed.SourceId.StartsWith(prefix, StringComparison.Ordinal))
            Invalid("Task lifecycle changes require an observed sessionless host action.");
        var payload = observed.Payload;
        if (observed.Kind == SceneKind.TaskArchiveChanged)
        {
            Object(payload, ["Task", "archived", "previous"]);
            IdObject(payload.GetProperty("Task"));
            if (payload.GetProperty("archived").ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                Invalid("Task archive state requires an explicit archived value.");
            var previous = payload.GetProperty("previous");
            if (previous.ValueKind != JsonValueKind.Null)
            {
                Identifier(payload, "previous");
                if (!previous.GetString()!.StartsWith(TaskLifecycleEvent.ArchiveSourcePrefix, StringComparison.Ordinal) ||
                    previous.GetString() == observed.SourceId)
                    Invalid("Task archive history must identify a previous action.");
            }
            return true;
        }
        if (observed.Kind == SceneKind.SessionEndRequested)
        {
            Object(payload, ["Task", "Session", "reason"]);
            IdObject(payload.GetProperty("Task"));
            IdObject(payload.GetProperty("Session"));
            OneOf(payload, "reason", "user-request");
            return true;
        }
        Object(payload, ["Task", "outcome", "Evidence"]);
        IdObject(payload.GetProperty("Task"));
        Text(payload, "outcome", ContractLimits.MaxTaskBriefLength);
        var evidence = payload.GetProperty("Evidence");
        if (evidence.ValueKind != JsonValueKind.Array || evidence.GetArrayLength() > ContractLimits.MaxEvidenceReferences)
            Invalid("Task evidence must be a bounded list.");
        var seen = new HashSet<(string?, string?)>();
        foreach (var item in evidence.EnumerateArray())
        {
            Object(item, ["kind", "id"]);
            OneOf(item, "kind", TaskLifecycleEvent.SessionEvidence, TaskLifecycleEvent.FileEvidence, TaskLifecycleEvent.CheckEvidence);
            Identifier(item, "id");
            if (!seen.Add((item.GetProperty("kind").GetString(), item.GetProperty("id").GetString())))
                Invalid("A task evidence reference was repeated.");
        }
        return true;
    }

    private static void EvidenceIds(JsonElement value)
    {
        if (!value.TryGetProperty("SUPPORTED_BY", out var evidence)) return;
        if (evidence.ValueKind == JsonValueKind.String) { Identifier(evidence.GetString()); return; }
        if (evidence.ValueKind != JsonValueKind.Array || evidence.GetArrayLength() > ContractLimits.MaxEvidenceReferences)
            Invalid("Evidence must contain bounded Check references.");
        foreach (var check in evidence.EnumerateArray())
        {
            if (check.ValueKind != JsonValueKind.String) Invalid("Evidence references must be identifiers.");
            Identifier(check.GetString());
        }
    }

    private static void Object(JsonElement value, string[] required, string[]? optional = null)
    {
        if (value.ValueKind != JsonValueKind.Object) Invalid("A payload member must be an object.");
        foreach (var name in required)
            if (!value.TryGetProperty(name, out _)) Invalid("A required payload member is absent.");
        foreach (var property in value.EnumerateObject())
            if (!required.Contains(property.Name, StringComparer.Ordinal) &&
                !(optional?.Contains(property.Name, StringComparer.Ordinal) ?? false))
                Invalid("An unapproved payload member is present.");
    }

    private static bool HasAny(JsonElement value, params string[] names) =>
        names.Any(name => value.TryGetProperty(name, out _));

    private static bool IsString(JsonElement value, string name, string expected) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var item) &&
        item.ValueKind == JsonValueKind.String && item.GetString() == expected;

    private static void Identifier(JsonElement value, string name) => Text(value, name, ContractLimits.MaxIdentifierLength);
    public static void Identifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > ContractLimits.MaxIdentifierLength)
            Invalid("An identifier is blank or too long.");
    }

    public static bool IsFullSha256Digest(string? digest) => digest is { Length: 71 } &&
        digest.StartsWith("sha256:", StringComparison.Ordinal) && !digest.AsSpan(7).ContainsAnyExcept("0123456789abcdef");

    private static void OptionalIdentifier(JsonElement value, string name)
    {
        if (value.TryGetProperty(name, out _)) Identifier(value, name);
    }

    private static void Text(JsonElement value, string name, int maximum)
    {
        if (!value.TryGetProperty(name, out var item) || item.ValueKind != JsonValueKind.String)
            Invalid("A text payload member is required.");
        var text = item.GetString();
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximum) Invalid("A text payload member is blank or too long.");
    }

    private static void OneOf(JsonElement value, string name, params string[] choices)
    {
        if (!value.TryGetProperty(name, out var item) || item.ValueKind != JsonValueKind.String ||
            !choices.Contains(item.GetString(), StringComparer.Ordinal))
            Invalid("A payload value is outside its defined choices.");
    }

    private static DateTimeOffset Timestamp(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var item) || item.ValueKind != JsonValueKind.String || !item.TryGetDateTimeOffset(out _))
            Invalid("A payload timestamp is required.");
        return item.GetDateTimeOffset();
    }

    private static void PrimaryTimestamp(JsonElement value, string name, DateTimeOffset at)
    {
        if (Timestamp(value, name) != at) Invalid("The primary payload timestamp must match the envelope instant.");
    }

    private static void Boolean(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var item) || item.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            Invalid("A payload boolean is required.");
    }

    private static void OptionalInteger(JsonElement value, string name, long minimum, long maximum = long.MaxValue)
    {
        if (value.TryGetProperty(name, out var item)) Integer(item, minimum, maximum);
    }

    private static void Integer(JsonElement value, long minimum, long maximum = long.MaxValue)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number) || number < minimum || number > maximum)
            Invalid("A payload integer is outside its valid range.");
    }

    private static void Invalid(string message) => throw new MindStoreException(MindStoreError.InvalidInput, message);
}
