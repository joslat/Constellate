using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Constellate.Mind.Host;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Opt-in local probe, outside test discovery. Actual inference requires separate reviewed invocation.</summary>
internal static class StandardCliQualification
{
    private sealed record BridgeIdentity(string Run, int Pid, long CreationTicks);
    private sealed record BridgeCompletion(BridgeIdentity Identity, bool Disposed);

    internal static async Task<int> RunAsync(string name, string executable)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = timeout.Token;
            var harness = name == "claude" ? StandardCliHarness.ClaudeCode : StandardCliHarness.Codex;
            var parent = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "actual-standard-cli");
            Directory.CreateDirectory(parent); StandardCliLaunch.RealPath(parent);
            var root = Path.Combine(parent, "qualification-" + Guid.NewGuid().ToString("N")); CreatePrivate(root);
            bool correlated = false; bool bridgeClosed = false; StandardCliResult? result = null;
            await using (var fixture = await StandardCliRunTests.RealFixture.StartAsync(harness, ct, Path.Combine(root, "store")))
            {
                var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                var launch = await StandardCliLaunch.PrepareAsync(new(harness, executable, StandardCliRunTests.Dotnet(),
                    typeof(SyntheticCliProgram).Assembly.Location, root, "qualification.rule", fixture.Binding), ct);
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
                using var observedBridge = await bridge;
                if (observedBridge is not null) bridgeClosed = await CloseBridgeAsync(observedBridge, launch.Directory);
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
            var qualified = correlated && bridgeClosed && result is { ChildClosed: true, PipesDrained: true, Outcome: StandardCliOutcome.Completed };
            await WriteNewAsync(Path.Combine(root, "status.json"), new { harness = name, outcome = result?.Outcome.ToString(), correlated, bridgeClosed, qualified });
            Console.WriteLine($"qualification harness={name} outcome={result?.Outcome} correlated={correlated} bridgeClosed={bridgeClosed} qualified={qualified}");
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
            var identity = new BridgeIdentity(run, self.Id, self.StartTime.ToUniversalTime().Ticks);
            await WriteNewAsync(Path.Combine(directory, "bridge-start.json"), identity);
            var disposed = false;
            try { await StdioBridge.RunAsync(connection); disposed = true; }
            finally { await WriteNewAsync(Path.Combine(directory, "bridge-complete.json"), new BridgeCompletion(identity, disposed)); }
            return 0;
        }
        catch { return 1; } // Protocol stdout/stderr remain reserved; never print exception or return content.
    }

    internal static async Task<Process?> ObserveBridgeAsync(string directory, Task finished, CancellationToken ct)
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
                    if (process.StartTime.ToUniversalTime().Ticks == identity.CreationTicks) { _ = process.SafeHandle; return process; }
                }
                catch { }
                process?.Dispose(); return null;
            }
            if (finished.IsCompleted) return null;
            try { await Task.Delay(20, ct); } catch (OperationCanceledException) { return null; }
        }
        return null;
    }

    internal static async Task<bool> CloseBridgeAsync(Process process, string directory)
    {
        var originalExit = process.WaitForExitAsync();
        try
        {
            await originalExit.WaitAsync(TimeSpan.FromSeconds(10));
            var completion = await ReadAsync<BridgeCompletion>(Path.Combine(directory, "bridge-complete.json"));
            return process.ExitCode == 0 && completion.Disposed && completion.Identity.Run == Path.GetFileName(directory) &&
                completion.Identity.Pid == process.Id && completion.Identity.CreationTicks == process.StartTime.ToUniversalTime().Ticks;
        }
        catch
        {
            try { if (!process.HasExited) process.Kill(); } catch { }
            return false;
        }
        finally { await originalExit; } // Retain the exact handle/task until actual exit, even after bounded observation failed.
    }

    private static async Task<T> ReadAsync<T>(string path)
    {
        StandardCliLaunch.RealPath(path);
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > 4096) throw new InvalidDataException();
        return (await JsonSerializer.DeserializeAsync<T>(file)) ?? throw new InvalidDataException();
    }

    private static async Task WriteNewAsync<T>(string path, T value)
    {
        StandardCliLaunch.RealPath(path);
        var pending = path + ".pending"; StandardCliLaunch.RealPath(pending);
        await using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        { await JsonSerializer.SerializeAsync(file, value); await file.FlushAsync(); }
        File.Move(pending, path, overwrite: false);
    }

    private static void CreatePrivate(string path)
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
