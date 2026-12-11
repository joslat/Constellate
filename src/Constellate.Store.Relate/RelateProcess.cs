using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed record RelateProcessOptions(string BinaryPath, string DatabaseDirectory, TimeSpan? StartupTimeout = null);

/// <summary>Owns one authenticated local child and its driver. Never removes a store or another process.</summary>
public sealed class RelateProcess : IAsyncDisposable
{
    /// <summary>The lines of Relate's error output the run log keeps when it exits or fails to start.</summary>
    internal const int ErrorLinesKept = 40;
    private static readonly ConcurrentDictionary<string, bool> Described = new(StringComparer.Ordinal);
    private readonly Process child;
    private readonly ConcurrentQueue<string> diagnostics = new();
    private readonly ConcurrentQueue<string> errors = new();
    private bool disposed;
    private int stopping;
    public IDriver Driver { get; }
    public Uri BoltAddress { get; }
    public int ProcessId => child.Id;

    private RelateProcess(Process child, IDriver driver, Uri address)
    {
        this.child = child;
        Driver = driver;
        BoltAddress = address;
    }

    private const string NoHangUp = "/usr/bin/nohup";

    public static async Task<RelateProcess> StartAsync(RelateProcessOptions options, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        await VerifyBinaryAsync(options.BinaryPath, ct);
        Directory.CreateDirectory(options.DatabaseDirectory);
        using var portReservation = new TcpListener(IPAddress.Loopback, 0);
        portReservation.Start();
        var port = ((IPEndPoint)portReservation.LocalEndpoint).Port;
        portReservation.Stop();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        RunLog.Redact(password);
        var started = Stopwatch.GetTimestamp();
        // On a Mac and on Linux, Relate ignores a terminal's hang-up (issue 8). Closing the Terminal that started Constellate hangs up
        // every process it started, and Relate died at once, before the app, which handles the hang-up, could stop it. nohup only
        // sets that and starts Relate in its place (same process); output goes to the app's pipes, as before.
        var binary = Path.GetFullPath(options.BinaryPath);
        var ignoreHangUp = Platform.Current.Kind != SystemKind.Windows && File.Exists(NoHangUp);
        var start = new ProcessStartInfo(ignoreHangUp ? NoHangUp : binary)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true
        };
        if (ignoreHangUp) start.ArgumentList.Add(binary);
        foreach (var argument in new[] { "serve", "--database", Path.GetFullPath(options.DatabaseDirectory), "--bolt", port.ToString(System.Globalization.CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(argument);
        start.Environment["RELATE_AUTH"] = "constellate:" + password;
        var child = new Process { StartInfo = start };
        var address = new Uri($"bolt://127.0.0.1:{port}");
        var driver = GraphDatabase.Driver(address, AuthTokens.Basic("constellate", password),
            configuration => configuration.WithConnectionTimeout(TimeSpan.FromSeconds(1)).WithConnectionLivenessCheckTimeout(TimeSpan.Zero));
        var owner = new RelateProcess(child, driver, address);
        void Capture(object sender, DataReceivedEventArgs line)
        {
            if (line.Data is not null)
            {
                owner.diagnostics.Enqueue(line.Data.Replace(password, "[redacted]", StringComparison.Ordinal));
                while (owner.diagnostics.Count > 32) owner.diagnostics.TryDequeue(out _);
            }
        }
        void CaptureError(object sender, DataReceivedEventArgs line)
        {
            Capture(sender, line);
            if (line.Data is null) return;
            owner.errors.Enqueue(line.Data.Replace(password, "[redacted]", StringComparison.Ordinal));
            while (owner.errors.Count > ErrorLinesKept) owner.errors.TryDequeue(out _);
        }
        child.OutputDataReceived += Capture;
        child.ErrorDataReceived += CaptureError;
        // An exit the owner did not ask for is written to the run log with its code and the end of Relate's error output.
        child.EnableRaisingEvents = true;
        child.Exited += (_, _) =>
        {
            if (Volatile.Read(ref owner.stopping) != 0) return;
            int? code = null;
            try { code = child.ExitCode; } catch (InvalidOperationException) { }
            RunLog.Warn("relate", "exited", "Relate exited while the app still used it.", ("pid", SafeId(child)), ("port", port),
                ("exitCode", code), ("stderr", owner.ErrorTail()));
        };
        try
        {
            child.Start();
            RunLog.Info("relate", "start", "Relate was started.", ("pid", child.Id), ("port", port));
            child.BeginOutputReadLine(); child.BeginErrorReadLine();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(options.StartupTimeout ?? TimeSpan.FromSeconds(15));
            while (true)
            {
                timeout.Token.ThrowIfCancellationRequested();
                if (child.HasExited)
                    throw new InvalidOperationException("Relate exited during startup. " + string.Join(Environment.NewLine, owner.diagnostics));
                try
                {
                    await driver.VerifyConnectivityAsync().WaitAsync(timeout.Token);
                    RunLog.Info("relate", "ready", "Relate answered on its port.", ("pid", child.Id), ("port", port), ("ms", RunLog.Since(started)));
                    return owner;
                }
                catch (Neo4jException) { }
                await Task.Delay(75, timeout.Token);
            }
        }
        catch (Exception error)
        {
            int? code = null;
            try { if (child.HasExited) code = child.ExitCode; } catch (InvalidOperationException) { }
            Volatile.Write(ref owner.stopping, 1);
            if (error is OperationCanceledException && ct.IsCancellationRequested)
                RunLog.Info("relate", "start-cancelled", "Relate's start was cancelled.", ("port", port), ("ms", RunLog.Since(started)));
            else
                RunLog.Error("relate", "start-failed", "Relate did not become ready.", error, ("port", port), ("exitCode", code),
                    ("ms", RunLog.Since(started)), ("stderr", owner.ErrorTail()));
            await owner.DisposeAsync();
            throw;
        }
    }

    /// <summary>The end of Relate's error output, at most <see cref="ErrorLinesKept"/> lines, the password already removed.</summary>
    internal string ErrorTail() => string.Join("\n", errors);

    private static int? SafeId(Process process)
    {
        try { return process.Id; } catch (InvalidOperationException) { return null; }
    }

    public static async Task VerifyBinaryAsync(string path, CancellationToken ct = default)
    {
        var platform = Platform.Current.RuntimeKey;
        using var resource = typeof(RelateProcess).Assembly.GetManifestResourceStream("Constellate.Store.Relate.releases.json")
            ?? throw new InvalidOperationException("Missing pinned Relate release manifest.");
        using var manifest = await JsonDocument.ParseAsync(resource, cancellationToken: ct);
        if (!manifest.RootElement.GetProperty("platforms").TryGetProperty(platform, out var release))
            throw new PlatformNotSupportedException("No pinned Relate binary for this platform.");
        var expected = release.GetProperty("sha256").GetString()!;
        string hash;
        try
        {
            await using var file = File.OpenRead(path);
            hash = Convert.ToHexString(await SHA256.HashDataAsync(file, ct));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            RunLog.Error("relate", "binary-unreadable", "The Relate binary could not be read.", error, ("path", Path.GetFullPath(path)));
            throw;
        }
        var matches = hash.Equals(expected, StringComparison.OrdinalIgnoreCase);
        // Described once per binary in a run's log (a mismatch every time): the same binary is checked before every store it opens.
        var full = Path.GetFullPath(path);
        var level = matches ? RunLogLevel.Info : RunLogLevel.Error;
        if (RunLog.IsEnabled(level) && (!matches || Described.TryAdd(full, true)))
            RunLog.Write(level, "relate", "binary",
                matches ? "The Relate binary matches the pinned release." : "The Relate binary does not match the pinned release checksum.", null,
                ("path", full), ("platform", platform), ("sha256", hash.ToLowerInvariant()), ("matchesPin", matches ? "yes" : "no"),
                // "pinned" is the manifest's version for this checksum, not the binary's own --version (env.txt runs that).
                ("pinned", matches && manifest.RootElement.TryGetProperty("version", out var version) ? version.GetString() : "not reported"));
        if (!matches) throw new InvalidOperationException("Relate binary does not match the pinned release checksum.");
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;
        Volatile.Write(ref stopping, 1);
        try { await Driver.DisposeAsync(); }
        finally
        {
            try
            {
                if (!child.HasExited)
                {
                    child.Kill(entireProcessTree: true);
                    await child.WaitForExitAsync();
                    RunLog.Info("relate", "stopped", "Relate was stopped by its owner.", ("pid", child.Id), ("exitCode", child.ExitCode));
                }
                else RunLog.Info("relate", "stopped", "Relate had already exited.", ("pid", child.Id), ("exitCode", child.ExitCode),
                    ("stderr", ErrorTail()));
            }
            catch (InvalidOperationException) { /* Start failed before a child existed. */ }
            finally { child.Dispose(); }
        }
    }
}
