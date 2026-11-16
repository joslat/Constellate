using System.Text.Json.Serialization;

namespace Constellate.Recorder.Ahp;

[JsonConverter(typeof(JsonStringEnumConverter<CopilotObservationCheck>))]
public enum CopilotObservationCheck { NotReported, Matches, Mismatch }

/// <summary>
/// Fixed checks only; no observed identity, path, provider string or event content.
/// SdkMappedLocal evaluates the SDK's mapped flag, not original wire-field presence.
/// </summary>
public sealed record CopilotEmptyObservationDiagnostics(int TotalEvents, int StartEvents, int OtherEvents,
    bool ExactStartOnly, CopilotObservationCheck MetadataSessionId, CopilotObservationCheck MetadataWorkspace,
    CopilotObservationCheck MetadataGitRoot, CopilotObservationCheck SdkMappedLocal,
    CopilotObservationCheck StartSessionId, CopilotObservationCheck StartWorkspace,
    CopilotObservationCheck StartGitRoot, CopilotObservationCheck Producer, bool? AlreadyInUse,
    bool ModelProviderReported, bool StrictBindingAccepted)
{
    internal static CopilotEmptyObservationDiagnostics Evaluate(EmptyCopilotFacts facts, string sessionId, string workspace)
    {
        var metadataSession = Text(facts.MetadataSessionId, sessionId);
        var metadataWorkspace = PathCheck(facts.MetadataWorkspace, workspace);
        var metadataGitRoot = PathCheck(facts.MetadataGitRoot, workspace);
        var local = facts.Remote is null ? CopilotObservationCheck.NotReported
            : facts.Remote == false ? CopilotObservationCheck.Matches : CopilotObservationCheck.Mismatch;
        var startSession = Text(facts.StartSessionId, sessionId);
        var startWorkspace = PathCheck(facts.StartWorkspace, workspace);
        var startGitRoot = PathCheck(facts.StartGitRoot, workspace);
        var producer = Text(facts.Producer, "copilot-agent");
        var required = new[] { metadataSession, metadataWorkspace, metadataGitRoot, local,
            startSession, startWorkspace, startGitRoot, producer };
        return new(facts.TotalEvents, facts.StartEvents, facts.TotalEvents - facts.StartEvents, facts.Empty,
            metadataSession, metadataWorkspace, metadataGitRoot, local, startSession, startWorkspace,
            startGitRoot, producer, facts.AlreadyInUse, !string.IsNullOrWhiteSpace(facts.ModelProvider),
            facts.Empty && facts.AlreadyInUse != true && required.All(check => check == CopilotObservationCheck.Matches));
    }

    private static CopilotObservationCheck Text(string? actual, string expected) => string.IsNullOrEmpty(actual)
        ? CopilotObservationCheck.NotReported : actual == expected ? CopilotObservationCheck.Matches : CopilotObservationCheck.Mismatch;

    private static CopilotObservationCheck PathCheck(string? actual, string expected)
    {
        if (string.IsNullOrEmpty(actual)) return CopilotObservationCheck.NotReported;
        if (!Path.IsPathFullyQualified(actual)) return CopilotObservationCheck.Mismatch;
        try
        {
            return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(actual)), expected,
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
                ? CopilotObservationCheck.Matches : CopilotObservationCheck.Mismatch;
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or IOException)
        { return CopilotObservationCheck.Mismatch; }
    }
}
