namespace Constellate.Recorder.Hooks;

/// <summary>
/// Trusted-parent opt-in for independently captured Write/Edit versions.
/// The callback stays in the original parent; hook processes receive no ledger authority.
/// </summary>
public sealed class ClaudeHandoffFileObservationOptions(string hooksAssembly, ClaudeEventSink observeFile)
{
    internal string HooksAssembly { get; } = hooksAssembly;
    internal ClaudeEventSink ObserveFile { get; } = observeFile;
    internal Func<string, CancellationToken, Task<FileStream>>? AcquirePublicationLock { get; init; }
    internal Func<string, CancellationToken, Task<byte[]>>? ReadSemanticsSnapshot { get; init; }
    public override string ToString() => "One trusted owned file-observation request";
}
