using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The little Markdown a chat bubble shows styled (the rehearsal of 8 December: Claude's replies showed **bold**, backticks and
/// "- " literally). The words stay as written: only the recognised markers go, and any other syntax is shown as it is.
/// </summary>
public sealed class ChatMarkdownTests
{
    /// <summary>The reply the rehearsal showed raw.</summary>
    private const string Finding = "**Is the plan done?** No. Steps 1 to 4 are ticked in `PLAN.md`";

    [Fact]
    public void TheRehearsalsReplyIsBoldWordsThenPlainWordsThenCode()
    {
        var blocks = ChatMarkdown.Parse(Finding);
        var paragraph = Assert.IsType<ChatParagraph>(Assert.Single(blocks));
        Assert.Equal(new[]
        {
            new ChatSpan("Is the plan done?", Bold: true), new ChatSpan(" No. Steps 1 to 4 are ticked in "), new ChatSpan("PLAN.md", Code: true)
        }, Assert.Single(paragraph.Lines));
        Assert.True(ChatMarkdown.IsStyled(blocks));
        Assert.Equal("Is the plan done? No. Steps 1 to 4 are ticked in PLAN.md", ChatMarkdown.Shown(blocks));
    }

    [Fact]
    public void ListItemsKeepTheirNumbersTheirLinesAndTheirDepth()
    {
        var blocks = ChatMarkdown.Parse("Done:\n- one\n- two, **bold**\n  and more of two\n\n1. first\n2) second\n   - under the second\n* starred");
        Assert.Equal(new ChatBlock[]
        {
            new ChatParagraph([[new("Done:")]], false),
            new ChatListItem("•", false, 0, [[new("one")]], false),
            new ChatListItem("•", false, 0, [[new("two, "), new("bold", Bold: true)], [new("and more of two")]], false),
            new ChatListItem("1.", true, 0, [[new("first")]], true),
            new ChatListItem("2)", true, 0, [[new("second")]], false),
            new ChatListItem("•", false, 1, [[new("under the second")]], false),
            new ChatListItem("•", false, 0, [[new("starred")]], false)
        }, blocks, BlockComparer.Instance);
        Assert.Equal("Done:\n• one\n• two, bold\nand more of two\n\n1. first\n2) second\n  • under the second\n• starred", ChatMarkdown.Shown(blocks));
    }

    [Fact]
    public void AFencedCodeBlockKeepsItsLinesExactlyAndNoMarkerInsideItIsRead()
    {
        const string Code = "dotnet test --filter \"A**b**\"\n  `x` - not a list\n\n1. not a list either";
        var blocks = ChatMarkdown.Parse("Run:\n```bash\n" + Code + "\n```\nDone.");
        Assert.Equal(new ChatBlock[]
        {
            new ChatParagraph([[new("Run:")]], false), new ChatCode(Code, false), new ChatParagraph([[new("Done.")]], false)
        }, blocks, BlockComparer.Instance);
        Assert.True(ChatMarkdown.IsStyled(blocks));
    }

    [Fact]
    public void BlankLinesPartParagraphsAndASingleNewlineStaysALine()
    {
        var blocks = ChatMarkdown.Parse("One\ntwo\n\n\nThree");
        Assert.Equal(new ChatBlock[] { new ChatParagraph([[new("One")], [new("two")]], false), new ChatParagraph([[new("Three")]], true) },
            blocks, BlockComparer.Instance);
        // Nothing in it is styled: it is shown as one plain text, as every message was before.
        Assert.False(ChatMarkdown.IsStyled(blocks));
    }

    [Theory]
    [InlineData("# A heading")]
    [InlineData("*one star* and _underscores_")]
    [InlineData("[a link](https://example.com) and <https://example.com>")]
    [InlineData("![an image](picture.png)")]
    [InlineData("<b>not html</b> &amp;")]
    [InlineData("**no closing pair")]
    [InlineData("a ** b ** c")]
    [InlineData("***three stars***")]
    [InlineData("`no closing backtick")]
    [InlineData("``` a fence with no end\nstill words")]
    [InlineData("-no space\n1.no space\n-")]
    [InlineData("\\*escaped\\* stays")]
    [InlineData("> a quote\n---\n| a | table |")]
    public void AnythingElseIsShownAsItIs(string words)
    {
        var blocks = ChatMarkdown.Parse(words);
        Assert.False(ChatMarkdown.IsStyled(blocks));
        Assert.Equal(words, ChatMarkdown.Shown(blocks));
    }

    [Theory]
    [InlineData("Use **`dotnet test`** now", "Use dotnet test now")]
    [InlineData("A `**not bold**` code span", "A **not bold** code span")]
    [InlineData("Two ``a `tick` inside`` spans", "Two a `tick` inside spans")]
    [InlineData("**one** and **two**", "one and two")]
    [InlineData("Keep  two  spaces **and  these**", "Keep  two  spaces and  these")]
    public void OnlyTheMarkersGoTheWordsStay(string words, string shown) => Assert.Equal(shown, ChatMarkdown.Shown(ChatMarkdown.Parse(words)));

    [AvaloniaFact]
    public void PlainWordsAreOneTextAsBeforeAndStyledWordsAreBlocksThatKeepTheWords()
    {
        const string Plain = "Plain words.\n\nA second paragraph, still plain.";
        var plain = Assert.IsType<TextBlock>(ChatMarkdown.Render(Plain, "Body", Night.Text));
        Assert.Equal((Plain, "Body", Plain), (plain.Text, plain.Name, ChatMarkdown.GetWords(plain)));

        const string Styled = Finding + "\n\nNext:\n- step 5\n- step 6\n\n```js\nexport const find = () => [];\n```";
        var panel = Assert.IsType<StackPanel>(ChatMarkdown.Render(Styled, "Body", Night.Text));
        Assert.Equal(("Body", Styled), (panel.Name, ChatMarkdown.GetWords(panel)));
        Assert.Contains("chat-markdown", panel.Classes);
        Assert.Equal(5, panel.Children.Count);

        // Bold in a heavier weight, code in the code font on a darker ground; the words in the body's own colour.
        var runs = Assert.IsType<TextBlock>(panel.Children[0]).Inlines!.OfType<Run>().ToArray();
        Assert.Equal(new[] { "Is the plan done?", " No. Steps 1 to 4 are ticked in ", "PLAN.md" }, runs.Select(run => run.Text));
        Assert.Equal(FontWeight.SemiBold, runs[0].FontWeight);
        Assert.Equal(FontWeight.Normal, runs[1].FontWeight);
        Assert.Same(Night.Mono, runs[2].FontFamily);
        Assert.NotNull(runs[2].Background);
        Assert.Same(Night.Text, ((TextBlock)panel.Children[0]).Foreground);

        // Each list item: its marker in a column of its own, the words beside it, so that a wrapped line hangs under the words.
        foreach (var (row, words) in new[] { (panel.Children[2], "step 5"), (panel.Children[3], "step 6") })
        {
            var item = Assert.IsType<Grid>(row);
            Assert.Contains("chat-list-item", item.Classes);
            Assert.Equal(2, item.ColumnDefinitions.Count);
            var marker = item.Children.OfType<TextBlock>().Single(child => Grid.GetColumn(child) == 0);
            var text = item.Children.OfType<TextBlock>().Single(child => Grid.GetColumn(child) == 1);
            Assert.Equal("•", marker.Text);
            Assert.Equal(words, string.Concat(text.Inlines!.OfType<Run>().Select(run => run.Text)));
            Assert.Equal(TextWrapping.Wrap, text.TextWrapping);
        }

        // The fenced block in the code font, exactly as written, with no fence and no language name.
        var code = Assert.IsType<Border>(panel.Children[4]);
        Assert.Contains("chat-code", code.Classes);
        var codeText = Assert.IsType<TextBlock>(code.Child);
        Assert.Equal("export const find = () => [];", codeText.Text);
        Assert.Same(Night.Mono, codeText.FontFamily);
    }

    /// <summary>Compares blocks by what they hold: their spans, line by line.</summary>
    private sealed class BlockComparer : IEqualityComparer<ChatBlock>
    {
        internal static readonly BlockComparer Instance = new();

        public bool Equals(ChatBlock? x, ChatBlock? y) => (x, y) switch
        {
            (ChatParagraph a, ChatParagraph b) => a.AfterBlank == b.AfterBlank && Same(a.Lines, b.Lines),
            (ChatListItem a, ChatListItem b) => (a.Marker, a.Ordered, a.Level, a.AfterBlank) == (b.Marker, b.Ordered, b.Level, b.AfterBlank) &&
                Same(a.Lines, b.Lines),
            (ChatCode a, ChatCode b) => a == b,
            _ => false
        };

        public int GetHashCode(ChatBlock block) => block.GetType().GetHashCode();

        private static bool Same(IReadOnlyList<IReadOnlyList<ChatSpan>> a, IReadOnlyList<IReadOnlyList<ChatSpan>> b) =>
            a.Count == b.Count && a.Zip(b).All(pair => pair.First.SequenceEqual(pair.Second));
    }
}
