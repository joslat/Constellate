using System.Globalization;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

internal static class ProcessFailureOutput
{
    internal static async Task ObserveAsync(Func<Task> action, ITestOutputHelper output)
    {
        try { await action(); }
        catch (Exception error)
        {
            try
            {
                if (LocalProcessFailureObservation.TryRead(error) is { } observation) output.WriteLine(Format(observation));
            }
            catch { /* Test output cannot replace the original failure. */ }
            throw;
        }
    }

    internal static string Format(LocalProcessFailureObservation observation)
    {
        static string Value<T>(T? value) where T : struct => value is { } present
            ? Convert.ToString(present, CultureInfo.InvariantCulture) ?? "not reported" : "not reported";
        return "Local process failure observation v1 " +
            $"start-enter-ms={Value(observation.StartEnteredMs)} start-return-ms={Value(observation.StartReturnedMs)} " +
            $"failure-observed-ms={Value(observation.FailureObservedMs)} caller-cancel={Value(observation.CallerCancellationRequested)} linked-cancel={Value(observation.LinkedCancellationRequested)} " +
            $"stdout-at-failure={Value(observation.StdoutAtFailure)} stderr-at-failure={Value(observation.StderrAtFailure)} write-at-failure={Value(observation.WriteAtFailure)} exit-at-failure={Value(observation.ExitAtFailure)} " +
            $"cleanup-enter-ms={Value(observation.CleanupEnteredMs)} exited-before-stop={Value(observation.ExitedBeforeStop)} stop-requested={Value(observation.StopRequested)} " +
            $"cleanup-finished-ms={Value(observation.CleanupFinishedMs)} cleanup-joined={Value(observation.CleanupJoined)} " +
            $"stdout-after-cleanup={Value(observation.StdoutAfterCleanup)} stderr-after-cleanup={Value(observation.StderrAfterCleanup)} write-after-cleanup={Value(observation.WriteAfterCleanup)} " +
            $"exit-after-cleanup={Value(observation.ExitAfterCleanup)} reap-after-cleanup={Value(observation.ReapAfterCleanup)} exit-code={Value(observation.ExitCode)}";
    }
}
