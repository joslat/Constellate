using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        RelateProcess? process = null; RelateMindStore? store = null;
        int? pid = null; bool? disposeReturned = null;
        var passed = false; var stage = "arguments"; var elapsed = Stopwatch.StartNew();
        try
        {
            if (args is not ["--root", var root, "--relate", var binary] ||
                !Path.IsPathFullyQualified(root) || !Path.IsPathFullyQualified(binary)) throw new InvalidDataException();
            FreshPrivateRoot(root);
            stage = "production-start"; elapsed.Restart();
            process = await RelateProcess.StartAsync(new(binary, Path.Combine(root, "store")));
            pid = process.ProcessId;
            Report(new { Stage = stage, ElapsedMilliseconds = elapsed.ElapsedMilliseconds, ProcessId = pid });
            stage = "production-open"; elapsed.Restart();
            store = await RelateMindStore.OpenAsync(process.Driver,
                new("idle-lab", Bootstrap: new("Idle regression", [], [new(HarnessId.Codex, "Authored lab fixture")])));
            // One authored fixture event, not evidence of a real harness/model session.
            var seed = new SceneEvent(0, "idle-lab-start", DateTimeOffset.UtcNow, "idle-lab", "idle-session",
                HarnessId.Codex, SceneKind.SessionStarted, Observed.Reported, JsonSerializer.SerializeToElement(new { }));
            await store.RecordAsync(seed, new("idle-lab", "idle-session", HarnessId.Codex,
                "idle-fixture", Observed.Observed, EventCapabilities.Lifecycle), default);
            stage = "initial-read"; elapsed.Restart();
            var first = await store.ReadEventsAsync(0, 100, default);
            if (first.Items.Count != 1) throw new InvalidDataException();
            var canonical = JsonSerializer.Serialize(first, SceneEventJson.Options);
            Report(new { Stage = stage, ElapsedMilliseconds = elapsed.ElapsedMilliseconds, Items = first.Items.Count, ProcessId = pid });
            stage = "idle"; elapsed.Restart();
            Report(new { Stage = "idle-start", PlannedMilliseconds = 360000, ProcessId = pid });
            await Task.Delay(TimeSpan.FromMinutes(6)); // No probe-initiated calls; internal activity is unobserved.
            Report(new { Stage = stage, ElapsedMilliseconds = elapsed.ElapsedMilliseconds, ProcessId = pid });
            stage = "first-late-read"; elapsed.Restart();
            var late = await store.ReadEventsAsync(0, 100, default); // Same owner/store/query. No reopen or retry.
            passed = JsonSerializer.Serialize(late, SceneEventJson.Options) == canonical;
            Report(new { Stage = stage, ElapsedMilliseconds = elapsed.ElapsedMilliseconds, Items = late.Items.Count, CanonicalPageEqual = passed, ProcessId = pid });
        }
        catch (Exception error) { Failure(stage, elapsed.ElapsedMilliseconds, error); }
        finally
        {
            try
            {
                if (store is not null)
                    try { await store.DisposeAsync(); } catch (Exception error) { passed = false; Failure("store-dispose", null, error); }
            }
            finally
            {
                if (process is not null)
                {
                    elapsed.Restart();
                    try { await process.DisposeAsync(); disposeReturned = true; }
                    catch (Exception error) { passed = false; disposeReturned = false; Failure("production-dispose", elapsed.ElapsedMilliseconds, error); }
                }
                Report(new { Stage = "complete", Passed = passed, ProcessId = pid, ProductionDisposeReturned = disposeReturned,
                    PrivateOriginalWaitAndDrains = "not reported by public API", SyntheticFixture = true, ModelCalled = false, CauseConfirmed = false });
            }
        }
        return passed ? 0 : 1;
    }
    private static void Failure(string stage, long? milliseconds, Exception error)
    {
        try
        {
            var type = error.GetType().Name;
            if (type is not ("ServiceUnavailableException" or "SessionExpiredException" or "ClientException" or "TransientException" or
                "DatabaseException" or "AuthenticationException" or "InvalidDataException" or "InvalidOperationException" or
                "IOException" or "OperationCanceledException" or "TaskCanceledException" or "MindStoreException")) type = "other";
            var code = (error as Neo4jException)?.Code;
            if (code is not null && (code.Length > 128 || !Regex.IsMatch(code, "^[A-Za-z0-9._-]+$"))) code = null;
            Report(new { Stage = stage, Passed = false, ElapsedMilliseconds = milliseconds, ErrorType = type, ErrorCode = code });
        }
        catch { }
    }
    private static void Report(object value) { try { Console.WriteLine(JsonSerializer.Serialize(value)); } catch { } }
    private static void FreshPrivateRoot(string path)
    {
        for (string? p = Path.GetFullPath(path); p is not null; p = Path.GetDirectoryName(p))
            if (Path.Exists(p) && (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException();
        if (Path.Exists(path)) throw new InvalidDataException();
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent(); var sid = identity.User ?? throw new InvalidOperationException();
            var acl = new DirectorySecurity(); acl.SetOwner(sid); acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            FileSystemAclExtensions.Create(new DirectoryInfo(path), acl);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}