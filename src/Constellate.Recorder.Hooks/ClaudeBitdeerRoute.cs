using System.Diagnostics;

namespace Constellate.Recorder.Hooks;

/// <summary>Explicit trusted Bitdeer selection for one Claude child; never persisted or inherited.</summary>
public sealed class ClaudeBitdeerRoute
{
    private const string ModelPrefix = "zai-org/GLM-";
    private readonly string model;
    private readonly string credential;

    public ClaudeBitdeerRoute(string model, string credential)
    {
        if (model is null || model.Length is < 13 or > 128 || !model.StartsWith(ModelPrefix, StringComparison.Ordinal) ||
            model.AsSpan(ModelPrefix.Length).ContainsAnyExcept("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._-"))
            throw Invalid();
        if (credential is null || credential.Length is < 16 or > 8192 || credential.Any(char.IsWhiteSpace) || credential.Any(char.IsControl))
            throw Invalid();
        this.model = model; this.credential = credential;
    }

    internal void Apply(ProcessStartInfo start)
    {
        start.Environment["ANTHROPIC_BASE_URL"] = "https://api-inference.bitdeer.ai";
        start.Environment["ANTHROPIC_AUTH_TOKEN"] = credential;
        foreach (var name in new[] { "ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL", "ANTHROPIC_DEFAULT_HAIKU_MODEL" })
            start.Environment[name] = model;
    }

    private static InvalidDataException Invalid() => new("claude_bitdeer_route_invalid");
    public override string ToString() => "One explicit private Claude Bitdeer route";
}
