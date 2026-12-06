using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>
/// "From Relate" under a drawn answer: the statement the store runs, and on an explicit click its rows, the app's
/// wall-clock time and whether they agree with the drawing. The drawing itself still comes from the loaded events.
/// </summary>
public sealed partial class MainWindow
{
    private IMindStore? _attachedLedgerStore;
    private readonly HashSet<(StoreQueryKind, string)> _storeCypherShown = [];
    private readonly Dictionary<(StoreQueryKind, string), StoreQueryOutcome> _storeQueryOutcomes = [];
    private (StoreQueryKind, string)? _storeQueryRunning;

    /// <summary>Completes when the last explicit store run is on screen; null before the first run.</summary>
    internal Task? StoreQueryRun { get; private set; }

    /// <summary>A replay's own isolated store. The replay owns it and outlives the window; the window only reads it, on request.</summary>
    internal void AttachLedgerStore(IMindStore store) => _attachedLedgerStore = store;

    /// <summary>The Relate store this window may read, or null. The statements shown are the Relate store's, so no other kind of store is run.</summary>
    private RelateMindStore? QueryableStore => (_live?.Store ?? _attachedLedgerStore) as RelateMindStore;

    private void RenderFromRelate(StoreQueryKind kind, string target)
    {
        var key = (kind, target);
        var scene = _controller.Scene;
        var block = new StackPanel { Name = "FromRelate", Spacing = 8 };
        AutomationProperties.SetName(block, kind == StoreQueryKind.Stale ? "From Relate: sessions holding a replaced revision" : "From Relate: the path to the words");
        _details.Children.Add(block);
        Section("FROM RELATE", block);

        var buttons = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        var shown = _storeCypherShown.Contains(key);
        var show = ActionButton(shown ? "Hide the Cypher" : "Show the Cypher", () =>
        {
            if (!_storeCypherShown.Remove(key)) _storeCypherShown.Add(key);
            Refresh(this, EventArgs.Empty);
        });
        show.Name = "ShowStoreCypher"; show.Classes.Add("quiet");
        buttons.Children.Add(show);

        var store = QueryableStore;
        var atEnd = scene.Seq == _controller.Document.LastSequence;
        var running = _storeQueryRunning == key;
        if (store is not null && atEnd)
        {
            var run = ActionButton(running ? "Running on the store…" : "Run on the store", () => BeginStoreQuery(kind, target));
            // One run at a time; another block's run waits until this one is on screen.
            run.Name = "RunOnStore"; run.Classes.Add("quiet"); run.IsEnabled = _storeQueryRunning is null && !_windowClosed;
            buttons.Children.Add(run);
        }
        block.Children.Add(buttons);

        if (store is not null && _controller.Document.Origin == ReplayOrigin.AuthoredFixture)
            Detail("This store holds the authored design preview, not a recorded run.", name: "StoreQueryAuthored", parent: block);
        if (store is null) Detail("Running it on the store is not available in this view.", name: "StoreQueryUnavailable", parent: block);
        else if (!atEnd)
            Detail("The store holds the whole record, so the query runs only at its last position, where the drawing shows the same moment.",
                name: "StoreQueryUnavailable", parent: block);

        if (shown)
        {
            Detail(StoreQueryPresentation.Introduction(kind), parent: block);
            foreach (var statement in StoreQueryPresentation.Statements(kind))
            {
                Detail(statement.Step, parent: block);
                var text = new SelectableTextBlock { Name = "StoreCypherStatement", Text = statement.Cypher, FontFamily = Night.Mono, FontSize = 10.5, FontFeatures = ExactCharacters,
                    Foreground = Night.Text, TextWrapping = TextWrapping.Wrap };
                AutomationProperties.SetName(text, "Cypher · " + statement.Step);
                block.Children.Add(new Border { Background = Night.Raised, BorderBrush = Night.Line, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4), Padding = new Thickness(8), Child = text });
            }
            Section("PARAMETERS", block);
            foreach (var parameter in StoreQueryPresentation.Parameters(kind, _controller.Document.Workspace, target))
                block.Children.Add(new SelectableTextBlock { Name = "StoreCypherParameter", Text = parameter, FontFamily = Night.Mono, FontSize = 10.5, FontFeatures = ExactCharacters,
                    Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap });
        }

        if (_storeQueryOutcomes.TryGetValue(key, out var outcome) &&
            (!ReferenceEquals(outcome.Document, _controller.Document) || outcome.Seq != scene.Seq)) outcome = null;
        if (outcome is null) return;
        if (outcome.Failure is { } failure) { Detail(failure, name: "StoreQueryFailure", parent: block); return; }
        Detail(StoreQueryPresentation.Answered(outcome), name: "StoreQueryTiming", parent: block);
        foreach (var row in outcome.Rows)
            block.Children.Add(new SelectableTextBlock { Name = "StoreQueryRow", Text = row, FontFamily = Night.Mono, FontSize = 10.5,
                Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap });
        var agreement = new TextBlock { Name = "StoreQueryAgreement", Text = outcome.Agreement, TextWrapping = TextWrapping.Wrap,
            Foreground = outcome.Agrees ? Night.Secondary : Night.Amber };
        block.Children.Add(agreement);
    }

    private void BeginStoreQuery(StoreQueryKind kind, string target)
    {
        var store = QueryableStore;
        if (store is null || _windowClosed || _storeQueryRunning is not null) return;
        var document = _controller.Document;
        var scene = _controller.Scene;
        if (scene.Seq != document.LastSequence) return;
        _storeQueryRunning = (kind, target);
        StoreQueryRun = RunStoreQueryAsync(store, kind, target, document, scene);
        Refresh(this, EventArgs.Empty);
    }

    private async Task RunStoreQueryAsync(IMindStore store, StoreQueryKind kind, string target, ReplayDocument document, ReplayScene scene)
    {
        StoreQueryOutcome? outcome = null;
        try
        {
            var token = _windowLifetime.Token;
            // Off the UI thread; the answer is applied on it.
            outcome = await Task.Run(() => StoreQueryPresentation.RunAsync(store, kind, target, document, scene, token), token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            _storeQueryRunning = null;
            if (!_windowClosed)
            {
                if (outcome is not null) _storeQueryOutcomes[(kind, target)] = outcome;
                Refresh(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Gap 9: the existing behaviour check, one line per revision issued to the session that wrote this file version.</summary>
    /// <summary>JetBrains Mono joins "->" and "<-" into arrow glyphs; the Cypher boxes show the characters Relate runs.</summary>
    private static readonly FontFeatureCollection ExactCharacters = [new FontFeature { Tag = "calt", Value = 0 }, new FontFeature { Tag = "liga", Value = 0 }];

    private void RenderRuleIssuance(ArtifactNode artifact)
    {
        Section("BEHAVIOUR CHECK · " + Path.GetFileName(artifact.Path.Replace('\\', '/')), parent: null);
        foreach (var line in RuleIssuancePresentation.For(_controller.Document, _controller.Scene, artifact))
        {
            Detail(line.Text, name: "RuleIssuedBeforeWrite");
            FullDetail("Behaviour check rule-issued-before-write (an AgentEval tool-call assertion; the order comes from the recorded sequence): " + line.Notice);
            if (line.Packet is { } packet) Link(TraceLabel(packet), packet);
        }
        Detail(RuleIssuancePresentation.Caveat, name: "RuleIssuedBeforeWriteCaveat");
    }
}
