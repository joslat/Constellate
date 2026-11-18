using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Constellate.Budget;

internal sealed record OwnedUsageExit<T>(T? Value, bool Started, bool Exited, bool PipesClosed, int? ExitCode, bool ForcedTermination) where T : class;

/// <summary>The concrete process/pipe settlement shared by the two control-only readers.</summary>
internal static class OwnedUsageProcess
{
    internal static ProcessStartInfo StartInfo(string executable, string cwd, IReadOnlyList<string> prefix, IEnumerable<string> arguments)
    {
        var info = new ProcessStartInfo(executable) { WorkingDirectory = cwd, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = new UTF8Encoding(false, true),
            StandardErrorEncoding = new UTF8Encoding(false, true) };
        foreach (var argument in prefix.Concat(arguments)) info.ArgumentList.Add(argument);
        return info;
    }

    internal static async Task<OwnedUsageExit<T>> Run<T>(ProcessStartInfo start,
        Func<StreamReader, StreamWriter, Task<T>> exchange, Action requireBudget, CancellationToken token, TimeSpan closeGrace) where T : class
    {
        using var child = new Process { StartInfo = start };
        Task? exit = null; Task? stderr = null; Task<T>? stdout = null; T? value = null;
        var started = false; var forced = false; var settled = false;
        try
        {
            requireBudget();
            if (!child.Start()) throw new IOException("Owned usage process did not start.");
            started = true; exit = child.WaitForExitAsync();
            requireBudget();
            stderr = DrainErrors(child.StandardError); stdout = exchange(child.StandardOutput, child.StandardInput);
            await Task.WhenAll(stdout, stderr, exit).WaitAsync(token);
            requireBudget(); value = await stdout;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { }
        finally
        {
            if (started)
            {
                try { child.StandardInput.Close(); } catch (Exception error) when (error is not OutOfMemoryException) { }
                var original = Task.WhenAll(exit!, (Task?)stdout ?? Task.CompletedTask, stderr ?? Task.CompletedTask);
                try { await original.WaitAsync(closeGrace); }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    try { if (!child.HasExited) { forced = true; child.Kill(entireProcessTree: true); } } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    try { child.StandardOutput.Dispose(); } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    try { child.StandardError.Dispose(); } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                    try { await original; } catch (Exception failure) when (failure is not OutOfMemoryException) { }
                }
                settled = exit!.IsCompletedSuccessfully && stdout?.IsCompletedSuccessfully is true && stderr?.IsCompletedSuccessfully is true;
            }
        }
        var exited = started && exit!.IsCompletedSuccessfully;
        int? code = exited ? child.ExitCode : null;
        try { requireBudget(); } catch (Exception error) when (error is not OutOfMemoryException) { value = null; }
        return new(settled && !forced && code == 0 ? value : null, started, exited,
            stdout?.IsCompleted is true && stderr?.IsCompleted is true, code, forced);
    }

    private static async Task DrainErrors(StreamReader reader)
    {
        var buffer = new char[4096]; var total = 0; int read;
        while ((read = await reader.ReadAsync(buffer)) != 0)
            if ((total += read) > 65_536) throw new InvalidDataException("Owned usage diagnostics exceeded their bound.");
    }
}

internal sealed class UsageJsonLines(StreamReader reader)
{
    private int total; private int count;
    internal async Task<JsonElement?> Read(CancellationToken ct)
    {
        var line = new StringBuilder(); var one = new char[1];
        while (true)
        {
            var read = await reader.ReadAsync(one.AsMemory(), ct);
            if (read == 0) { if (line.Length != 0) throw new InvalidDataException("Truncated usage frame."); return null; }
            if (++total > 262_144 || line.Length >= 65_536) throw new InvalidDataException("Usage output exceeded its bound.");
            if (one[0] == '\n') break;
            line.Append(one[0]);
        }
        if (++count > 128) throw new InvalidDataException("Too many usage frames.");
        using var document = JsonDocument.Parse(line.ToString(), new JsonDocumentOptions { MaxDepth = 16 });
        QuotaJson.ValidateStructure(document.RootElement);
        return document.RootElement.Clone();
    }
}
