using Constellate.Contracts;

namespace Constellate.Recorder.Ahp;

public enum CodingRole { Importer, Control, Proposer, Fixer }
public enum CodingSourceFile { ImportBatch, SummaryExport }
public enum CodingModelRoute { Default, Gpt6Luna }

public sealed record CodingContextStatus(bool BindingVerified, bool AuthenticationVerified, bool OfferVerified, bool Prepared)
{
    public bool InferenceEnabled { get; init; }
}

/// <summary>An actual application write; the sink records this exact event through the Mind host.</summary>
public sealed class CodingFileObservation
{
    public SceneEvent Event { get; }
    public string SnapshotPath { get; }
    public string Digest { get; }
    public string ArtifactId { get; }
    internal CodingFileObservation(SceneEvent observed, string snapshotPath, string digest, string artifactId)
    { Event = observed; SnapshotPath = snapshotPath; Digest = digest; ArtifactId = artifactId; }
    public override string ToString() => "One private observed coding artifact version";
}

public delegate Task<RecordedEvent> CodingArtifactSink(CodingFileObservation observation, CancellationToken ct);
public sealed record CodingSourceResult(string ArtifactId, string Digest);

public sealed record CodingRunLimits
{
    /// <summary>Trusted fixed session configuration. Catalogue eligibility is not inference entitlement.</summary>
    public CodingModelRoute ModelRoute { get; init; }
    public CopilotEmptySessionLimits Sessions { get; init; } = new();
    public int EventQueueCapacity { get; init; } = 256;
    public TimeSpan ExecutionTimeout { get; init; } = TimeSpan.FromMinutes(2);
    public TimeSpan ExecutionDrainTimeout { get; init; } = TimeSpan.FromSeconds(8);
    internal void Validate()
    {
        _ = ModelIdentifier(ModelRoute);
        Sessions.Validate();
        if (EventQueueCapacity is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(EventQueueCapacity));
        foreach (var timeout in new[] { ExecutionTimeout, ExecutionDrainTimeout })
            if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromMinutes(10)) throw new ArgumentOutOfRangeException(nameof(timeout));
    }
    internal static string? ModelIdentifier(CodingModelRoute route) => route switch
    {
        CodingModelRoute.Default => null,
        CodingModelRoute.Gpt6Luna => "gpt-6-luna",
        _ => throw new ArgumentOutOfRangeException(nameof(ModelRoute))
    };
}
