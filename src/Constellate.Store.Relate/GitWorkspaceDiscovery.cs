using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

/// <summary>Trusted local configuration, not a protocol payload or authority selected by note content.</summary>
public sealed record GitWorkspaceLocation(
    [property: JsonIgnore] string Checkout,
    [property: JsonIgnore] string Home,
    [property: JsonIgnore] string GitDirectory,
    [property: JsonIgnore] string CommonDirectory,
    [property: JsonIgnore] string Branch)
{
    public override string ToString() => "GitWorkspaceLocation { Validated = true }";
}

// Per-operation OS cleanup seam; production calls retain the original Process operations.
internal sealed record ProcessCleanupActions(Func<Process, bool> HasExited, Action<Process> Stop, Func<Process, Task> Reap);

/// <summary>Read-only discovery for the one supported ordinary/linked Git layout. Never invokes repository code.</summary>
public static class GitWorkspaceDiscovery
{
    public static async Task<GitWorkspaceLocation> DiscoverAsync(string directory, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(directory) || directory.Length > 8192 || directory.Any(char.IsControl)) throw Conflict();
        var requested = Path.GetFullPath(directory);
        RequireRealPath(requested);
        if (!Directory.Exists(requested)) throw Conflict();
        var result = await GitAsync(requested, ["rev-parse", "--path-format=absolute", "--show-toplevel", "--git-common-dir", "--git-dir"], ct).ConfigureAwait(false);
        if (result.Exit != 0) throw Conflict();
        var lines = Text(result.Bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length != 3 || lines.Any(line => !Path.IsPathFullyQualified(line) || line.Any(char.IsControl))) throw Conflict();
        var checkout = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[0]));
        var common = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[1]));
        var git = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lines[2]));
        RequireRealPath(checkout); RequireRealPath(common); RequireRealPath(git);
        if (!Inside(requested, checkout, allowEqual: true) || Path.GetFileName(common) != ".git" || !Directory.Exists(common)) throw Conflict();
        var marker = Path.Combine(checkout, ".git"); RequireRealPath(marker);
        if (Directory.Exists(marker))
        {
            if (!SamePath(marker, common) || !SamePath(git, common)) throw Conflict();
        }
        else if (File.Exists(marker))
        {
            if (!SamePath(Path.GetFullPath(await PointerAsync(marker, "gitdir: ", ct).ConfigureAwait(false), checkout), git) ||
                !SamePath(Path.GetDirectoryName(git)!, Path.Combine(common, "worktrees")) ||
                !SamePath(Path.GetFullPath(await PointerAsync(Path.Combine(git, "commondir"), "", ct).ConfigureAwait(false), git), common) ||
                !SamePath(Path.GetFullPath(await PointerAsync(Path.Combine(git, "gitdir"), "", ct).ConfigureAwait(false), git), marker)) throw Conflict();
        }
        else throw Conflict();
        var symbolic = await GitAsync(checkout, ["symbolic-ref", "--quiet", "HEAD"], ct).ConfigureAwait(false);
        var branch = symbolic.Exit == 0 ? Text(symbolic.Bytes).TrimEnd('\r', '\n') : "detached";
        if (symbolic.Exit is not (0 or 1) || branch.Length == 0 || branch.Any(char.IsControl) ||
            symbolic.Exit == 0 && !branch.StartsWith("refs/heads/", StringComparison.Ordinal)) throw Conflict();
        ct.ThrowIfCancellationRequested();
        return new(checkout, Path.GetDirectoryName(common)!, git, common, branch);
    }

    /// <summary>Reads one locally available full HEAD commit without inspecting working files or the index.
    /// A captured commit is an observation, not a lock on HEAD or a claim of complete repository history.</summary>
    public static async Task<(string Repository, string Commit)> ReadHeadAsync(string directory, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var first = await DiscoverAsync(directory, ct).ConfigureAwait(false);
        var result = await GitAsync(first.Checkout,
            ["--no-lazy-fetch", "--no-replace-objects", "rev-parse", "--verify", "HEAD^{commit}"], ct).ConfigureAwait(false);
        var commit = Text(result.Bytes).TrimEnd('\r', '\n');
        if (result.Exit != 0 || commit.Length is not (40 or 64) ||
            !commit.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')) throw Conflict();
        var last = await DiscoverAsync(first.Checkout, ct).ConfigureAwait(false);
        if (!SamePath(first.Checkout, last.Checkout) || !SamePath(first.CommonDirectory, last.CommonDirectory) ||
            !SamePath(first.GitDirectory, last.GitDirectory)) throw Conflict();
        ct.ThrowIfCancellationRequested();
        var common = Path.GetFullPath(last.CommonDirectory);
        var repository = "repo:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            OperatingSystem.IsWindows() ? common.ToUpperInvariant() : common)));
        return (repository, commit.ToLowerInvariant());
    }
    internal static async Task<(int Exit, byte[] Bytes)> GitAsync(string checkout, IReadOnlyList<string> arguments, CancellationToken ct,
        int maxBytes = 32768, bool ignoreGrafts = false)
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = checkout };
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        if (ignoreGrafts) start.Environment["GIT_GRAFT_FILE"] = start.Environment["GIT_CONFIG_GLOBAL"];
        foreach (var arg in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false", "-C", checkout }.Concat(arguments)) start.ArgumentList.Add(arg);
        return await ProcessAsync(start, null, maxBytes, TimeSpan.FromSeconds(5), ct, rejectErrors: true).ConfigureAwait(false);
    }

    internal static async Task<(int Exit, byte[] Bytes)> ProcessAsync(ProcessStartInfo start, string? input, int maxBytes, TimeSpan timeout, CancellationToken ct,
        bool rejectErrors = false, ProcessCleanupActions? cleanup = null)
    {
        long? origin = null;
        try { origin = Stopwatch.GetTimestamp(); } catch { }
        long? Elapsed()
        {
            try { return origin is { } value ? (long)Stopwatch.GetElapsedTime(value).TotalMilliseconds : null; }
            catch { return null; }
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(timeout);
        var startEntered = Elapsed();
        using var child = Process.Start(start) ?? throw Conflict();
        var startReturned = Elapsed();
        var stdout = BoundedBytesAsync(child.StandardOutput.BaseStream, maxBytes, deadline.Token);
        var stderr = BoundedBytesAsync(child.StandardError.BaseStream, 8192, deadline.Token);
        var write = input is null ? Task.CompletedTask : WriteInputAsync(child, input, deadline.Token);
        Task? exit = null; Task? reap = null; Exception? failure = null;
        LocalProcessFailureObservation? observation = null;
        var cleanupJoined = false;
        try
        {
            exit = child.WaitForExitAsync(deadline.Token);
            await Task.WhenAll(stdout, stderr, write, exit).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
            if (rejectErrors && (await stderr.ConfigureAwait(false)).Length != 0) throw Conflict();
            return (child.ExitCode, await stdout.ConfigureAwait(false));
        }
        catch (Exception error)
        {
            failure = error;
            if (deadline.IsCancellationRequested)
            {
                try
                {
                    observation = new()
                    {
                        StartEnteredMs = startEntered, StartReturnedMs = startReturned, FailureObservedMs = Elapsed(),
                        CallerCancellationRequested = ct.IsCancellationRequested, LinkedCancellationRequested = deadline.IsCancellationRequested,
                        StdoutAtFailure = stdout.Status, StderrAtFailure = stderr.Status, WriteAtFailure = write.Status, ExitAtFailure = exit?.Status
                    };
                }
                catch { /* Observation must not replace the original error. */ }
            }
            throw;
        }
        finally
        {
            var cleanupEntered = Elapsed();
            var failures = new List<(string Stage, Exception Error)>();
            bool? exited = null;
            try { exited = cleanup?.HasExited(child) ?? child.HasExited; }
            catch (Exception error) { failures.Add(("process.inspect", error)); }
            try
            {
                if (observation is not null) observation = observation with
                { CleanupEnteredMs = cleanupEntered, ExitedBeforeStop = exited, StopRequested = exited != true };
            }
            catch { }
            if (exited != true)
            {
                try
                {
                    if (cleanup is null) child.Kill(entireProcessTree: true);
                    else cleanup.Stop(child);
                }
                catch (Exception error) { failures.Add(("process.stop", error)); }
            }
            // Each owned settlement is attempted even if another cleanup step failed.
            // Original OS reaping can outlast the acquisition budget; no detached wait is introduced.
            try
            {
                reap = cleanup is null ? child.WaitForExitAsync() : cleanup.Reap(child);
                await reap.ConfigureAwait(false);
            }
            catch (Exception error) { failures.Add(("process.reap", error)); }
            try { await Task.WhenAll(stdout, stderr, write).ConfigureAwait(false); }
            catch (Exception error)
            {
                // The original operation already owns canceled/faulted pipe results.
                if (failure is null) failures.Add(("process.join", error));
            }
            cleanupJoined = reap?.IsCompletedSuccessfully == true && stdout.IsCompleted && stderr.IsCompleted && write.IsCompleted;
            if (failure is not null && observation is not null)
            {
                int? exitCode = null;
                try { if (reap?.IsCompletedSuccessfully == true) exitCode = child.ExitCode; } catch { }
                try
                {
                    observation = observation with
                    {
                        CleanupFinishedMs = Elapsed(), CleanupJoined = cleanupJoined,
                        StdoutAfterCleanup = stdout.Status, StderrAfterCleanup = stderr.Status, WriteAfterCleanup = write.Status,
                        ExitAfterCleanup = exit?.Status, ReapAfterCleanup = reap?.Status, ExitCode = exitCode
                    };
                    LocalProcessFailureObservation.TryAttach(failure, observation);
                }
                catch { /* Diagnostic failure cannot replace the original error. */ }
            }
            if (failure is not null) CleanupFailures.TryAttach(failure, failures);
            else if (failures.Count != 0)
            {
                var primary = failures[0].Error;
                CleanupFailures.TryAttach(primary, failures);
                ExceptionDispatchInfo.Capture(primary).Throw();
            }
        }
    }

    private static async Task WriteInputAsync(Process child, string input, CancellationToken ct)
    {
        await child.StandardInput.WriteAsync(input.AsMemory(), ct).ConfigureAwait(false);
        child.StandardInput.Close();
    }

    internal static async Task<byte[]> BoundedBytesAsync(Stream stream, int bound, CancellationToken ct)
    {
        using var bytes = new MemoryStream(); var buffer = new byte[4096]; int count;
        while ((count = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) != 0)
        {
            if (bytes.Length + count > bound) throw Conflict();
            bytes.Write(buffer, 0, count);
        }
        return bytes.ToArray();
    }

    private static async Task<string> PointerAsync(string path, string prefix, CancellationToken ct)
    {
        RequireRealPath(path);
        if (!File.Exists(path)) throw Conflict();
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var streamDisposal = stream.ConfigureAwait(false);
        return await ReadPointerAsync(stream, prefix, ct).ConfigureAwait(false);
    }

    internal static async Task<string> ReadPointerAsync(Stream stream, string prefix, CancellationToken ct)
    {
        // The byte budget applies to this opened stream before trimming, independent of stale path metadata.
        var text = Text(await BoundedBytesAsync(stream, 8192, ct).ConfigureAwait(false)).TrimEnd('\r', '\n');
        if (!text.StartsWith(prefix, StringComparison.Ordinal) || text.Length == prefix.Length || text.Any(char.IsControl)) throw Conflict();
        return text[prefix.Length..];
    }

    internal static void RequireRealPath(string path)
    {
        for (var current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(current); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if ((attributes & FileAttributes.ReparsePoint) != 0) throw Conflict();
        }
    }

    internal static bool SamePath(string first, string second) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    internal static bool Inside(string path, string parent, bool allowEqual = false) => allowEqual && SamePath(path, parent) ||
        Path.GetFullPath(path).StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent)) + Path.DirectorySeparatorChar,
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    internal static string Text(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { throw new MindStoreException(MindStoreError.InvalidInput, "Shared-mind source is not valid UTF-8."); }
    }
    internal static MindStoreException Conflict() => new(MindStoreError.Conflict, "Shared-mind source could not be verified.");
}
