using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The chat's motion when a click takes it to a row (7 December 2026): an eased scroll from wherever the chat is to the row,
/// about 450 to 650 ms by distance (<see cref="ChatScrollMotion"/>), ending with the row's top a quarter of the way down; then
/// the row's selection outline appears, with a soft glow in the row's own author colour that fades in, holds and fades out
/// (about 1.2 s); the outline stays while the item is selected. A click during the scroll turns it towards the new row from where it is. Scrolling by hand stops it. With Less
/// motion the chat jumps there with no glow (MainWindow.Conversation.cs).
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Where the reached row's top ends: this share of the chat's height below its top.</summary>
    internal const double ChatRowPlace = 0.25;
    private const double ChatGlowBlur = 18;

    private readonly ChatScrollMotion _chatScroll = new();
    private readonly DispatcherTimer _chatTimer = new() { Interval = TimeSpan.FromMilliseconds(15) };
    private readonly long _chatClockStart = Stopwatch.GetTimestamp();
    private bool _chatTimerWired;
    private bool _chatGlowOnArrival;
    private bool _chatOutlineHeld;
    /// <summary>A scroll to a row is asked for and waits for the chat's layout (MainWindow.Conversation.cs).</summary>
    private bool _chatScrollPending;
    private Color? _chatGlowPending;
    private (TimeSpan Start, Color Color)? _chatGlow;
    private double? _chatOffsetSet;

    /// <summary>Tests only: the clock the chat's motion reads, so that a test can stand at any moment of it.</summary>
    internal Func<TimeSpan>? ChatClockForTests { get; set; }

    private TimeSpan ChatClock => ChatClockForTests?.Invoke() ?? Stopwatch.GetElapsedTime(_chatClockStart);

    /// <summary>True while the chat scrolls towards a row.</summary>
    internal bool ChatScrolling => _chatScroll.Running;

    /// <summary>True from the moment a scroll to a row is asked for until it ends: the outline and the glow wait for it.</summary>
    private bool ChatMoving => _chatScrollPending || _chatScroll.Running;

    /// <summary>The glow's strength on the reached row now, 0 to 1; 0 when there is none.</summary>
    internal double ChatGlowStrength => _chatGlow is { } glow ? ChatScrollMotion.Glow(ChatClock - glow.Start) : 0;

    /// <summary>The row the chat is at: the selected row, or the latest while the replay clock moves.</summary>
    private Control? ChatRow() =>
        _details.GetLogicalDescendants().OfType<Control>().FirstOrDefault(control => control.Classes.Contains("conversation-current"));

    /// <summary>Scrolls to <paramref name="destination"/>; with a colour, the row glows in it when the scroll ends.</summary>
    private void MoveChatTo(double destination, Color? glow)
    {
        ClearChatGlow();
        _chatGlowPending = glow;
        var now = ChatClock;
        if (!_chatScroll.Running && Math.Abs(_detailsScroll.Offset.Y - destination) < 0.5)
        {
            // Already there: nothing to scroll; the outline shows and the glow starts at once.
            ShowChatOutline();
            if (glow is { } color) _chatGlow = (now, color);
            _chatGlowPending = null;
        }
        else _chatScroll.Start(_detailsScroll.Offset.Y, destination, now);
        if (!_chatTimerWired)
        {
            _chatTimerWired = true;
            _chatTimer.Tick += (_, _) => AdvanceChatMotion();
        }
        _chatTimer.Start();
        AdvanceChatMotion();
    }

    /// <summary>One frame of the scroll and the glow, at the chat clock's time.</summary>
    internal void AdvanceChatMotion()
    {
        if (_windowClosed) { StopChatMotion(); return; }
        var now = ChatClock;
        if (_chatScroll.Running)
        {
            // An offset that is not the one set last was set by hand, or by another navigation: the scroll gives way to it.
            if (_chatOffsetSet is { } set && Math.Abs(_detailsScroll.Offset.Y - set) > 2)
            {
                _chatScroll.Stop();
                _chatGlowPending = null;
                ShowChatOutline();
            }
            else
            {
                var (offset, done) = _chatScroll.At(now);
                var maximum = Math.Max(0, _detailsScroll.ScrollBarMaximum.Y);
                _detailsScroll.Offset = new Vector(0, Math.Clamp(offset, 0, maximum));
                _chatOffsetSet = _detailsScroll.Offset.Y;
                if (done) ShowChatOutline();
                if (done && _chatGlowPending is { } color)
                {
                    _chatGlowPending = null;
                    _chatGlow = (now, color);
                }
            }
        }
        if (!_chatScroll.Running) _chatOffsetSet = null;
        RefreshChatGlow();
        if (_chatGlow is { } glow && now - glow.Start >= ChatScrollMotion.GlowDuration) ClearChatGlow();
        if (!_chatScroll.Running && _chatGlow is null) _chatTimer.Stop();
    }

    /// <summary>Puts the glow, at its strength now, on the row the chat is at; a row drawn again keeps it.</summary>
    private void RefreshChatGlow()
    {
        if (_chatGlow is not { } glow) return;
        var strength = ChatScrollMotion.Glow(ChatClock - glow.Start);
        if (ChatRow() is { } row && row.Classes.Contains("conversation-selected"))
            row.Effect = strength <= 0 ? null : new DropShadowEffect { OffsetX = 0, OffsetY = 0, BlurRadius = ChatGlowBlur, Color = glow.Color, Opacity = strength };
    }

    private void ClearChatGlow()
    {
        _chatGlow = null;
        if (ChatRow() is { } row) row.Effect = null;
    }

    private void StopChatMotion()
    {
        _chatScroll.Stop();
        _chatGlowPending = null;
        _chatOffsetSet = null;
        ClearChatGlow();
        ShowChatOutline();
        _chatTimer.Stop();
    }

    /// <summary>The selection outline on the reached row, now that the chat is there (or will not move).</summary>
    private void ShowChatOutline()
    {
        if (!_chatOutlineHeld) return;
        _chatOutlineHeld = false;
        if (ChatRow() is { } row && row.Classes.Contains("conversation-selected")) EmphasizeConversationRow(row, selected: true);
    }

    /// <summary>The row's own author colour: the harness's for the agent and for what is not words (its calls, files and checks),
    /// your green for yours and the brief, the Overseer's violet for its messages.</summary>
    private Color ChatGlowColor(Control row)
    {
        var brush = row.Classes.Contains("chat-overseer") ? Night.OverseerLine
            : row.Classes.Contains("chat-you") ? Night.Green
            : _conversationSession is { } id && _controller.Scene.Sessions.GetValueOrDefault(id) is { } session
                ? HarnessPresentation.Brush(session.Harness) : Night.Copilot;
        return brush is ISolidColorBrush solid ? solid.Color : Colors.White;
    }
}
