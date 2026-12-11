using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>One vector scene, using the same presentation state as the native Inspector.</summary>
public sealed partial class WorkspaceCanvas(ReplayController controller, Action? revealInspector = null) : Control
{
    private readonly List<(Rect Bounds, string Id, ReplaySelectionKind Kind, SceneKind? Observation)> _targets = [];
    private readonly List<string> _ruleCaptions = [];
    private readonly List<string> _checkCaptions = [];
    internal IReadOnlyList<string> VisibleCheckCaptions => _checkCaptions;
    private readonly List<string> _fileLabels = [];
    /// <summary>The file names drawn under the sessions, one for each session that wrote files (issue 5).</summary>
    internal IReadOnlyList<string> VisibleFileLabels => _fileLabels;
    // Scene-space geometry of the last frame, so tests can check that lines keep clear of words.
    private readonly List<Rect> _ruleWords = [];
    private readonly List<(Point Start, Point Bend, Point End, Rect Caption)> _deliveryLines = [];
    internal IReadOnlyList<Rect> RuleWordBounds => _ruleWords;
    internal IReadOnlyList<(Point Start, Point Bend, Point End, Rect Caption)> DeliveryLines => _deliveryLines;
    private bool _fullCanvasDetails;
    private string? _hoveredNode;
    internal bool FullDetails { get => _fullCanvasDetails; set { _fullCanvasDetails = value; if (_hoveredNode is { } id) ToolTip.SetTip(this, NodeIdentity(id)); InvalidateVisual(); } }
    internal string NodeLabel(string id) => controller.Scene.Sessions.TryGetValue(id, out var session) ? session.Name ?? "Role not reported"
        : controller.Scene.Artifacts.TryGetValue(id, out var artifact) ? Path.GetFileName(artifact.Path.Replace('\\', '/')) : "Observation not reported";
    internal string NodeIdentity(string id) => ReplayLabels.Tip(controller.Scene, id, FullDetails, controller.Document.RecordingContext is not null);
    private readonly List<Rect> _trayBounds = [];
    private double SceneWidth => controller.Scene.Worktrees.Bands.Count == 0
        ? Math.Max(1000, 280 + (controller.Scene.Sessions.Values.Count(IsActiveSession) - 1) * 220) : 1000;

    private bool IsActiveSession(SessionNode session) => !controller.Scene.IsArchivedTask(session.Task) &&
        !controller.Scene.Runs.Members.ContainsKey(session.Id);
    private double SceneHeight => ContentHeight;
    internal Matrix SceneToCanvas
    {
        get
        {
            var width = SceneWidth;
            var height = SceneHeight;
            var scale = Math.Min(Bounds.Width / width, Bounds.Height / height);
            return Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(
                (Bounds.Width - width * scale) / 2, (Bounds.Height - height * scale) / 2);
        }
    }
    public IReadOnlyList<string> VisibleNodeIds => _targets.Select(target => target.Id).ToArray();
    // Captions continue a line ("R2  said by you"): only the first letter is lowered, so a session's role keeps its case.
    private static string LowerFirst(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
    internal IReadOnlyList<string> VisibleRuleCaptions => _ruleCaptions.AsReadOnly();

    /// <summary>The key of the rule the last frame drew, or null when it drew none.</summary>
    internal string? DrawnRuleKey { get; private set; }

    /// <summary>The recorded run's rule: drawn whenever the ledger holds it, so the recorded run reads as it always has.</summary>
    internal const string RecordedRunRule = "import.checkpoint";

    /// <summary>
    /// The one rule the canvas draws (issue 10). The recorded run's rule whenever the ledger holds it. Otherwise the rule
    /// selected anywhere in the window, else the rule whose latest revision is the most recent. Before, only the recorded run's
    /// rule was ever drawn, so a live workspace showed its sessions and no rule.
    /// </summary>
    internal static string? FocusRuleKey(ReplayScene scene, string? selection)
    {
        if (scene.Rules.Values.Any(rule => rule.Key == RecordedRunRule)) return RecordedRunRule;
        if (selection is not null && scene.Rules.TryGetValue(selection, out var selected)) return selected.Key;
        return scene.Rules.Values.OrderBy(rule => rule.At ?? DateTimeOffset.MinValue).LastOrDefault()?.Key;
    }
    public Point? PositionOf(string id) => _targets.Where(target => target.Id == id).Select(target =>
        (Point?)target.Bounds.Center.Transform(SceneToCanvas)).FirstOrDefault();
    public string? PathGuidance => controller.LedgerSelection is not null && controller.Scene.Trace(controller.LedgerSelection).Count > 0
        ? null : ReplayNarrative.For(controller.Scene, controller.Document.RecordingContext is not null, controller.HarnessFilter).PassingPathGuidance;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (controller.Scene.Worktrees.Bands.Count == 0) return base.MeasureOverride(availableSize);
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : SceneWidth;
        return new Size(width, SceneHeight * width / SceneWidth);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        _frameTime = System.Diagnostics.Stopwatch.GetTimestamp();
        try { RenderScene(context); }
        finally { _frameTime = 0; }
    }

