using System.Text.Json.Serialization;

namespace Constellate.Contracts;

/// <summary>Private producer metadata only. Ownership requires the original launch and exact platform-stamped process handle.</summary>
public sealed record CliBridgeIdentity(
    [property: JsonRequired] string Run,
    [property: JsonRequired] int Pid,
    [property: JsonRequired] string CreationStamp)
{
    public override string ToString() => "One private CLI bridge identity";
}

/// <summary>A positive disposal acknowledgement is separate from physical exit, exit code and an owner stop request.</summary>
public sealed record CliBridgeCompletion(
    [property: JsonRequired] CliBridgeIdentity Identity,
    [property: JsonRequired] bool Disposed)
{
    public override string ToString() => "One private CLI bridge acknowledgement";
}

public static class CliBridgeProtocol
{
    public const string RunPrefix = "standard-cli-";
    public const string StartFile = "bridge-start.json";
    public const string CompletionFile = "bridge-complete.json";
    public const int MaxSignalBytes = 4096;
    public const int MaxCreationStampCharacters = 96;
}
