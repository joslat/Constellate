using Avalonia.Media;
using Avalonia.Media.Immutable;
using Constellate.Contracts;

namespace Constellate.App;

internal static class HarnessPresentation
{
    internal static string Monogram(HarnessId harness) => harness switch
    { HarnessId.Copilot => "CP", HarnessId.ClaudeCode => "CC", HarnessId.Codex => "CX", _ => "?" };
    internal static string Name(HarnessId harness) => harness switch
    { HarnessId.Copilot => "GitHub Copilot", HarnessId.ClaudeCode => "Claude Code", HarnessId.Codex => "Codex", _ => "Harness not reported" };

    internal static bool IncludesSession(ReplayScene scene, HarnessId? filter, string? id) =>
        filter is null || id is not null && scene.Sessions.GetValueOrDefault(id)?.Harness == filter;

    internal static bool IncludesCheck(ReplayScene scene, HarnessId? filter, CheckNode check) =>
        IncludesSession(scene, filter, scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session);

    private static readonly IBrush ClaudeCodeHue = new ImmutableSolidColorBrush(Color.Parse("#d95926"));
    private static readonly IBrush CodexHue = new ImmutableSolidColorBrush(Color.Parse("#199e70"));

    /// <summary>The one harness-to-colour table: the header marks, the canvases, the timeline and the allowance chip
    /// all use it, so a harness has one hue in every view. Amber is not a harness hue; it marks work under a replaced rule.
    /// The monogram carries the harness identity independently of the hue.</summary>
    internal static IBrush Brush(HarnessId harness) => harness switch
    {
        HarnessId.Copilot => Night.Copilot,
        HarnessId.ClaudeCode => ClaudeCodeHue,
        HarnessId.Codex => CodexHue,
        _ => Night.Muted
    };
}
