namespace Constellate.Shared;

/// <summary>How much the run log keeps. <see cref="Off"/> keeps nothing.</summary>
internal enum RunLogLevel { Debug = 0, Info = 1, Warn = 2, Error = 3, Off = 4 }

/// <summary>
/// The run log (docs/cross-platform/diagnostics.md): one JSON line per event, written by the app, the mind host and the store
/// into one file per run, so a run on any system can be read afterwards. It is a no-op until the app installs a
/// <see cref="RunLogFile"/>: tests and libraries stay silent unless a test turns it on.
/// <para>Each assembly compiles its own copy of this file, as it does the platform layer. The copies meet through one AppContext
/// slot that holds only framework types, so an event the store writes lands in the file the app opened.</para>
/// <para>Never pass a rule's or memory item's words, chat text, a brief, a prompt, file contents, a key, a token or an
/// authorization header. Paths are fine: the file writes the home folder as <c>~</c> and never the user's name.</para>
/// </summary>
internal static class RunLog
{
    /// <summary>The environment switch that overrides the level: debug, info, warn or off.</summary>
    internal const string LevelVariable = "CONSTELLATE_LOG";

    private const string Slot = "Constellate.RunLog";

    // What the installed file offers every copy: is a level kept; write one event; never write this secret.
    private static Tuple<Func<int, bool>, Action<int, string, string, string, KeyValuePair<string, object?>[], Exception?>, Action<string>>? Sink =>
        AppContext.GetData(Slot) as Tuple<Func<int, bool>, Action<int, string, string, string, KeyValuePair<string, object?>[], Exception?>, Action<string>>;

    /// <summary>The file this copy installed, when it is the app's copy; null elsewhere and when nothing is installed.</summary>
    internal static RunLogFile? Current { get; private set; }

    internal static bool IsEnabled(RunLogLevel level) => level != RunLogLevel.Off && Sink is { } sink && sink.Item1((int)level);

    internal static void Debug(string area, string evt, string msg, params ReadOnlySpan<(string Key, object? Value)> data) =>
        Write(RunLogLevel.Debug, area, evt, msg, null, data);

    /// <summary>An event. A data entry named "ms" is written as the event's duration.</summary>
    internal static void Info(string area, string evt, string msg, params ReadOnlySpan<(string Key, object? Value)> data) =>
        Write(RunLogLevel.Info, area, evt, msg, null, data);

    internal static void Warn(string area, string evt, string msg, params ReadOnlySpan<(string Key, object? Value)> data) =>
        Write(RunLogLevel.Warn, area, evt, msg, null, data);

    /// <summary>An error, with the exception's type, message and stack when there is one. The file is flushed at once.</summary>
    internal static void Error(string area, string evt, string msg, Exception? error, params ReadOnlySpan<(string Key, object? Value)> data) =>
        Write(RunLogLevel.Error, area, evt, msg, error, data);

    internal static void Write(RunLogLevel level, string area, string evt, string msg, Exception? error,
        params ReadOnlySpan<(string Key, object? Value)> data)
    {
        if (level == RunLogLevel.Off || Sink is not { } sink || !sink.Item1((int)level)) return;
        var entries = new KeyValuePair<string, object?>[data.Length];
        for (var index = 0; index < data.Length; index++) entries[index] = KeyValuePair.Create(data[index].Key, data[index].Value);
        try { sink.Item2((int)level, area, evt, msg, entries, error); }
        // The log never stops the app: a full disk or a closed file loses the line, nothing else.
        catch (Exception failure) when (failure is IOException or ObjectDisposedException or UnauthorizedAccessException) { }
    }

    /// <summary>A value that is never written, whoever writes it: a password or token this process made. Short values are ignored.</summary>
    internal static void Redact(string? secret)
    {
        if (!string.IsNullOrEmpty(secret) && Sink is { } sink) sink.Item3(secret);
    }

    /// <summary>The time since <paramref name="started"/> in milliseconds, for an "ms" entry.</summary>
    internal static double Since(long started) => Math.Round(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, 1);

    /// <summary>The level CONSTELLATE_LOG names, or null when it is unset or names none.</summary>
    internal static RunLogLevel? ParseLevel(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "debug" => RunLogLevel.Debug,
        "info" => RunLogLevel.Info,
        "warn" or "warning" => RunLogLevel.Warn,
        "off" or "none" => RunLogLevel.Off,
        _ => null
    };

    /// <summary>The level in force: CONSTELLATE_LOG when it names one, else info while "Write a run log" is on, else off.</summary>
    internal static RunLogLevel ResolveLevel(string? variable, bool writeRunLog) =>
        ParseLevel(variable) ?? (writeRunLog ? RunLogLevel.Info : RunLogLevel.Off);

    /// <summary>
    /// Makes <paramref name="file"/> the run log of this process, for every assembly's copy, until the result is disposed; the
    /// one installed before is then restored. The app does this once at startup; a test that reads the log does it around its run.
    /// </summary>
    internal static IDisposable Install(RunLogFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var previousSink = AppContext.GetData(Slot);
        var previousFile = Current;
        AppContext.SetData(Slot, Tuple.Create<Func<int, bool>, Action<int, string, string, string, KeyValuePair<string, object?>[], Exception?>, Action<string>>(
            level => file.Keeps((RunLogLevel)level),
            (level, area, evt, msg, data, error) => file.Write((RunLogLevel)level, area, evt, msg, data, error),
            file.AddSecret));
        Current = file;
        EventHandler flush = (_, _) => file.Flush();
        AppDomain.CurrentDomain.ProcessExit += flush;
        return new Restore(() =>
        {
            AppDomain.CurrentDomain.ProcessExit -= flush;
            AppContext.SetData(Slot, previousSink);
            Current = previousFile;
            file.Flush();
        });
    }

    private sealed class Restore(Action restore) : IDisposable
    {
        private int disposed;
        public void Dispose() { if (Interlocked.Exchange(ref disposed, 1) == 0) restore(); }
    }
}