    private void RenderScene(DrawingContext context)
    {
        context.FillRectangle(Night.Ground, new Rect(Bounds.Size));
        _targets.Clear();
        _ruleCaptions.Clear(); _checkCaptions.Clear(); _fileLabels.Clear(); _ruleWords.Clear(); _deliveryLines.Clear();
        _trayBounds.Clear();
        _workLabels.Clear(); _workingSessions.Clear(); _callTicks = 0;
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var transform = SceneToCanvas;
        using var placement = context.PushTransform(transform);
        // Keep the primary captions legible when the Inspector compresses the graph.
        // Leave the scene coordinates and secondary metadata at their original scale.
        var primaryLabelScale = Math.Clamp(.82 / transform.M11, 1, 1.6);
        var scene = controller.Scene;
        var ruleKey = FocusRuleKey(scene, controller.LedgerSelection);
        DrawnRuleKey = null;
        var rules = ruleKey is null ? [] : scene.Rules.Values.Where(rule => rule.Key == ruleKey).ToArray();
        var sessions = scene.Sessions.Values.Where(IsActiveSession).OrderBy(session => session.Started).ToArray();
        if (rules.Length == 0 && sessions.Length == 0)
        {
            Text(context, scene.Sessions.Count == 0 && scene.Rules.Count == 0 ? "No rule or session observations at this clock position."
                : "No active session observations at this clock position.", 70, 110, 14, Night.Muted);
            return;
        }
        var head = ruleKey is not null && scene.Heads.GetValueOrDefault(ruleKey) is { } headId ? scene.Rules.GetValueOrDefault(headId) : null;
        var current = scene.PendingProposals.LastOrDefault(rule => rule.Key == ruleKey) ?? head ?? rules.LastOrDefault();
        var previous = current?.Id != head?.Id ? head : current is null ? null : scene.Predecessors(current.Id)
            .Select(id => scene.Rules.GetValueOrDefault(id)).FirstOrDefault(rule => rule is not null) ?? current;
        var selectedPath = controller.LedgerSelection is not null && scene.Checks.ContainsKey(controller.LedgerSelection)
            ? scene.Trace(controller.LedgerSelection).ToHashSet(StringComparer.Ordinal) : [];
        var stale = ruleKey is null ? new HashSet<string>(StringComparer.Ordinal)
            : scene.StaleHolders(ruleKey).Select(session => session.Id).ToHashSet(StringComparer.Ordinal);
        const double ruleY = 105;
        if (rules.Length > 0)
        { Text(context, "RULE", 72, 28, 11, Night.Muted); Text(context, ruleKey!, 154, 28, 12, Night.Text, true); DrawnRuleKey = ruleKey; }
        else Text(context, "OBSERVED SESSIONS", 72, 28, 11, Night.Muted);

        var positions = SessionPositions(context, sessions);
        if (controller.HarnessFilter is { } filter)
        {
            foreach (var session in sessions.Where(session => session.Harness != filter)) positions.Remove(session.Id);
            if (positions.Count == 0) Text(context, "No sessions are shown for this harness at the selected time.", 72, 174, 13, Night.Secondary);
        }
        var clockBottoms = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var handover in scene.Handovers.Values.Where(handover => handover.ConfirmedAt is not null))
        {
            if (!positions.TryGetValue(handover.From, out var from) || !positions.TryGetValue(handover.To, out var to) ||
                from.Y != to.Y || Math.Abs(to.X - from.X) < 130) continue;
            var direction = Math.Sign(to.X - from.X);
            var gap = positions.Values.Where(position => position.Y == to.Y && (to.X - position.X) * direction > 0)
                .Select(position => Math.Abs(to.X - position.X)).DefaultIfEmpty(0).Min();
            if (gap < 130) continue;
            var x = to.X - direction * gap / 2;
            Shape(context, Diamond(x, from.Y, 7), Night.Ground, Night.Text, 1.5);
            Target(new Rect(x - 10, from.Y - 10, 20, 20), handover.Id);
        }

        // Every delivery line is planned first, so each caption can be placed clear of all the other lines.
        var planned = new List<(DeliveryNode Delivery, Point Start, Point End)>();
        foreach (var delivery in scene.Deliveries)
        {
            if (!positions.TryGetValue(delivery.Session, out var position) || !scene.Rules.TryGetValue(delivery.Revision, out var given) || given.Key != ruleKey) continue;
            if (delivery.Revision != previous?.Id && delivery.Revision != current?.Id) continue;
            var ruleX = delivery.Revision == previous?.Id ? 160 : 570;
            planned.Add((delivery, new Point(ruleX, ruleY + 14), new Point(position.X, position.Y - 24)));
        }
        for (var index = 0; index < planned.Count; index++)
        {
            var (delivery, start, end) = planned[index];
            var highlight = selectedPath.Contains(delivery.Packet) || _hoveredNode == delivery.Packet;
            var isStale = stale.Contains(delivery.Session);
            var brush = highlight ? SelectionBrush : isStale ? Night.Amber : Night.Strong;
            using var fade = FadeMark(context, delivery.Packet, delivery.Revision, halo: null);
            // A delivery reads from the rule to the session that received it. It leaves the rule straight down,
            // clear of the rule's words, then runs to the session.
            var reveal = LineReveal(delivery.Packet, delivery.Revision);
            var deliveryCaption = FormatText(FullDetails ? delivery.Packet : "Delivery", 10, highlight ? SelectionBrush : Night.Muted, true, width: 170, singleLine: true);
            var captionSize = new Size(deliveryCaption.Width, deliveryCaption.Height);
            // The place is planned for the wider of the two detail levels' captions, so a caption and its target stay put
            // when the detail level changes.
            var fullCaption = FullDetails ? deliveryCaption : FormatText(delivery.Packet, 10, Night.Muted, true, width: 170, singleLine: true);
            var at = CaptionPlace(start, end, ruleY + RuleWordsDepth, new Size(Math.Max(captionSize.Width, fullCaption.Width), Math.Max(captionSize.Height, fullCaption.Height)),
                planned.Where((_, other) => other != index).Select(other => (other.Start, other.End)), _deliveryLines.Select(line => line.Caption).ToArray());
            var path = RuleLine(context, start, end, ruleY + RuleWordsDepth, brush, highlight ? 2 : 1, isStale, reveal, at);
            // The caption sits beside its line, never on it, and its halo lights when the line's tip gets there.
            HaloAlongLine(context, reveal, path.CaptionFraction, path.Anchor, 11, brush);
            using (RevealLabel(context, reveal, path.CaptionFraction))
                context.DrawText(deliveryCaption, path.Caption);
            _deliveryLines.Add((start, path.Bend, end, new Rect(path.Caption, captionSize)));
            Target(new Rect(path.Caption.X - 8, path.Caption.Y - 7, 145, 26), delivery.Packet);
        }

