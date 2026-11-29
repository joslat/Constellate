using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>Trusted one-task/one-recipient configuration, never an agent argument.</summary>
public sealed class HandoffConfiguration(string checkout, string taskId, string goal, string recipientOwner,
    IReadOnlyList<string> sourceSessions, Func<string, bool> sourceIsQuiescent)
{
    /// <summary>Trusted owner opt-in only; recipient registrations remain least-authority.</summary>
    public bool AllowFileObservations { get; init; }
    public bool AllowGitObservations { get; init; }
    /// <summary>Trusted owning-workspace cancellation for the Git observer only; receipt and drain APIs stay usable.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public CancellationToken GitObservationCancellation { get; init; }
    private const int MaxAllowedGitObservations = 1024;
    /// <summary>Finite retained observations for this owned action, including uncertain first intents. The trusted owner may lower this limit.</summary>
    public int MaxGitObservations { get; init; } = MaxAllowedGitObservations;
    public bool AllowToolObservations { get; init; }
    public bool AllowRootHookObservations { get; init; }
    public string Checkout { get; } = checkout;
    public string TaskId { get; } = taskId;
    public string Goal { get; } = goal;
    public string RecipientOwner { get; } = recipientOwner;
    public IReadOnlyList<string> SourceSessions { get; } = Array.AsReadOnly(sourceSessions.ToArray());
    internal Func<string, bool> SourceIsQuiescent { get; } = sourceIsQuiescent;
    public override string ToString() => "One configured hand-over recipient";

    internal void Validate(IReadOnlyList<SourceRegistration> sources)
    {
        SceneEventValidation.Identifier(TaskId); SceneEventValidation.Identifier(RecipientOwner);
        if (MaxGitObservations is < 1 or > MaxAllowedGitObservations)
            throw new ArgumentException("The owned Git observation limit must be between 1 and 1024.");
        if (AllowGitObservations && !AllowFileObservations)
            throw new ArgumentException("Git observations require confirmed owned file observations.");
        if (!Path.IsPathFullyQualified(Checkout) || string.IsNullOrWhiteSpace(Goal) || Goal.Length > ContractLimits.MaxRevisionTextLength ||
            SourceSessions.Count == 0 || SourceSessions.Distinct(StringComparer.Ordinal).Count() != SourceSessions.Count || SourceIsQuiescent is null)
            throw new ArgumentException("A trusted checkout, task goal and owned source set are required.");
        var recipient = sources.SingleOrDefault(source => source.Owner == RecipientOwner);
        if (recipient is not { Session: not null, Harness: HarnessId.ClaudeCode, CanUseTools: true, Capabilities: EventCapabilities.None } ||
            recipient.SubagentObserver is not null || recipient.WorktreeObserver is not null || recipient.ClaudeRootStop is not null)
            throw new ArgumentException("A fresh least-authority Claude recipient registration is required.");
        if (sources.Any(source => !ReferenceEquals(source, recipient) && source.Session == recipient.Session))
            throw new ArgumentException("The hand-over recipient requires its own exclusive session registration.");
        foreach (var id in SourceSessions)
        {
            SceneEventValidation.Identifier(id);
            if (!sources.Any(source => source.Session == id && source.CanUseTools && source.Harness != recipient.Harness))
                throw new ArgumentException("Every hand-over source must be owned in another harness.");
        }
    }
}
