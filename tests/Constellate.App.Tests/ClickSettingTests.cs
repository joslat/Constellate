using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// "When you click a mark" (7 December 2026; the owner: "when we click on the graphic visualization it goes to the
/// inspector... can we have other configuration visible on the UI so that it goes to the chat interface?"). The toolbar's
/// "Click opens: Inspector · Chat" and the Settings choice are one setting. With the Conversation chosen, a mark that has a row
/// in the chat (the session, a reply, an Overseer message, a file, a check) opens the Conversation at that row, selected; a mark
/// with no row in the chat (a rule revision, a delivery) opens the Inspector as before.
/// </summary>
public sealed class ClickSettingTests
{
    private const string Coding = "coding-2";

    [AvaloniaFact]
    public void ClickOpensTheInspectorOrTheConversationAtThatRowAsTheSettingSays()
    {
        var document = Recorded(out var reply, out var message);
        var settings = new AppSettings(null, _ => null);
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Workspace);
        var window = new MainWindow(controller, null, settings);
        window.Show();
        try
        {
            AppSettingsTests.Settle();
            AppSettingsTests.Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            var scene = controller.Scene;
            var check = scene.Checks.Values.First(item => !item.IsFileDigest);
            var file = scene.Artifacts[check.Artifact];
            var canvas = AppSettingsTests.Find<WorkspaceCanvas>(window, "WorkspaceCanvas");

            // The default, as before: a click on a file opens the Inspector.
            Assert.False(controller.ClickOpensConversation);
            Assert.True(AppSettingsTests.Find<ToggleButton>(window, "ClickOpensInspector").IsChecked);
            Press(file.Id);
            Assert.Equal((InspectorTab.Inspector, file.Id), (controller.Tab, controller.Selection));

            // "Click opens: Chat" in the toolbar: the same setting as in Settings, saved there.
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "ClickOpensChat"));
            Assert.Equal("conversation", settings.Value(SettingsCatalog.ClickOpens));
            Assert.True(controller.ClickOpensConversation);
            controller.SetTab(InspectorTab.Inspector);

            // A file, its check and the session itself, clicked on the Workspace: the Conversation at that row, selected.
            Press(file.Id);
            AssertAt(file.Session, (SceneKind.FileWritten, file.Id));
            controller.SetTab(InspectorTab.Inspector);
            Press(check.Id);
            AssertAt(file.Session, (SceneKind.CheckRecorded, check.Id));
            controller.SetTab(InspectorTab.Inspector);
            Press(file.Session);
            Assert.Equal((InspectorTab.Conversation, file.Session), (controller.Tab, controller.ConversationSelection!.Value.Session));
            Assert.Null(controller.ConversationSelection!.Value.Row);

            // On the Timeline: Claude Code's reply, and an Overseer message (its mark carries the message's source).
            controller.SetView(ReplayView.Timeline);
            controller.SetTab(InspectorTab.Inspector);
            controller.SelectVisual(reply, ReplaySelectionKind.RecordedTurn, null);
            AssertAt(Coding, (SceneKind.TurnEnded, reply));
            controller.SetTab(InspectorTab.Inspector);
            controller.SelectVisual(Coding, ReplaySelectionKind.LedgerItem, null, command: message);
            AssertAt(Coding, (SceneKind.SessionCommandRequested, message));
            Assert.Equal("Overseer · sent on the operator’s behalf", Selected().GetLogicalDescendants().OfType<TextBlock>().First().Text);
            OverseerPlanTests.Capture(window, "click-opens-chat-overseer-message-1440x900.png");

            // A mark with no row in the chat opens the Inspector as before: a rule revision, a delivery.
            controller.SetTab(InspectorTab.Inspector);
            var revision = scene.Rules.Keys.First();
            controller.SelectVisual(revision, ReplaySelectionKind.LedgerItem, null);
            AppSettingsTests.Settle();
            Assert.Equal((InspectorTab.Inspector, revision), (controller.Tab, controller.Selection));
            var packet = scene.Deliveries[0].Packet;
            controller.SelectVisual(packet, ReplaySelectionKind.LedgerItem, null);
            AppSettingsTests.Settle();
            Assert.Equal((InspectorTab.Inspector, packet), (controller.Tab, controller.Selection));

            // Back to the Inspector for every click.
            AppSettingsTests.Click(AppSettingsTests.Find<Button>(window, "ClickOpensInspector"));
            Assert.Equal("inspector", settings.Value(SettingsCatalog.ClickOpens));
            controller.SetView(ReplayView.Workspace);
            AppSettingsTests.Settle();
            Press(file.Id);
            Assert.Equal((InspectorTab.Inspector, file.Id), (controller.Tab, controller.Selection));
        }
        finally { window.Close(); }

        void Press(string id)
        {
            AppSettingsTests.Settle();
            var canvas = AppSettingsTests.Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var at = canvas.PositionOf(id) ?? throw new InvalidOperationException(id + " is not drawn on the Workspace.");
            var point = canvas.TranslatePoint(at, window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            AppSettingsTests.Settle();
        }

        Control Selected() => Assert.Single(window.GetLogicalDescendants().OfType<Control>(), row => row.Classes.Contains("conversation-selected"));

        void AssertAt(string session, (SceneKind Kind, string Id) row)
        {
            AppSettingsTests.Settle();
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            Assert.Equal((session, row), (controller.ConversationSelection!.Value.Session, controller.ConversationSelection!.Value.Row!.Value));
            // The row is the one in view, marked selected in the visual language's way.
            Assert.Contains(Selected().Classes, name => name == "conversation-current");
        }
    }

    /// <summary>The recorded checkpoint story, then a Claude Code session with a reply and an Overseer plan follow-up it received.</summary>
    private static ReplayDocument Recorded(out string reply, out string message)
    {
        var story = ReplayTests.Story().Events;
        var workspace = story[0].Workspace;
        var events = story.ToList();
        var seq = story[^1].Seq;
        var at = story[^1].At.AddMinutes(5);
        events.Add(Event(SceneKind.SessionStarted, "click:start", Coding, HarnessId.ClaudeCode, new { role = "Coding" }));
        reply = "click-reply-1";
        events.Add(Event(SceneKind.TurnEnded, "click:reply", Coding, HarnessId.ClaudeCode,
            new { Interaction = new { id = reply, author = "claude-code", text = "Step 1 is written and ticked in PLAN.md.", at = at.AddSeconds(seq + 1) } }));
        var id = Guid.Parse("8d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10");
        var plan = new OverseerPlanFollowUp("plan-1", [2], "Write the exporter", [], Guid.Parse("9d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10"), true, 1);
        message = SessionCommandEvent.RequestSource(id);
        events.Add(Event(SceneKind.SessionCommandRequested, message, null, HarnessId.None, new
        {
            Task = new { id = "task-click" }, Session = new { id = Coding },
            Command = new { id = id.ToString("D"), action = SessionCommandEvent.FollowUp, text = plan.Prompt, OverseerPlan = plan.ToPayload() }
        }));
        events.Add(Event(SceneKind.SessionCommandObserved, SessionCommandEvent.ObservationSource(id, SessionCommandEvent.InputEcho), Coding,
            HarnessId.ClaudeCode, new
            {
                Command = new { id = id.ToString("D"), fact = SessionCommandEvent.InputEcho },
                Native = new { session = "native-click", ordinal = 2, digest = "sha256:" + new string('c', 64) }
            }));
        return ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new("click-receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))));

        SceneEvent Event(SceneKind kind, string source, string? session, HarnessId harness, object payload)
        {
            seq++;
            return new(seq, source, at.AddSeconds(seq), workspace, session, harness, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        }
    }
}
