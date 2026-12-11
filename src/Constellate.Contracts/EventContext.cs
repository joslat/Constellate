namespace Constellate.Contracts;

/// <summary>Trusted in-process registration/policy; never deserialized from an event or protocol body.</summary>
public sealed record EventContext(
    string Workspace, string? Session, HarnessId Harness, string SourceOwner,
    Observed NormalizedHow, EventCapabilities Capabilities)
{
    /// <summary>Trusted host binding for one observed root-session group; never event input.</summary>
    public RunEventBinding? Run { get; init; }

    /// <summary>Trusted local checkout observation, never supplied by recorder/model JSON.</summary>
    public WorktreeEventBinding? Worktree { get; init; }

    /// <summary>Trusted exact Git membership proof; never supplied by event or context JSON.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public ArtifactCommitEventBinding? ArtifactCommit { get; init; }

    public void ValidateScope(SceneEvent observed)
    {
        SceneEventValidation.Identifier(SourceOwner);
        if (Workspace != observed.Workspace || Session != observed.Session || Harness != observed.Harness)
            throw new MindStoreException(MindStoreError.Forbidden, "Event does not match its registered scope.");
        if (!Enum.IsDefined(NormalizedHow) || (Capabilities & ~EventCapabilities.All) != 0)
            throw new MindStoreException(MindStoreError.InvalidInput, "Unknown event authority.");
        if (Capabilities.HasFlag(EventCapabilities.ComposerWords) && !Capabilities.HasFlag(EventCapabilities.Words))
            throw new MindStoreException(MindStoreError.InvalidInput, "Composer words provenance requires words capture authority.");
        if (Harness == HarnessId.None && !Capabilities.HasFlag(EventCapabilities.HostIdentity))
            throw new MindStoreException(MindStoreError.Forbidden, "No-harness observations require trusted host identity.");
        if (observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal)
            && !Capabilities.HasFlag(EventCapabilities.HostIdentity))
            throw new MindStoreException(MindStoreError.Forbidden, "Host event identities are reserved.");
        if (Run is not null)
        {
            SceneEventValidation.Identifier(Run.RunId);
            if (Run.MemberSession is not null) SceneEventValidation.Identifier(Run.MemberSession);
            if (!MatchesRun(observed))
                throw new MindStoreException(MindStoreError.Forbidden, "Event does not match its trusted run binding.");
        }
        if (Worktree is not null && !MatchesWorktree(observed))
            throw new MindStoreException(MindStoreError.Forbidden, "Event does not match its trusted checkout binding.");
        if (ArtifactCommit is not null && !MatchesArtifactCommit(observed))
            throw new MindStoreException(MindStoreError.Forbidden, "Event does not match its trusted artifact commit binding.");
    }

    /// <summary>Structural recognition grants no authority. Unsupported kinds remain raw-only.</summary>
    public bool CanProject(SceneEvent observed)
    {
        if (!SceneEventValidation.ValidatePayload(observed)) return false;
        if (observed.Harness == HarnessId.None && !Capabilities.HasFlag(EventCapabilities.HostIdentity)) return false;
        // A session's own instruction on an existing task is the same human request as a new task's brief, under the same authority.
        if (observed.Kind is SceneKind.TaskCreated or SceneKind.TaskContinued)
            return NormalizedHow == Observed.Observed && SourceOwner == TaskCreationEvent.Owner &&
                Capabilities.HasFlag(EventCapabilities.TaskCreation | EventCapabilities.HostIdentity);
        if (observed.Kind is SceneKind.TaskFinished or SceneKind.SessionEndRequested or SceneKind.TaskArchiveChanged)
            return NormalizedHow == Observed.Observed && SourceOwner == TaskCreationEvent.Owner &&
                Capabilities.HasFlag(EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity);
        if (observed.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved)
            return NormalizedHow == Observed.Observed && SourceOwner == SessionCommandEvent.Owner &&
                Workspace == observed.Workspace && Session == observed.Session && Harness == observed.Harness &&
                Capabilities.HasFlag(EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity);
        if (observed.Kind == SceneKind.RuleRetentionChanged)
            return NormalizedHow == Observed.Observed && SourceOwner == RuleRetentionEvent.Owner &&
                Capabilities.HasFlag(EventCapabilities.RuleRetention | EventCapabilities.HostIdentity);
        if (observed.Kind == SceneKind.OverseerPermissionChanged)
            return NormalizedHow == Observed.Observed && SourceOwner == OverseerPermissionEvent.Owner &&
                Capabilities.HasFlag(EventCapabilities.OverseerPermission | EventCapabilities.HostIdentity);
        if (observed.Kind == SceneKind.PersonalItemOverlaid)
            return NormalizedHow == Observed.Observed && SourceOwner == PersonalOverlayEvent.Owner &&
                Capabilities.HasFlag(EventCapabilities.PersonalOverlay | EventCapabilities.HostIdentity);
        if (observed.Kind == SceneKind.RuleRetractionChanged)
            return NormalizedHow == Observed.Observed && SourceOwner == RuleRetractionEvent.Owner &&
                Workspace == observed.Workspace && Session == observed.Session && Harness == observed.Harness &&
                Capabilities.HasFlag(EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity);
        if (observed.Kind == SceneKind.ArtifactCommitObserved)
            return NormalizedHow == Observed.Observed && SourceOwner == "constellate-git" &&
                observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal) &&
                Capabilities.HasFlag(EventCapabilities.ArtifactCommits | EventCapabilities.HostIdentity) && MatchesArtifactCommit(observed);
        if (observed.Payload.TryGetProperty("handoverProtocol", out _))
            return NormalizedHow == Observed.Observed && SourceOwner == "constellate-handover" &&
                observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal) &&
                Capabilities.HasFlag(EventCapabilities.Handovers | EventCapabilities.HostIdentity);
        if (observed.Payload.TryGetProperty("resetBalanceProtocol", out _))
            return NormalizedHow == Observed.Observed && SourceOwner == "constellate-reset-balances" &&
                observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal) &&
                Capabilities.HasFlag(EventCapabilities.EnteredResetBalances | EventCapabilities.HostIdentity);
        var required = observed.Kind switch
        {
            SceneKind.SettingsChanged => EventCapabilities.Bootstrap,
            SceneKind.SessionStarted or SceneKind.SessionEnded => EventCapabilities.Lifecycle,
            SceneKind.WorktreeObserved when NormalizedHow == Observed.Observed && MatchesWorktree(observed)
                => EventCapabilities.Worktrees,
            SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded
                when NormalizedHow == Observed.Observed && MatchesRun(observed) => EventCapabilities.Runs,
            SceneKind.FileWritten or SceneKind.FileCaptureStopped => EventCapabilities.Files,
            SceneKind.CheckRecorded => EventCapabilities.Checks,
            SceneKind.InputNeeded => EventCapabilities.Proposals,
            SceneKind.TurnEnded or SceneKind.InterimWordsObserved => EventCapabilities.Words,
            SceneKind.ToolReturned when Is(observed, "tool", "read_decision") => EventCapabilities.ToolDelivery,
            SceneKind.ToolReturned when Is(observed, "tool", "recall") => EventCapabilities.HookDelivery,
            SceneKind.InputAnswered when observed.Payload.TryGetProperty("Interaction", out _) => EventCapabilities.Approval,
            SceneKind.InputAnswered when observed.Payload.TryGetProperty("Packet", out _) => EventCapabilities.ComposerDelivery,
            _ => EventCapabilities.None
        };
        return required != EventCapabilities.None && Capabilities.HasFlag(required);
    }

    private bool MatchesRun(SceneEvent observed)
    {
        if (Run is null || Session is null || observed.Session != Session || observed.Workspace != Workspace ||
            !Is(observed, "runProtocol", "observed-subagents-v1") ||
            observed.Harness != Harness || observed.Kind is not (SceneKind.RunStarted or SceneKind.RunMemberStarted or
                SceneKind.RunMemberEnded or SceneKind.RunEnded) ||
            !observed.Payload.TryGetProperty("Run", out var run) || run.ValueKind != System.Text.Json.JsonValueKind.Object ||
            !run.TryGetProperty("id", out var id) || id.ValueKind != System.Text.Json.JsonValueKind.String ||
            id.GetString() != Run.RunId || Run.RunId == Session) return false;
        if (observed.Kind is not (SceneKind.RunMemberStarted or SceneKind.RunMemberEnded))
            return Run.MemberSession is null;
        return Run.MemberSession is not null && Run.MemberSession != Session && Run.MemberSession != Run.RunId &&
            observed.Payload.TryGetProperty("Member", out var member) && member.ValueKind == System.Text.Json.JsonValueKind.Object &&
            member.TryGetProperty("id", out var child) && child.ValueKind == System.Text.Json.JsonValueKind.String &&
            child.GetString() == Run.MemberSession;
    }

    private bool MatchesWorktree(SceneEvent observed) => Worktree is not null && Session is not null &&
        observed.Kind == SceneKind.WorktreeObserved && observed.Session == Session && observed.Workspace == Workspace &&
        observed.Harness == Harness && observed.At.EqualsExact(Worktree.ObservedAt) && Is(observed, "worktreeProtocol", "worktree-v1") &&
        observed.Payload.TryGetProperty("Worktree", out var checkout) && checkout.ValueKind == System.Text.Json.JsonValueKind.Object &&
        Matches(checkout, "id", Worktree.Id) && Matches(checkout, "repository", Worktree.Repository) &&
        Matches(checkout, "folder", Worktree.Folder) && Matches(checkout, "branch", Worktree.Branch);

    private bool MatchesArtifactCommit(SceneEvent observed) => ArtifactCommit is not null && Session is not null &&
        observed.Kind == SceneKind.ArtifactCommitObserved && observed.Workspace == Workspace && observed.Session == Session &&
        observed.Harness == Harness && observed.At != default && observed.At.EqualsExact(ArtifactCommit.ObservedAt) &&
        Is(observed, "artifactCommitProtocol", "artifact-commit-v1") &&
        observed.Payload.TryGetProperty("Artifact", out var artifact) && artifact.ValueKind == System.Text.Json.JsonValueKind.Object &&
        Matches(artifact, "id", ArtifactCommit.Artifact) && Matches(artifact, "path", ArtifactCommit.Path) && Matches(artifact, "digest", ArtifactCommit.Digest) &&
        observed.Payload.TryGetProperty("Git", out var git) && git.ValueKind == System.Text.Json.JsonValueKind.Object &&
        Matches(git, "repository", ArtifactCommit.Repository) && Matches(git, "commit", ArtifactCommit.Commit) && Matches(git, "blob", ArtifactCommit.Blob) &&
        git.TryGetProperty("byteLength", out var length) && length.ValueKind == System.Text.Json.JsonValueKind.Number &&
        length.TryGetInt64(out var bytes) && bytes == ArtifactCommit.ByteLength;
    private static bool Matches(System.Text.Json.JsonElement value, string name, string? expected) =>
        value.TryGetProperty(name, out var property) && (expected is null
            ? property.ValueKind == System.Text.Json.JsonValueKind.Null
            : property.ValueKind == System.Text.Json.JsonValueKind.String && property.GetString() == expected);

    private static bool Is(SceneEvent observed, string key, string value) =>
        observed.Payload.TryGetProperty(key, out var property)
        && property.ValueKind == System.Text.Json.JsonValueKind.String && property.GetString() == value;
}

