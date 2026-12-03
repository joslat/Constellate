using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class SessionSettingsPresentationTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddDays(1);

    [AvaloniaFact]
    public void AnOwnedBriefIsVisibleAtItsReceiptBeforeTheLaterSessionAndModel()
    {
        const string task = "task:controlled";
        const string brief = "  Preserve the résumé.\r\nKeep the exact line.  ";
        var created = new SceneEvent(1, TaskCreationEvent.SourcePrefix + "controlled", Start, "workspace", null, HarnessId.None,
            SceneKind.TaskCreated, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = task, goal = brief } }));
        var document = ReplayDocument.FromRecordedEvents([
            new(created, new("task-receipt", "workspace", created.SourceId, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)),
            Record(2, "session", SceneKind.SessionStarted, new { role = "Coding", Task = new { id = task } }),
            Settings(3, "session", "owned-task-run", "system", "init", new { model = "fixture/model" })
        ]);
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Select("session", InspectorTab.Inspector);
        controller.Seek(1);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Assert.Equal(brief, Text("UnstartedTaskBrief"));
            Assert.Null(Text("SessionReportedModel"));
            Assert.DoesNotContain("Coding session", Text("ScopeBreadcrumb")!);
            controller.Seek(2);
            Assert.Equal(brief, Text("OwnedSessionBrief"));
            Assert.Equal("Model · not reported", Text("SessionReportedModel"));
            Assert.Contains("Coding session", Text("ScopeBreadcrumb")!);
            controller.Seek(3);
            Assert.Equal("Model · fixture/model · reported at startup", Text("SessionReportedModel"));
            controller.Seek(0);
            Assert.Null(Text("UnstartedTaskBrief"));
            Assert.Null(Text("OwnedSessionBrief"));
        }
        finally { window.Close(); }

        string? Text(string name)
        {
            Dispatcher.UIThread.RunJobs();
            return window.GetLogicalDescendants().OfType<TextBlock>().SingleOrDefault(element => element.Name == name)?.Text;
        }
    }

    [AvaloniaFact]
    public void SettingsFollowTheSelectedSessionAndItsRecordedClock()
    {
        var document = ReplayDocument.FromRecordedEvents([
            Record(1, "first", SceneKind.SessionStarted, new { role = "Importer" }),
            Settings(2, "first", "first-run", "system", "init", new { model = "fixture/model", permissionMode = "default" }),
            Record(3, "second", SceneKind.SessionStarted, new { role = "Control" }),
            Settings(4, "first", "unrelated-run", "result", "success", new { model = "fixture/model", contextWindow = 99 }),
            Settings(5, "first", "first-run", "result", "success", new { model = "fixture/other", contextWindow = 123 }),
            Settings(6, "first", "first-run", "result", "success", new { model = "fixture/model", contextWindow = 11 }, ordinal: 1),
            Settings(7, "first", "first-run", "result", "success", new { model = "fixture/model", contextWindow = 12 }, nativeSession: "foreign-native"),
            Settings(8, "first", "first-run", "result", "success", new { model = "fixture/model", contextWindow = 1_000_000 }),
            Settings(9, "second", "second-run", "system", "init", new { effort = "medium" }),
            Settings(10, "first", "claimed-run", "system", "init", null, how: Observed.Reported),
            Settings(11, "first", "unbound-run", "system", "init", null, sourceId: "unbound-init"),
            Settings(12, "first", "restarted-run", "system", "init", null),
            Settings(13, "first", "first-run", "result", "success", new { model = "fixture/model", contextWindow = 16 })
        ]);
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Select("first", InspectorTab.Inspector);
        controller.Seek(1);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Assert.Equal("Model · not reported", Read("SessionReportedModel"));
            controller.Seek(2);
            Assert.Equal("Model · fixture/model · reported at startup", Read("SessionReportedModel"));
            Assert.Equal("Mode · default · reported at startup", Read("SessionReportedMode"));
            Assert.Equal("Effort · not reported", Read("SessionReportedEffort"));
            controller.Seek(7);
            Assert.Equal("Context · not reported", Read("SessionReportedContext"));
            controller.Seek(8);
            Assert.Equal("Context · 1,000,000-token window reported in CLI result · use not reported", Read("SessionReportedContext"));
            controller.Seek(9);
            controller.Select("second", InspectorTab.Inspector);
            Assert.Equal("Model · not reported", Read("SessionReportedModel"));
            Assert.Equal("Effort · medium · reported at startup", Read("SessionReportedEffort"));
            Assert.Equal("Context · not reported", Read("SessionReportedContext"));
            controller.Select("first", InspectorTab.Inspector);
            controller.Seek(11);
            Assert.Equal("Mode · default · reported at startup", Read("SessionReportedMode"));
            controller.Seek(13);
            Assert.Equal("Model · not reported", Read("SessionReportedModel"));
            Assert.Equal("Context · not reported", Read("SessionReportedContext"));
            Assert.Equal("Mode · not reported", Read("SessionReportedMode"));
            controller.Seek(8);
            Assert.Equal("Model · fixture/model · reported at startup", Read("SessionReportedModel"));
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }

        string? Read(string name)
        {
            Dispatcher.UIThread.RunJobs();
            var row = Assert.Single(window.GetLogicalDescendants().OfType<TextBlock>(), element => element.Name == name);
            Assert.True(row.IsEffectivelyVisible);
            return row.Text;
        }
    }

    private static RecordedEvent Settings(long seq, string session, string run, string type, string subtype, object? settings,
        long? ordinal = null, string? nativeSession = null, Observed how = Observed.Observed, string? sourceId = null)
    {
        var frame = ordinal ?? seq;
        var cli = new Dictionary<string, object>
        {
            ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = frame, ["receivedAt"] = Start.AddSeconds(seq),
            ["frameDigest"] = "sha256:" + new string('a', 64), ["frameBytes"] = 100, ["type"] = type, ["subtype"] = subtype,
            ["nativeSessionId"] = nativeSession ?? run
        };
        if (settings is not null) cli["settings"] = settings;
        return Record(seq, session, SceneKind.HarnessObserved, new { Cli = cli },
            sourceId ?? SceneEventValidation.CliFrameSourceId(run, frame, SceneKind.HarnessObserved), how);
    }

    private static RecordedEvent Record(long seq, string session, SceneKind kind, object payload, string? sourceId = null,
        Observed how = Observed.Observed)
    {
        var source = sourceId ?? "settings-test:" + seq;
        var item = new SceneEvent(seq, source, Start.AddSeconds(seq), "workspace", session, HarnessId.ClaudeCode,
            kind, how, JsonSerializer.SerializeToElement(payload));
        var projection = kind == SceneKind.SessionStarted ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly;
        return new(item, new("receipt:" + seq, item.Workspace, item.SourceId, seq),
            new(projection, ExportStatus.NotApplicable, false));
    }
}
