using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>A run of a chat message's words, as shown: in bold, in the code font, both, or plain.</summary>
internal sealed record ChatSpan(string Text, bool Bold = false, bool Code = false);

/// <summary>One block of a chat message: a paragraph, a list item or a fenced code block.</summary>
/// <param name="AfterBlank">A blank line comes before it. It is set apart from the block above, as one of another kind is.</param>
internal abstract record ChatBlock(bool AfterBlank);

/// <summary>Lines of words, each its own line as written.</summary>
internal sealed record ChatParagraph(IReadOnlyList<IReadOnlyList<ChatSpan>> Lines, bool AfterBlank) : ChatBlock(AfterBlank);

/// <param name="Marker">"•" for "- ", "* " or "+ "; the number as written, with its "." or ")", for an ordered item.</param>
/// <param name="Level">How far it is indented under an item above it, from 0.</param>
internal sealed record ChatListItem(string Marker, bool Ordered, int Level, IReadOnlyList<IReadOnlyList<ChatSpan>> Lines, bool AfterBlank)
    : ChatBlock(AfterBlank);

/// <summary>The lines between a fence of three or more backticks and its closing fence, exactly as written.</summary>
internal sealed record ChatCode(string Text, bool AfterBlank) : ChatBlock(AfterBlank);

/// <summary>
/// The little Markdown a chat bubble shows as styled text (the rehearsal of 8 December saw Claude's replies with their **, ` and
/// "- " shown literally): **bold**, `inline code` in the code font, "- " and "1. " list items with a hanging indent, blank-line
/// paragraphs, and fenced code blocks in the code font. Text only: no link opens, no image loads, no HTML is read. The words
/// stay as written: only these markers are taken away, and any other syntax (a heading, *one star*, a link, an unclosed **, a
/// fence with no end) is shown as it is. The same for every author: Claude, you and the Overseer.
/// </summary>
internal static class ChatMarkdown
{
    /// <summary>The words of a message exactly as recorded, on the control that shows them, styled or not.</summary>
    internal static readonly AttachedProperty<string?> WordsProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Words", typeof(ChatMarkdown));

    internal static string? GetWords(Control control) => control.GetValue(WordsProperty);

