using System.Security.Cryptography;
using System.Text;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>Configuration supplied by the application, never by protocol arguments.</summary>
public sealed class SourceRegistration
{
    public string Owner { get; }
    public string? Session { get; }
    public HarnessId Harness { get; }
    public EventCapabilities Capabilities { get; }
    public bool CanUseTools { get; }
    internal string? OwnedTask { get; init; }
    internal string? ToolDecisionKey { get; private init; }
    internal bool RuleReadOnly { get; init; }
    /// <summary>A session started from the app's form that does not only review rules may also propose and read evidence (W4).</summary>
    internal bool CanPropose { get; init; }
    /// <summary>Trusted opt-in observer configuration, never supplied by hook/model JSON.</summary>
    public ClaudeSubagentObserverBinding? SubagentObserver { get; init; }
    public WorktreeObservationBinding? WorktreeObserver { get; init; }
    public ClaudeRootStopBinding? ClaudeRootStop { get; init; }
    internal byte[] TokenHash { get; }

    public SourceRegistration(string token, string owner, string? session, HarnessId harness,
        EventCapabilities capabilities = EventCapabilities.None, bool canUseTools = false)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length < 16)
            throw new ArgumentException("A source bearer secret must contain at least 16 characters.", nameof(token));
        SceneEventValidation.Identifier(owner);
        if (session is not null) SceneEventValidation.Identifier(session);
        if (!Enum.IsDefined(harness) || harness == HarnessId.None)
            throw new ArgumentException("A public source requires a reported harness.", nameof(harness));
        const EventCapabilities external = EventCapabilities.Lifecycle | EventCapabilities.Files |
            EventCapabilities.Checks | EventCapabilities.Words;
        if ((capabilities & ~external) != 0)
            throw new ArgumentException("Public source registrations cannot grant internal authority.", nameof(capabilities));
        if (canUseTools && session is null)
            throw new ArgumentException("Tool callers require a registered session.", nameof(session));
        Owner = owner; Session = session; Harness = harness; Capabilities = capabilities; CanUseTools = canUseTools;
        TokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }

    /// <summary>A trusted task role that can discover and read one decision.</summary>
    public static SourceRegistration ForTaskDecision(string token, string owner, string session, HarnessId harness,
        string taskId, string decisionKey)
    {
        SceneEventValidation.Identifier(taskId);
        SceneEventValidation.Identifier(decisionKey);
        return new(token, owner, session, harness, canUseTools: true) { OwnedTask = taskId, ToolDecisionKey = decisionKey };
    }
}

public sealed record MindHostOptions(string Workspace, IReadOnlyList<SourceRegistration> Sources, int Port = 0)
{
    /// <summary>Trusted owner selection for the in-process composer, never a model/protocol argument.</summary>
    public HarnessId ComposerHarness { get; init; } = HarnessId.Copilot;
    /// <summary>Trusted existing owner's ordinary Git home; this does not attest the injected store's OS lease/path.</summary>
    public string? WorktreeHome { get; init; }
    public HandoffConfiguration? Handoff { get; init; }
    /// <summary>Opt-in in-process memory. The trusted owner supplies the driver of this bound ledger.</summary>
    public HostMemoryOptions? Memory { get; init; }

    internal void Validate()
    {
        SceneEventValidation.Identifier(Workspace);
        if (!Enum.IsDefined(ComposerHarness)) throw new ArgumentOutOfRangeException(nameof(ComposerHarness));
        if (Port is < 0 or > 65535) throw new ArgumentOutOfRangeException(nameof(Port));
        if (Sources.Count == 0 || Sources.Select(s => s.Owner).Distinct(StringComparer.Ordinal).Count() != Sources.Count)
            throw new ArgumentException("Source owners must be nonempty and unique.", nameof(Sources));
        if (Sources.Any(source => source.SubagentObserver is not null &&
            (source.Harness != HarnessId.ClaudeCode || source.Session is null || source.CanUseTools || source.Capabilities != EventCapabilities.None)))
            throw new ArgumentException("A subagent observer requires its own Claude root binding without tools or external event capabilities.", nameof(Sources));
        if (Sources.Any(source => source.WorktreeObserver is not null && (source.Session is null || WorktreeHome is null)))
            throw new ArgumentException("Checkout observations require an existing owner home and root session.", nameof(Sources));
        if (Sources.Any(source => source.ClaudeRootStop is not null && (source.WorktreeObserver is null || source.Harness != HarnessId.ClaudeCode ||
            source.CanUseTools || source.Capabilities != EventCapabilities.None)))
            throw new ArgumentException("Root Stop requires a separate Claude observer credential and trusted checkout.", nameof(Sources));
        if (Sources.Select(s => Convert.ToHexString(s.TokenHash)).Distinct(StringComparer.Ordinal).Count() != Sources.Count)
            throw new ArgumentException("Every source requires a distinct bearer secret.", nameof(Sources));
        if (Sources.Where(s => s.Session is not null).GroupBy(s => s.Session!, StringComparer.Ordinal)
            .Any(group => group.Select(s => s.Harness).Distinct().Skip(1).Any()))
            throw new ArgumentException("A registered session must bind one harness.", nameof(Sources));
        Handoff?.Validate(Sources);
    }
}
