using System.Buffers;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Constellate.Shared;

/// <summary>
/// One run's log file: <c>constellate-&lt;yyyyMMdd-HHmmss&gt;-&lt;pid&gt;.jsonl</c> (UTC) in the platform's log folder, one JSON
/// object per line: <c>t</c> (UTC, ISO 8601 with milliseconds), <c>lvl</c>, <c>area</c>, <c>evt</c>, <c>msg</c>, an optional flat
/// <c>data</c> object and an optional <c>ms</c> duration. Thread-safe and buffered; flushed on every warning or error, once a
/// second while lines wait, and at exit. The file is created by its first line, and then only the newest
/// <see cref="KeepFiles"/> run logs are kept. At <see cref="CapBytes"/> it writes one line saying so and keeps only warnings and
/// errors; at twice that it stops. Every string passes through <see cref="RunLogScrubber"/> on its way in.
/// </summary>
internal sealed class RunLogFile : IDisposable
{
    internal const int KeepFiles = 20;
    internal const long CapBytes = 10L * 1024 * 1024;
    internal const string Prefix = "constellate-";
    internal const string Extension = ".jsonl";
    private static readonly JsonWriterOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly object gate = new();
    private readonly RunLogScrubber scrubber;
    private readonly IPlatform platform;
    private readonly Func<DateTimeOffset> clock;
    private readonly long cap;
    private readonly int keep;
    private FileStream? stream;
    private Timer? flusher;
    private long written;
    private int level;
    private bool capped, stopped, dirty, failed, disposed;

    /// <param name="folder">The folder the file goes in; created owner-only when it is missing.</param>
    /// <param name="started">When the run started, for the file's name.</param>
    internal RunLogFile(string folder, RunLogLevel level, RunLogScrubber scrubber, DateTimeOffset started, int processId,
        IPlatform? platform = null, Func<DateTimeOffset>? clock = null, long cap = CapBytes, int keep = KeepFiles)
    {
        Folder = folder;
        Path = System.IO.Path.Combine(folder, FileName(started, processId));
        this.level = (int)level;
        this.scrubber = scrubber;
        this.platform = platform ?? Platform.Current;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
        this.cap = cap;
        this.keep = Math.Max(1, keep);
    }

    /// <summary>This process's run log, in the platform's log folder, scrubbing this machine's home folder, user name and secrets.</summary>
    internal static RunLogFile ForThisProcess(RunLogLevel level, IPlatform? platform = null)
    {
        var system = platform ?? Platform.Current;
        return new(system.LogFolder, level, RunLogScrubber.ForThisProcess(system), DateTimeOffset.UtcNow, Environment.ProcessId, system);
    }

    internal static string FileName(DateTimeOffset started, int processId) =>
        Prefix + started.UtcDateTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" +
        processId.ToString(CultureInfo.InvariantCulture) + Extension;

    internal string Folder { get; }
    internal string Path { get; }

    /// <summary>True once the first line created the file.</summary>
    internal bool Created { get { lock (gate) return stream is not null; } }

    internal RunLogLevel Level
    {
        get => (RunLogLevel)Volatile.Read(ref level);
        set => Volatile.Write(ref level, (int)value);
    }

    /// <summary>Whether an event at this level would be written now.</summary>
    internal bool Keeps(RunLogLevel at)
    {
        var current = Level;
        return at != RunLogLevel.Off && current != RunLogLevel.Off && at >= current && !(Volatile.Read(ref capped) && at < RunLogLevel.Warn);
    }

    internal void AddSecret(string secret) => scrubber.Add(secret);

