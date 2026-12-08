using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class ChatResumeTests
{
    /// <summary>
    /// A coding session whose test-command guard did not answer as it must before the launch is started without Bash, and the
    /// launcher's result says so (<see cref="ClaudeBriefResult.TestsOff"/>). The window then says it beside Start session…, after
    /// what it says of the process: "Running tests is off for this session: the test-command guard did not start." The result is the
    /// launcher's own record type, given to the window's own start path in place of a launch; what the window shows for it is under test.
    /// </summary>
    [AvaloniaFact]
    public async Task WhenTheLaunchSaysTestsAreOffTheWindowSaysSoBesideStartSession()
    {
        const string Words = "Write the importer and run its tests.";
        await using var chat = await Chat.OpenAsync(output);
        var owner = chat.Owner;
        var request = owner.CaptureBrief(Words, ClaudeBriefModel.Sonnet);
        Assert.False(request.RuleReadOnly);
        var launch = new TaskCompletionSource<OwnedBriefOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        ((Dictionary<string, Task<OwnedBriefOutcome>>)GetField(owner, "briefAttempts")!)[request.Task.SessionId] = launch.Task;
        Begin(chat, request);
        var line = Find<TextBlock>(chat.Window, "OwnedSessionStatus");
        Assert.DoesNotContain(ChatBoxPresentation.TestsOff, line.Text ?? "", StringComparison.Ordinal);

        launch.SetResult(new OwnedBriefOutcome(request.Task.TaskId, request.Task.SessionId,
            new ClaudeBriefResult(StandardCliOutcome.Completed, StartRecorded: true, EndRecorded: true, ExitCode: 0, ReportedModel: null,
                ResultSucceeded: true, ClientCostUsd: null, CleanupConfirmed: true) { TestsOff = true }));
        await chat.UntilAsync(() => line.Text?.Contains(ChatBoxPresentation.TestsOff, StringComparison.Ordinal) == true,
            "the window said running tests is off");
        Assert.Equal("Running tests is off for this session: the test-command guard did not start.", ChatBoxPresentation.TestsOff);
        Assert.Equal("Claude Code process exited with code 0. " + ChatBoxPresentation.TestsOff, line.Text);
        Assert.True(line.IsEffectivelyVisible);
    }
}
