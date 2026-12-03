using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<string, string> _retractionDrafts = new(StringComparer.Ordinal);
    private (string Revision, string Message)? _retractionVerificationNotice;
    private bool _openingRetractionReview;

    private void RenderRuleRetraction(RuleNode rule)
    {
        if (_controller.View != ReplayView.Memory || BrowsingArchive) return;
        var request = _controller.Scene.RuleRetractionFor(rule.Id);
        if (request is not null)
        {
            Section("RETRACTION");
            Detail(request.Reason, name: "RecordedRetractionReason");
            Detail(request.Review is not null ? "Retracted for future delivery."
                : request.ApprovalSource is { } source ? RetractionPublicationText(source) : "Awaiting your approval.",
                name: "RetractionReviewState");
            if (request.Review is { } review)
            {
                Detail(review.Repository + " · " + review.Branch + " · pull request #" + review.PullRequest.ToString(CultureInfo.InvariantCulture));
                FullDetail("Merge commit " + review.Commit + " · review " + review.ReviewId.ToString(CultureInfo.InvariantCulture));
                return;
            }
        }

        if (_workspace is not { } owner || !owner.CanReviewRuleRetraction(rule.Id)) return;
        if (_retractionVerificationNotice is { } notice && notice.Revision == rule.Id)
            Detail(notice.Message, name: "RetractionVerificationStatus");
        if (owner.RuleRetractionRetry is { } pending)
        {
            if (pending.Revision == rule.Id)
                AddAction("Confirm original retraction action", () => SubmitRetraction(owner, rule.Id, retry: true));
            return;
        }
        if (request?.ApprovalSource is { } approvalSource)
        {
            if (RetractionExport(approvalSource) is ExportStatus.Pending or ExportStatus.Conflict)
                AddAction("Retry writing review note", () => BeginLiveAction("Writing the original review note…", async ct =>
                {
                    await owner.RetryRetractionPublicationAsync(rule.Id, request.Id, ct).ConfigureAwait(false);
                    return null;
                }));
            if (RetractionExport(approvalSource) == ExportStatus.Succeeded)
                AddAction("Verify merged pull request…", () => OpenRetractionActivation(owner, rule, request));
            return;
        }
        if (request is null) AddAction("Propose retraction…", () => OpenRetractionForm(owner, rule));
        else
        {
            AddAction("Review retraction…", () => OpenRetractionForm(owner, rule, request));
            AddAction("Propose a different reason…", () => OpenRetractionForm(owner, rule));
        }

        void AddAction(string label, Action action)
        {
            var button = ActionButton(label, action);
            button.Name = "RuleRetractionAction";
            button.Tag = (rule.Id, label);
            button.IsEnabled = !_actionPending;
            _details.Children.Add(button);
        }
    }

    private string RetractionPublicationText(string approvalSource)
    {
        if (_controller.IsReplay || !_controller.FollowingLive || !_controller.FeedAvailable)
            return "Approval recorded. Shared review required.";
        return RetractionExport(approvalSource) switch
        {
            ExportStatus.Succeeded => "Note written to .mind. Ready for shared review.",
            ExportStatus.Conflict => "Approval recorded. Resolve the shared-mind conflict before retrying the note.",
            ExportStatus.Pending => "Approval recorded. Writing the shared note is pending.",
            _ => "Approval recorded. Shared review required."
        };
    }

    private ExportStatus? RetractionExport(string approvalSource) =>
        _controller.Document.Records.FirstOrDefault(row => row.Event.SourceId == approvalSource)?.Metadata.Export;

    private async void OpenRetractionActivation(LiveWorkspaceSession owner, RuleNode rule, RuleRetractionNode request)
    {
        if (_windowClosed || _actionPending || _openingRetractionReview || !owner.CanReviewRuleRetraction(rule.Id)) return;
        var originalButton = FocusManager?.GetFocusedElement() as Button;
        RetractionReviewDestination destination;
        _openingRetractionReview = true;
        try { destination = await owner.GetRetractionReviewDestinationAsync(request.Id, _windowLifetime.Token); }
        catch (OperationCanceledException) when (_windowClosed) { return; }
        catch (MindStoreException error) { RetractionVerificationNotice(rule.Id, error.Message); return; }
        catch (Exception error) when (error is not OutOfMemoryException)
        { RetractionVerificationNotice(rule.Id, "The bound GitHub destination could not be read."); return; }
        finally { _openingRetractionReview = false; }
        if (_windowClosed || _actionPending || !owner.CanReviewRuleRetraction(rule.Id)) return;
        var input = new TextBox { Name = "RetractionPullRequest", PlaceholderText = "Pull request number", MaxLength = 10 };
        AutomationProperties.SetName(input, "Merged pull request number");
        var confirm = new Button { Content = "Verify and activate", IsEnabled = false };
        var cancel = new Button { Content = "Cancel" };
        var panel = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 10, Children =
            {
                Label("Verify merged pull request", 22),
                Label(destination.Target.Repository + " · " + destination.Target.Branch, 13),
                Label("GitHub repository ID " + destination.RepositoryId.ToString(CultureInfo.InvariantCulture), 12, Night.Secondary),
                Label(rule.Key + " · " + rule.Id, 12, Night.Secondary),
                Label("The reviewed note must be in this branch’s current Git commit.", 12, Night.Secondary),
                Label("Successful verification stops new delivery of this revision and keeps earlier receipts.", 12, Night.Secondary),
                input,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { confirm, cancel } }
            }
        };
        var dialog = new Window
        {
            Title = "Verify merged pull request", Width = 520, Height = 340, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = panel }
        };
        var number = 0;
        var submitted = false;
        input.TextChanged += (_, _) => confirm.IsEnabled = int.TryParse(input.Text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        confirm.Click += (_, _) => { if (confirm.IsEnabled) { submitted = true; dialog.Close(); } };
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (!submitted)
        {
            RestoreRetractionFocus(originalButton);
            return;
        }
        _retractionVerificationNotice = null;
        BeginLiveAction("Verifying the reviewed note…", async ct =>
        {
            try
            {
                await owner.ActivateReviewedRetractionAsync(rule.Id, request.Id, destination, number, ct).ConfigureAwait(false);
                return null;
            }
            catch (MindStoreException error)
            { return () => _retractionVerificationNotice = (rule.Id, error.Message); }
        });
    }

    private void RetractionVerificationNotice(string revision, string message)
    {
        if (_windowClosed) return;
        _retractionVerificationNotice = (revision, message);
        Refresh(this, EventArgs.Empty);
    }

    private async void OpenRetractionForm(LiveWorkspaceSession owner, RuleNode rule, RuleRetractionNode? request = null)
    {
        if (_windowClosed || _actionPending || !owner.CanReviewRuleRetraction(rule.Id)) return;
        var originalButton = FocusManager?.GetFocusedElement() as Button;
        var proposal = request is null;
        var title = proposal ? "Propose retraction" : "Approve retraction for review";
        var confirm = new Button { Name = "ConfirmRuleRetraction", Content = title, IsEnabled = !proposal };
        var cancel = new Button { Content = "Cancel" };
        var header = new StackPanel
        {
            Spacing = 8, Children =
            {
                Label(title, 22),
                Label(ReplayLabels.Rule(rule.Key), 13),
                Label(rule.Id, 11, Night.Secondary),
                Label(proposal ? "Give a reason for withdrawing this revision." : "Approval authorizes writing a note to .mind for review.",
                    12, Night.Secondary),
                Label("The rule stays available while review is pending.", 12, Night.Secondary)
            }
        };
        var reason = new TextBox
        {
            Name = "RuleRetractionReason", Text = proposal ? _retractionDrafts.GetValueOrDefault(rule.Id) : request?.Reason,
            IsReadOnly = !proposal, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxLength = ContractLimits.MaxRevisionTextLength,
            PlaceholderText = "Reason for retraction"
        };
        AutomationProperties.SetName(reason, proposal ? "Reason for retraction" : "Exact recorded reason");
        if (proposal)
        {
            confirm.IsEnabled = !string.IsNullOrWhiteSpace(reason.Text);
            reason.TextChanged += (_, _) =>
            {
                _retractionDrafts[rule.Id] = reason.Text ?? "";
                confirm.IsEnabled = !string.IsNullOrWhiteSpace(reason.Text);
            };
        }
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { confirm, cancel } };
        var panel = new Grid
        {
            Margin = new Thickness(20), RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 12,
            Children = { header, reason, actions }
        };
        Grid.SetRow(reason, 1);
        Grid.SetRow(actions, 2);
        var dialog = new Window
        {
            Title = title, Name = "RuleRetractionForm", Width = 520, Height = 400, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel
        };
        var submitted = false;
        dialog.Opened += (_, _) => (proposal ? (Control)reason : cancel).Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        confirm.Click += (_, _) => { if (confirm.IsEnabled) { submitted = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (submitted) SubmitRetraction(owner, rule.Id, reason.Text, request?.Id);
        else RestoreRetractionFocus(originalButton);
    }

    private void RestoreRetractionFocus(Button? originalButton)
    {
        if (originalButton is not null && UsableKeyboardFocus(originalButton) && originalButton.Focus(NavigationMethod.Tab)) return;
        var matching = _details.Children.OfType<Button>().FirstOrDefault(button => originalButton is not null &&
            Equals(button.Tag, originalButton.Tag) && UsableKeyboardFocus(button));
        if (matching is null || !matching.Focus(NavigationMethod.Tab)) _tabs[InspectorTab.Inspector].Focus(NavigationMethod.Tab);
    }

    private void SubmitRetraction(LiveWorkspaceSession owner, string revision, string? reason = null, Guid? approval = null, bool retry = false)
    {
        BeginLiveAction("Saving the retraction action…", async ct =>
        {
            var export = await owner.SaveRuleRetractionAsync(revision, reason, approval, retry, ct).ConfigureAwait(false);
            return export == ExportStatus.NotApplicable ? () => _retractionDrafts.Remove(revision) : null;
        });
    }
}
