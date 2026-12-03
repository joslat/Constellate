using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class SelectedWorkspaceTests
{
    [AvaloniaFact]
    public void PinActionFollowsTheExactVisibleRevisionCard()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        controller.Select("checkpoint-r1");
        var memory = new MemoryView(controller);
        memory.SetRetention(ownedLive: true, busy: false, null, false, null);
        memory.Refresh();
        var pin = memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "RuleRetention");
        Assert.True(pin.IsVisible);
        memory.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Name == "ShowReplacedRevisions").IsChecked = false;
        Assert.False(pin.IsVisible);
        controller.Select("checkpoint-r2");
        memory.Refresh();
        Assert.True(pin.IsVisible);
    }

    [AvaloniaFact]
    public async Task OwnedMemoryPinsTheExactImportedRuleAcrossReopenAndKeepsHistoryReadOnly()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var repo = Path.Combine(paths.Root, "repository");
        const string words = "Controlled imported working rule.";
        await InitializeAsync(repo);
        await WriteMindAsync(repo, words);
        await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled retention fixture");
        var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
        var before = await File.ReadAllBytesAsync(note, ct);
        var options = paths.Options with { WorkspacePath = repo };
        var first = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        try
        {
            await CheckWindow(first, "Pin rule", "Remove pin", pinned: true);
        }
        finally { await first.DisposeAsync(); }

        var reopened = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        try
        {
            Assert.Equal(first.DataDirectory, reopened.DataDirectory);
            Assert.True(reopened.Controller.Scene.IsRulePinned("r1"));
            await CheckWindow(reopened, "Remove pin", "Pin rule", pinned: false);
        }
        finally { await reopened.DisposeAsync(); }

        Assert.Equal(before, await File.ReadAllBytesAsync(note, ct));
        await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), first.DataDirectory), ct);
        var (rows, _, _) = await process.Driver.ExecutableQuery("MATCH (r:Revision {id:'r1'}) RETURN r.pinned AS pinned,r.text AS words").ExecuteAsync(ct);
        var row = Assert.Single(rows);
        Assert.False(row["pinned"].As<bool>());
        Assert.Equal(words, row["words"].As<string>());

        async Task CheckWindow(LiveWorkspaceSession owner, string action, string nextAction, bool pinned)
        {
            var controller = owner.Controller;
            var fence = controller.Scene.Seq;
            controller.SetView(ReplayView.Memory);
            var window = App.CreateLiveWindow(owner);
            window.Show(); Dispatcher.UIThread.RunJobs();
            try
            {
                Button RuleRow() => window.GetLogicalDescendants().OfType<Button>().Single(item => item.Name == "MemoryDecision0");
                Assert.True(RuleRow().Focus(NavigationMethod.Tab));
                window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
                window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("r1", controller.LedgerSelection);
                Assert.True(RuleRow().IsFocused);

                var button = window.GetLogicalDescendants().OfType<Button>().Single(item => item.Name == "RuleRetention");
                var filter = window.GetLogicalDescendants().OfType<CheckBox>().Single(item => item.Name == "ShowReplacedRevisions");
                var scope = window.GetLogicalDescendants().OfType<ComboBox>().Single(item => item.Name == "MemoryScopeChoice");
                scope.SelectedItem = "Session";
                Assert.False(button.IsEnabled || button.IsEffectivelyVisible);
                var originalAction = window.ActionCompletion;
                button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Assert.Same(originalAction, window.ActionCompletion);
                Assert.Equal(fence, controller.Scene.Seq);
                scope.SelectedItem = "Workspace";
                Assert.True(button.IsEffectivelyVisible);
                Assert.Equal(action, button.Content);
                Assert.True(button.Focus(NavigationMethod.Tab));
                window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
                window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
                await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(pinned, controller.Scene.IsRulePinned("r1"));
                Assert.Equal(nextAction, button.Content);
                Assert.True(filter.IsFocused);
                window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                window.KeyRelease(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                Assert.True(button.IsFocused);
                Assert.Equal("r1", controller.Scene.Heads["rule"]);
                Assert.Equal(words, controller.Scene.Rules["r1"].Text);
                var added = Assert.Single(controller.Document.Records, record => record.Event.Seq > fence);
                Assert.Equal(SceneKind.RuleRetentionChanged, added.Event.Kind);
                Assert.Equal(ExportStatus.NotApplicable, added.Metadata.Export);
                var authored = ReplayDocument.FromAuthoredEvents(controller.Document.Events);
                Assert.False(authored.At(authored.LastSequence).IsRulePinned("r1"));
                controller.Seek(fence); Dispatcher.UIThread.RunJobs();
                Assert.Equal(!pinned, controller.Scene.IsRulePinned("r1"));
                Assert.False(button.IsEffectivelyVisible);
                Assert.True(filter.IsFocused);
                Assert.Throws<InvalidOperationException>(() => { _ = owner.SetRuleRetentionAsync("r1", pinned, ct); });
            }
            finally { window.Close(); await window.ConnectionShutdown; }
        }
    }
}
