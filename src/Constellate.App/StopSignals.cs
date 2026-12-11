using System.Runtime.InteropServices;

namespace Constellate.App;

/// <summary>
/// A stop signal ends the app the way closing its window does. On macOS and Linux, SIGTERM (kill, a logout) and SIGHUP (the
/// Terminal window that started the app was closed) otherwise end the process at once: no stop line in the run log, and the
/// Relate child left running (the first run on a Mac, 11 December 2026). The first signal cancels the run, which closes the
/// windows, stops the sessions, the mind host and every Relate child, and writes the stop line. A second stop signal is left to
/// the system, which ends the process at once. Ctrl+C (SIGINT) keeps its own handler in <see cref="Program"/>.
/// </summary>
internal sealed class StopSignals : IDisposable
{
    private readonly CancellationTokenSource cancellation;
    private readonly List<PosixSignalRegistration> registrations = [];
    private int received;

    /// <summary>The signals handled here: none on Windows, where closing a console or logging off reaches the app another way.</summary>
    internal static IReadOnlyList<PosixSignal> Signals { get; } =
        Platform.Current.Kind == SystemKind.Windows ? [] : [PosixSignal.SIGTERM, PosixSignal.SIGHUP];

    /// <param name="register">False in tests: <see cref="Handle"/> is then called directly.</param>
    internal StopSignals(CancellationTokenSource cancellation, bool register = true)
    {
        this.cancellation = cancellation;
        if (!register) return;
        foreach (var signal in Signals) registrations.Add(PosixSignalRegistration.Create(signal, Handle));
    }

    internal void Handle(PosixSignalContext context)
    {
        if (Interlocked.Exchange(ref received, 1) != 0)
        {
            RunLog.Warn("app", "stop-signal", "A second stop signal (" + context.Signal + "): the system ends the app now.",
                ("signal", context.Signal.ToString()));
            return;
        }
        context.Cancel = true;
        RunLog.Info("app", "stop-signal", "The system asked the app to stop (" + context.Signal + "); it closes as if its window were closed.",
            ("signal", context.Signal.ToString()));
        try { cancellation.Cancel(); }
        catch (AggregateException) { /* The retained operation still owns its cancellation and close. */ }
    }

    public void Dispose()
    {
        foreach (var registration in registrations) registration.Dispose();
        registrations.Clear();
    }
}
