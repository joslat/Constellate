namespace Constellate.Recorder.Hooks;

/// <summary>Trusted parent opt-in; hooks receive no Host writer authority.</summary>
public sealed class ClaudeHandoffRootHookObservationOptions(string hooksAssembly, ClaudeEventSink observeHook)
{
    internal string HooksAssembly { get; } = hooksAssembly;
    internal ClaudeEventSink ObserveHook { get; } = observeHook;
    public override string ToString() => "One trusted root-hook observation request";
}