        if (previous is not null)
        {
            // One brush per rule per frame, shared by its halo and its mark.
            var previousBrush = RuleBrush(previous, previous.State == "superseded");
            using var fade = FadeMark(context, previous.Id, 160, ruleY, 21, previousBrush, previous.State);
            Rule(context, previous, previousBrush, 160, ruleY, false);
            // The recorded run's first revision is an assumption; any other rule's says what its record says (issue 10).
            var caption = previous.ImportedOrigins is { Count: > 0 } ? "Imported history · source claim" :
                previous.State == "superseded" ? "R1  replaced" : ruleKey == RecordedRunRule ? "R1  an assumption"
                : "R1  " + LowerFirst(MemoryProjection.Basis(previous, controller.Document.RecordingContext is not null)) + ", " +
                  (previous.At is { } firstAt ? ReplayTime.Short(firstAt) : "time not reported");
            _ruleCaptions.Add(caption); Text(context, caption, 184, ruleY - 17, 13, Night.Secondary);
            RuleWords(context, previous.Text ?? "Wording not reported", 184, ruleY + 5, Night.Muted);
            if (previous.State == "superseded") Line(context, new Point(184, ruleY - 6), new Point(201, ruleY - 6), Night.Strong);
        }
        if (current is not null && current.Id != previous?.Id)
        {
            var currentBrush = RuleBrush(current, false);
            using var fade = FadeMark(context, current.Id, 570, ruleY, 21, currentBrush, current.State);
            var reveal = LineReveal(current.Id, current.State);
            Rule(context, current, currentBrush, 570, ruleY, selectedPath.Contains(current.Id));
            var packagedRecording = controller.Document.RecordingContext is not null;
            // A first revision that is still a proposal has no R1 beside it.
            var number = previous is null ? "R1  " : "R2  ";
            var caption = current.ImportedOrigins is { Count: > 0 } ? "Imported history · source claim"
                : current.State == "proposed" ? packagedRecording ? number + "recorded proposal" : number + "proposed · waits on you"
                : number + LowerFirst(MemoryProjection.Basis(current, packagedRecording)) + ", " + (current.At is { } at ? ReplayTime.Short(at) : "time not reported");
            _ruleCaptions.Add(caption); Text(context, caption, 594, ruleY - 17, 13, Night.Text);
            RuleWords(context, current.Text ?? "Proposal wording not reported", 594, ruleY + 5, Night.Secondary);
            if (current.State == "proposed" && current.Proposer is not null && positions.TryGetValue(current.Proposer, out var proposerX))
            {
                var path = RuleLine(context, new Point(570, ruleY + 16), new Point(proposerX.X, proposerX.Y - 42), ruleY + RuleWordsDepth, Night.Amber, 1.5, true, reveal);
                using (RevealLabel(context, reveal, path.CaptionFraction))
                    Text(context, "proposes", path.Caption.X, path.Caption.Y, 10, Night.Secondary, true);
            }
            if (scene.Predecessors(current.Id).Count > 0)
            {
                // Drawn from the newer rule towards the rule it replaces.
                var from = new Point(530, ruleY); var to = new Point(382, ruleY);
                Line(context, from, to, Night.Strong, reveal: reveal);
                using (RevealLabel(context, reveal, ArrivalMotion.FractionAlong(from, to, new Point(410, ruleY))))
                    Text(context, scene.Predecessors(current.Id).Count == 1 ? "REPLACES" : "REPLACES " + scene.Predecessors(current.Id).Count, 410, ruleY - 22, 10, Night.Muted);
            }
            if (current.WordsId is not null && scene.Words.TryGetValue(current.WordsId, out var words) && selectedPath.Contains(words.Id))
            {
                Line(context, new Point(570, ruleY - 18), new Point(570, 43), Night.Text, 2);
                context.DrawEllipse(Night.Ground, new Pen(Night.Text, 2), new Point(570, 35), 8, 8);
                context.DrawEllipse(Night.Text, null, new Point(570, 35), 2, 2);
                Text(context, (words.Author == "you" ? packagedRecording ? "Recorded sentence" : ReplayLabels.OwnerSentenceTitle(words)
                    : ReplayLabels.WordsAuthor(words.Author, packagedRecording)) + ", " + ReplayTime.Short(words.At), 588, 25, 13, Night.Text);
                Target(new Rect(552, 15, 190, 35), words.Id, ReplaySelectionKind.RecordedTurn);
            }
        }

