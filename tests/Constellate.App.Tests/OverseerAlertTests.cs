using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// No limit on the Overseer's messages, and an alert when they bring no progress (the owner, 8 December, after the final take:
/// "no limit on messages. and if a lot are needed we can raise an alert with the user"). In a live selected workspace with the
/// product's own store, host, launcher, hooks and window; the Claude Code process is <see cref="ControlledOwnedClaudeChild"/>,
/// which ticks PLAN.md only as the test tells it to. The run log is installed for the process, so these tests run alone.
/// </summary>
[Collection(RunLogProcessCollection.Name)]
public sealed class OverseerAlertTests(ITestOutputHelper output)
{
    private const string Brief = "Build the importer and the exporter.";
    private const string NoProgress = "The Overseer sent 3 follow-ups and no step was ticked, so it stopped.";
    private const string Done = "Keep going ended: every step in PLAN.md is ticked.";

    private static string Plan(params bool[] ticked)
    {
        string[] words = ["Write the importer", "Write the exporter", "Add the tests"];
        return string.Concat(words.Take(ticked.Length).Select((step, index) => "- [" + (ticked[index] ? "x" : " ") + "] " + step + "\n"));
    }

    /// <summary>
    /// Under the workspace permission the session writes its plan and then ticks nothing. After three follow-ups with no new tick
    /// the Overseer stops sending to it and says so in the header and in the session's Conversation, with Continue and Take over,
    /// and the run log has the stop, its reason "no progress", and the alert. Take over opens the chat at its message box and
    /// clears the alert there and under the header; Continue, still in the Inspector, is the owner's click: a new permission for
    /// this session, recorded on each message it carries and in the run log, and the Overseer sends again at once. The session
    /// then ticks every step. No message carries a word the fixed template does not.
    /// </summary>
    [AvaloniaFact]
    public async Task ThreeFollowUpsWithNoTickStopTheOverseerWithAnAlertTakeOverAndContinueAreYoursAndTheRunLogSaysSo()
    {
        using var folder = new RunLogTests.Folder();
        RunLogFile file;
        string session;
        OverseerPlanTests.PlanWork? opened = null;
        try
        {
            using (var run = AppRunLog.Start(new AppSettings(null, _ => null), "live",
                new RunLogFile(folder.Root, RunLogLevel.Info, RunLogScrubber.ForThisProcess(Platform.Current), DateTimeOffset.UtcNow, Environment.ProcessId),
                _ => null))
            {
                file = run.File;
                var work = opened = await OverseerPlanTests.PlanWork.OpenAsync(output, control =>
                {
                    control.Writes(1, ("PLAN.md", Plan(false, false, false)));
                    // The fourth message, the first after Continue: the session builds every step and ticks them.
                    control.Writes(5, ("src/Importer.cs", "class Importer {}\n"), ("PLAN.md", Plan(true, true, true)));
                });
                var controller = work.Controller;
                var started = await work.StartSessionAsync(Brief);
                session = started.Id;
                work.Inspect(started);
                await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
                work.Press("OverseerPlanGiveWorkspace");
                await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
                var grant = controller.Scene.OverseerWorkspaceGrant!;

                // Three follow-ups by itself, the session ticks nothing, and the Overseer stops and asks.
                await work.TurnAsync(3, "the third message's turn ended");
                await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == NoProgress, "the Overseer stopped for no progress");
                await work.QuietAsync();
                await work.QuietAsync();
                var asked = Sent(controller);
                Assert.Equal(new[] { 1, 2, 3 }, asked.Select(command => command.OverseerPlan!.Ordinal));
                Assert.All(asked, command => Assert.Equal(grant.Source, command.OverseerPlan!.Grant));
                Assert.Equal(started.Name + ": " + NoProgress, work.Named("OverseerAlertLine"));
                Assert.True(Panel(work, "OverseerAlertRow").IsVisible);
                Assert.Equal(new[] { "Send", "Continue", "Take over" }, work.OverseerRows().SkipWhile(row => row != "Send").Take(3));
                OverseerPlanTests.Capture(work.Window, "overseer-alert-no-progress-header-1440x900.png");
                work.Press("OpenConversationSession");
                Assert.Equal(NoProgress, work.Named("ConversationOverseerAlert"));
                Assert.True(Panel(work, "ConversationOverseerAlertRow").IsVisible);
                OverseerPlanTests.Capture(work.Window, "overseer-alert-no-progress-conversation-1440x900.png");

                // Take over: the chat's message box has the focus, and the alert leaves the header and the chat.
                work.Inspect(started);
                work.Press("OverseerAlertTakeOver");
                Assert.Equal((InspectorTab.Conversation, true), (controller.Tab, Find<TextBox>(work, "OwnedFollowUpInput").IsFocused));
                Assert.False(Panel(work, "OverseerAlertRow").IsVisible);
                Assert.False(Panel(work, "ConversationOverseerAlertRow").IsVisible);
                await work.QuietAsync();
                Assert.Equal(3, Sent(controller).Length);

                // Continue, in the Inspector: a new permission of yours, and the Overseer sends again at once.
                work.Inspect(started);
                Assert.Contains("Continue", work.OverseerRows());
                work.Press("OverseerPlanContinue");
                var resumed = await work.TurnAsync(4, "the message after Continue ended its turn");
                Assert.Equal((true, 1, (string?)null), (resumed.OverseerPlan!.Standing, resumed.OverseerPlan.Ordinal, resumed.OverseerPlan.Grant));
                Assert.NotEqual(asked[0].OverseerPlan!.Permission, resumed.OverseerPlan.Permission);
                Assert.Equal(asked[2].Text, resumed.Text);
                await work.UntilAsync(() => work.Named("OverseerPlanNotice") == Done, "every step was ticked");
                await work.QuietAsync();
                Assert.Equal(4, Sent(controller).Length);
                Assert.Equal(new[] { Brief }.Concat(Sent(controller).Select(command => command.Text!)), work.Messages());
                Assert.False(Panel(work, "OverseerAlertRow").IsVisible);
                // Every message the Overseer sent is captioned as sent on your behalf.
                controller.Select(started.Id, InspectorTab.Inspector);
                work.Calm();
                work.Press("OpenConversationSession");
                Assert.All(work.Bubbles("RecordedFollowUpText"), bubble => Assert.StartsWith("Overseer · sent on your behalf", bubble[0], StringComparison.Ordinal));
                await work.DisposeAsync();
                opened = null;
                run.Stop(0, "ended normally");
            }

            // The run log: the stop with its reason, the alert, Take over and Continue, each naming the session, never a word sent.
            var lines = File.ReadAllLines(file.Path).Select(line => JsonDocument.Parse(line).RootElement)
                .Where(line => line.GetProperty("area").GetString() == "overseer").ToArray();
            output.WriteLine(string.Join("\n", lines.Select(line => line.GetRawText())));
            Assert.Equal(new[] { "send", "send", "send", "stop", "alert", "take-over", "continue", "send", "stop" },
                lines.Select(line => line.GetProperty("evt").GetString()));
            Assert.All(lines, line => Assert.Equal(session, line.GetProperty("data").GetProperty("session").GetString()));
            var stop = lines[3].GetProperty("data");
            Assert.Equal(("no progress", "workspace", 3), (stop.GetProperty("reason").GetString(), stop.GetProperty("permission").GetString(), stop.GetProperty("sent").GetInt32()));
            var alert = lines[4].GetProperty("data");
            Assert.Equal(("no progress", 3), (alert.GetProperty("reason").GetString(), alert.GetProperty("withoutTick").GetInt32()));
            Assert.Equal("every step ticked", lines[^1].GetProperty("data").GetProperty("reason").GetString());
            var text = File.ReadAllText(file.Path);
            Assert.DoesNotContain("Write the importer", text, StringComparison.Ordinal);
            Assert.DoesNotContain(Brief, text, StringComparison.Ordinal);
        }
        finally { if (opened is not null) await opened.DisposeAsync(); }
    }

    private static SessionCommandRequest[] Sent(ReplayController controller) =>
        controller.Scene.SessionCommands.Values.Where(command => command.OverseerPlan is not null).ToArray();

    private static StackPanel Panel(OverseerPlanTests.PlanWork work, string name) =>
        work.Window.GetLogicalDescendants().OfType<StackPanel>().Single(panel => panel.Name == name);

    private static T Find<T>(OverseerPlanTests.PlanWork work, string name) where T : Control =>
        work.Window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
}
