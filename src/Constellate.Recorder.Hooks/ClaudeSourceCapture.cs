using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

internal sealed record ClaudeWriteProof(string Call, string Path, byte[] Bytes, long StartedOrdinal, long ReturnedOrdinal);

/// <summary>Only one permitted completed native Write and independently read quiescent bytes can create an artifact.</summary>
internal static class ClaudeSourceCapture
{
    private const int MaxBytes = 1_048_576;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    internal const string ApiFile = "FixtureApi.md";

    internal static async Task StageAsync(StandardCliLaunch launch, ClaudeCodingOptions options, CancellationToken ct)
    {
        await WriteNewAsync(Path.Combine(launch.WorkspaceDirectory, ApiFile), options.FixtureApi, ct);
        if (options.FailedImporter is not { } source) return;
        SceneEventValidation.Identifier(source.ArtifactId);
        RequireDigest(source.Digest);
        if (!Path.IsPathFullyQualified(source.SnapshotPath)) throw Invalid();
        var relative = Path.GetRelativePath(options.Launch.PrivateParent, source.SnapshotPath);
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw Invalid();
        var bytes = await ReadRealAsync(source.SnapshotPath, ct);
        if (Digest(bytes) != source.Digest) throw Invalid();
        await WriteNewAsync(Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs"), bytes, ct);
    }

    internal static string ResolveReadPath(StandardCliLaunch launch, ClaudeCodingOptions options, string requested)
    {
        var allowed = new[] { ApiFile, options.Target, options.FailedImporter is null ? null : "ImportBatch.cs" }.OfType<string>().ToArray();
        return Resolve(launch.WorkspaceDirectory, requested, allowed);
    }

    internal static string ResolveWritePath(StandardCliLaunch launch, ClaudeCodingOptions options, string requested)
    {
        if (options.Target is null) throw Invalid();
        return Resolve(launch.WorkspaceDirectory, requested, [options.Target]);
    }

    private static string Resolve(string directory, string requested, string[] allowed)
    {
        if (string.IsNullOrWhiteSpace(requested) || requested.Length > 8192) throw Invalid();
        var full = Path.GetFullPath(Path.IsPathFullyQualified(requested) ? requested : Path.Combine(directory, requested));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!allowed.Any(name => string.Equals(full, Path.Combine(directory, name), comparison))) throw Invalid();
        StandardCliLaunch.RealPath(full);
        if (Directory.Exists(full)) throw Invalid();
        return full;
    }

    internal static async Task VerifyWorkspaceAsync(StandardCliLaunch launch, ClaudeCodingOptions options, CancellationToken ct)
    {
        StandardCliLaunch.RealPath(launch.WorkspaceDirectory);
        foreach (var path in Directory.EnumerateFileSystemEntries(launch.WorkspaceDirectory))
        {
            StandardCliLaunch.RealPath(path);
            if (Path.GetFileName(path) == ".git") continue;
            if (Directory.Exists(path) || Path.GetFileName(path) != ApiFile && Path.GetFileName(path) != (options.Target ?? "ImportBatch.cs")) throw Invalid();
        }
        if (!(await ReadRealAsync(Path.Combine(launch.WorkspaceDirectory, ApiFile), ct)).AsSpan().SequenceEqual(options.FixtureApi)) throw Invalid();
        if (options.Role == ClaudeCodingRole.Proposer && Digest(await ReadRealAsync(Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs"), ct)) != options.FailedImporter!.Digest)
            throw Invalid();
    }

    internal static async Task<ClaudeSourceObservation> CaptureAsync(StandardCliLaunch launch, ClaudeCodingOptions options,
        ClaudeWriteProof proof, StandardCliResult process, ClaudeBridgeExitFacts bridge, CliEventRecorder recorder, CancellationToken ct)
    {
        if (process.Outcome != StandardCliOutcome.Completed || !process.ChildClosed || !process.PipesDrained || !bridge.OwnedClosed ||
            options.Target is null || proof.ReturnedOrdinal <= proof.StartedOrdinal) throw Invalid();
        await VerifyWorkspaceAsync(launch, options, ct);
        var path = ResolveWritePath(launch, options, proof.Path);
        var bytes = await ReadRealAsync(path, ct);
        if (!bytes.AsSpan().SequenceEqual(proof.Bytes)) throw Invalid();
        var digest = Digest(bytes);
        var directory = Path.Combine(launch.Directory, "source-observations");
        StandardCliLaunch.RealPath(directory); Directory.CreateDirectory(directory);
        var snapshot = Path.Combine(directory, digest[7..] + ".cs");
        await WriteNewAsync(snapshot, bytes, ct);
        if (Digest(await ReadRealAsync(path, ct)) != digest || Digest(await ReadRealAsync(snapshot, ct)) != digest) throw Invalid();
        var identity = ClaudeToolCalls.FixedFileIdentity(Path.GetFileName(launch.Directory), proof.Call);
        var artifact = "claude:" + identity + ":" + digest;
        var value = new { id = artifact, path = options.Target, digest };
        var payload = options.Role == ClaudeCodingRole.Fixer
            ? JsonSerializer.SerializeToElement(new { Artifact = value, SUPERSEDES = options.FailedImporter!.ArtifactId })
            : JsonSerializer.SerializeToElement(new { Artifact = value });
        var observed = new SceneEvent(0, ClaudeToolCalls.FileObservationSource(identity), DateTimeOffset.UtcNow, options.Launch.Binding.Workspace,
            options.Launch.Binding.Session, HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed, payload);
        var receipt = await recorder.RecordAsync(observed, ProjectionDisposition.Applied);
        return new(observed, snapshot, digest, artifact, receipt);
    }

    internal static async Task<byte[]> ReadRealAsync(string path, CancellationToken ct)
    {
        StandardCliLaunch.RealPath(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 1 or > MaxBytes || (info.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw Invalid();
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length is < 1 or > MaxBytes) throw Invalid();
        using var copy = new MemoryStream(); await input.CopyToAsync(copy, ct);
        if (copy.Length is < 1 or > MaxBytes) throw Invalid();
        var bytes = copy.ToArray(); _ = Utf8.GetString(bytes); return bytes;
    }

    private static async Task WriteNewAsync(string path, byte[] bytes, CancellationToken ct)
    {
        StandardCliLaunch.RealPath(path);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.WriteAsync(bytes, ct); await file.FlushAsync(ct); file.Flush(true);
    }
    internal static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static void RequireDigest(string value)
    {
        if (value.Length != 71 || !value.StartsWith("sha256:", StringComparison.Ordinal) || value[7..].Any(character => !char.IsAsciiHexDigitLower(character))) throw Invalid();
    }
    private static InvalidDataException Invalid() => new("claude_source_unconfirmed");
}
