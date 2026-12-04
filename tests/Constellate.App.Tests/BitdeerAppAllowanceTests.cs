using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BitdeerAppAllowanceTests
{
    [Fact]
    public async Task BitdeerRefreshCannotInvokeAnInjectedFirstPartyReaderOrCreateMeasuredAllowance()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var reads = new List<HarnessId>();
        await using var owner = await LiveWorkspaceSession.OpenAsync(Options(paths), action => action(),
            LiveWorkspaceSession.CreateCodingOwner, TestContext.Current.CancellationToken,
            accountAllowanceReader: (source, _, _) => { reads.Add(source); return Task.FromResult(ReportedFirstParty()); });
        Assert.True(owner.UsesClaudeBitdeerRoute);
        Assert.False(owner.PresenceFacts.ClaudeAccountConfigured);
        Assert.Empty(reads); Assert.Null(owner.AllowanceFor(HarnessId.ClaudeCode).Reading);
        var reading = await owner.RefreshAllowanceAsync(HarnessId.ClaudeCode, TestContext.Current.CancellationToken);
        Assert.Empty(reads);
        Assert.False(reading.Available); Assert.Empty(reading.Windows); Assert.Null(reading.AccountScope);
        Assert.False(reading.FieldPresenceVerified); Assert.False(reading.ResetSemanticsVerified);
        Assert.Contains("Bitdeer", reading.Source, StringComparison.Ordinal);
        var report = owner.AllowanceFor(HarnessId.ClaudeCode).Report!;
        Assert.Null(report.Claude); Assert.Null(report.Codex); Assert.False(report.ConfigurationNeeded);
        var gauge = BudgetPolicy.Gauge(reading, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
        Assert.Equal(GaugeState.NotReported, gauge.State); Assert.Null(gauge.UsedPercentage); Assert.Null(gauge.UsableResetAt);
        Assert.Empty(owner.Controller.Document.Events); Assert.Equal(0, owner.Status.Claude!.CanonicalStarts);
        await owner.RefreshAllowanceAsync(HarnessId.Copilot, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { HarnessId.Copilot }, reads);
        Assert.False(owner.AllowanceFor(HarnessId.ClaudeCode).Reading!.Available);
        Assert.Equal(HarnessId.ClaudeCode, owner.Harness);
    }

    [AvaloniaFact]
    public async Task BitdeerAllowanceNamesItsSourceAndKeepsWorkspaceResetsSeparate()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var reads = 0;
        await using var owner = await LiveWorkspaceSession.OpenAsync(Options(paths),
            action => Dispatcher.UIThread.Post(action), LiveWorkspaceSession.CreateCodingOwner,
            TestContext.Current.CancellationToken,
            accountAllowanceReader: (_, _, _) => { reads++; return Task.FromResult(ReportedFirstParty()); });
        var window = App.CreateLiveWindow(owner); window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.False(owner.PresenceFacts.ClaudeAccountConfigured);
            var chip = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "AllowanceChip");
            Assert.Contains(Labels(chip), text => text.EndsWith("Bitdeer figures not reported", StringComparison.Ordinal));
            chip.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            var controls = window.GetLogicalDescendants().OfType<Control>();
            var refresh = Assert.Single(controls.OfType<Button>(), button => button.Name == "RefreshAllowanceButton");
            Assert.False(refresh.IsEffectivelyVisible);
            refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            Assert.Null(owner.AllowanceFor(HarnessId.ClaudeCode).Reading);
            await owner.RefreshAllowanceAsync(HarnessId.ClaudeCode, TestContext.Current.CancellationToken);
            window.RefreshAllowancePresentation(DateTimeOffset.UtcNow); Dispatcher.UIThread.RunJobs();
            var labels = Labels(window);
            Assert.Contains(labels, value => value.Contains("Configured Bitdeer route", StringComparison.Ordinal));
            Assert.Contains("Bitdeer account usage and resets are not reported.", labels);
            Assert.Contains("Workspace-entered Claude reset balances are separate from Bitdeer allowance.", labels);
            Assert.DoesNotContain(labels, value => value.Contains("Separate default logged-in account report", StringComparison.Ordinal));
            var sourceDetails = Assert.Single(controls.OfType<Expander>(), detail => detail.Name == "AllowanceSourceDetails");
            Assert.False(sourceDetails.IsEffectivelyVisible);
            Assert.DoesNotContain(controls, value => value.Name is "AccountTotalFill" or "AllowanceWindowFill" or "ReportedResetCount");
            Assert.Equal(0, reads);
            Assert.Empty(owner.Controller.Document.Events);
            Assert.Equal(0, owner.Status.Claude!.CanonicalStarts);

            Assert.True((await owner.SaveResetBalanceAsync(new("weekly", 2, "not-reported", null), TestContext.Current.CancellationToken)).Saved);
            owner.Controller.SetView(ReplayView.Presence); Dispatcher.UIThread.RunJobs();
            var card = Assert.Single(controls.OfType<Button>(), button => button.Name == "PresenceHarnessClaudeCode");
            var cardLabels = Labels(card);
            Assert.Contains("Bitdeer account usage and resets are not reported.", cardLabels);
            Assert.Contains("Weekly resets: 2", cardLabels);
            Assert.Contains(cardLabels, text => text.StartsWith("Entered by you", StringComparison.Ordinal));

            card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            var selector = Assert.Single(controls.OfType<ComboBox>(), picker => picker.Name == "AllowanceSourceSelector");
            selector.SelectedIndex = 2; Dispatcher.UIThread.RunJobs();
            Assert.Contains(controls.OfType<Button>(), button => button.Name == "RefreshAllowanceButton" && button.IsEffectivelyVisible && button.IsEnabled);
            Assert.Equal(0, reads);
        }
        finally { window.Close(); Dispatcher.UIThread.RunJobs(); await window.ConnectionShutdown; }
    }

    private static string[] Labels(Control parent) => parent.GetLogicalDescendants().OfType<TextBlock>()
        .Select(value => value.Text ?? "").ToArray();

    private static LiveWorkspaceOptions Options(LiveWorkspaceTests.Paths paths) => paths.Options with
    {
        Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath,
        BitdeerRoute = new(BitdeerAppRouteTests.Model, BitdeerAppRouteTests.FixtureCredential)
    };
    private static AllowanceReport ReportedFirstParty() => new(new(DateTimeOffset.UtcNow,
        [new("controlled-first-party", 100, 1, 99, DateTimeOffset.UtcNow.AddHours(1), false, 0, false, false)],
        "Controlled first-party account report", FieldPresenceVerified: true, AccountScope: "controlled-first-party")
        { ResetSemanticsVerified = true });
}
