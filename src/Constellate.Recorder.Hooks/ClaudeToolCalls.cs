namespace Constellate.Recorder.Hooks;

/// <summary>
/// The identities a recorded tool call shares with the file observation the same call produced. A reader that holds a
/// call's run, its native session and its call id can find that call's file observation, and nothing else.
/// </summary>
public static class ClaudeToolCalls
{
    /// <summary>A recorded frame larger than this is not admitted by the ledger contract, so its tool calls are not recorded.</summary>
    internal const int MaxRecordedFrameBytes = 262144;

    /// <summary>The identity of the file observation of an owned session's Write or Edit call.</summary>
    public static string OwnedFileIdentity(string run, string nativeSession, string toolCall) =>
        CliEventRecorder.Hash(run + "\0" + nativeSession + "\0" + toolCall);

    /// <summary>The identity of the file observation of a fixed-workflow Write call.</summary>
    public static string FixedFileIdentity(string run, string toolCall) => CliEventRecorder.Hash(run + "\0" + toolCall);

    /// <summary>The source of a recorded file observation with this identity.</summary>
    public static string FileObservationSource(string identity) => "cli:file:" + identity;
}
