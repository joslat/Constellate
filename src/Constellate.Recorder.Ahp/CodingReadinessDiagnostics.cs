using System.Text.Json.Serialization;

namespace Constellate.Recorder.Ahp;

[JsonConverter(typeof(JsonStringEnumConverter<CodingReadinessStage>))]
public enum CodingReadinessStage
{
    NotStarted, ClientAuthentication, SessionAuthentication, BridgeAttachment,
    InitialMetadata, OfferUpdate, FinalMetadata, Complete, DiscoveryOfferUpdate, ModelReadback
}

[JsonConverter(typeof(JsonStringEnumConverter<CodingReadinessOutcome>))]
public enum CodingReadinessOutcome { NotStarted, InProgress, Failed, Cancelled, Succeeded }

/// <summary>Fixed scalar metadata checks. No observed name, alias, path, token or exception is exposed.</summary>
public sealed record CodingMetadataDiagnostics(bool Reported, int? Count, int MindIdentities, int SourceIdentities,
    int KnownRows, bool SixUniqueValidKnownModelNames, bool ExactApprovedSet)
{
    internal static CodingMetadataDiagnostics NotReported { get; } = new(false, null, 0, 0, 0, false, false);
}

/// <summary>Historical preparation and owned-cleanup facts, readable after disposal. Never supplies capability.</summary>
public sealed record CodingReadinessDiagnostics(CodingReadinessStage Stage, CodingReadinessOutcome Outcome,
    CodingMetadataDiagnostics InitialMetadata, CodingMetadataDiagnostics FinalMetadata,
    CopilotEmptySessionStatus Lifetime, CopilotMindBridgeStatus Bridge);
