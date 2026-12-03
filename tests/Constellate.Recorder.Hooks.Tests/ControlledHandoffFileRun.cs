using System.IO.Pipes;
using System.Net.Sockets;
using System.Text;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>One test-owned actual Run/control pipe; every original is released and joined on assertion failure.</summary>
internal sealed class ControlledHandoffFileRun : IAsyncDisposable
{
    internal ClaudeHandoffRun Run { get; }
    internal Task<ClaudeHandoffResult> Original { get; }
    private readonly NamedPipeServerStream pipe;
    private readonly Task connection;
    private StreamWriter? writer;
    private bool released;
    private ControlledHandoffFileRun(ClaudeHandoffRun run, NamedPipeServerStream pipe, CancellationToken ct)
    {
        Run = run; this.pipe = pipe;
        connection = pipe.WaitForConnectionAsync();
        Original = run.ExecuteAsync(ct);
    }
    internal static async Task<ControlledHandoffFileRun> StartAsync(ControlledHandoffFileFixture fixture,
        ClaudeHandoffOptions options, CancellationToken ct)
    {
        var run = await ClaudeHandoffRun.PrepareAsync(options, ct);
        try
        {
            var pipe = new NamedPipeServerStream(fixture.ControlPipe, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            return new(run, pipe, ct);
        }
        catch { await run.DisposeAsync(); throw; }
    }
    internal async Task WaitReadyAsync(CancellationToken ct)
    {
        var admitted = await Task.WhenAny(connection, Original).WaitAsync(ct);
        if (!ReferenceEquals(admitted, connection)) { await Original; throw new InvalidDataException("fixture:original-ended-before-hold"); }
        await connection;
        using var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, leaveOpen: true);
        if (await reader.ReadLineAsync(ct) != "ready") throw new InvalidDataException("fixture:held-original-unconfirmed");
        writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true);
    }
    internal async Task ReleaseAsync()
    {
        if (released) return;
        // An intentionally rejected native frame may already have stopped this exact original.
        // Only its positively closed/drained result makes the later control write unnecessary.
        if (Original.IsCompletedSuccessfully && (await Original).Process is { ChildClosed: true, PipesDrained: true })
        { released = true; return; }
        if (!connection.IsCompletedSuccessfully || !pipe.IsConnected) return;
        released = true;
        writer ??= new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true);
        try { await writer.WriteLineAsync("release"); await writer.FlushAsync(); }
        finally { try { writer.Dispose(); } finally { writer = null; } }
    }
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!connection.IsCompleted) await Task.WhenAny(connection, Original);
            await ReleaseAsync();
        }
        finally
        {
            try { writer?.Dispose(); }
            finally
            {
                writer = null; pipe.Dispose();
                try { await connection; }
                catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException) { }
                catch (SocketException error) when (error.SocketErrorCode == SocketError.OperationAborted) { }
                finally
                {
                    try { await Original; }
                    finally { await Run.DisposeAsync(); }
                }
            }
        }
    }
}
