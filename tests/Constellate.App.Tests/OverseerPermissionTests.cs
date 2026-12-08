using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The Overseer's permission dialog and what follows it, in a live selected workspace. The store, the host, the bridge and
/// the window are the product's own. The Claude Code process is <see cref="ControlledOwnedClaudeChild"/>: no model runs.
/// </summary>
public sealed class OverseerPermissionTests(ITestOutputHelper output)
{
    private const string RuleKey = "rule";
    private const string OriginalWords = "Original imported rule.";
    private const string EditedWords = "Observed file edit awaiting the owner.";
    private const string ApprovedWords = "Save each row and its checkpoint together.";
    private const string Brief = "Review the shared rule named rule.";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string LiveSection = "OVERSEER";
    private const string ReplaySection = "OVERSEER GUIDANCE · SELECTED TIME";
    private const string GuidanceTitle = "An approved rule replaced a delivered revision";
    private const string GuidanceDetail = "The ledger shows an earlier revision of rule delivered to this session.";
    private const string EarlierPacketLink = "Earlier recorded packet";
    private const string ApprovedRevisionLink = "Approved revision at this time";
    private const string Offer = "Allow one Overseer rule check…";
    private const string ManualSuggestion = "Review Overseer suggestion in Conversation";
    private const string DialogTitle = "Allow one Overseer rule check";
    private const string DialogExplanation = "When Claude is ready, Overseer sends this read-only follow-up on the existing session. " +
        "It uses this session’s model and allowance. You can revoke permission while it waits.";
    private const string Lookup = "Call Constellate read_decision once with this exact input: {\"key\":\"rule\"}. " +
        "Summarize the returned rule in one sentence. Use no other tools.";
    private const string AllowButton = "Allow one rule check";
    private const string CancelButton = "Cancel";
    private const string PendingGrant = "One rule check authorized. Waiting for this session to be ready.";
    private const string RevokeButton = "Revoke permission";
    private const string RefusedPermission = "The original Overseer permission is no longer available.";

    [AvaloniaFact]
    public async Task TheOfferIsShownOnlyLiveAndClosingTheDialogWithoutAllowingSendsAndGrantsNothing()
    {
        await using var review = await StaleReview.OpenAsync(output);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var guidance = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(controller.Scene, session));
        Assert.Equal(controller.Scene.Heads[RuleKey], guidance.Revision);
        Assert.Equal(Assert.Single(controller.Scene.Deliveries).Packet, guidance.Packet);

        // Live, for the rule-review session that holds the replaced revision: the guidance, then the offer.
        Assert.False(controller.IsReplay);
        Assert.Equal(new[] { LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, Offer, ManualSuggestion },
            OverseerBlock(window));
        Assert.True(Find<Button>(window, "OverseerAllowRuleRead").IsEffectivelyEnabled);
        // Showing the offer sends nothing and opens nothing.
        await review.NothingWasSentAsync();

