using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// U1 (7 December 2026): the app answers fast and smoothly, measured in docs/performance.md. These tests hold the three fixes to
/// the behaviour they had (the same answers, the same rows), and the small frictions found on the way to what they now say.
/// </summary>
public sealed class FastSmoothTests
{
    /// <summary>
    /// Fix 1: whether a live workspace holds checkpoint history is read several times on each redraw; it is projected once per
    /// ledger snapshot, not on every read. The answer still follows each new snapshot, on the window's thread and off it.
    /// </summary>
    [AvaloniaFact]
    public async Task CheckpointHistoryIsProjectedOncePerSnapshotAndFollowsEachNewSnapshot()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct,
            accountAllowanceReader: (_, _, _) => Task.FromResult(new AllowanceReport(new(DateTimeOffset.UtcNow, [], "Controlled report"))));
        var first = owner.Controller.Document;
        Assert.False(owner.CheckpointHistoryOnly);
        Assert.False(owner.CheckpointHistoryOnly);
        Assert.False(await Task.Run(() => owner.CheckpointHistoryOnly, ct));

        // A session proposes the demo's export rule: the next snapshot holds its head, and the answer follows it.
        var session = "session:" + Guid.NewGuid().ToString("N");
        await owner.Ledger.Store.RecordAsync(new SceneEvent(0, "controlled-start-" + session, DateTimeOffset.UtcNow, owner.Workspace, session,
                HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "Coding" })),
            new(owner.Workspace, session, HarnessId.Copilot, "controlled-test", Observed.Observed, EventCapabilities.Lifecycle), ct);
        await owner.Ledger.Store.ProposeRevisionAsync(new(owner.Workspace, session), "summary.format", "Export a summary of the imported rows.", [], ct);
        Assert.True(await owner.RefreshAsync(ct));
        Dispatcher.UIThread.RunJobs();
        Assert.NotSame(first, owner.Controller.Document);
        Assert.True(owner.Controller.FollowingLive);
        Assert.True(owner.CheckpointHistoryOnly);
        Assert.True(await Task.Run(() => owner.CheckpointHistoryOnly, ct));
    }

    private static RecordedEvent[] With(RecordedEvent[] recording, params SceneEvent[] more)
    {
        var records = recording.ToList();
        foreach (var item in more)
        {
            var seq = records.Count + 1;
            var applied = SceneEventValidation.ValidatePayload(item);
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }
        return records.ToArray();
    }

    /// <summary>The chat's rows: its bubbles, its tool calls and its file and check rows.</summary>
    private static Control[] Rows(Window window) => window.GetLogicalDescendants().OfType<Control>()
        .Where(row => row.Name is "ChatRow" or "ConversationToolCallRow" || row is Button && row.Classes.Contains("chat-system")).ToArray();

    private static string Text(Control row) => string.Join(" ", row.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().First(control => control.Name == name);

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
