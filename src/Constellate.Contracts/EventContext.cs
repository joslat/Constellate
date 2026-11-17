namespace Constellate.Contracts;

/// <summary>Trusted in-process registration/policy; never deserialized from an event or protocol body.</summary>
public sealed record EventContext(
    string Workspace, string? Session, HarnessId Harness, string SourceOwner,
    Observed NormalizedHow, EventCapabilities Capabilities)
{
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
    }

    /// <summary>Structural recognition grants no authority. Unsupported kinds remain raw-only.</summary>
    public bool CanProject(SceneEvent observed)
    {
        if (!SceneEventValidation.ValidatePayload(observed)) return false;
        if (observed.Harness == HarnessId.None && !Capabilities.HasFlag(EventCapabilities.HostIdentity)) return false;
        var required = observed.Kind switch
        {
            SceneKind.SettingsChanged => EventCapabilities.Bootstrap,
            SceneKind.SessionStarted or SceneKind.SessionEnded => EventCapabilities.Lifecycle,
            SceneKind.FileWritten => EventCapabilities.Files,
            SceneKind.CheckRecorded => EventCapabilities.Checks,
            SceneKind.InputNeeded => EventCapabilities.Proposals,
            SceneKind.TurnEnded => EventCapabilities.Words,
            SceneKind.ToolReturned when Is(observed, "tool", "read_decision") => EventCapabilities.ToolDelivery,
            SceneKind.ToolReturned when Is(observed, "tool", "recall") => EventCapabilities.HookDelivery,
            SceneKind.InputAnswered when observed.Payload.TryGetProperty("Interaction", out _) => EventCapabilities.Approval,
            SceneKind.InputAnswered when observed.Payload.TryGetProperty("Packet", out _) => EventCapabilities.ComposerDelivery,
            _ => EventCapabilities.None
        };
        return required != EventCapabilities.None && Capabilities.HasFlag(required);
    }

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
    All = (1 << 12) - 1
}