        // At a selected time nothing is offered, and the workspace refuses the very scope it handed out live.
        // This history holds no imported revision, so the read-only guidance row is asserted on a recording, in the next test.
        var liveScope = Assert.IsType<OverseerRuleRead>(review.Owner.SelectOverseerRuleRead(session));
        controller.Seek(controller.Scene.Seq);
        Settle();
        Assert.True(controller.IsReplay);
        Assert.Equal(session.Id, controller.Selection);
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(),
            button => button.Name is "OverseerAllowRuleRead" or "OverseerRevoke" or "OverseerPrepareFollowUp");
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == LiveSection);
        Assert.Null(review.Owner.SelectOverseerRuleRead(session));
        var unavailable = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = review.Owner.DispatchOwnedCommandAsync(session, liveScope.Prompt, retry: false, TestContext.Current.CancellationToken, overseer: liveScope);
        });
        Assert.Equal("This command is unavailable for the selected turn.", unavailable.Message);
        controller.ReturnToLive();
        Settle();
        Assert.False(controller.IsReplay);
        await review.NothingWasSentAsync();

        // The dialog: its title, what it says will be sent, its two buttons, and where the keyboard starts.
        var dialog = OpenPermissionDialog(window, focusOffer: true);
        Assert.Equal(DialogTitle, dialog.Title);
        Assert.False(dialog.CanResize);
        Assert.Equal(new[]
        {
            DialogTitle, RuleKey, "Approved revision " + guidance.Revision, "Earlier packet " + guidance.Packet, DialogExplanation, Lookup,
            AllowButton, CancelButton
        }, dialog.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text));
        var buttons = dialog.GetLogicalDescendants().OfType<Button>().ToArray();
        Assert.Equal(new[] { AllowButton, CancelButton }, buttons.Select(Caption));
        Assert.Equal("ConfirmOverseerGrant", buttons[0].Name);
        Assert.False(buttons[0].IsDefault);
        Assert.Same(buttons[1], dialog.FocusManager?.GetFocusedElement());

        // Enter acts on the button that has the keyboard, which is Cancel. The key press closes the dialog.
        dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        await AssertClosedWithoutPermissionAsync();
        // The keyboard returns to the offer it came from.
        Assert.Same(Find<Button>(window, "OverseerAllowRuleRead"), window.FocusManager?.GetFocusedElement());

        dialog = OpenPermissionDialog(window);
        dialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        await AssertClosedWithoutPermissionAsync();

        dialog = OpenPermissionDialog(window);
        Click(dialog.GetLogicalDescendants().OfType<Button>().Single(button => Caption(button) == CancelButton));
        await AssertClosedWithoutPermissionAsync();

        dialog = OpenPermissionDialog(window);
        dialog.Close();
        await AssertClosedWithoutPermissionAsync();

        async Task AssertClosedWithoutPermissionAsync()
        {
            Settle();
            Assert.Empty(window.OwnedWindows);
            await review.NothingWasSentAsync();
            Assert.Equal(new[] { LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, Offer, ManualSuggestion },
                OverseerBlock(window));
        }
    }

    [AvaloniaFact]
    public void InARecordingTheSameGuidanceIsShownForTheSelectedTimeWithNoOverseerControl()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.SetView(ReplayView.Timeline);
        controller.Seek(21);
        controller.Select("chat-1", InspectorTab.Inspector);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            Assert.True(controller.IsReplay);
            Assert.Equal(new[]
            {
                GuidanceTitle, "The ledger shows an earlier revision of import.checkpoint delivered to this session.",
                EarlierPacketLink, ApprovedRevisionLink
            }, After(window, ReplaySection, 4));
            Assert.Equal("OverseerGuidanceTitle", window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == GuidanceTitle).Name);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == LiveSection);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(),
                button => button.Name?.StartsWith("Overseer", StringComparison.Ordinal) == true || Caption(button) is Offer or ManualSuggestion or RevokeButton);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AllowingSendsExactlyOneLookupOfTheNamedRevisionToTheReviewSessionAndNeverASecond()
    {
        await using var review = await StaleReview.OpenAsync(output);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var guidance = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(controller.Scene, session));
        var scope = Assert.IsType<OverseerRuleRead>(review.Owner.SelectOverseerRuleRead(session));
        Assert.Equal((RuleKey, guidance.Revision, guidance.Packet), (scope.Key, scope.Revision, scope.EarlierPacket));
        Assert.Equal(Lookup, scope.Prompt);
        var earlier = Assert.Single(controller.Scene.Deliveries);

        // The session the product started for "Review shared rules only" was given one tool, and it is a lookup.
        Assert.Equal(new[] { "read_decision" }, review.Journal("tools").Single().GetProperty("names").EnumerateArray().Select(name => name.GetString()));
        var launch = review.Journal("launch").Single().GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray();
        Assert.Equal("", launch[Array.IndexOf(launch, "--tools") + 1]);
        Assert.Equal(new[] { "mcp__constellate__read_decision" },
            launch.Skip(Array.IndexOf(launch, "--allowedTools") + 1).TakeWhile(arg => !arg.StartsWith("--", StringComparison.Ordinal)));

        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        Assert.Empty(window.OwnedWindows);
        var command = await review.SentAsync();

        // One request, to this session, with the fixed words, bound to the revision and the packet the guidance named.
        Assert.Equal((session.Id, SessionCommandEvent.FollowUp, Lookup, scope), (command.Session, command.Action, command.Text, command.Overseer));
        Assert.Null(command.Revision);
        Assert.Null(command.Target);
        Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded }, review.Facts(command));
        // The process received the task brief and then that one message, and nothing else.
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
        // The host issued exactly the approved revision during that turn, to that session, and linked it to the request.
        var issued = Assert.Single(controller.Scene.Deliveries, delivery => delivery.OverseerCommand == command.Id);
        Assert.Equal((session.Id, scope.Revision), (issued.Session, issued.Revision));
        Assert.Equal(new[] { earlier.Packet, issued.Packet }, controller.Scene.Deliveries.Select(delivery => delivery.Packet));
        var lookup = review.Journal("lookup").Single(entry => entry.GetProperty("turn").GetInt32() == 2);
        Assert.False(lookup.GetProperty("error").GetBoolean());
        Assert.Contains(scope.Revision, lookup.GetProperty("content").GetString(), StringComparison.Ordinal);
        Assert.Equal(new[] { session.Id }, controller.Scene.SessionCommands.Values.Select(item => item.Session).Concat(
            controller.Scene.Deliveries.Select(delivery => delivery.Session)).Distinct());

        // One time: the offer is gone, the workspace hands out no second scope, and the original scope is refused.
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name is "OverseerAllowRuleRead" or "OverseerRevoke");
        Assert.Null(review.Owner.SelectOverseerRuleRead(session));
        var refused = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = review.Owner.DispatchOwnedCommandAsync(session, scope.Prompt, retry: false, TestContext.Current.CancellationToken, overseer: scope);
        });
        Assert.Equal(RefusedPermission, refused.Message);
        await review.QuietAsync();
        Assert.Equal(command, Assert.Single(controller.Scene.SessionCommands.Values));
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
        // The session now holds the approved revision, so the guidance no longer applies to it.
        Assert.Null(OverseerGuidance.At(controller.Scene, session));
        Assert.Empty(OverseerBlock(window));
    }

    [AvaloniaFact]
    public async Task TheSuggestionIsAGhostUntilSentThenTheInspectorAndConversationSayOverseerSentItOnTheOwnersBehalf()
    {
        await using var review = await StaleReview.OpenAsync(output);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var scope = Assert.IsType<OverseerRuleRead>(review.Owner.SelectOverseerRuleRead(session));
        var draft = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(controller.Scene, session)).Draft;

        // Before anything is sent, the Overseer's suggested reply is not a message: a ghost with no fill, its dashed line at
        // reduced strength, and a caption that says it was not sent.
        Click(window, "OverseerPrepareFollowUp");
        RenderConversation(window, "overseer-suggested-reply-not-sent.png");
        var (ghostWords, ghostTint, ghostLine) = Face(window, "OverseerFollowUpPreview");
        Assert.Equal(new[] { "Overseer · suggested reply · not sent yet", draft }, ghostWords);
        Assert.Equal(0, Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(ghostTint.Background).Color.A);
        Assert.InRange(ghostLine.Opacity, 0.3, 0.99);
        await review.NothingWasSentAsync();
        controller.Select(session.Id, InspectorTab.Inspector);
        Settle();

        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        var command = await review.SentAsync();
        var issued = Assert.Single(controller.Scene.Deliveries, delivery => delivery.OverseerCommand == command.Id);

        // Inspector: who asked and when, the exact words, what Claude Code acknowledged and reported, and three links.
        // It says the rule was issued. It does not say the session read it or acted on it. The next control ends the session.
        var history = After(window, "SESSION COMMANDS", 8);
        Assert.Equal(new[]
        {
            "Overseer rule check authorized · " + ReplayTime.Format(command.At, seconds: true), Lookup,
            "Claude acknowledged the follow-up", "Claude reported a successful turn",
            EarlierPacketLink, "Revision you authorized", "Exact rule issued during the Overseer turn", "End Session"
        }, history);
        ClickCaption(window, "Exact rule issued during the Overseer turn");
        Assert.Equal(issued.Packet, controller.Selection);
        controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
        ClickCaption(window, "Revision you authorized");
        Assert.Equal(scope.Revision, controller.Selection);
        controller.Select(session.Id, InspectorTab.Inspector);
        Settle();

        // Timeline: the same three statements, as marks.
        Assert.Equal(new[] { "Overseer rule check authorized", "Claude acknowledged the follow-up", "Claude reported a successful turn" },
            TimelineProjection.Create(controller.Document, controller.Scene).Marks.Where(mark => mark.Kind == TimelineMarkKind.SessionCommand)
                .Select(mark => mark.Label));

        // Conversation, live: the message is attributed to the Overseer acting for the owner, in its filled violet tint with the
        // dashed line at full strength. The suggestion is gone, since the session now holds the approved revision.
        Click(window, "OpenConversationSession");
        RenderConversation(window, "overseer-sent-on-your-behalf.png");
        Assert.Equal(new[] { "Overseer · sent on your behalf", Lookup, "Claude reported a successful turn" }, Bubble(window, "RecordedFollowUpText"));
        Assert.Contains(new[] { "Claude Code", "Controlled reply 2." }, Bubbles(window, "ConversationReply"));
        var (_, sentTint, sentLine) = Face(window, "RecordedFollowUpText");
        Assert.Same(Night.OverseerBubble, sentTint.Background);
        Assert.Equal(1, sentLine.Opacity);
        Assert.NotEqual(ghostTint.Background, sentTint.Background);
        Assert.True(ghostLine.Opacity < sentLine.Opacity);
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Name == "OverseerFollowUpPreview");

        // Conversation, read at a selected time: still your own workspace, so still sent on your behalf (8 December). Only a
        // recording, a window without a workspace, speaks of an operator.
        controller.Seek(controller.Scene.Seq);
        Settle();
        Assert.Equal(new[] { "Overseer · sent on your behalf", Lookup, "Claude reported a successful turn" }, Bubble(window, "RecordedFollowUpText"));
    }

    [AvaloniaFact]
    public async Task APermissionThatWaitsCanBeRevokedOrLapsesWhenTheOwnerMovesAwayAndThenNothingIsSentWithoutANewOne()
    {
        await using var review = await StaleReview.OpenAsync(output, holdFirstTurn: true);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        string[] offered = [LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, Offer];
        string[] waiting = [LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, PendingGrant, RevokeButton];

        // The session is still on its first turn. The owner may give permission now; the lookup waits.
        Assert.False(review.Owner.OwnedBriefControls(session).Activity.CanFollowUp);
        Assert.Equal(offered, OverseerBlock(window));
        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        Assert.Equal(waiting, OverseerBlock(window));
        Assert.Equal("OverseerPendingGrant", window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == PendingGrant).Name);
        await review.NothingWasSentAsync();
        Assert.Equal(waiting, OverseerBlock(window));

        // Revoke: the permission is withdrawn and the offer returns.
        Click(window, "OverseerRevoke");
        Assert.Equal(offered, OverseerBlock(window));

        // A second permission lapses when the owner selects something else, with no Revoke.
        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        Assert.Equal(waiting, OverseerBlock(window));
        controller.Select(controller.Scene.Heads[RuleKey], InspectorTab.Inspector);
        Settle();
        controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
        Assert.Equal(offered, OverseerBlock(window));

        // The session becomes ready. Neither withdrawn permission sends anything.
        review.Release(turn: 1);
        await review.UntilAsync(() => review.Owner.OwnedBriefControls(session).Activity.CanFollowUp, "the first turn finished");
        await review.NothingWasSentAsync();
        Assert.Equal(offered.Append(ManualSuggestion), OverseerBlock(window));

        // Only a new permission sends, and it sends once.
        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        var command = await review.SentAsync();
        Assert.Equal(Lookup, command.Text);
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
    }

    [AvaloniaFact]
    public async Task APermissionGivenWhileTheSessionIsBusyIsSentOnceWhenTheSessionIsReady()
    {
        await using var review = await StaleReview.OpenAsync(output, holdFirstTurn: true);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var scope = Assert.IsType<OverseerRuleRead>(review.Owner.SelectOverseerRuleRead(session));
        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        Assert.Contains(PendingGrant, OverseerBlock(window));
        await review.NothingWasSentAsync();

        review.Release(turn: 1);
        var command = await review.SentAsync();
        Assert.Equal((session.Id, Lookup, scope), (command.Session, command.Text, command.Overseer));
        await review.QuietAsync();
        Assert.Equal(command, Assert.Single(controller.Scene.SessionCommands.Values));
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Name == "OverseerPendingGrant");
        Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name is "OverseerAllowRuleRead" or "OverseerRevoke");
    }

    [AvaloniaFact]
    public async Task ASessionCannotGiveThePermissionToItself()
    {
        await using var review = await StaleReview.OpenAsync(output, holdFirstTurn: true);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var scope = Assert.IsType<OverseerRuleRead>(review.Owner.SelectOverseerRuleRead(session));
        string[] offered = [LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, Offer];

        // The session posts the very request the window would record after the owner's permission, with its own credential:
        // once as the host records it, and once in its own name.
        var id = Guid.NewGuid();
        var payload = JsonSerializer.SerializeToElement(new
        {
            Task = new { id = session.Task }, Session = new { id = session.Id },
            Command = new
            {
                id, action = SessionCommandEvent.FollowUp, text = scope.Prompt,
                Overseer = new { key = scope.Key, revision = scope.Revision, earlierPacket = scope.EarlierPacket, initialization = scope.Initialization }
            }
        });
        var asHost = new SceneEvent(0, SessionCommandEvent.RequestSource(id), DateTimeOffset.UtcNow, review.Owner.Workspace, null,
            HarnessId.None, SceneKind.SessionCommandRequested, Observed.Observed, payload);
        Assert.True(SceneEventValidation.ValidatePayload(asHost));
        var hostForm = SceneEventJson.Serialize(asHost);
        // The contract will not even write the second form, so it is posted as raw JSON with the session's own identity.
        Assert.Throws<MindStoreException>(() => SceneEventJson.Serialize(asHost with { Session = session.Id, Harness = HarnessId.ClaudeCode }));
        var own = JsonNode.Parse(SceneEventJson.Serialize(new SceneEvent(0, "controlled-session-identity", DateTimeOffset.UtcNow,
            review.Owner.Workspace, session.Id, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { role = "Coding" }))))!.AsObject();
        var sessionForm = JsonNode.Parse(hostForm)!.AsObject();
        var changed = 0;
        foreach (var field in own.Where(field => field.Value is JsonValue value && value.TryGetValue<string>(out var text) &&
            text is { } identity && (identity == session.Id || field.Key.Equals("harness", StringComparison.OrdinalIgnoreCase))).ToArray())
        {
            sessionForm[field.Key] = field.Value!.DeepClone();
            changed++;
        }
        Assert.Equal(2, changed);
        review.Forge("forged-1-as-host.json", hostForm);
        review.Forge("forged-2-as-session.json", sessionForm.ToJsonString());
        await review.UntilAsync(() => review.Journal("forged").Length == 2, "the session posted both requests");
        foreach (var attempt in review.Journal("forged")) output.WriteLine("Session-posted request: " + attempt.GetRawText());

        // Neither becomes a request, a permission or a dialog, while the session is busy or once it is ready.
        await review.NothingWasSentAsync();
        Assert.Equal(offered, OverseerBlock(window));
        review.Release(turn: 1);
        await review.UntilAsync(() => review.Owner.OwnedBriefControls(session).Activity.CanFollowUp, "the first turn finished");
        await review.NothingWasSentAsync();
        Assert.Equal(offered.Append(ManualSuggestion), OverseerBlock(window));
        Assert.DoesNotContain(controller.Document.Records, record => record.Metadata.Projection == ProjectionDisposition.Applied &&
            record.Event.Kind == SceneKind.SessionCommandRequested);
    }

    [AvaloniaFact]
    public async Task ACodingSessionIsNeverOfferedTheLookupAndAHandMadeScopeForItIsRefused()
    {
        await using var review = await StaleReview.OpenAsync(output, ruleReviewOnly: false);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        var guidance = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(controller.Scene, session));
        Assert.NotNull(guidance.Draft);
        Assert.Contains("read_decision", review.Journal("tools").Single().GetProperty("names").EnumerateArray().Select(name => name.GetString()));

        // The same guidance, and the suggestion the owner may send by hand. No offer to send on the owner's behalf.
        Assert.Equal(new[] { LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, ManualSuggestion }, OverseerBlock(window));
        Assert.Null(review.Owner.SelectOverseerRuleRead(session));
        var forged = new OverseerRuleRead(RuleKey, guidance.Revision!, guidance.Packet!, "controlled-initialization");
        var refused = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = review.Owner.DispatchOwnedCommandAsync(session, forged.Prompt, retry: false, TestContext.Current.CancellationToken, overseer: forged);
        });
        Assert.Equal(RefusedPermission, refused.Message);
        await review.NothingWasSentAsync();
    }

    [AvaloniaFact]
    public async Task WhenTheSessionAnswersWithoutTheLookupTheInspectorSaysIssuanceIsUnconfirmedAndOffersNoSecondLookup()
    {
        await using var review = await StaleReview.OpenAsync(output, skipSecondLookup: true);
        var (window, controller, session) = (review.Window, review.Controller, review.Session);
        Click(OpenPermissionDialog(window), "ConfirmOverseerGrant");
        var command = await review.SentAsync();
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
        Assert.DoesNotContain(review.Journal("lookup"), entry => entry.GetProperty("turn").GetInt32() == 2);
        Assert.DoesNotContain(controller.Scene.Deliveries, delivery => delivery.OverseerCommand == command.Id);

        // The turn succeeded, but no rule was issued in it. The Inspector says so instead of implying a read.
        Assert.Equal(new[]
        {
            "Overseer rule check authorized · " + ReplayTime.Format(command.At, seconds: true), Lookup,
            "Claude acknowledged the follow-up", "Claude reported a successful turn",
            EarlierPacketLink, "Revision you authorized", "Exact rule issuance unconfirmed.", "End Session"
        }, After(window, "SESSION COMMANDS", 8));

        // The session still holds the replaced revision, so the guidance stays. The one lookup for this revision is spent.
        Assert.Equal(new[] { LiveSection, GuidanceTitle, GuidanceDetail, EarlierPacketLink, ApprovedRevisionLink, ManualSuggestion }, OverseerBlock(window));
        Assert.Null(review.Owner.SelectOverseerRuleRead(session));
        await review.QuietAsync();
        Assert.Equal(command, Assert.Single(controller.Scene.SessionCommands.Values));
        Assert.Equal(new[] { Brief, Lookup }, review.Messages());
    }

    /// <summary>
    /// One live selected workspace in which an owned Claude Code session was given a rule that the owner has since replaced.
    /// </summary>
    private sealed class StaleReview : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths;
        private readonly string control;
        private StaleReview(LiveWorkspaceTests.Paths paths, string control, LiveWorkspaceSession owner, MainWindow window)
        {
            this.paths = paths; this.control = control; Owner = owner; Window = window;
        }

        internal LiveWorkspaceSession Owner { get; }
        internal MainWindow Window { get; }
        internal ReplayController Controller => Owner.Controller;
        internal SessionNode Session => Assert.Single(Controller.Scene.Sessions.Values);

        internal static async Task<StaleReview> OpenAsync(ITestOutputHelper output, bool holdFirstTurn = false, bool ruleReviewOnly = true,
            bool skipSecondLookup = false)
        {
            var ct = TestContext.Current.CancellationToken;
            var stage = "fixture";
            var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            LiveWorkspaceSession? owner = null;
            MainWindow? window = null;
            try
            {
                var repo = Path.Combine(paths.Root, "repository");
                await SelectedWorkspaceTests.InitializeAsync(repo);
                await SelectedWorkspaceTests.WriteMindAsync(repo, OriginalWords);
                await SelectedWorkspaceTests.GitAsync(repo, "add", ".mind");
                await SelectedWorkspaceTests.GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                    "commit", "--quiet", "-m", "Controlled Overseer source");
                var options = paths.Options with
                {
                    WorkspacePath = repo, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable
                };
                Assert.True(File.Exists(options.ClaudeExecutablePath), "The controlled Claude Code child is this test project's own host.");
                stage = "import";
                await using (var imported = await LiveWorkspaceSession.OpenAsync(options, action => action(),
                    inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct))
                    Assert.Equal(OriginalWords, imported.Controller.Scene.Rules[imported.Controller.Scene.Heads[RuleKey]].Text);

                // The owner edits the shared rule file while the workspace is closed. Reopening observes the edit.
                var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
                await File.WriteAllTextAsync(note, (await File.ReadAllTextAsync(note, ct)).Replace(OriginalWords, EditedWords, StringComparison.Ordinal),
                    new UTF8Encoding(false), ct);
                var control = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
                Directory.CreateDirectory(control);
                await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.InitialKeyFile), RuleKey, ct);
                if (holdFirstTurn) await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.HoldFile(1)), "", ct);
                if (skipSecondLookup) await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.SkipLookupFile(2)), "", ct);

                stage = "reopen";
                owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                    inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
                Assert.True(owner.Status.Ready);
                Assert.Empty(owner.Controller.Scene.Sessions);
                Assert.Single(owner.Controller.Scene.FileCandidates.Values, candidate => candidate.IsPending);
                window = App.CreateLiveWindow(owner);
                window.Show();
                Settle();
                var review = new StaleReview(paths, control, owner, window);

                // The owner starts the session from the window's own form, as "Review shared rules only" unless told otherwise.
                stage = "start-session";
                Click(window, "StartOwnedSession");
                var form = Assert.Single(window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
                // Each session here is a new task, as every session from the form was before a task could be continued.
                Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
                Find<TextBox>(form, "OwnedSessionBriefInput").Text = Brief;
                var reviewOnly = Find<CheckBox>(form, "OwnedSessionRuleReadOnly");
                Assert.Equal("Review shared rules only", reviewOnly.Content);
                reviewOnly.IsChecked = ruleReviewOnly;
                Settle();
                Click(form, "ConfirmOwnedSession");
                stage = "first-delivery";
                await review.UntilAsync(() => owner.Controller.Scene.Deliveries.Count == 1, "the session received the original rule");
                if (!holdFirstTurn)
                    await review.UntilAsync(() => owner.OwnedBriefControls(review.Session).Activity.CanFollowUp, "the first turn finished");

                // The owner answers the observed file edit in the composer. That sentence becomes the rule.
                stage = "approval";
                owner.Controller.SetView(ReplayView.Memory);
                Settle();
                Click(window, "MemoryFileCandidate0");
                Find<TextBox>(window, "ComposerInput").Text = ApprovedWords;
                Settle();
                Click(window, "SendButton");
                await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
                Settle();
                var head = owner.Controller.Scene.Rules[owner.Controller.Scene.Heads[RuleKey]];
                Assert.Equal((ApprovedWords, "user-stated", "approved"), (head.Text, head.Basis, head.State));

                stage = "inspect-session";
                owner.Controller.SetView(ReplayView.Timeline);
                owner.Controller.Select(review.Session.Id, InspectorTab.Inspector);
                Settle();
                return review;
            }
            catch
            {
                output.WriteLine("Controlled Overseer fixture failed at stage=" + stage);
                var journal = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder, ControlledOwnedClaudeChild.JournalFile);
                if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
                if (window is not null) { window.Close(); await window.ConnectionShutdown; }
                if (owner is not null) await owner.DisposeAsync();
                paths.Dispose();
                throw;
            }
        }

        /// <summary>What the controlled process wrote down: its launch, its tools, each message it received, each lookup.</summary>
        internal JsonElement[] Journal(string entry)
        {
            var path = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (!File.Exists(path)) return [];
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.Clone(); })
                .Where(line => line.GetProperty("entry").GetString() == entry).ToArray();
        }

        internal string[] Messages() => Journal("message").Select(entry => entry.GetProperty("text").GetString()!).ToArray();

        internal string[] Facts(SessionCommandRequest command) =>
            Controller.Scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).Select(fact => fact.Fact).ToArray();

        internal void Release(int turn) => File.WriteAllText(Path.Combine(control, ControlledOwnedClaudeChild.ReleaseFile(turn)), "");

        internal void Forge(string file, string json)
        {
            // Complete before the child can see it under the name it looks for.
            var staged = Path.Combine(control, file + ".staged");
            File.WriteAllText(staged, json, new UTF8Encoding(false));
            File.Move(staged, Path.Combine(control, file));
        }

        /// <summary>The one Overseer request, once Claude Code has reported the end of its turn.</summary>
        internal async Task<SessionCommandRequest> SentAsync()
        {
            await UntilAsync(() => Controller.Scene.SessionCommands.Count != 0 && Controller.Scene.SessionCommandFacts.Any(fact =>
                fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed or SessionCommandEvent.DispatchSkipped),
                "the Overseer request was recorded with the end of its turn");
            await UntilAsync(() => Owner.OwnedBriefControls(Session).Activity.CanFollowUp &&
                !Window.GetLogicalDescendants().OfType<TextBlock>().Any(block => block.Name == "OwnedSessionCommandStatus"),
                "the window settled after the Overseer turn");
            // A successful turn's reply is recorded separately from its result fact, and may follow it.
            var command = Assert.Single(Controller.Scene.SessionCommands.Values);
            if (Controller.Scene.SessionCommandFacts.Any(fact => fact.Id == command.Id && fact.Fact == SessionCommandEvent.TurnSucceeded))
                await UntilAsync(() => MemorySearchPresentation.Sources(Controller.Document, Controller.Scene.Seq).Any(turn =>
                    turn.Kind == SceneKind.TurnEnded && turn.InteractionId == "claude-reply:" + command.Id.ToString("N")),
                    "the reply of the Overseer turn was recorded");
            return command;
        }

        /// <summary>No request in the ledger, no message to the process beyond its brief, no permission held, no dialog.</summary>
        internal async Task NothingWasSentAsync()
        {
            await QuietAsync();
            Assert.Empty(Controller.Scene.SessionCommands);
            Assert.Empty(Controller.Scene.SessionCommandFacts);
            Assert.Equal(new[] { Brief }, Messages());
            Assert.Single(Controller.Scene.Deliveries);
            Assert.DoesNotContain(Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Name == "OwnedSessionCommandStatus");
            Assert.Empty(Window.OwnedWindows);
        }

        /// <summary>Long enough for a request that had been made to reach the ledger and the process.</summary>
        internal async Task QuietAsync()
        {
            var ct = TestContext.Current.CancellationToken;
            for (var pass = 0; pass < 8; pass++)
            {
                Settle();
                await Task.Delay(50, ct);
            }
            await Owner.RefreshAsync(ct);
            Settle();
        }

        internal async Task UntilAsync(Func<bool> reached, string what)
        {
            var ct = TestContext.Current.CancellationToken;
            for (var attempt = 0; attempt < 600; attempt++)
            {
                Settle();
                if (reached()) return;
                await Owner.RefreshAsync(ct);
                Settle();
                if (reached()) return;
                await Task.Delay(50, ct);
            }
            Assert.Fail("Timed out waiting until " + what + ".");
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                Window.Close();
                await Window.ConnectionShutdown;
            }
            finally
            {
                try { await Owner.DisposeAsync(); }
                finally { paths.Dispose(); }
            }
        }
    }

    private static Window OpenPermissionDialog(Window window, bool focusOffer = false)
    {
        var offer = Find<Button>(window, "OverseerAllowRuleRead");
        Assert.Equal(Offer, Caption(offer));
        if (focusOffer) Assert.True(offer.Focus(NavigationMethod.Tab));
        Click(offer);
        return Assert.Single(window.OwnedWindows, dialog => dialog.Name == "OverseerGrantForm");
    }

    /// <summary>The Inspector's Overseer rows, from the section heading to the last Overseer control.</summary>
    private static string?[] OverseerBlock(Window window)
    {
        var heading = window.GetLogicalDescendants().OfType<TextBlock>().SingleOrDefault(block => block.Text is LiveSection or ReplaySection);
        if (heading is null) return [];
        var rows = Assert.IsAssignableFrom<Panel>(heading.Parent).Children;
        var first = rows.IndexOf(heading);
        var last = rows.Select((row, index) => (row, index)).Last(item => item.row.Name?.StartsWith("Overseer", StringComparison.Ordinal) == true).index;
        return rows.Skip(first).Take(last - first + 1).Select(Caption).ToArray();
    }

    /// <summary>The rows that follow a section heading in the Inspector.</summary>
    private static string?[] After(Window window, string section, int count)
    {
        var heading = window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == section);
        var rows = Assert.IsAssignableFrom<Panel>(heading.Parent).Children;
        return rows.Skip(rows.IndexOf(heading) + 1).Take(count).Select(Caption).ToArray();
    }

    private static string?[] Bubble(Window window, string name) => Assert.Single(Bubbles(window, name));

    /// <summary>The one chat bubble whose words are in a text block of this name: its rows, its tint and its Overseer line.</summary>
    private static (string?[] Rows, Border Tint, Avalonia.Controls.Shapes.Rectangle Line) Face(Window window, string name)
    {
        var words = Assert.Single(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Name == name);
        var tint = words.GetLogicalAncestors().OfType<Border>().First(border => border.Name == "ChatBubbleTint");
        var line = Assert.Single(Assert.IsAssignableFrom<Panel>(tint.Parent).Children.OfType<Avalonia.Controls.Shapes.Rectangle>(),
            shape => shape.Name == "OverseerDashes");
        return (Assert.IsAssignableFrom<Panel>(words.Parent).Children.Select(Caption).ToArray(), tint, line);
    }

    /// <summary>
    /// When CONSTELLATE_CHAT_RENDER names a folder, the window at 1440 by 900 with the Conversation scrolled to its end, rendered
    /// headless, for a person to look at. Otherwise nothing.
    /// </summary>
    private static void RenderConversation(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("CONSTELLATE_CHAT_RENDER") is not { Length: > 0 } directory) return;
        window.Width = 1440; window.Height = 900;
        Settle();
        var scroll = Find<ScrollViewer>(window, "ContextDetailsScroll");
        scroll.Offset = new Avalonia.Vector(0, scroll.ScrollBarMaximum.Y);
        Settle();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static string?[][] Bubbles(Window window, string name) => window.GetLogicalDescendants().OfType<TextBlock>()
        .Where(block => block.Name == name).Select(block => Assert.IsAssignableFrom<Panel>(block.Parent).Children.Select(Caption).ToArray()).ToArray();

    private static string? Caption(Control control) => control switch
    {
        TextBlock text => text.Text,
        Button { Content: string caption } => caption,
        Button { Content: TextBlock caption } => caption.Text,
        _ => null
    };

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Window window, string name) => Click(Find<Button>(window, name));

    private static void ClickCaption(Window window, string caption) =>
        Click(window.GetLogicalDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && Caption(button) == caption));

    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, (button.Name ?? Caption(button)) + " is not available.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
