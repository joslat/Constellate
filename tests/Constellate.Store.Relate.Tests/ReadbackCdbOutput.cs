using System.Text;
using System.Text.RegularExpressions;

namespace Constellate.Store.Relate.Tests;

// Test-only diagnostics. Raw debugger output never leaves this streaming parser.
internal sealed class ReadbackCdbOutput
{
    internal const int InputLimit = 64 * 1024;
    internal const int ReportLimit = 8 * 1024;
    internal const string ReadyMarker = "CONSTELLATE_DEBUG_READY";
    internal const string BeginMarker = "CONSTELLATE_AV_BEGIN";
    internal const string EndMarker = "CONSTELLATE_AV_END";
    internal TaskCompletionSource<bool> Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static readonly Regex Frame = new(
        @"^(?<index>[0-9a-fA-F]{2})\s+(?<module>[A-Za-z_][A-Za-z0-9_.-]{0,63})(?:!(?<symbol>[A-Za-z_?$][A-Za-z0-9_:.$?@<>~-]{0,127}))?(?<offset>\+0x[0-9a-fA-F]{1,16})?$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private readonly object gate = new();
    private readonly StringBuilder line = new(512);
    private readonly List<string> frames = [];
    private int bytesRead;
    private bool discardLine, ready, begun, complete, accessViolation;
    private string? unavailable;

    internal void Accept(ReadOnlySpan<byte> bytes, bool stdout)
    {
        lock (gate)
        {
            if (unavailable == "output-limit") return; // The pumps still drain/discard both pipes.
            if (bytes.Length > InputLimit - bytesRead)
            {
                Fail("output-limit");
                line.Clear(); frames.Clear();
                return;
            }
            bytesRead += bytes.Length;
            if (!stdout || unavailable is not null) return;
            foreach (var value in bytes)
            {
                if (value == '\n')
                {
                    if (!discardLine) ParseLine(line.ToString().Trim());
                    line.Clear(); discardLine = false;
                }
                else if (value == '\r') { }
                else if (value > 0x7f || (value < 0x20 && value != '\t') || line.Length == 512)
                {
                    discardLine = true; line.Clear();
                }
                else if (!discardLine) line.Append((char)value);
            }
        }
    }

    private void ParseLine(string value)
    {
        if (value == ReadyMarker) { ready = true; Ready.TrySetResult(true); return; }
        if (!ready) return;
        if (value == BeginMarker)
        {
            if (begun) Fail("ambiguous-capture");
            begun = true;
            return;
        }
        if (!begun || complete) return;
        if (value == EndMarker) { complete = true; return; }
        if (value.Equals("ExceptionCode: c0000005 (Access violation)", StringComparison.OrdinalIgnoreCase))
        {
            accessViolation = true;
            return;
        }
        if (frames.Count == 32) return;
        var match = Frame.Match(value);
        if (!match.Success || (!match.Groups["symbol"].Success && !match.Groups["offset"].Success)) return;
        var index = Convert.ToInt32(match.Groups["index"].Value, 16);
        if (index != frames.Count) return;
        frames.Add($"#{index:x2} {match.Groups["module"].Value}" +
            (match.Groups["symbol"].Success ? "!" + match.Groups["symbol"].Value : "") + match.Groups["offset"].Value);
    }

    // Callers supply only fixed reason codes, never exception messages or debugger text.
    internal void Unavailable(ReadbackCdbFailure reason)
    {
        lock (gate)
        {
            if (reason == ReadbackCdbFailure.CleanupUnconfirmed) unavailable = "debugger-cleanup-unconfirmed";
            Fail(reason switch
            {
                ReadbackCdbFailure.UnsupportedPlatform => "unsupported-platform",
                ReadbackCdbFailure.InvalidPath => "invalid-debugger-path",
                ReadbackCdbFailure.StartFailed => "debugger-start-failed",
                ReadbackCdbFailure.AttachTimeout => "attach-timeout",
                ReadbackCdbFailure.AttachCancelled => "attach-cancelled",
                ReadbackCdbFailure.AttachFailed => "attach-failed",
                ReadbackCdbFailure.ReadFailed => "capture-read-failed",
                ReadbackCdbFailure.CleanupUnconfirmed => "debugger-cleanup-unconfirmed",
                _ => "capture-unavailable"
            });
        }
    }

    private void Fail(string reason)
    {
        unavailable ??= reason;
        Ready.TrySetResult(false);
    }

    internal void EndOutput()
    {
        lock (gate)
        {
            if (!ready) Fail("attach-failed");
            Ready.TrySetResult(false);
        }
    }

    internal string Report
    {
        get
        {
            lock (gate)
            {
                var reason = unavailable ?? (!ready ? "attach-not-reported" : begun && !complete ? "incomplete-capture" :
                    begun && (!accessViolation || frames.Count == 0) ? "unusable-stack" : null);
                if (reason is not null) return $"Native crash capture: not reported ({reason}).";
                if (!begun) return "Native crash capture: attached; no second-chance access violation observed.";
                var report = "Native crash capture: attached; exception 0xC0000005\n" + string.Join('\n', frames);
                return report.Length <= ReportLimit ? report : "Native crash capture: not reported (report-limit).";
            }
        }
    }
}

internal enum ReadbackCdbFailure
{
    UnsupportedPlatform, InvalidPath, StartFailed, AttachTimeout, AttachCancelled,
    AttachFailed, ReadFailed, CleanupUnconfirmed
}
