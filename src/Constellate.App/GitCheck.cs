using System.Diagnostics;

namespace Constellate.App;

/// <summary>
/// Git counts as present only when it answers. On a Mac without Apple's Command Line Tools, /usr/bin/git is a stub that only
/// offers to install them: the first run on a Mac (10 December 2026) logged git "/usr/bin/git" as found on such a Mac. Live mode
/// needs Git and the recorded run does not, so only live mode asks, and only Git's own answer (<c>git --version</c>, with a time
/// limit) counts. Asking the stub also opens Apple's offer to install the tools, which is what a Mac without them needs.
/// A check never fails the app: whatever goes wrong while asking counts as "did not answer".
/// </summary>
internal static class GitCheck
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    /// <summary>What to do when --workspace names a folder that is in no Git repository (issue 6), as the chooser says it.</summary>
    internal const string NotARepository = "--workspace needs a folder of a local Git repository, and this one is not in one. For a new " +
        "project, start Constellate without --workspace and choose Create workspace.";

    /// <summary>What to do when Git does not answer, for this system.</summary>
    internal static string WhatToDo => Platform.Current.Kind switch
    {
        SystemKind.MacOS => "Live mode needs Git, and Git did not answer. On a Mac it comes with Apple's Command Line Tools: " +
            "run xcode-select --install in Terminal, then start again.",
        SystemKind.Windows => "Live mode needs Git, and Git did not answer. Install Git for Windows (https://git-scm.com), then start again.",
        _ => "Live mode needs Git, and Git did not answer. Install it with your package manager, then start again."
    };

    internal static Task<bool> AnswersAsync(CancellationToken ct = default) => AnswersAsync("git", ["--version"], Limit, ct);

    /// <summary>
    /// True only when the check ran and Git did not answer: what a failure message may then say. False when Git answered, or
    /// when <paramref name="ct"/> stopped the check first (closing the window does not wait for Git).
    /// </summary>
    internal static async Task<bool> SurelyMissingAsync(CancellationToken ct, string program = "git")
    {
        if (ct.IsCancellationRequested) return false;
        try { return !await AnswersAsync(program, ["--version"], Limit, ct).ConfigureAwait(false) && !ct.IsCancellationRequested; }
        catch (OperationCanceledException) { return false; }
    }

    /// <summary>True when <paramref name="program"/> starts and exits with 0 within <paramref name="limit"/>. Its output is read
    /// and dropped; it is stopped when the limit passes. Only <paramref name="ct"/> ends it with an exception.</summary>
    internal static async Task<bool> AnswersAsync(string program, IReadOnlyList<string> arguments, TimeSpan limit, CancellationToken ct)
    {
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        Process? child;
        try { child = Process.Start(start); }
        catch (Exception error) when (error is not OutOfMemoryException) { return false; }
        if (child is null) return false;
        using (child)
        {
            var output = child.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var errors = child.StandardError.ReadToEndAsync(CancellationToken.None);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(limit);
            try
            {
                await child.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
                return child.ExitCode == 0;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return false; }
            catch (Exception error) when (error is not (OutOfMemoryException or OperationCanceledException)) { return false; }
            finally
            {
                try { if (!child.HasExited) child.Kill(entireProcessTree: true); }
                catch (Exception error) when (error is not OutOfMemoryException) { /* It ended, or it cannot be stopped: nothing more to do. */ }
                try { await Task.WhenAll(output, errors).WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException) { }
            }
        }
    }
}