        foreach (var session in sessions)
        {
            if (!positions.TryGetValue(session.Id, out var position)) continue;
            var x = position.X; var sessionY = position.Y;
            var trailOffset = sessionY - 280;
            var live = session.Ended is null;
            var size = live ? 24 : 13;
            var highlighted = selectedPath.Contains(session.Id) || _hoveredNode == session.Id;
            var identity = HarnessPresentation.Brush(session.Harness);
            var brush = highlighted ? SelectionBrush : identity;
            var sessionVariant = live ? "live" : "ended";
            using (FadeMark(context, session.Id, x, sessionY, size + 8, identity, sessionVariant))
            {
                if (live) context.DrawEllipse(null, new Pen(PendingFor(session.Id) ? Night.Amber : identity, 2), new Point(x, sessionY), 40, 40);
                Shape(context, Hexagon(x, sessionY, size), null, brush, live ? 2.5 : 1.5);
                if (scene.Runs.Groups.Any(group => group.RootSession == session.Id && group.Members.Count > 0))
                    Shape(context, Hexagon(x, sessionY, size + 6), null, identity, 1);
                MarkOutline(context, session.Id, x, sessionY, live ? 31 : 20);
                Text(context, HarnessPresentation.Monogram(session.Harness), x - (live ? 9 : 7), sessionY - (live ? 8 : 6), live ? 12 : 9, Night.Text, weight: FontWeight.SemiBold);
                if (stale.Contains(session.Id)) Badge(context, "received R1", x + 22, sessionY - 36, Night.Amber);
            }
            var role = NodeLabel(session.Id);
            var roleText = FormatText(role, 12, Night.Secondary, width: 170);
            var drawnRole = LargerLabel(role, 12, primaryLabelScale, Night.Secondary, 170) ?? roleText;
            var identityText = FormatText(HarnessPresentation.Name(session.Harness) + (FullDetails ? " · " + session.Id : ""), 10, Night.Text, width: 170, singleLine: true);
            var identityOffset = 29 + roleText.Height + 2;
            var clockText = FormatText(FullDetails ? ReplayTime.Short(session.Started) + (session.Ended is null ? " · end not reported" : " to " + ReplayTime.Short(session.Ended.Value))
                : "Started " + ReplayTime.Short(session.Started), 10, Night.Muted, mono: true);
            var snapshotText = scene.Worktrees.Bands.Count == 0 ? null : FormatText(
                scene.Worktrees.Sessions.GetValueOrDefault(session.Id)?.Caption ?? "Worktree not reported", 9, Night.Secondary, width: 195, singleLine: true);
            double labelOffset = live ? 22 : 0;
            var clockOffset = Math.Max(72, 51 + roleText.Height + 2);
            if (snapshotText is not null)
            {
                // Keep the complete visible label stack above the existing file ring. A wrapped
                // live role may use the spare gap below its halo; short-role geometry is unchanged.
                var bottom = Math.Max(112, clockOffset + labelOffset + clockText.Height + 1) + snapshotText.Height;
                labelOffset = Math.Max(0, labelOffset - Math.Max(0, bottom + 3 - 139));
            }
            var clockY = sessionY + clockOffset + labelOffset;
            var clockBottom = clockY + clockText.Height; clockBottoms[session.Id] = clockBottom;
            Target(new Rect(x - 44, sessionY - 44, 88, 144), session.Id, observation: SceneKind.SessionStarted);
            using (context.PushOpacity(MarkOpacity(session.Id, sessionVariant)))
            {
                context.DrawText(drawnRole, new(x - 75, sessionY + 29 + labelOffset + (roleText.Height - drawnRole.Height)));
                context.DrawText(identityText, new(x - 75, sessionY + identityOffset + labelOffset));
                context.DrawText(clockText, new(x - 62, clockY));
            }
            if (clockOffset > 72) Target(new Rect(x - 75, sessionY + 51 + labelOffset, 195, clockBottom - sessionY - 51 - labelOffset), session.Id, observation: SceneKind.SessionStarted);
            var stemTop = Math.Min(419 + trailOffset, Math.Max(sessionY + (scene.Worktrees.Bands.Count > 0 ? 140 : 96 + labelOffset), clockBottom + 4));
            DrawWork(context, session, x, sessionY, identity, stemTop + 2, 411 + trailOffset, scene.Artifacts.Values.Any(file => file.Session == session.Id),
                primaryLabelScale);
            var artifactTargetTop = 411 + trailOffset;
            if (snapshotText is not null)
            {
                var snapshotY = Math.Max(sessionY + 112, clockBottom + 1);
                using (context.PushOpacity(MarkOpacity(session.Id, sessionVariant)))
                    context.DrawText(snapshotText, new(x - 75, snapshotY));
                artifactTargetTop = Math.Max(artifactTargetTop, snapshotY + snapshotText.Height + 2);
                var snapshotTargetBottom = Math.Min(snapshotY + 18, artifactTargetTop - 1);
                Target(new Rect(x - 75, snapshotY - 4, 195, snapshotTargetBottom - snapshotY + 4), session.Id, observation: SceneKind.SessionStarted);
            }

            // Every file of a session sits at the same place, so one is named there: the one selected anywhere in the window, hovered
            // or on the keyboard, else the latest; the session's other files (not their versions) are counted beside it. Names drawn one
            // over another made one unreadable word (issue 5). In recorded order, so the latest file's ring and target are the top ones.
            var files = scene.Artifacts.Values.Where(file => file.Session == session.Id).OrderBy(file => file.ObservationSequence).ToArray();
            var named = files.LastOrDefault(file => controller.LedgerSelection == file.Id || selectedPath.Contains(file.Id) || _hoveredNode == file.Id ||
                IsFocused && _keyboardTarget?.Id == file.Id) ?? files.LastOrDefault();
            var otherFiles = files.Select(file => file.Path).Distinct(StringComparer.Ordinal).Count() - 1;
            foreach (var artifact in files)
            {
                var pathBrush = (selectedPath.Contains(artifact.Id) || _hoveredNode == artifact.Id) ? SelectionBrush : stale.Contains(session.Id) ? Night.Amber : Night.Secondary;
                using (FadeMark(context, artifact.Id, x, 427 + trailOffset, 13, pathBrush))
                {
                    // The trail reads from the session down to the file it wrote.
                    var reveal = LineReveal(artifact.Id);
                    var trailStart = Math.Min(419 + trailOffset, Math.Max(sessionY + (scene.Worktrees.Bands.Count > 0 ? 140 : 96 + labelOffset), clockBottom + 4));
                    Line(context, new Point(x, trailStart), new Point(x, 419 + trailOffset), pathBrush, highlighted ? 2 : 1, reveal: reveal);
                    context.DrawEllipse(Night.Ground, new Pen(pathBrush, 1.5), new Point(x, 427 + trailOffset), 8, 8);
                    MarkOutline(context, artifact.Id, x, 427 + trailOffset, 12);
                    if (artifact == named)
                    {
                        var file = NodeLabel(artifact.Id) + (otherFiles > 0 ? " +" + otherFiles.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
                        _fileLabels.Add(file);
                        var fileText = LargerLabel(file, 10, primaryLabelScale, Night.Secondary, 180, mono: true)
                            ?? FormatText(file, 10, Night.Secondary, mono: true, width: 180, singleLine: true);
                        using (RevealLabel(context, reveal, 1))
                            context.DrawText(fileText, new(x + 17, 419 + trailOffset));
                    }
                }
                Target(new Rect(x - 12, artifactTargetTop, 210, 443 + trailOffset - artifactTargetTop), artifact.Id, observation: SceneKind.FileWritten);
                foreach (var check in scene.Checks.Values.Where(check => check.Artifact == artifact.Id))
                {
                    var state = check.Passed ? Night.Green : Night.Red;
                    using var fade = FadeMark(context, check.Id, x, 497 + trailOffset, 13, state);
                    // The check hangs from the file it ran against.
                    var reveal = LineReveal(check.Id);
                    Line(context, new Point(x, 436 + trailOffset), new Point(x, 485 + trailOffset), pathBrush, highlighted ? 2 : 1, reveal: reveal);
                    context.DrawRectangle(null, new Pen(state, 2), new Rect(x - 8, 489 + trailOffset, 16, 16), 2, 2);
                    Text(context, check.Passed ? "✓" : "×", x - 6, 486 + trailOffset, 15, Night.Text);
                    MarkOutline(context, check.Id, x, 497 + trailOffset, 14);
                    var result = ReplayLabels.Result(check); _checkCaptions.Add(result);
                    using (RevealLabel(context, reveal, 1))
                    {
                        var largerResult = LargerLabel(result, 12, Math.Min(primaryLabelScale, 1.4), state, 180, weight: FontWeight.SemiBold);
                        if (largerResult is { Height: <= 21 })
                            context.DrawText(largerResult, new(x + 18, Math.Min(483, 502 - largerResult.Height) + trailOffset));
                        else Text(context, result, x + 18, 483 + trailOffset, 12, state, weight: FontWeight.SemiBold);
                        // Wraps under the result rather than running past the last column.
                        Text(context, ReplayLabels.InjectedStop(check) +
                            (FullDetails ? " · " + ReplayTime.Short(check.At) : ""), x + 18, 503 + trailOffset, 10, Night.Muted, true, width: 165);
                    }
                    Target(new Rect(x - 16, 481 + trailOffset, 216, 48), check.Id, observation: SceneKind.CheckRecorded);
                }
            }
        }
        foreach (var groups in scene.Runs.Groups.GroupBy(group => group.RootSession))
            if (positions.TryGetValue(groups.Key, out var rootX))
            {
                var siblings = groups.ToArray();
                var selected = controller.SelectionKind == ReplaySelectionKind.ObservedMember && controller.Selection is { } memberId
                    ? scene.Runs.Members.GetValueOrDefault(memberId)?.GroupId : controller.SelectionKind == ReplaySelectionKind.ObservedRun ? controller.Selection : null;
                RunTray(context, siblings.FirstOrDefault(group => group.Id == selected) ?? siblings[0], rootX, siblings, clockBottoms[groups.Key]);
            }
        if (PathGuidance is { } guidance)
            Text(context, guidance, 70, SceneHeight - 10, 11, Night.Muted);
        DrawKeyboardFocus(context);
    }

