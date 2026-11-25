using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Mind.Host;
using Constellate.Shared;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Opt-in local probe, outside test discovery. Actual inference requires separate reviewed invocation.</summary>
internal static class StandardCliQualification
{
    internal sealed record BridgeIdentity([property: JsonRequired] string Run, [property: JsonRequired] int Pid, [property: JsonRequired] string CreationStamp);
    private sealed record BridgeCompletion([property: JsonRequired] BridgeIdentity Identity, [property: JsonRequired] bool Disposed);
    internal sealed record ObservedBridge(Process Process, BridgeIdentity Identity, string MatchedCreationStamp, Task OriginalExit);
    internal sealed record BridgeShutdown(bool IdentityMatched, bool ExitObserved, int? ExitCode, bool? DisposalAcknowledged, bool StopRequested)
    {
        internal bool OwnedClosed => IdentityMatched && ExitObserved;
    }

    internal static Task<int> DispatchAsync(string[] args, Func<string, string?>? readProcessVariable = null,
        Func<string, string, ClaudeBitdeerRoute?, Task<int>>? invoke = null)
    {
        var run = invoke ?? RunAsync;
        if (args is ["--qualify-standard-cli", "--allow-actual-model", "claude" or "codex", _])
            return run(args[2], args[3], null);
        if (args is not ["--qualify-standard-cli", "--allow-actual-model", "claude", var executable, "--bitdeer-model", var model] ||
            !NativeExecutable(executable)) return Task.FromResult(2);
        try
        {
            var credential = (readProcessVariable ?? (name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Process)))("BITDEER_API_KEY");
            var route = new ClaudeBitdeerRoute(model, credential ?? string.Empty);
            return run("claude", executable, route);
        }
        catch (InvalidDataException) { return Task.FromResult(2); }
    }

    private static bool NativeExecutable(string path)
    {
        try { return Path.IsPathFullyQualified(path) && File.Exists(path) && !Path.GetExtension(path).Equals(".cmd", StringComparison.OrdinalIgnoreCase); }
        catch (ArgumentException) { return false; }
    }

    internal static StandardCliOptions CreateLaunchOptions(StandardCliHarness harness, string executable,
        string root, StandardCliBinding binding, ClaudeBitdeerRoute? route) =>
        new(harness, executable, StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            root, "qualification.rule", binding) { BitdeerRoute = route };

    internal static async Task<int> RunAsync(string name, string executable, ClaudeBitdeerRoute? route = null)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = timeout.Token;
            var harness = name == "claude" ? StandardCliHarness.ClaudeCode : StandardCliHarness.Codex;
            var parent = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "actual-standard-cli");
            Directory.CreateDirectory(parent); StandardCliLaunch.RealPath(parent);
            var root = Path.Combine(parent, "qualification-" + Guid.NewGuid().ToString("N")); CreatePrivate(root);
            bool correlated = false; var shutdown = new BridgeShutdown(false, false, null, null, false); StandardCliResult? result = null;
            await using (var fixture = await StandardCliRunTests.RealFixture.StartAsync(harness, ct, Path.Combine(root, "store")))
            {
                var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                var launch = await StandardCliLaunch.PrepareAsync(CreateLaunchOptions(harness, executable, root, fixture.Binding, route), ct);
                await WriteNewAsync(Path.Combine(root, "before.json"), before);
                await using var run = new OwnedStandardCliRun(launch);
                var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var bridge = ObserveBridgeAsync(launch.Directory, finished.Task, ct);
                try
                {
                    result = await run.ExecuteAsync(async token =>
                    {
                        if (run.ProcessId is null) throw new InvalidDataException();
                        // The adapter still owns the original handle and has not sent stdin yet.
                        await fixture.StartCliSessionAsync(token);
                    }, ct);
                }
                finally { finished.TrySetResult(); }
                var observedBridge = await bridge;
                using var retainedBridge = observedBridge?.Process;
                shutdown = await CloseBridgeAsync(observedBridge, launch.Directory);
                var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                await WriteNewAsync(Path.Combine(root, "after.json"), after);
                if (result.Outcome == StandardCliOutcome.Completed && result.Observation is not null)
                {
                    var receipt = CliMindReadCorrelation.Require(result.Observation, fixture.Binding, harness, "qualification.rule", fixture.Rule, before, after);
                    correlated = true;
                    await WriteNewAsync(Path.Combine(root, "correlation.json"), new
                    {
                        nativeSession = result.Observation.NativeSession, nativeCall = result.Observation.NativeCall,
                        reportedModel = result.Observation.ReportedModel, canonicalSession = fixture.Binding.Session,
                        packet = result.Observation.Packet.Id, revision = fixture.Rule.Id, receipt,
                        beforeCount = before.Count, afterCount = after.Count
                    });
                }
            } // Actual original CLI, bridge, Host, store and pinned Relate disposal precede a successful helper exit.
            var qualified = correlated && shutdown.OwnedClosed && result is { ChildClosed: true, PipesDrained: true, Outcome: StandardCliOutcome.Completed };
            await WriteNewAsync(Path.Combine(root, "status.json"), new
            {
                harness = name, outcome = result?.Outcome.ToString(), correlated,
                bridgeIdentityMatched = shutdown.IdentityMatched, bridgeExitObserved = shutdown.ExitObserved, bridgeExitCode = shutdown.ExitCode,
                bridgeDisposalAcknowledged = shutdown.DisposalAcknowledged, bridgeStopRequested = shutdown.StopRequested, qualified
            });
            Console.WriteLine($"qualification harness={name} outcome={result?.Outcome} correlated={correlated} bridgeIdentityMatched={shutdown.IdentityMatched} bridgeExitObserved={shutdown.ExitObserved} bridgeExitCode={shutdown.ExitCode?.ToString() ?? "not-reported"} bridgeDisposalAcknowledged={shutdown.DisposalAcknowledged?.ToString() ?? "not-reported"} bridgeStopRequested={shutdown.StopRequested} qualified={qualified}");
            return qualified ? 0 : 1;
        }
        catch { Console.WriteLine("qualification-unavailable"); return 1; }
    }

    internal static async Task<int> BridgeAsync()
    {
        try
        {
            var connection = Environment.GetEnvironmentVariable(StandardCliLaunch.ConnectionVariable) ?? throw new InvalidDataException();
            if (!Path.IsPathFullyQualified(connection) || Path.GetFileName(connection) != "connection.json") throw new InvalidDataException();
            var directory = Path.GetDirectoryName(connection)!; StandardCliLaunch.RealPath(directory);
            var run = Path.GetFileName(directory);
            if (!run.StartsWith("standard-cli-", StringComparison.Ordinal) || !Guid.TryParseExact(run[13..], "N", out _)) throw new InvalidDataException();
            using var self = Process.GetCurrentProcess();
            var identity = new BridgeIdentity(run, self.Id, CliProcessCreation.Read(self));
            await WriteNewAsync(Path.Combine(directory, "bridge-start.json"), identity);
            var disposed = false;
            try { await StdioBridge.RunAsync(connection); disposed = true; }
            finally { await WriteNewAsync(Path.Combine(directory, "bridge-complete.json"), new BridgeCompletion(identity, disposed)); }
            return 0;
        }
        catch { return 1; } // Protocol stdout/stderr remain reserved; never print exception or return content.
    }

    internal static async Task<ObservedBridge?> ObserveBridgeAsync(string directory, Task finished, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var path = Path.Combine(directory, "bridge-start.json");
            if (File.Exists(path))
            {
                // Only the same private GUID-scoped helper identity supplies ownership; never enumerate by process name.
                var identity = await ReadAsync<BridgeIdentity>(path);
                if (identity.Run != Path.GetFileName(directory) || identity.Pid <= 0) return null;
                Process? process = null;
                try
                {
                    process = Process.GetProcessById(identity.Pid);
                    _ = process.SafeHandle;
                    var stamp = CliProcessCreation.Read(process);
                    if (stamp == identity.CreationStamp) return new(process, identity, stamp, process.WaitForExitAsync());
                }
                catch { }
                process?.Dispose(); return null;
            }
            if (finished.IsCompleted) return null;
            try { await Task.Delay(20, ct); } catch (OperationCanceledException) { return null; }
        }
        return null;
    }

    internal static async Task<BridgeShutdown> CloseBridgeAsync(ObservedBridge? observed, string directory, TimeSpan? observationTimeout = null)
    {
        if (observed is null) return new(false, false, null, null, false);
        var process = observed.Process; var identity = observed.Identity;
        // Only the original positively observed handle/snapshot supplies ownership; an ACK cannot supply it.
        if (identity.Run != Path.GetFileName(directory) || identity.Pid != process.Id ||
            identity.CreationStamp != observed.MatchedCreationStamp || process.SafeHandle.IsClosed)
            return new(false, false, null, null, false);
        // Linux proc state can disappear at exit. Keep the admission's exact birth stamp and wait,
        // rather than reopening a PID that could now be absent or belong to another process.
        var originalExit = observed.OriginalExit;
        var stopRequested = false;
        try
        {
            await originalExit.WaitAsync(observationTimeout ?? TimeSpan.FromSeconds(10));
        }
        catch
        {
            try { if (!process.HasExited) { stopRequested = true; process.Kill(); } } catch { }
        }
        finally { await originalExit; } // Retain the exact handle/task until actual exit, even after bounded observation failed.
        bool? disposalAcknowledged = null;
        try
        {
            var completion = await ReadAsync<BridgeCompletion>(Path.Combine(directory, "bridge-complete.json"));
            disposalAcknowledged = completion.Identity == identity && completion.Disposed;
        }
        catch { /* Missing/unreadable acknowledgment is not reported; it does not erase exact exit observation. */ }
        return new(true, true, process.ExitCode, disposalAcknowledged, stopRequested);
    }

    private static async Task<T> ReadAsync<T>(string path)
    {
        StandardCliLaunch.RealPath(path);
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (file.Length is < 1 or > 4096) throw new InvalidDataException();
        var bytes = new byte[checked((int)file.Length)]; await file.ReadExactlyAsync(bytes);
        if (file.ReadByte() != -1) throw new InvalidDataException();
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
        CliJson.RejectDuplicates(document.RootElement);
        return document.RootElement.Deserialize<T>(new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow }) ?? throw new InvalidDataException();
    }

    internal static async Task WriteNewAsync<T>(string path, T value)
    {
        StandardCliLaunch.RealPath(path);
        var pending = path + ".pending"; StandardCliLaunch.RealPath(pending);
        await using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        { await JsonSerializer.SerializeAsync(file, value); await file.FlushAsync(); }
        File.Move(pending, path, overwrite: false);
    }

    internal static void CreatePrivate(string path)
    {
        StandardCliLaunch.RealPath(path);
        if (Path.Exists(path)) throw new InvalidDataException();
        if (OperatingSystem.IsWindows())
        {
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(acl);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
