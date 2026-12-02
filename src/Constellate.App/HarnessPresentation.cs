using Avalonia.Media;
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

    // Identity hue follows first observed appearance; monograms carry the harness identity independently.
    internal static IBrush Brush(HarnessId harness, ReplayScene scene)
    {
        // ReplayScene inserts observed starts in canonical sequence order; late native time must not reshuffle identity.
        var order = scene.Sessions.Values
            .Select(session => session.Harness).Distinct().ToArray();
        return Array.IndexOf(order, harness) switch
        {
            0 => Night.Copilot,
            1 => new SolidColorBrush(Color.Parse("#d95926")),
            2 => new SolidColorBrush(Color.Parse("#199e70")),
            _ => Night.Muted
        };
    }
}