    private bool PendingFor(string session) => controller.Scene.PendingProposals.Any(rule => rule.Proposer == session);
    private void Rule(DrawingContext context, RuleNode rule, IBrush brush, double x, double y, bool highlight)
    {
        var solid = rule.Basis == "user-stated";
        Shape(context, Diamond(x, y, 14), null, brush, highlight ? 2.5 : 1.5, !solid);
        if (solid) context.DrawEllipse(brush, null, new Point(x, y), 3, 3);
        if (controller.Scene.IsRulePinned(rule.Id))
        {
            var retentionRing = new Pen(Night.Text, 1);
            context.DrawEllipse(null, retentionRing, new Point(x, y), 16, 16);
            context.DrawEllipse(null, retentionRing, new Point(x, y), 19, 19);
        }
        MarkOutline(context, rule.Id, x, y, 21);
        Target(new Rect(x - 26, y - 28, 360, 68), rule.Id);
    }

    private void MarkOutline(DrawingContext context, string id, double x, double y, double radius)
    {
        var selected = controller.LedgerSelection == id;
        if (selected || _hoveredNode == id)
            InteractionVisuals.Outline(context, new Rect(x - radius, y - radius, radius * 2, radius * 2), selected);
    }
    private void RunTray(DrawingContext context, ObservedGroupNode group, Point root, IReadOnlyList<ObservedGroupNode> siblings, double clockBottom)
    {
        // The original artifact/check trail has priority. A dense canvas keeps group access in
        // the root Inspector/timeline rather than placing an opaque panel over provenance.
        var rootX = root.X; var y = root.Y + 112;
        const double width = 190, height = 148;
        var banded = controller.Scene.Worktrees.Bands.Count > 0;
        var leftEdge = banded ? 64 : 8; var rightEdge = banded ? 946 : SceneWidth - 8;
        var occupied = _targets.Select(target => target.Bounds).Concat(_trayBounds).ToArray();
        var lefts = new[] { Math.Clamp(rootX - 93, leftEdge, rightEdge - width), (double)leftEdge }
            .Concat(occupied.Select(bounds => bounds.Right + 8)).Where(left => left >= leftEdge && left + width <= rightEdge)
            .Distinct().OrderBy(left => Math.Abs(left + 93 - rootX));
        var available = lefts.Select(left => new Rect(left, y, width, height))
            .Where(bounds => occupied.All(item => !bounds.Inflate(4).Intersects(item))).ToArray();
        if (available.Length == 0) return;
        var bounds = available[0]; var x = bounds.X; _trayBounds.Add(bounds);
        var identity = HarnessPresentation.Brush(group.Harness);
        using var fade = FadeMark(context, group.Id, null, halo: null);
        var associationY = Math.Max(y - 2, clockBottom + 2);
        // The association path runs from the root session across, then down into the tray.
        var across = Math.Abs(x + 93 - rootX); var down = Math.Abs(y - associationY);
        var reveal = LineReveal(group.Id);
        Line(context, new(rootX, associationY), new(x + 93, associationY), identity, dashed: true,
            reveal: ArrivalMotion.SegmentReveal(reveal, 0, across, across + down));
        Line(context, new(x + 93, associationY), new(x + 93, y), identity,
            reveal: ArrivalMotion.SegmentReveal(reveal, across, down, across + down));
        context.DrawRectangle(Night.Panel, new Pen(controller.SelectionKind == ReplaySelectionKind.ObservedRun && controller.Selection == group.Id ? Night.Text : Night.Line, 1),
            bounds, 6, 6);
        // The halo is drawn over the panel, where the association line enters the tray, so the panel does not hide it.
        ArrivalHalo(context, group.Id, null, new Point(x + 93, y), 11, identity);
        Text(context, group.Members.Count == 0 ? "OBSERVER · NO CHILD STARTS" : "OBSERVED SUB-AGENTS", x + 8, y + 7, 9, Night.Secondary, width: width - 16);
        Text(context, group.Closed is null ? "ROOT grouping · open" : "ROOT grouping · closed", x + 8, y + 23, 9, Night.Muted, width: width - (siblings.Count > 1 ? 54 : 16));
        Target(new Rect(x, y, width, 40), group.Id, ReplaySelectionKind.ObservedRun);
        if (group.Folded)
        {
            context.DrawRectangle(Night.Raised, new Pen(identity, 1), new Rect(x + 8, y + 47, width - 16, 30), 3, 3);
            Text(context, group.Members.Count + " observed members · folded", x + 14, y + 55, 10, Night.Text, width: width - 28);
            Target(new Rect(x + 8, y + 47, width - 16, 30), group.Id, ReplaySelectionKind.ObservedRun);
        }
        else
            for (var i = 0; i < group.Members.Count; i++)
            {
                var member = group.Members[i]; var point = new Point(x + 15 + i % 10 * 17.5, y + 50 + i / 10 * 17);
                Shape(context, Hexagon(point.X, point.Y, 6), member.LatestIsStart ? null : identity, identity, 1.2);
                if (member.LatestIsStart) context.DrawEllipse(identity, null, point, 1.5, 1.5);
                if (controller.SelectionKind == ReplaySelectionKind.ObservedMember && controller.Selection == member.Id)
                    Shape(context, Hexagon(point.X, point.Y, 8.5), null, Night.Text, 1);
                Target(new Rect(point.X - 8, point.Y - 8, 16, 16), member.Id, ReplaySelectionKind.ObservedMember);
            }
        Text(context, group.Members.Count == 0 ? "No child starts observed." : $"{group.Members.Count} observed · {group.LatestStarts} start / {group.LatestStops} stop", x + 8, y + 118, 9, Night.Secondary, width: width - 16);
        Text(context, "Response activity · outcomes unknown", x + 8, y + 132, 8, Night.Muted, width: width - 16);
        if (siblings.Count > 1)
        {
            var index = siblings.Select((item, i) => (item, i)).Single(pair => pair.item.Id == group.Id).i;
            Text(context, $"{index + 1}/{siblings.Count} ›", x + width - 38, y + 23, 9, Night.Text, width: 34);
            Target(new Rect(x + width - 40, y + 20, 38, 18), siblings[(index + 1) % siblings.Count].Id, ReplaySelectionKind.ObservedRun);
        }
    }

