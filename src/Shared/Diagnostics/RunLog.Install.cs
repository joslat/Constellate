namespace Constellate.Shared;

/// <summary>
/// The half of <see cref="RunLog"/> that installs a <see cref="RunLogFile"/>, in the assemblies that link the whole folder (the
/// app, the mind host, the store). <c>RunLog.cs</c> alone is the writer's half: an assembly that only registers a secret or
/// writes a line (the Budget library) links that file and needs nothing else.
/// </summary>
internal static partial class RunLog
{
    /// <summary>The file this copy installed, when it is the app's copy; null elsewhere and when nothing is installed.</summary>
    internal static RunLogFile? Current { get; private set; }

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
