using System.Diagnostics;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Git counts only when it answers (the first run on a Mac, 11 December 2026: a Mac without Apple's Command Line Tools has a
/// /usr/bin/git stub, which the start log reported as found). Git itself stands in for each case: it answers, fails, or waits.
/// </summary>
public sealed class GitCheckTests
{
    [Fact]
    public async Task GitThatAnswersCounts() =>
        Assert.True(await GitCheck.AnswersAsync("git", ["--version"], GitCheck.Limit, CancellationToken.None));

    [Fact]
    public async Task AMissingProgramDoesNotCount() =>
        Assert.False(await GitCheck.AnswersAsync("constellate-no-such-git-" + Guid.NewGuid().ToString("N"), ["--version"], GitCheck.Limit,
            CancellationToken.None));

    [Fact]
    public async Task AProgramThatFailsDoesNotCount() =>
        Assert.False(await GitCheck.AnswersAsync("git", ["--constellate-no-such-option"], GitCheck.Limit, CancellationToken.None));

    [Fact]
    public async Task AProgramThatDoesNotAnswerInTimeIsStoppedAndDoesNotCount()
    {
        // git hash-object --stdin waits for input that never comes.
        var clock = Stopwatch.StartNew();
        Assert.False(await GitCheck.AnswersAsync("git", ["hash-object", "--stdin"], TimeSpan.FromMilliseconds(500), CancellationToken.None));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(8), "the time limit stops the wait");
    }

    [Fact]
    public void WhatToDoNamesTheStepForThisSystem()
    {
        Assert.StartsWith("Live mode needs Git, and Git did not answer.", GitCheck.WhatToDo);
        if (OperatingSystem.IsMacOS()) Assert.Contains("xcode-select --install", GitCheck.WhatToDo);
        else if (OperatingSystem.IsWindows()) Assert.Contains("https://git-scm.com", GitCheck.WhatToDo);
        else Assert.Contains("package manager", GitCheck.WhatToDo);
    }

    [Fact]
    public async Task OnlyAGitThatSurelyDidNotAnswerCountsAsMissing()
    {
        Assert.False(await GitCheck.SurelyMissingAsync(CancellationToken.None));
        Assert.True(await GitCheck.SurelyMissingAsync(CancellationToken.None, "constellate-no-such-git-" + Guid.NewGuid().ToString("N")));
    }

    [Fact]
    public async Task ACheckStoppedByClosingTheWindowSaysNothingAboutGitAndThrowsNothing()
    {
        using var closed = new CancellationTokenSource();
        await closed.CancelAsync();
        Assert.False(await GitCheck.SurelyMissingAsync(closed.Token, "constellate-no-such-git-" + Guid.NewGuid().ToString("N")));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GitCheck.AnswersAsync("git", ["hash-object", "--stdin"], GitCheck.Limit, closed.Token));
    }
}
