namespace Constellate.Mind.Host;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var init = args is ["init", "--workspace", _];
        var direct = args is ["bridge", "--connection", _];
        var environment = args is ["bridge", "--connection-env", _];
        var owned = args is ["bridge-owned", "--connection-env", _];
        if (!init && !direct && !environment && !owned)
        {
            await Console.Error.WriteLineAsync("Usage: Constellate.Mind.Host init --workspace PATH | bridge --connection PATH | bridge --connection-env NAME | bridge-owned --connection-env NAME");
            return 2;
        }
        using var shutdown = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, eventArgs) => { eventArgs.Cancel = true; shutdown.Cancel(); };
        Console.CancelKeyPress += cancel;
        try
        {
            if (init)
            {
                var plan = await WorkspaceInitialization.PlanAsync(args[2], shutdown.Token);
                await plan.ApplyAsync(shutdown.Token);
                shutdown.Token.ThrowIfCancellationRequested();
                await Console.Out.WriteLineAsync("configured_unbound");
            }
            else
            {
                var path = environment || owned ? ConnectionFromEnvironment(args[2]) : args[2];
                if (owned) await OwnedStdioBridge.RunAsync(path, shutdown.Token);
                else await StdioBridge.RunAsync(path, shutdown.Token);
            }
            return 0;
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
            if (!init) return 0;
            await Console.Error.WriteLineAsync("init_cancelled");
            return 1;
        }
        catch (Exception)
        {
            await Console.Error.WriteLineAsync(init ? "init_failed" : "bridge_start_failed");
            return 1;
        }
        finally { Console.CancelKeyPress -= cancel; }
    }

    private static string ConnectionFromEnvironment(string name)
    {
        if (name.Length is < 1 or > 128 || !(char.IsAsciiLetter(name[0]) || name[0] == '_') ||
            name.Any(character => !(char.IsAsciiLetterOrDigit(character) || character == '_')))
            throw new InvalidDataException("invalid_handoff");
        var value = Environment.GetEnvironmentVariable(name);
        if (value is null || value.Length is < 1 or > 8192 || value.Any(char.IsControl) || !Path.IsPathFullyQualified(value))
            throw new InvalidDataException("invalid_handoff");
        return value;
    }
}