    internal void Write(RunLogLevel at, string area, string evt, string msg, IReadOnlyList<KeyValuePair<string, object?>>? data = null, Exception? error = null)
    {
        if (!Keeps(at)) return;
        var now = clock();
        var bytes = Format(now, at, area, evt, msg, data ?? [], error);
        lock (gate)
        {
            if (disposed || stopped || failed || capped && at < RunLogLevel.Warn || !Open()) return;
            if (!capped && written + bytes.Length > cap)
            {
                capped = true;
                Append(Format(now, RunLogLevel.Warn, "log", "cap-reached", "The run log reached " + Megabytes(cap) +
                    "; from here it keeps only warnings and errors.", [], null));
                if (at < RunLogLevel.Warn) { FlushLocked(); return; }
            }
            if (capped && written + bytes.Length > 2 * cap)
            {
                stopped = true;
                Append(Format(now, RunLogLevel.Error, "log", "stopped", "The run log reached " + Megabytes(2 * cap) +
                    "; nothing more is written in this run.", [], null));
                FlushLocked();
                return;
            }
            Append(bytes);
            if (at >= RunLogLevel.Warn) FlushLocked();
        }
    }

    internal void Flush() { lock (gate) FlushLocked(); }

    /// <summary>The file's lines as written so far, flushed first. Empty when it was never created. Throws an
    /// <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when the file cannot be read; callers catch it.</summary>
    internal string[] ReadLines()
    {
        lock (gate)
        {
            FlushLocked();
            if (stream is null || !File.Exists(Path)) return [];
            using var reader = new StreamReader(new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), new UTF8Encoding(false));
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
    }

