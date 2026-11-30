using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Shared;

namespace Constellate.Mind.Host;

/// <summary>Private lifetime handoff around the unchanged four-tool bridge. Metadata alone grants no ownership.</summary>
internal static class OwnedStdioBridge
{
    internal static Task RunAsync(string connectionPath, CancellationToken ct = default)
    {
        var failure = new BridgeFailureState();
        return RunCoreAsync(connectionPath, (path, token) => StdioBridge.RunCoreAsync(path, failure, token), ct, failure);
    }

    // A narrow producer seam for metadata/failure tests; production always invokes the real bridge above.
    internal static async Task RunCoreAsync(string connectionPath, Func<string, CancellationToken, Task> serve, CancellationToken ct, BridgeFailureState? failure = null)
    {
        var directory = RequireRun(connectionPath);
        // Persistent single-attempt marker also refuses reuse after a crash before signal publication.
        using var owner = new FileStream(Path.Combine(directory, "bridge-owner.lock"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var self = Process.GetCurrentProcess();
        var identity = new CliBridgeIdentity(Path.GetFileName(directory), self.Id, CliProcessCreation.Read(self));
        await PublishAsync(directory, CliBridgeProtocol.StartFile, identity);
        var disposed = false;
        try
        {
            ct.ThrowIfCancellationRequested();
            await serve(connectionPath, ct);
            disposed = true; // RunAsync returned only after its await-using disposers finished.
        }
        catch (Exception error)
        {
            try
            {
                // Private, ignored and best-effort. Never overwrite evidence or replace the original error.
                if (!Path.Exists(Path.Combine(directory, BridgeFailureState.FileName)))
                    await PublishAsync(directory, BridgeFailureState.FileName, (failure ?? new()).Describe(error));
            }
            catch { /* The diagnostic grants no authority and cannot acknowledge disposal. */ }
            throw;
        }
        finally { await PublishAsync(directory, CliBridgeProtocol.CompletionFile, new CliBridgeCompletion(identity, disposed)); }
    }

    private static string RequireRun(string connectionPath)
    {
        if (!Path.IsPathFullyQualified(connectionPath) || Path.GetFileName(connectionPath) != "connection.json") throw Invalid();
        WorkspaceInitialization.RealPath(connectionPath);
        if (!File.Exists(connectionPath)) throw Invalid();
        var directory = Path.GetDirectoryName(Path.GetFullPath(connectionPath))!;
        var name = Path.GetFileName(directory);
        if (!name.StartsWith(CliBridgeProtocol.RunPrefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(name[CliBridgeProtocol.RunPrefix.Length..], "N", out var run) || run == Guid.Empty) throw Invalid();
        if (OperatingSystem.IsWindows()) RequirePrivateWindowsDirectory(directory);
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            if (File.GetUnixFileMode(directory) != (UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute)) throw Invalid();
        }
        else throw Invalid();
        var ignore = Path.Combine(directory, ".gitignore"); WorkspaceInitialization.RealPath(ignore);
        using (var file = new FileStream(ignore, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (file.Length != 2 || file.ReadByte() != '*' || file.ReadByte() != '\n') throw Invalid();
        }
        foreach (var signal in new[] { CliBridgeProtocol.StartFile, CliBridgeProtocol.CompletionFile })
        {
            var path = Path.Combine(directory, signal); WorkspaceInitialization.RealPath(path);
            if (Path.Exists(path)) throw Invalid();
        }
        return directory;
    }

    [SupportedOSPlatform("windows")]
    private static void RequirePrivateWindowsDirectory(string directory)
    {
        using var current = WindowsIdentity.GetCurrent();
        var security = new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access);
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        if (!security.AreAccessRulesProtected || rules.Length != 1 || current.User is null ||
            !rules[0].IdentityReference.Equals(current.User) || rules[0].AccessControlType != AccessControlType.Allow ||
            rules[0].FileSystemRights != FileSystemRights.FullControl ||
            rules[0].InheritanceFlags != (InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit) ||
            rules[0].PropagationFlags != PropagationFlags.None) throw Invalid();
    }

    private static async Task PublishAsync<T>(string directory, string name, T value)
    {
        WorkspaceInitialization.RealPath(directory);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, SceneEventJson.Options);
        if (bytes.Length > CliBridgeProtocol.MaxSignalBytes) throw Invalid();
        var pending = Path.Combine(directory, "." + name + "." + Guid.NewGuid().ToString("N") + ".pending");
        var target = Path.Combine(directory, name);
        WorkspaceInitialization.RealPath(pending); WorkspaceInitialization.RealPath(target);
        await using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.WriteAsync(bytes, CancellationToken.None);
            file.Flush(flushToDisk: true);
        }
        WorkspaceInitialization.RealPath(directory); WorkspaceInitialization.RealPath(target);
        File.Move(pending, target); // No overwrite: complete immutable signals, never a partial final JSON.
    }

    private static InvalidDataException Invalid() => new("owned_bridge_unavailable");
}

// Only a caught operation's original exception proves its phase. A replacement error (including
// one from any unchanged using/await-using disposer) is deliberately lifecycle-unclassified.
internal enum BridgeFailurePhase { ConnectionLoad, UpstreamInitialize, Catalogue }

internal sealed class BridgeFailureState
{
    internal const string FileName = "bridge-failure.json";
    private Exception? observed;
    private BridgeFailurePhase phase;

    internal void Observe(BridgeFailurePhase value, Exception error) { phase = value; observed = error; }

    internal BridgeFailureDiagnostic Describe(Exception error) => new(
        ReferenceEquals(observed, error) ? phase switch
        {
            BridgeFailurePhase.ConnectionLoad => "connection-load",
            BridgeFailurePhase.UpstreamInitialize => "upstream-initialize",
            BridgeFailurePhase.Catalogue => "catalogue",
            _ => "downstream-or-lifecycle"
        } : "downstream-or-lifecycle",
        error switch
        {
            OperationCanceledException => "cancelled",
            TimeoutException => "timeout",
            HttpRequestException => "transport",
            InvalidDataException => "invalid-data",
            IOException => "io",
            _ => "other"
        });
}

internal sealed record BridgeFailureDiagnostic(string Phase, string Category);