    // Immutable: it is made wherever this class is first used, a test thread included, and belongs to no thread.
    private static readonly IBrush CodeBrush = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromArgb(0x48, 0x00, 0x00, 0x00));
    private const int MaxLevel = 4;

    /// <summary>The message's blocks, in order.</summary>
    internal static IReadOnlyList<ChatBlock> Parse(string words)
    {
        var lines = words.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var blocks = new List<ChatBlock>();
        var paragraph = new List<string>();
        var blank = false;
        void Flush()
        {
            if (paragraph.Count == 0) return;
            blocks.Add(new ChatParagraph(paragraph.Select(Inline).ToArray(), blank));
            paragraph.Clear();
            blank = false;
        }
        for (var i = 0; i < lines.Length;)
        {
            var line = lines[i];
            if (Fence(line) is { } fence && Closing(lines, i + 1, fence) is { } end)
            {
                Flush();
                blocks.Add(new ChatCode(string.Join('\n', lines[(i + 1)..end]), blank));
                blank = false;
                i = end + 1;
                continue;
            }
            if (string.IsNullOrWhiteSpace(line))
            {
                Flush();
                blank = blocks.Count > 0;
                i++;
                continue;
            }
            if (Item(line) is { } item)
            {
                Flush();
                var itemLines = new List<string> { item.Text };
                i++;
                // A line indented under the item, and not an item or a fence itself, goes on with it.
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && Item(lines[i]) is null && Fence(lines[i]) is null &&
                    Indent(lines[i]) >= item.Indent + 2)
                    itemLines.Add(lines[i++].TrimStart(' '));
                blocks.Add(new ChatListItem(item.Marker, item.Ordered, Math.Min(item.Indent / 2, MaxLevel), itemLines.Select(Inline).ToArray(), blank));
                blank = false;
                continue;
            }
            paragraph.Add(line);
            i++;
        }
        Flush();
        return blocks;
    }

    /// <summary>Whether anything in the message is styled; a message with none is shown as one plain text, as before.</summary>
    internal static bool IsStyled(IReadOnlyList<ChatBlock> blocks) => blocks.Any(block => block switch
    {
        ChatParagraph paragraph => paragraph.Lines.Any(line => line.Any(span => span.Bold || span.Code)),
        _ => true
    });

    /// <summary>What the message shows, as text: its words without the markers taken away, a list item after its marker.</summary>
    internal static string Shown(IReadOnlyList<ChatBlock> blocks) => string.Join("\n", blocks.Select((block, index) =>
        (index > 0 && block.AfterBlank ? "\n" : "") + block switch
        {
            ChatParagraph paragraph => Lines(paragraph.Lines),
            ChatListItem item => new string(' ', item.Level * 2) + item.Marker + " " + Lines(item.Lines),
            ChatCode code => code.Text,
            _ => ""
        }));

    private static string Lines(IReadOnlyList<IReadOnlyList<ChatSpan>> lines) => string.Join("\n", lines.Select(line => string.Concat(line.Select(span => span.Text))));

    /// <summary>
    /// The control that shows a message's words: one plain text when nothing in it is styled, so a plain message reads exactly as
    /// before; otherwise one block under another. Either carries the words as recorded (<see cref="WordsProperty"/>) and its name.
    /// </summary>
    internal static Control Render(string words, string? name, IBrush foreground, double? fontSize = null, double lineHeight = 20)
    {
        var blocks = Parse(words);
        if (!IsStyled(blocks))
        {
            var plain = Body(foreground, fontSize, lineHeight);
            plain.Name = name;
            plain.Text = words;
            plain.SetValue(WordsProperty, words);
            return plain;
        }
        var panel = new StackPanel { Name = name, Spacing = 0 };
        panel.Classes.Add("chat-markdown");
        panel.SetValue(WordsProperty, words);
        AutomationProperties.SetName(panel, Shown(blocks));
        for (var index = 0; index < blocks.Count; index++)
        {
            var block = blocks[index];
            Control shown = block switch
            {
                ChatParagraph paragraph => Text(paragraph.Lines, foreground, fontSize, lineHeight),
                ChatListItem item => ListItem(item, foreground, fontSize, lineHeight),
                ChatCode code => CodeBlock(code.Text, foreground, fontSize),
                _ => throw new InvalidOperationException("Unknown chat block.")
            };
            // Blocks a blank line parts, and blocks of another kind, are set apart; the items of one list sit close together.
            var apart = index > 0 && (block.AfterBlank || block.GetType() != blocks[index - 1].GetType() || block is not ChatListItem);
            shown.Margin = new Thickness(shown.Margin.Left, index == 0 ? 0 : apart ? 8 : 2, 0, 0);
            panel.Children.Add(shown);
        }
        return panel;
    }

    private static TextBlock Body(IBrush foreground, double? fontSize, double lineHeight)
    {
        var text = new TextBlock { Foreground = foreground, FontFamily = Night.Inter, TextWrapping = TextWrapping.Wrap, LineHeight = lineHeight };
        if (fontSize is { } size) text.FontSize = size;
        return text;
    }

    private static TextBlock Text(IReadOnlyList<IReadOnlyList<ChatSpan>> lines, IBrush foreground, double? fontSize, double lineHeight)
    {
        var text = Body(foreground, fontSize, lineHeight);
        var inlines = new InlineCollection();
        for (var index = 0; index < lines.Count; index++)
        {
            if (index > 0) inlines.Add(new LineBreak());
            foreach (var span in lines[index])
            {
                var run = new Run(span.Text);
                if (span.Bold) run.FontWeight = FontWeight.SemiBold;
                if (span.Code)
                {
                    run.FontFamily = Night.Mono;
                    run.Background = CodeBrush;
                    if (fontSize is { } size) run.FontSize = size - 1;
                }
                inlines.Add(run);
            }
        }
        text.Inlines = inlines;
        AutomationProperties.SetName(text, Lines(lines));
        return text;
    }

    private static Grid ListItem(ChatListItem item, IBrush foreground, double? fontSize, double lineHeight)
    {
        // The marker in a column of its own, the words beside it: a line that wraps starts under the words, not under the marker.
        var marker = Body(foreground, fontSize, lineHeight);
        marker.Text = item.Marker;
        marker.TextWrapping = TextWrapping.NoWrap;
        marker.MinWidth = 14;
        marker.Margin = new Thickness(0, 0, 6, 0);
        marker.Classes.Add("chat-list-marker");
        var words = Text(item.Lines, foreground, fontSize, lineHeight);
        Grid.SetColumn(words, 1);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(item.Level * 16, 0, 0, 0), Children = { marker, words } };
        row.Classes.Add("chat-list-item");
        return row;
    }

    private static Border CodeBlock(string code, IBrush foreground, double? fontSize)
    {
        var text = new TextBlock
        {
            Text = code, Foreground = foreground, FontFamily = Night.Mono, TextWrapping = TextWrapping.Wrap, LineHeight = 18,
            FontSize = (fontSize ?? 13) - 1
        };
        var block = new Border { Background = CodeBrush, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 6), Child = text,
            HorizontalAlignment = HorizontalAlignment.Stretch };
        block.Classes.Add("chat-code");
        return block;
    }

    /// <summary>A fence that opens a code block: up to three spaces, three or more backticks, then an info string with no backtick.</summary>
    private static int? Fence(string line)
    {
        var indent = Indent(line);
        if (indent > 3) return null;
        var count = 0;
        while (indent + count < line.Length && line[indent + count] == '`') count++;
        return count >= 3 && !line[(indent + count)..].Contains('`') ? count : null;
    }

    /// <summary>The line that closes a fence of <paramref name="length"/> backticks: as many or more, and nothing else.</summary>
    private static int? Closing(string[] lines, int from, int length)
    {
        for (var index = from; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length >= length && line.All(character => character == '`') && Indent(lines[index]) <= 3) return index;
        }
        return null;
    }

    /// <summary>A list item: "- ", "* " or "+ ", or a number of one to nine digits with "." or ")", then a space and its words.</summary>
    private static (string Marker, bool Ordered, int Indent, string Text)? Item(string line)
    {
        var indent = Indent(line);
        var at = indent;
        if (at < line.Length && line[at] is '-' or '*' or '+')
        {
            if (at + 1 < line.Length && line[at + 1] == ' ' && line[(at + 1)..].Trim().Length > 0)
                return ("•", false, indent, line[(at + 2)..].TrimStart(' '));
            return null;
        }
        var digits = 0;
        while (at + digits < line.Length && char.IsAsciiDigit(line[at + digits])) digits++;
        if (digits is 0 or > 9 || at + digits + 1 >= line.Length || line[at + digits] is not ('.' or ')') || line[at + digits + 1] != ' ' ||
            line[(at + digits + 1)..].Trim().Length == 0)
            return null;
        return (line[at..(at + digits + 1)], true, indent, line[(at + digits + 2)..].TrimStart(' '));
    }

    private static int Indent(string line)
    {
        var count = 0;
        while (count < line.Length && line[count] == ' ') count++;
        return count;
    }

    /// <summary>
    /// One line's spans. A code span is a run of backticks closed by a run of the same length; its words are kept exactly. Bold is a
    /// pair of "**", the first followed and the second preceded by a character that is not a space, outside code spans; a "**" with
    /// no pair, and any other run of stars, is shown as it is.
    /// </summary>
    internal static IReadOnlyList<ChatSpan> Inline(string line)
    {
        // Code spans first: they take precedence over every other marker.
        var codes = new List<(int Start, int End, int Fence)>();
        for (var at = 0; at < line.Length;)
        {
            if (line[at] != '`') { at++; continue; }
            var run = Run(line, at, '`');
            var close = -1;
            for (var next = at + run; next < line.Length;)
            {
                if (line[next] != '`') { next++; continue; }
                var length = Run(line, next, '`');
                if (length == run) { close = next; break; }
                next += length;
            }
            if (close < 0) { at += run; continue; }
            codes.Add((at, close + run, run));
            at = close + run;
        }
        bool InCode(int index) => codes.Any(code => index >= code.Start && index < code.End);

        // Then the pairs of "**" outside them.
        var bold = new List<int>();
        int? open = null;
        for (var at = 0; at < line.Length;)
        {
            if (line[at] != '*' || InCode(at)) { at++; continue; }
            var run = Run(line, at, '*');
            if (run == 2)
            {
                var before = at > 0 ? line[at - 1] : ' ';
                var after = at + 2 < line.Length ? line[at + 2] : ' ';
                if (open is { } start && !char.IsWhiteSpace(before) && at > start + 2)
                {
                    bold.Add(start);
                    bold.Add(at);
                    open = null;
                }
                else if (open is null && !char.IsWhiteSpace(after)) open = at;
            }
            at += run;
        }

        var spans = new List<ChatSpan>();
        var text = new System.Text.StringBuilder();
        var strong = false;
        void Emit(bool code)
        {
            if (text.Length == 0) return;
            var value = text.ToString();
            text.Clear();
            if (spans.Count > 0 && spans[^1] is { } last && last.Bold == strong && last.Code == code)
                spans[^1] = last with { Text = last.Text + value };
            else spans.Add(new(value, strong, code));
        }
        for (var at = 0; at < line.Length;)
        {
            if (codes.FirstOrDefault(code => code.Start == at) is { Fence: > 0 } span)
            {
                Emit(code: false);
                text.Append(line, span.Start + span.Fence, span.End - span.Start - 2 * span.Fence);
                Emit(code: true);
                at = span.End;
                continue;
            }
            if (bold.Contains(at))
            {
                Emit(code: false);
                strong = !strong;
                at += 2;
                continue;
            }
            text.Append(line[at]);
            at++;
        }
        Emit(code: false);
        return spans;
    }

    private static int Run(string line, int at, char character)
    {
        var length = 0;
        while (at + length < line.Length && line[at + length] == character) length++;
        return length;
    }
}