    private void Target(Rect bounds, string id, ReplaySelectionKind kind = ReplaySelectionKind.LedgerItem, SceneKind? observation = null) =>
        _targets.Add((bounds, id, kind, observation));
    public string? NodeAt(Point point) => HitTarget(point).Id;

    private (Rect Bounds, string Id, ReplaySelectionKind Kind, SceneKind? Observation) HitTarget(Point point)
    {
        if (!SceneToCanvas.TryInvert(out var canvasToScene)) return default;
        var local = point.Transform(canvasToScene);
        return _targets.LastOrDefault(target => target.Bounds.Contains(local));
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var id = NodeAt(e.GetPosition(this));
        if (id == _hoveredNode) return;
        _hoveredNode = id; ToolTip.SetTip(this, id is null ? null : NodeIdentity(id)); InvalidateVisual();
    }
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e); _hoveredNode = null; ToolTip.SetTip(this, null); InvalidateVisual();
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var target = HitTarget(e.GetPosition(this));
        if (target.Id is { } id)
        {
            controller.SelectVisual(id, target.Kind, target.Observation, revealInspector);
            PresentSelection();
            e.Handled = true;
        }
    }
    /// <summary>A connecting line, drawn from <paramref name="a"/> towards <paramref name="b"/> as far as
    /// <paramref name="reveal"/>. Dashes start at <paramref name="a"/>, so a growing line keeps them in place.</summary>
    private static void Line(DrawingContext c, Point a, Point b, IBrush brush, double width = 1, bool dashed = false, double reveal = 1)
    {
        if (reveal <= 0) return;
        c.DrawLine(new Pen(brush, width, dashed ? new DashStyle([4,4], 0) : null), a, ArrivalMotion.PointAlong(a, b, reveal));
    }
    private void RuleWords(DrawingContext context, string words, double x, double y, IBrush brush)
    {
        var text = FormatText(words, 11, brush, width: 330);
        context.DrawText(text, new Point(x, y));
        _ruleWords.Add(new Rect(x, y, text.WidthIncludingTrailingWhitespace, text.Height));
    }

    /// <summary>How far below a rule's diamond its words can reach: they start 5 below it and are at most 44 tall.</summary>
    internal const double RuleWordsDepth = 52;

    /// <summary>Where a line from a rule bends, where its caption's anchor is on the line, and where the caption goes.</summary>
    internal readonly record struct RulePath(Point Bend, Point Anchor, Point Caption, double CaptionFraction);

    /// <summary>The path a line from a rule takes: straight down from <paramref name="start"/> to <paramref name="clearY"/>,
    /// below the rule's words, then straight to <paramref name="end"/>. The caption is placed beside the second leg, on the
    /// side the line does not run through, so the line never crosses the rule's words or its own caption.</summary>
    internal static RulePath PlanRuleLine(Point start, Point end, double clearY, double at = 0.5)
    {
        var bend = new Point(start.X, Math.Clamp(clearY, start.Y, Math.Max(start.Y, end.Y)));
        var stub = bend.Y - start.Y;
        var leg = Math.Sqrt((end.X - bend.X) * (end.X - bend.X) + (end.Y - bend.Y) * (end.Y - bend.Y));
        var total = stub + leg;
        var anchor = new Point(bend.X + (end.X - bend.X) * at, bend.Y + (end.Y - bend.Y) * at);
        // A text line is about 13 high. Down-right: above the line. Down-left: below it. Straight down: beside it.
        var caption = new Point(anchor.X + 8, end.X > bend.X ? anchor.Y - 17 : end.X < bend.X ? anchor.Y + 4 : anchor.Y - 6);
        return new(bend, anchor, caption, total <= 0 ? 1 : (stub + leg * at) / total);
    }

    /// <summary>Where along its second leg a delivery's caption goes: the middle, unless another delivery line runs
    /// through the caption there, then the nearest place along the leg where no line does. A caption never covers one
    /// already placed (issue 10: two deliveries of one revision fan out from one point, and every place crossed the other
    /// line, so both captions fell back to the middle, one over the other); where no place is clear of both, the nearest
    /// place clear of the captions wins.</summary>
    internal static double CaptionPlace(Point start, Point end, double clearY, Size caption, IEnumerable<(Point Start, Point End)> others,
        IReadOnlyList<Rect>? placed = null)
    {
        var legs = new List<(Point From, Point To)>();
        foreach (var other in others)
        {
            var bend = PlanRuleLine(other.Start, other.End, clearY).Bend;
            legs.Add((other.Start, bend)); legs.Add((bend, other.End));
        }
        double? apart = null;
        foreach (var at in (ReadOnlySpan<double>)[0.5, 0.4, 0.6, 0.3, 0.7, 0.2, 0.8])
        {
            var path = PlanRuleLine(start, end, clearY, at);
            var area = new Rect(path.Caption, caption);
            if (placed is not null && placed.Any(other => other.Inflate(2).Intersects(area))) continue;
            apart ??= at;
            if (SegmentCrosses(start, path.Bend, area) || SegmentCrosses(path.Bend, end, area)) continue;
            var clear = true;
            foreach (var leg in legs) if (SegmentCrosses(leg.From, leg.To, area)) { clear = false; break; }
            if (clear) return at;
        }
        return apart ?? 0.5;
    }

    /// <summary>Whether the segment from <paramref name="a"/> to <paramref name="b"/> passes through the area (Liang-Barsky clipping).</summary>
    private static bool SegmentCrosses(Point a, Point b, Rect area)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, low = 0, high = 1;
        foreach (var (p, q) in (ReadOnlySpan<(double, double)>)[(-dx, a.X - area.Left), (dx, area.Right - a.X), (-dy, a.Y - area.Top), (dy, area.Bottom - a.Y)])
        {
            if (p == 0) { if (q < 0) return false; continue; }
            var t = q / p;
            if (p < 0) low = Math.Max(low, t); else high = Math.Min(high, t);
            if (low > high) return false;
        }
        return true;
    }

    private static RulePath RuleLine(DrawingContext c, Point start, Point end, double clearY, IBrush brush, double width, bool dashed, double reveal, double at = 0.5)
    {
        var path = PlanRuleLine(start, end, clearY, at);
        var stub = path.Bend.Y - start.Y;
        var leg = Math.Sqrt((end.X - path.Bend.X) * (end.X - path.Bend.X) + (end.Y - path.Bend.Y) * (end.Y - path.Bend.Y));
        if (stub > 0) Line(c, start, path.Bend, brush, width, dashed, ArrivalMotion.SegmentReveal(reveal, 0, stub, stub + leg));
        Line(c, path.Bend, end, brush, width, dashed, ArrivalMotion.SegmentReveal(reveal, stub, leg, stub + leg));
        return path;
    }

    private IBrush RuleBrush(RuleNode rule, bool replaced) =>
        controller.Scene.PendingProposals.Any(candidate => candidate.Id == rule.Id) ? Night.Amber : replaced ? Night.Muted : Night.Text;
    private static void Shape(DrawingContext c, IReadOnlyList<Point> points, IBrush? fill, IBrush outline, double width, bool dashed = false)
    {
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        { path.BeginFigure(points[0], fill is not null); foreach (var p in points.Skip(1)) path.LineTo(p); path.EndFigure(true); }
        c.DrawGeometry(fill, new Pen(outline, width, dashed ? new DashStyle([3,3], 0) : null), geometry);
    }
    private static Point[] Diamond(double x, double y, double r) => [new(x,y-r), new(x+r,y), new(x,y+r), new(x-r,y)];
    private static Point[] Hexagon(double x, double y, double r) => Enumerable.Range(0,6)
        .Select(i => new Point(x + r * Math.Cos(i * Math.PI / 3), y + r * Math.Sin(i * Math.PI / 3))).ToArray();
    private static void Text(DrawingContext context, string value, double x, double y, double size, IBrush brush,
        bool mono = false, double width = 900, FontWeight? weight = null, bool singleLine = false)
        => context.DrawText(FormatText(value, size, brush, mono, width, weight, singleLine), new Point(x, y));
    private static FormattedText FormatText(string value, double size, IBrush brush,
        bool mono = false, double width = 900, FontWeight? weight = null, bool singleLine = false)
    {
        var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(mono ? Night.Mono : Night.Inter, weight: weight ?? FontWeight.Normal), size, brush)
        { MaxTextWidth = width, MaxTextHeight = 44, Trimming = TextTrimming.CharacterEllipsis };
        if (singleLine) text.MaxLineCount = 1;
        return text;
    }
    private static FormattedText? LargerLabel(string value, double size, double scale, IBrush brush,
        double width, bool mono = false, FontWeight? weight = null)
    {
        if (scale <= 1 || value.AsSpan().IndexOfAny("\r\n\v\f\u0085\u2028\u2029") >= 0) return null;
        var text = FormatText(value, size * scale, brush, mono, weight: weight, singleLine: true);
        return text.Width <= width ? text : null;
    }
    private static void Badge(DrawingContext context, string text, double x, double y, IBrush mark)
    {
        context.DrawRectangle(Night.Ground, new Pen(mark, 1), new Rect(x,y,122,22), 10, 10);
        Text(context, text, x + 8, y + 3, 10, Night.Text);
    }
}
