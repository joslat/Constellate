using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>The words for one recorded tool call: one folded line, and what the record holds.</summary>
internal static class ToolCallPresentation
{
    internal const string ReplyNote = "Claude Code’s words appear as it moves on, and its reply when this turn ends. No partial text is shown.";
    internal const string Recorded = "Recorded: the tool’s name, its native call id, the type, protocol, digest, size and position of the " +
        "frame that reported it, and the time it arrived. Its arguments and its output are not recorded.";

    /// <summary>
    /// "Read · 14:02:07 · returned 14:02:08" once its own return frame is recorded; "Working · Read since 14:02:07" only while this
    /// app runs the process that reported it; otherwise "Read · 14:02:07 · return not reported".
    /// </summary>
    internal static string Line(ToolCallNode call) => call.State switch
    {
        ToolCallState.Open => "Working · " + call.Label + " since " + Time(call.CalledAt),
        ToolCallState.Returned => call.Label + " · " + Time(call.CalledAt) + " · returned " + Time(call.ReturnedAt!.Value),
        _ => call.Label + " · " + Time(call.CalledAt) + " · return not reported"
    };

    /// <summary>What the record holds for this call, field by field.</summary>
    internal static string Tip(ToolCallNode call) => Recorded +
        "\nTool " + (call.Tool ?? "not reported") + " · call id " + (call.CallId ?? "not reported") +
        "\nCall frame " + call.CalledDigest + Frame(call.CalledBytes, call.Run, call.CalledOrdinal, call.Block) + " · received " + Time(call.CalledAt) +
        (call.ReturnedDigest is { } returned
            ? "\nReturn frame " + returned + Frame(call.ReturnedBytes, call.Run, call.ReturnedOrdinal, call.ReturnedBlock) +
                (call.ReturnedAt is { } at ? " · received " + Time(at) : "")
            : "\nReturn frame not reported") + "\nTimes are UTC.";

    private static string Frame(long? bytes, string run, long? ordinal, long? block) =>
        (bytes is { } size ? " · " + size.ToString(CultureInfo.InvariantCulture) + " bytes" : " · size not reported") +
        " · run " + run + (ordinal is { } frame ? " · frame " + frame.ToString(CultureInfo.InvariantCulture) : " · frame not reported") +
        (block is { } index ? " · block " + index.ToString(CultureInfo.InvariantCulture) : "");

    internal static string Time(DateTimeOffset at) => at.ToUniversalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
}

public sealed partial class MainWindow
{
    /// <summary>
    /// One folded line per call in the thread. While it is open, an owned session's thread also says when the reply comes. The line
    /// sits in a frame with no line of its own, so that, when a click goes to this call, it carries the selection outline and the
    /// glow as a bubble does (7 December).
    /// </summary>
    private Control ToolCallRow(ToolCallNode call, bool ownsSession)
    {
        var open = call.State == ToolCallState.Open;
        var row = new TextBlock
        {
            Name = "ConversationToolCall", Text = ToolCallPresentation.Line(call), FontFamily = Night.Mono, FontSize = 11,
            Foreground = open ? Night.Text : Night.Secondary, TextWrapping = TextWrapping.Wrap, LineHeight = 18,
            // Not words: a centred row between the chat's bubbles.
            TextAlignment = TextAlignment.Center, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        ToolTip.SetTip(row, ToolCallPresentation.Tip(call));
        var frame = new Border
        {
            Name = "ConversationToolCallRow", Child = row, BorderThickness = new Avalonia.Thickness(1), BorderBrush = Brushes.Transparent,
            CornerRadius = new Avalonia.CornerRadius(6), Padding = new Avalonia.Thickness(1)
        };
        _details.Children.Add(frame);
        if (open && ownsSession && !_controller.IsReplay)
            _details.Children.Add(new TextBlock
            {
                Name = "ConversationWorkingNote", Text = ToolCallPresentation.ReplyNote, FontSize = 10, Foreground = Night.Muted,
                TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center
            });
        return frame;
    }
}