    /// <summary>Copies the file, flushed first, to <paramref name="destination"/>. False when there is nothing to copy or it failed.</summary>
    internal bool CopyTo(string destination)
    {
        lock (gate)
        {
            FlushLocked();
            if (stream is null) return false;
            try
            {
                using var source = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var target = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.Read);
                source.CopyTo(target);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>Flushes and closes the file. Never throws: a line that cannot be written is lost and nothing else.</summary>
    public void Dispose()
    {
        Timer? timer;
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            FlushLocked();
            // Closing writes what is still buffered, and that can fail as any write can (a full disk, a range another handle
            // locked, a volume that went away). The lines are lost, the handle is closed all the same, and the app never sees it.
            try { stream?.Dispose(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ObjectDisposedException) { failed = true; }
            stream = null;
            timer = flusher;
            flusher = null;
        }
        timer?.Dispose();
    }

    /// <summary>Deletes the oldest run logs in the folder so that, with the one about to be created, <paramref name="keep"/> remain.
    /// Only files named like a run log are touched; one that cannot be deleted is left.</summary>
    internal static void Rotate(string folder, int keep, string? except = null)
    {
        string[] logs;
        try { logs = Directory.GetFiles(folder, Prefix + "*" + Extension); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return; }
        foreach (var old in logs.Where(file => except is null || !string.Equals(file, except, StringComparison.OrdinalIgnoreCase))
                     .OrderByDescending(file => System.IO.Path.GetFileName(file), StringComparer.Ordinal).Skip(keep - 1))
        {
            try { File.Delete(old); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private bool Open()
    {
        if (stream is not null) return true;
        try
        {
            if (!Directory.Exists(Folder)) platform.CreateOwnerDirectory(Folder);
            Rotate(Folder, keep, Path);
            var options = new FileStreamOptions
            {
                Mode = FileMode.Append, Access = FileAccess.Write, Share = FileShare.ReadWrite | FileShare.Delete, BufferSize = 64 * 1024
            };
            platform.RestrictNewFile(options);
            stream = new FileStream(Path, options);
            written = stream.Length;
            flusher = new Timer(_ => Flush(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            failed = true;
            return false;
        }
    }

    private void Append(byte[] bytes)
    {
        try { stream!.Write(bytes); written += bytes.Length; dirty = true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { failed = true; }
    }

    private void FlushLocked()
    {
        if (stream is null || !dirty) return;
        try { stream.Flush(); dirty = false; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ObjectDisposedException) { failed = true; }
    }

    private static string Megabytes(long bytes) => (bytes / (1024 * 1024)).ToString(CultureInfo.InvariantCulture) + " MB";

    internal static string LevelName(RunLogLevel level) => level switch
    {
        RunLogLevel.Debug => "debug", RunLogLevel.Info => "info", RunLogLevel.Warn => "warn", RunLogLevel.Error => "error", _ => "off"
    };

    private byte[] Format(DateTimeOffset at, RunLogLevel lvl, string area, string evt, string msg,
        IReadOnlyList<KeyValuePair<string, object?>> data, Exception? error)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var json = new Utf8JsonWriter(buffer, JsonOptions))
        {
            json.WriteStartObject();
            json.WriteString("t", at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
            json.WriteString("lvl", LevelName(lvl));
            json.WriteString("area", scrubber.Scrub(area));
            json.WriteString("evt", scrubber.Scrub(evt));
            json.WriteString("msg", scrubber.Scrub(msg));
            double? ms = null;
            var open = false;
            void Begin() { if (!open) { json.WriteStartObject("data"); open = true; } }
            foreach (var (key, value) in data)
            {
                if (key == "ms" && Number(value) is { } duration) { ms = duration; continue; }
                Begin();
                WriteValue(json, key, value);
            }
            if (error is not null)
            {
                Begin();
                json.WriteString("exception", error.GetType().FullName);
                json.WriteString("message", scrubber.Scrub(error.Message));
                if (error.StackTrace is { } stack) json.WriteString("stack", scrubber.Scrub(stack));
                var inner = new List<string>();
                for (var cause = error.InnerException; cause is not null && inner.Count < 5; cause = cause.InnerException)
                    inner.Add(cause.GetType().FullName + ": " + cause.Message);
                if (inner.Count > 0) json.WriteString("inner", scrubber.Scrub(string.Join(" <- ", inner)));
            }
            if (open) json.WriteEndObject();
            if (ms is { } elapsed) json.WriteNumber("ms", elapsed);
            json.WriteEndObject();
        }
        buffer.Write("\n"u8);
        return buffer.WrittenSpan.ToArray();
    }

    private void WriteValue(Utf8JsonWriter json, string key, object? value)
    {
        switch (value)
        {
            case null: json.WriteNull(key); break;
            case string text: json.WriteString(key, scrubber.Scrub(text)); break;
            case bool flag: json.WriteBoolean(key, flag); break;
            case int or long or short or byte or sbyte or ushort or uint: json.WriteNumber(key, Convert.ToInt64(value, CultureInfo.InvariantCulture)); break;
            case ulong large: json.WriteNumber(key, large); break;
            case double or float or decimal when Number(value) is { } number && double.IsFinite(number): json.WriteNumber(key, number); break;
            case TimeSpan span: json.WriteNumber(key, Math.Round(span.TotalMilliseconds, 1)); break;
            case DateTimeOffset moment: json.WriteString(key, moment.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)); break;
            case DateTime moment: json.WriteString(key, moment.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)); break;
            case Enum named: json.WriteString(key, named.ToString()); break;
            default: json.WriteString(key, scrubber.Scrub(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")); break;
        }
    }

    private static double? Number(object? value) => value switch
    {
        double number => number, float number => number, decimal number => (double)number,
        int or long or short or byte or uint or ulong or ushort or sbyte => Convert.ToDouble(value, CultureInfo.InvariantCulture),
        TimeSpan span => Math.Round(span.TotalMilliseconds, 1),
        _ => null
    };
}

/// <summary>
/// What the run log never holds: every string is scrubbed before it is written. Secrets (values of environment variables whose
/// names say key, token, secret, password, credential, auth or connection, and values a process registers) become
/// <c>[redacted]</c>; the home folder becomes <c>~</c>; the user's name, standing as a word of its own, becomes <c>[user]</c>; and
/// any other profile folder's name (a Windows short name such as RUNNER~1, another account's folder under /Users or /home)
/// becomes <c>[user]</c> too.
/// </summary>
internal sealed class RunLogScrubber
{
    private static readonly System.Text.RegularExpressions.Regex ProfileFolders = new(
        """(?<root>[A-Za-z]:[\\/]Users[\\/]|/Users/|/home/)(?!(?:Shared|Public|Default|All Users|\[user\])(?:[\\/]|$))(?<name>[^\\/\s"':;]+)""",
        System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    internal const string Redacted = "[redacted]";
    internal const string User = "[user]";
    /// <summary>The shortest secret replaced: shorter values (a flag, a port) would blank ordinary words.</summary>
    internal const int ShortestSecret = 8;
    /// <summary>The shortest environment value treated as a secret.</summary>
    internal const int ShortestEnvironmentSecret = 12;
    private static readonly string[] SecretMarkers = ["KEY", "TOKEN", "SECRET", "PASSWORD", "PASSWD", "CREDENTIAL", "AUTH", "CONNECTION", "COOKIE"];

    private readonly object gate = new();
    private readonly string[] homes;
    private readonly string? user;
    private readonly StringComparison paths;
    private string[] secrets;

    internal RunLogScrubber(string? home, string? userName, StringComparison pathComparison, IEnumerable<string>? secrets = null)
    {
        var trimmed = string.IsNullOrEmpty(home) ? null : home.TrimEnd('\\', '/');
        homes = trimmed is not { Length: > 1 } ? [] : new[] { trimmed, trimmed.Replace('\\', '/') }.Distinct(StringComparer.Ordinal).ToArray();
        user = string.IsNullOrWhiteSpace(userName) || userName.Length < 2 ? null : userName;
        paths = pathComparison;
        this.secrets = (secrets ?? []).Where(secret => secret.Length >= ShortestSecret).Distinct(StringComparer.Ordinal)
            .OrderByDescending(secret => secret.Length).ToArray();
    }

    /// <summary>For this process: its home folder, user name and the secret values in its environment.</summary>
    internal static RunLogScrubber ForThisProcess(IPlatform platform) =>
        new(platform.ProfileFolder, Environment.UserName, platform.VolumePathComparison, SecretValues(Environment.GetEnvironmentVariables()));

    /// <summary>The values of variables whose names say they hold a secret.</summary>
    internal static IEnumerable<string> SecretValues(IDictionary environment)
    {
        foreach (DictionaryEntry entry in environment)
            if (entry.Key is string name && entry.Value is string value && value.Length >= ShortestEnvironmentSecret &&
                SecretMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase)))
                yield return value;
    }

    /// <summary>True when the variable's name says it holds a secret.</summary>
    internal static bool NamesASecret(string name) => SecretMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase));

    internal void Add(string secret)
    {
        if (string.IsNullOrEmpty(secret) || secret.Length < ShortestSecret) return;
        lock (gate)
        {
            if (secrets.Contains(secret, StringComparer.Ordinal)) return;
            secrets = secrets.Append(secret).OrderByDescending(value => value.Length).ToArray();
        }
    }

    internal string Scrub(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";
        var result = text;
        foreach (var secret in Volatile.Read(ref secrets))
            result = result.Replace(secret, Redacted, StringComparison.Ordinal);
        foreach (var home in homes)
            result = Replace(result, home, "~", paths, wordStart: false);
        if (user is not null) result = Replace(result, user, User, StringComparison.OrdinalIgnoreCase, wordStart: true);
        return ProfileFolders.Replace(result, match => match.Groups["root"].Value + User);
    }

    /// <summary>Replaces each occurrence that ends a word (and, with <paramref name="wordStart"/>, starts one): "ada" in
    /// "/Users/ada/x" but not in "adapter".</summary>
    private static string Replace(string text, string needle, string replacement, StringComparison comparison, bool wordStart)
    {
        var at = text.IndexOf(needle, comparison);
        if (at < 0) return text;
        var result = new StringBuilder(text.Length);
        var from = 0;
        while (at >= 0)
        {
            var end = at + needle.Length;
            var startsWord = !wordStart || at == 0 || !char.IsLetterOrDigit(text[at - 1]);
            var endsWord = end == text.Length || !char.IsLetterOrDigit(text[end]);
            if (startsWord && endsWord)
            {
                result.Append(text, from, at - from).Append(replacement);
                from = end;
            }
            at = text.IndexOf(needle, at + Math.Max(1, needle.Length), comparison);
        }
        return result.Append(text, from, text.Length - from).ToString();
    }
}

/// <summary>The run summary a person copies for a bug report: the start lines, then the warnings and errors among the last lines.</summary>
internal static class RunLogSummary
{
    internal const int Tail = 200;

    internal static string Text(IReadOnlyList<string> lines, string fileName, int tail = Tail)
    {
        var text = new StringBuilder();
        text.Append("Constellate run summary · ").Append(fileName).Append(" · ").Append(lines.Count.ToString(CultureInfo.InvariantCulture))
            .AppendLine(" lines");
        var start = lines.Select(Parse).Where(line => line is { Area: "app" } && line.Value.Evt.StartsWith("start", StringComparison.Ordinal)).ToArray();
        var problems = lines.Skip(Math.Max(0, lines.Count - tail)).Select(Parse)
            .Where(line => line is { Level: "warn" or "error" }).ToArray();
        text.AppendLine("Start:");
        foreach (var line in start) text.AppendLine(Describe(line!.Value));
        if (start.Length == 0) text.AppendLine("  (no start lines)");
        text.Append("Warnings and errors in the last ").Append(tail.ToString(CultureInfo.InvariantCulture)).AppendLine(" lines:");
        foreach (var line in problems) text.AppendLine(Describe(line!.Value));
        if (problems.Length == 0) text.AppendLine("  (none)");
        return text.ToString();
    }

    /// <summary>The last warning or error, as "area/evt: message", or null.</summary>
    internal static string? LastProblem(IReadOnlyList<string> lines) =>
        lines.Select(Parse).LastOrDefault(line => line is { Level: "warn" or "error" }) is { } last
            ? last.Area + "/" + last.Evt + ": " + last.Msg + (last.Exception is { } type ? " (" + type + ")" : "") : null;

    internal readonly record struct Line(string T, string Level, string Area, string Evt, string Msg, string? Data, double? Ms, string? Exception);

    internal static Line? Parse(string line)
    {
        try
        {
            using var json = JsonDocument.Parse(line);
            var root = json.RootElement;
            string Text(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
            string? data = null, exception = null;
            if (root.TryGetProperty("data", out var values) && values.ValueKind == JsonValueKind.Object)
            {
                data = string.Join(" ", values.EnumerateObject().Where(entry => entry.Name != "stack")
                    .Select(entry => entry.Name + "=" + (entry.Value.ValueKind == JsonValueKind.String ? entry.Value.GetString() : entry.Value.GetRawText())));
                if (values.TryGetProperty("exception", out var type)) exception = type.GetString();
            }
            double? ms = root.TryGetProperty("ms", out var elapsed) && elapsed.ValueKind == JsonValueKind.Number ? elapsed.GetDouble() : null;
            return new(Text("t"), Text("lvl"), Text("area"), Text("evt"), Text("msg"), data, ms, exception);
        }
        catch (JsonException) { return null; }
    }

    private static string Describe(Line line) =>
        "  " + line.T + " " + line.Level.ToUpperInvariant().PadRight(5) + " " + line.Area + "/" + line.Evt + "  " + line.Msg +
        (string.IsNullOrEmpty(line.Data) ? "" : "  " + line.Data) +
        (line.Ms is { } ms ? "  (" + ms.ToString("0.#", CultureInfo.InvariantCulture) + " ms)" : "");
}
