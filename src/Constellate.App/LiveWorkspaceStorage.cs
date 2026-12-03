using System.Diagnostics;
using System.Text;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>Owns only the selected home's cooperating writer lease; never deletes a selected repository/store.</summary>
internal sealed class LiveWorkspaceStorage(FileStream lease, string workspace, GitWorkspaceLocation location, string dataDirectory,
    string privateDirectory) : IDisposable
{
    internal string Workspace { get; } = workspace;
    internal GitWorkspaceLocation Location { get; } = location;
    internal string Checkout => Location.Checkout;
    internal string DataDirectory { get; } = dataDirectory;
    internal string PrivateDirectory { get; } = privateDirectory;

    internal static async Task<LiveWorkspaceStorage> OpenAsync(string run, string? selected, WorkspaceSelection? selection, CancellationToken ct)
    {
        var checkout = selected;
        var create = selection?.Create == true;
        if (checkout is null)
        {
            checkout = Path.Combine(run, "workspace");
            Directory.CreateDirectory(checkout);
            await InitializeFreshGitAsync(checkout, run, ct).ConfigureAwait(false);
        }
        else if (create) await CreateSelectedGitAsync(checkout, run, ct).ConfigureAwait(false);
        var location = await GitWorkspaceDiscovery.DiscoverAsync(checkout, ct).ConfigureAwait(false);
        selection?.RequireMatches(location);
        if ((selected is null || create) && (!Directory.Exists(Path.Combine(checkout, ".git")) || !WorkspaceSelection.SameCheckout(checkout, location.Checkout)))
            throw new IOException("Fresh initialization did not bind the owned checkout.");
        var infrastructure = Path.Combine(location.Home, ".relate");
        CreatePrivateDirectory(infrastructure);
        // Local exclusion precedes identity, lease, source copies and the ledger, even in a
        // plain selected repository which has never run the separate configuration initializer.
        await EnsureExcludedAsync(infrastructure, ct).ConfigureAwait(false);
        var leasePath = Path.Combine(infrastructure, "live-workspace.lease");
        RequireRealFileOrMissing(leasePath);
        var lease = new FileStream(leasePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            RequireRealFileOrMissing(leasePath); ct.ThrowIfCancellationRequested();
            var data = selected is null ? Path.Combine(run, "store") : Path.Combine(infrastructure, "store");
            LiveWorkspaceOptions.RequireRealDirectory(data, allowMissing: true);
            var identityPath = Path.Combine(infrastructure, "workspace.identity");
            RequireRealFileOrMissing(identityPath);
            string identity;
            if (File.Exists(identityPath))
            {
                identity = await ReadIdentityAsync(identityPath, ct).ConfigureAwait(false);
            }
            else
            {
                if (Path.Exists(data)) throw new InvalidDataException("An existing store requires its original workspace identity.");
                identity = "live:" + Guid.NewGuid().ToString("N");
                var stage = identityPath + ".new-" + Guid.NewGuid().ToString("N");
                try
                {
                    await using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        await output.WriteAsync(Encoding.UTF8.GetBytes(identity), ct).ConfigureAwait(false);
                        await output.FlushAsync(ct).ConfigureAwait(false); output.Flush(flushToDisk: true);
                    }
                    ct.ThrowIfCancellationRequested(); File.Move(stage, identityPath); // Exclusive publication, never overwrite caller bytes.
                }
                finally { if (File.Exists(stage)) File.Delete(stage); }
            }
            ct.ThrowIfCancellationRequested();
            CreatePrivateDirectory(data);
            var reads = Path.Combine(infrastructure, "mind-reads"); CreatePrivateDirectory(reads);
            var privateDirectory = Path.Combine(reads, Path.GetFileName(run)); CreatePrivateDirectory(privateDirectory);
            return new(lease, identity, location, data, privateDirectory);
        }
        catch { lease.Dispose(); throw; }
    }

    internal async Task<bool> MatchesAsync(WorkspaceSelection selection, CancellationToken ct)
    {
        selection.RequireMatches(Location);
        var infrastructure = Path.Combine(Location.Home, ".relate");
        LiveWorkspaceOptions.RequireRealDirectory(infrastructure);
        var identityPath = Path.Combine(infrastructure, "workspace.identity");
        RequireRealFileOrMissing(identityPath);
        return Workspace == await ReadIdentityAsync(identityPath, ct).ConfigureAwait(false);
    }

    private static async Task<string> ReadIdentityAsync(string path, CancellationToken ct)
    {
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length is < 1 or > 128) throw new InvalidDataException("Workspace identity is unavailable.");
        var bytes = new byte[(int)input.Length];
        await input.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        var identity = new UTF8Encoding(false, true).GetString(bytes);
        if (!identity.StartsWith("live:", StringComparison.Ordinal) || !Guid.TryParseExact(identity[5..], "N", out _))
            throw new InvalidDataException("Workspace identity is unavailable.");
        return identity;
    }

    private static async Task CreateSelectedGitAsync(string checkout, string run, CancellationToken ct)
    {
        var parent = WorkspaceSelection.RequireNewCheckout(checkout);
        var staging = Path.Combine(parent, ".constellate-new-" + Guid.NewGuid().ToString("N"));
        ct.ThrowIfCancellationRequested();
        WorkspaceDirectory.CreateStage(staging);
        var published = false;
        try
        {
            LiveWorkspaceOptions.RequireRealDirectory(staging);
            await InitializeFreshGitAsync(staging, run, ct).ConfigureAwait(false);
            var initialized = await GitWorkspaceDiscovery.DiscoverAsync(staging, ct).ConfigureAwait(false);
            if (!WorkspaceSelection.SameCheckout(staging, initialized.Checkout) || !Directory.Exists(Path.Combine(staging, ".git")))
                throw new IOException("New workspace initialization did not produce its own checkout.");
            WorkspaceSelection.RequireNewCheckout(checkout);
            LiveWorkspaceOptions.RequireRealDirectory(staging);
            ct.ThrowIfCancellationRequested();
            // The completed checkout is published on the same volume without replacing a caller's folder.
            WorkspaceDirectory.Publish(staging, checkout);
            published = true;
        }
        finally
        {
            if (!published && Directory.Exists(staging))
            {
                LiveWorkspaceOptions.RequireRealDirectory(staging);
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static void CreatePrivateDirectory(string path)
    {
        LiveWorkspaceOptions.RequireRealDirectory(path, allowMissing: true);
        // CreateDirectory's Unix mode applies only to new directories; caller-owned modes
        // are never reset. Children carrying private data get their own private boundary.
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        LiveWorkspaceOptions.RequireRealDirectory(path);
    }

    private static async Task EnsureExcludedAsync(string infrastructure, CancellationToken ct)
    {
        var path = Path.Combine(infrastructure, ".gitignore"); RequireRealFileOrMissing(path);
        await using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        RequireRealFileOrMissing(path);
        if (file.Length > 65536) throw new InvalidDataException("Local infrastructure exclusion exceeded its bound.");
        var original = new byte[(int)file.Length]; await file.ReadExactlyAsync(original, ct).ConfigureAwait(false);
        var text = new UTF8Encoding(false, true).GetString(original);
        if (text.Contains('\0')) throw new InvalidDataException("Local infrastructure exclusion is invalid.");
        var last = text.Split('\n').Select(line => line.TrimEnd('\r')).LastOrDefault(line => line.Length != 0 && !line.StartsWith('#'));
        if (last == "*") return;
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var addition = Encoding.UTF8.GetBytes((text.Length != 0 && !text.EndsWith('\n') ? newline : "") + "*" + newline);
        if (original.Length + addition.Length > 65536) throw new InvalidDataException("Local infrastructure exclusion exceeded its bound.");
        // Append through the original exclusive handle, retaining all caller bytes and ACLs.
        await file.WriteAsync(addition, ct).ConfigureAwait(false); await file.FlushAsync(ct).ConfigureAwait(false); file.Flush(flushToDisk: true);
        ct.ThrowIfCancellationRequested();
    }

    private static void RequireRealFileOrMissing(string path)
    {
        if (new FileInfo(path).LinkTarget is not null || Path.Exists(path) && (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new IOException("Workspace infrastructure must be a real file.");
    }

    private static async Task InitializeFreshGitAsync(string checkout, string run, CancellationToken ct)
    {
        var template = Path.Combine(run, "empty-git-template"); Directory.CreateDirectory(template);
        var start = new ProcessStartInfo("git") { WorkingDirectory = checkout, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        foreach (var argument in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false", "init", "--quiet", "--initial-branch=main", "--template=" + template })
            start.ArgumentList.Add(argument);
        using var child = Process.Start(start) ?? throw new IOException("Fresh workspace initialization failed.");
        var stdout = ReadBoundedAsync(child.StandardOutput); var stderr = ReadBoundedAsync(child.StandardError);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            await child.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).ConfigureAwait(false); deadline.Token.ThrowIfCancellationRequested();
            if (child.ExitCode != 0) throw new IOException("Fresh workspace initialization failed.");
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync().ConfigureAwait(false); await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        }
    }

    private static async Task ReadBoundedAsync(StreamReader reader)
    {
        var buffer = new char[1024]; var count = 0;
        while (await reader.ReadAsync(buffer).ConfigureAwait(false) is var read && read != 0)
        {
            count = checked(count + read);
            if (count > 8192) throw new IOException("Fresh workspace initialization output exceeded its bound.");
        }
    }

    public void Dispose() => lease.Dispose();
}
