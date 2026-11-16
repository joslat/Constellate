using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed record RelateProcessOptions(string BinaryPath, string DatabaseDirectory, TimeSpan? StartupTimeout = null);

/// <summary>Owns one authenticated local child and its driver. Never removes a store or another process.</summary>
public sealed class RelateProcess : IAsyncDisposable
{
    private readonly Process child;
    private readonly ConcurrentQueue<string> diagnostics = new();
    private bool disposed;
    public IDriver Driver { get; }
    public Uri BoltAddress { get; }
    public int ProcessId => child.Id;

    private RelateProcess(Process child, IDriver driver, Uri address)
    {
        this.child = child;
        Driver = driver;
        BoltAddress = address;
    }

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
        var start = new ProcessStartInfo(Path.GetFullPath(options.BinaryPath))
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true
        };
        foreach (var argument in new[] { "serve", "--database", Path.GetFullPath(options.DatabaseDirectory), "--bolt", port.ToString(System.Globalization.CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(argument);
        start.Environment["RELATE_AUTH"] = "constellate:" + password;
        var child = new Process { StartInfo = start };
        var address = new Uri($"bolt://127.0.0.1:{port}");
        var driver = GraphDatabase.Driver(address, AuthTokens.Basic("constellate", password),
            configuration => configuration.WithConnectionTimeout(TimeSpan.FromSeconds(1)));
        var owner = new RelateProcess(child, driver, address);
        void Capture(object sender, DataReceivedEventArgs line)
        {
            if (line.Data is not null)
            {
                owner.diagnostics.Enqueue(line.Data.Replace(password, "[redacted]", StringComparison.Ordinal));
                while (owner.diagnostics.Count > 32) owner.diagnostics.TryDequeue(out _);
            }
        }
        child.OutputDataReceived += Capture;
        child.ErrorDataReceived += Capture;
        try
        {
            child.Start();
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
                    return owner;
                }
                catch (Neo4jException) { }
                await Task.Delay(75, timeout.Token);
            }
        }
        catch
        {
            await owner.DisposeAsync();
            throw;
        }
    }

    public static async Task VerifyBinaryAsync(string path, CancellationToken ct = default)
    {
        var architecture = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture;
        var expected = (OperatingSystem.IsWindows(), OperatingSystem.IsMacOS(), architecture) switch
        {
            (true, _, System.Runtime.InteropServices.Architecture.X64) => "08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A",
            (false, true, System.Runtime.InteropServices.Architecture.X64) => "71B161136572A32DB175C4EF61F7F9299868A30B7EC356A57D006841CCD84137",
            (false, true, System.Runtime.InteropServices.Architecture.Arm64) => "31C02DEB4C577B84E060E3EA51E0C96A54EF8E94DCB05559DC126432E6BC864C",
            (false, false, System.Runtime.InteropServices.Architecture.X64) => "2CA69BD6440D25B78C1677D11C0E3F2F5722601A4984475B331ABC0A4F9FED2A",
            (false, false, System.Runtime.InteropServices.Architecture.Arm64) => "6D8D37530070F238AC5578C1A6C69C737D7BD919B89E43CE2B631B612E8F9303",
            _ => throw new PlatformNotSupportedException("No pinned Relate 1.0.1 binary for this platform.")
        };
        await using var file = File.OpenRead(path);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, ct));
        if (hash != expected) throw new InvalidOperationException("Relate binary does not match the pinned 1.0.1 release checksum.");
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true;
        try { await Driver.DisposeAsync(); }
        finally
        {
            try
            {
                if (!child.HasExited)
                {
                    child.Kill(entireProcessTree: true);
                    await child.WaitForExitAsync();
                }
            }
            catch (InvalidOperationException) { /* Start failed before a child existed. */ }
            finally { child.Dispose(); }
        }
    }
}