[Flags]
public enum EventCapabilities
{
    None = 0,
    Lifecycle = 1 << 0,
    Files = 1 << 1,
    Checks = 1 << 2,
    Proposals = 1 << 3,
    Words = 1 << 4,
    ComposerWords = 1 << 5,
    ToolDelivery = 1 << 6,
    HookDelivery = 1 << 7,
    ComposerDelivery = 1 << 8,
    Approval = 1 << 9,
    Bootstrap = 1 << 10,
    HostIdentity = 1 << 11,
    Runs = 1 << 12,
    Worktrees = 1 << 13,
    EnteredResetBalances = 1 << 14,
    Handovers = 1 << 15,
    ArtifactCommits = 1 << 16,
    RuleRetention = 1 << 17,
    TaskCreation = 1 << 18,
    TaskLifecycle = 1 << 19,
    RuleRetraction = 1 << 20,
    PersonalOverlay = 1 << 21,
    /// <summary>The owner's standing permission for the Overseer, recorded by the host after an act in the window (7 December).</summary>
    OverseerPermission = 1 << 22,
    All = (1 << 23) - 1
}

/// <summary>Host-derived identities, never native hook JSON or model-selected authority.</summary>
public sealed record RunEventBinding(string RunId, string? MemberSession = null);

/// <summary>Opaque machine-local identities and observed display labels; no absolute paths or authority on the wire.</summary>
public sealed record WorktreeEventBinding(string Id, string Repository, string Folder, string? Branch, DateTimeOffset ObservedAt);

/// <summary>Host-derived Git proof for one existing artifact version at one local observation time.</summary>
public sealed record ArtifactCommitEventBinding(string Artifact, string Path, string Digest, string Repository,
    string Commit, string Blob, long ByteLength, DateTimeOffset ObservedAt);
