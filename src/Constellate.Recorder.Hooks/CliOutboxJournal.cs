using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Prospective local metadata, never credentials or store authority.</summary>
internal sealed record CliOutboxManifest([property: JsonRequired] int Version, [property: JsonRequired] string Directory,
    [property: JsonRequired] string Run, [property: JsonRequired] string Endpoint, [property: JsonRequired] string Workspace,
    [property: JsonRequired] string Session, [property: JsonRequired] string Grant);
internal sealed record CliOutboxIntent([property: JsonRequired] long Ordinal,
    [property: JsonRequired] ProjectionDisposition Projection, [property: JsonRequired] SceneEvent Event);
internal sealed record CliOutboxEntry(CliOutboxIntent Intent, EventReceipt? Receipt);

internal sealed record CliJournalValidationPhaseObservation(string Phase, string InclusiveScope,
    long Entered, long Completed, long Failed, long Timed, long TimingUnavailable,
    double? InclusiveTotalMilliseconds, double? InclusiveMaxMilliseconds);
internal sealed record CliFileGuardObservation(CliJournalValidationPhaseObservation Path,
    CliJournalValidationPhaseObservation? WindowsAclAcquisition, CliJournalValidationPhaseObservation? WindowsAclValidation)
{
    public string Boundary => "existing whole-validation file guards only; Windows-only regions unreported on other platforms";
    public string Overlap => "guard regions nest inside FileGuard, catalog/read-hash and whole validation; do not add nested inclusive totals";
}
internal sealed record CliJournalValidationObservation(long Entered, long Completed, long Failed, long Timed,
    long TimingUnavailable, double? InclusiveTotalMilliseconds, double? InclusiveMaxMilliseconds)
{
    public CliJournalValidationPhaseObservation? Catalog { get; init; }
    public CliJournalValidationPhaseObservation? FileGuard { get; init; }
    public CliJournalValidationPhaseObservation? ReadHash { get; init; }
    public CliFileGuardObservation? FileGuardDetails { get; init; }
    public string Boundary => "original RequireUnchangedCoreAsync body including awaits; per-journal inclusive timing";
    public string ObservationPoint => "after original body completion/failure; earlier records are immutable";
    public string Overlap => "file guard nests inside catalog and read/hash; inclusive totals also overlap callbacks/lifecycle; do not add";
}
/// <summary>One exclusively owned, private, bounded journal. Published bytes are never replaced or removed.</summary>
internal sealed class CliOutboxJournal : IDisposable
{
    internal const int MaxIntents = 8192;
    private const int MaxFiles = MaxIntents * 2 + 4098;
    private const long MaxBytes = 64L * 1024 * 1024;
    private readonly FileStream owner;
    private readonly Dictionary<string, byte[]> published = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim publication = new(1, 1);
    private readonly Action<CliJournalValidationObservation>? observeValidation;
    private readonly TimeProvider validationClock;
    private long validationsEntered, validationsCompleted, validationsFailed, validationsTimed, validationTimingUnavailable;
    private double validationTotalMilliseconds, validationMaxMilliseconds;
    private readonly ValidationPhase? catalogPhase, fileGuardPhase, readHashPhase;
    private readonly ClaudeSubagentHookFiles.ValidationFileGuardPhases? fileGuardDetails;
    internal string Directory { get; }
    internal CliOutboxManifest Manifest { get; }

    private CliOutboxJournal(string directory, CliOutboxManifest manifest, FileStream owner, byte[] manifestBytes,
        Action<CliJournalValidationObservation>? observeValidation = null, TimeProvider? validationClock = null)
    {
        Directory = directory; Manifest = manifest; this.owner = owner; published.Add("manifest.json", SHA256.HashData(manifestBytes));
        this.observeValidation = observeValidation; this.validationClock = validationClock ?? TimeProvider.System;
        if (observeValidation is not null)
        {
            catalogPhase = new(this.validationClock); fileGuardPhase = new(this.validationClock); readHashPhase = new(this.validationClock);
            fileGuardDetails = new(this.validationClock);
        }
    }

    internal static CliOutboxJournal Create(string runDirectory, string run, StandardCliBinding binding,
        Action<CliJournalValidationObservation>? observeValidation = null, TimeProvider? validationClock = null)
    {
        ValidateBinding(binding); SceneEventValidation.Identifier(run);
        var full = FullRun(runDirectory); var directory = Path.Combine(full, "cli-recording");
        ClaudeSubagentHookFiles.CreateDirectory(directory);
        FileStream? owner = null;
        try
        {
            owner = OpenLock(directory, FileMode.CreateNew);
            var manifest = new CliOutboxManifest(1, full, run, binding.Endpoint.AbsoluteUri, binding.Workspace, binding.Session, binding.Grant);
            var path = Path.Combine(directory, "manifest.json");
            var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, SceneEventJson.Options);
            using (var file = OpenNew(path))
            { file.Write(manifestBytes); file.Flush(true); }
            return new(directory, manifest, owner, manifestBytes, observeValidation, validationClock);
        }
        catch { owner?.Dispose(); throw Invalid(); }
    }

    internal static async Task<CliOutboxJournal> OpenAsync(string runDirectory, StandardCliBinding binding)
    {
        ValidateBinding(binding); var full = FullRun(runDirectory);
        ClaudeSubagentHookFiles.RequireDirectory(full);
        var directory = Path.Combine(full, "cli-recording"); ClaudeSubagentHookFiles.RequireDirectory(directory);
        FileStream? owner = null;
        try
        {
            ClaudeSubagentHookFiles.RequireFile(Path.Combine(directory, "owner.lock"));
            owner = OpenLock(directory, FileMode.Open);
            var manifestBytes = await ReadAsync(Path.Combine(directory, "manifest.json"), 16384);
            var manifest = Read<CliOutboxManifest>(manifestBytes);
            if (manifest.Version != 1 || manifest.Directory != full || manifest.Endpoint != binding.Endpoint.AbsoluteUri ||
                manifest.Workspace != binding.Workspace || manifest.Session != binding.Session || manifest.Grant != binding.Grant)
                throw Invalid();
            SceneEventValidation.Identifier(manifest.Run);
            return new(directory, manifest, owner, manifestBytes);
        }
        catch { owner?.Dispose(); throw Invalid(); }
    }

    internal async Task<IReadOnlyList<CliOutboxEntry>> ReadEntriesAsync()
    {
        ClaudeSubagentHookFiles.RequireDirectory(Directory);
        var intents = new SortedDictionary<long, CliOutboxIntent>(); var receipts = new Dictionary<long, EventReceipt>();
        var files = 0; long bytes = 0;
        foreach (var path in System.IO.Directory.EnumerateFileSystemEntries(Directory))
        {
            if (++files > MaxFiles) throw Invalid();
            ClaudeSubagentHookFiles.RequireFile(path);
            var info = new FileInfo(path); bytes = checked(bytes + info.Length); if (bytes > MaxBytes) throw Invalid();
            var name = info.Name;
            if (name == "owner.lock") { if (info.Length != 0) throw Invalid(); continue; }
            if (name == "manifest.json") { await RequireFileUnchangedAsync(name, 16384); continue; }
            var suffix = name.EndsWith(".pending.json", StringComparison.Ordinal) ? ".pending.json" :
                name.EndsWith(".receipt.json", StringComparison.Ordinal) ? ".receipt.json" :
                name.EndsWith(".frame", StringComparison.Ordinal) ? ".frame" : throw Invalid();
            var number = name[..^suffix.Length];
            if (number.Length != 20 || !long.TryParse(number, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var ordinal) || ordinal <= 0 ||
                number != ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture)) throw Invalid();
            if (suffix == ".frame")
            { if (ordinal > 4096 || info.Length is < 1 or > 262144) throw Invalid(); published.Add(name, SHA256.HashData(await ReadAsync(path, 262144))); continue; } // Never derive events from orphan frames.
            if (ordinal > MaxIntents) throw Invalid();
            if (suffix == ".pending.json")
            {
                var content = await ReadAsync(path, ContractLimits.MaxIngressBytes + 4096); published.Add(name, SHA256.HashData(content));
                var intent = Read<CliOutboxIntent>(content);
                if (intent.Ordinal != ordinal || !intents.TryAdd(ordinal, intent)) throw Invalid();
                ValidateIntent(intent, Manifest);
            }
            else
            {
                var content = await ReadAsync(path, 8192); published.Add(name, SHA256.HashData(content));
                var receipt = Read<EventReceipt>(content);
                if (receipt.Seq <= 0 || string.IsNullOrWhiteSpace(receipt.Id) || !receipts.TryAdd(ordinal, receipt)) throw Invalid();
            }
        }
        if (intents.Count > MaxIntents || receipts.Keys.Any(key => !intents.ContainsKey(key))) throw Invalid();
        var result = new List<CliOutboxEntry>(); var sources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (ordinal, intent) in intents)
        {
            if (ordinal != result.Count + 1L || !sources.Add(intent.Event.SourceId)) throw Invalid();
            receipts.TryGetValue(ordinal, out var receipt);
            if (receipt is not null && (receipt.Workspace != intent.Event.Workspace || receipt.SourceId != intent.Event.SourceId)) throw Invalid();
            result.Add(new(intent, receipt));
        }
        return result;
    }

    internal async Task RequireUnchangedAsync()
    {
        await publication.WaitAsync();
        try { await RequireUnchangedCoreAsync(); } finally { publication.Release(); }
    }
    private async Task RequireUnchangedCoreAsync()
    {
        var observation = BeginValidationObservation(); var completed = false;
        var catalogStart = catalogPhase?.Begin(); var catalogCompleted = false;
        try
        {
            ClaudeSubagentHookFiles.RequireDirectory(Directory);
            var names = new HashSet<string>(StringComparer.Ordinal); long bytes = 0;
            foreach (var path in System.IO.Directory.EnumerateFileSystemEntries(Directory))
            {
                var guardStart = fileGuardPhase?.Begin(); var guardCompleted = false;
                try { ClaudeSubagentHookFiles.RequireFile(path, fileGuardDetails); guardCompleted = true; }
                finally { fileGuardPhase?.Complete(guardStart, guardCompleted); }
                var name = Path.GetFileName(path);
                bytes = checked(bytes + new FileInfo(path).Length); if (bytes > MaxBytes || names.Count > MaxFiles) throw Invalid();
                if (name == "owner.lock") { if (new FileInfo(path).Length != 0) throw Invalid(); continue; }
                if (!names.Add(name) || !published.ContainsKey(name)) throw Invalid();
            }
            if (names.Count != published.Count) throw Invalid();
            catalogCompleted = true; catalogPhase?.Complete(catalogStart, true);
            var readHashStart = readHashPhase?.Begin(); var readHashCompleted = false;
            try
            {
                foreach (var name in names) await RequireFileUnchangedAsync(name, name.EndsWith(".frame", StringComparison.Ordinal) ? 262144 : ContractLimits.MaxIngressBytes + 4096, fileGuardPhase, fileGuardDetails);
                readHashCompleted = true;
            }
            finally { readHashPhase?.Complete(readHashStart, readHashCompleted); }
            completed = true;
        }
        finally
        {
            if (!catalogCompleted) catalogPhase?.Complete(catalogStart, false);
            CompleteValidationObservation(observation, completed);
        }
    }
    private (bool Enabled, long? Started) BeginValidationObservation()
    {
        if (observeValidation is null) return (false, null);
        long? started = null;
        try { started = validationClock.GetTimestamp(); } catch { /* Optional clocks cannot change validation. */ }
        validationsEntered++;
        return (true, started);
    }
    private void CompleteValidationObservation((bool Enabled, long? Started) observation, bool completed)
    {
        if (!observation.Enabled) return;
        long? ended = null;
        try { ended = validationClock.GetTimestamp(); } catch { }
        if (completed) validationsCompleted++; else validationsFailed++;
        var timed = false;
        if (observation.Started is { } start && ended is { } end)
        {
            try
            {
                var milliseconds = validationClock.GetElapsedTime(start, end).TotalMilliseconds;
                if (milliseconds >= 0 && double.IsFinite(milliseconds))
                {
                    validationTotalMilliseconds += milliseconds;
                    validationMaxMilliseconds = Math.Max(validationMaxMilliseconds, milliseconds);
                    validationsTimed++; timed = true;
                }
            }
            catch { /* Unavailable timing is explicit, never substituted with a duration. */ }
        }
        if (!timed) validationTimingUnavailable++;
        try
        {
            observeValidation!(new(validationsEntered, validationsCompleted, validationsFailed, validationsTimed,
                validationTimingUnavailable, validationsTimed == 0 ? null : validationTotalMilliseconds,
                validationsTimed == 0 ? null : validationMaxMilliseconds)
            {
                Catalog = catalogPhase?.Snapshot("catalog", "existing directory requirement and catalog/membership/size pass; includes first file guards"),
                FileGuard = fileGuardPhase?.Snapshot("file-guard", "existing path/ACL RequireFile calls at catalog and validation-read sites; nested inclusive"),
                ReadHash = readHashPhase?.Snapshot("read-hash", "existing per-file bounded read/hash loop; includes second file guards and awaits"),
                FileGuardDetails = fileGuardDetails?.Snapshot()
            });
        }
        catch { /* Optional observations cannot approve a failed validation or fail an intact one. */ }
    }
    private async Task RequireFileUnchangedAsync(string name, int limit, ValidationPhase? validationFileGuard = null,
        ClaudeSubagentHookFiles.ValidationFileGuardPhases? validationFileGuardDetails = null)
    {
        if (!published.TryGetValue(name, out var expected) || !SHA256.HashData(await ReadAsync(Path.Combine(Directory, name), limit, validationFileGuard, validationFileGuardDetails)).AsSpan().SequenceEqual(expected)) throw Invalid();
    }
    internal string Prefix(long ordinal) => Path.Combine(Directory, ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture));
    internal Task WriteIntentAsync(CliOutboxIntent intent)
    {
        ValidateIntent(intent, Manifest);
        return PublishAsync(Path.GetFileName(Prefix(intent.Ordinal)) + ".pending.json", JsonSerializer.SerializeToUtf8Bytes(intent, SceneEventJson.Options), false);
    }
    internal Task WriteFrameAsync(long ordinal, ReadOnlyMemory<byte> bytes) => PublishAsync(ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture) + ".frame", bytes, false);
    internal Task RejectReceiptAsync(long ordinal) => PublishAsync(Path.GetFileName(Prefix(ordinal)) + ".rejected", "receipt_rejected"u8.ToArray(), true);
    internal Task WriteReceiptAsync(long ordinal, EventReceipt receipt) =>
        PublishAsync(Path.GetFileName(Prefix(ordinal)) + ".receipt.json", JsonSerializer.SerializeToUtf8Bytes(receipt, SceneEventJson.Options), true);

    private async Task PublishAsync(string name, ReadOnlyMemory<byte> bytes, bool validate)
    {
        await publication.WaitAsync();
        try
        {
            // Own temporary publications cannot race a validation. Never refresh hashes from edited files.
            if (validate) await RequireUnchangedCoreAsync();
            if (published.ContainsKey(name)) throw Invalid();
            await WriteNewAsync(Path.Combine(Directory, name), bytes);
            published.Add(name, SHA256.HashData(bytes.Span));
            if (validate) await RequireUnchangedCoreAsync();
        }
        finally { publication.Release(); }
    }
    internal static async Task WriteNewAsync(string path, ReadOnlyMemory<byte> value)
    {
        // Same private metadata publication boundary as the existing subagent outbox. A crash remainder is retained, not repaired.
        await ClaudeSubagentHookFiles.WriteNewAsync(path, value.ToArray(), CancellationToken.None);
    }
    internal static async Task<byte[]> ReadAsync(string path, int limit, ValidationPhase? validationFileGuard = null,
        ClaudeSubagentHookFiles.ValidationFileGuardPhases? validationFileGuardDetails = null)
    {
        var guardStart = validationFileGuard?.Begin(); var guardCompleted = false;
        try { ClaudeSubagentHookFiles.RequireFile(path, validationFileGuardDetails); guardCompleted = true; }
        finally { validationFileGuard?.Complete(guardStart, guardCompleted); }
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length is < 1 || input.Length > limit) throw Invalid();
        using var bytes = new MemoryStream(); var buffer = new byte[8192];
        while (true)
        {
            var count = await input.ReadAsync(buffer); if (count == 0) break;
            if (bytes.Length + count > limit) throw Invalid(); await bytes.WriteAsync(buffer.AsMemory(0, count));
        }
        return bytes.ToArray();
    }
    internal static T Read<T>(byte[] bytes)
    {
        using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 32 }); CliJson.RejectDuplicates(json.RootElement);
        return json.RootElement.Deserialize<T>(SceneEventJson.Options) ?? throw Invalid();
    }
    internal static void ValidateIntent(CliOutboxIntent intent, CliOutboxManifest manifest)
    {
        var value = intent.Event ?? throw Invalid();
        if (intent.Ordinal is < 1 or > MaxIntents || intent.Projection is not (ProjectionDisposition.Applied or ProjectionDisposition.RawOnly) ||
            value.Seq != 0 || value.At == default || value.Workspace != manifest.Workspace || value.Session != manifest.Session ||
            value.Harness != HarnessId.ClaudeCode || value.How != Observed.Observed) throw Invalid();
        SceneEventValidation.ValidatePayload(value);
        if (value.Payload.TryGetProperty("Cli", out var cli))
        {
            if (intent.Projection != ProjectionDisposition.RawOnly || cli.GetProperty("run").GetString() != manifest.Run) throw Invalid();
        }
        else if (value.Payload.TryGetProperty("Hook", out var hook))
        {
            if (intent.Projection != ProjectionDisposition.RawOnly || hook.GetProperty("run").GetString() != manifest.Run) throw Invalid();
        }
        else if (value.Kind is not (SceneKind.SessionStarted or SceneKind.SessionEnded or SceneKind.FileWritten)) throw Invalid();
    }
    // Only the owning journal's validation read path receives this memory-only context.
    internal sealed class ValidationPhase(TimeProvider clock)
    {
        private long entered, completed, failed, timed, unavailable;
        private double totalMilliseconds, maxMilliseconds;
        internal long? Begin()
        {
            long? started = null;
            try { started = clock.GetTimestamp(); } catch { }
            entered++; return started;
        }
        internal void Complete(long? started, bool succeeded)
        {
            long? ended = null;
            try { ended = clock.GetTimestamp(); } catch { }
            if (succeeded) completed++; else failed++;
            var measured = false;
            if (started is { } start && ended is { } end)
            {
                try
                {
                    var milliseconds = clock.GetElapsedTime(start, end).TotalMilliseconds;
                    if (milliseconds >= 0 && double.IsFinite(milliseconds))
                    {
                        totalMilliseconds += milliseconds; maxMilliseconds = Math.Max(maxMilliseconds, milliseconds);
                        timed++; measured = true;
                    }
                }
                catch { }
            }
            if (!measured) unavailable++;
        }
        internal CliJournalValidationPhaseObservation Snapshot(string phase, string scope) =>
            new(phase, scope, entered, completed, failed, timed, unavailable,
                timed == 0 ? null : totalMilliseconds, timed == 0 ? null : maxMilliseconds);
    }
    private static string FullRun(string directory)
    {
        if (!Path.IsPathFullyQualified(directory)) throw Invalid();
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)); StandardCliLaunch.RealPath(full);
        if (!System.IO.Directory.Exists(full)) throw Invalid(); return full;
    }
    private static void ValidateBinding(StandardCliBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        foreach (var value in new[] { binding.Workspace, binding.Session, binding.Grant }) SceneEventValidation.Identifier(value);
        if (!binding.Endpoint.IsAbsoluteUri || binding.Endpoint.Scheme != "http" || binding.Endpoint.AbsolutePath != "/mcp" ||
            !System.Net.IPAddress.TryParse(binding.Endpoint.Host.Trim('[', ']'), out var address) || !System.Net.IPAddress.IsLoopback(address) ||
            binding.Endpoint.UserInfo.Length != 0 || binding.Endpoint.Query.Length != 0 || binding.Endpoint.Fragment.Length != 0) throw Invalid();
    }
    private static FileStream OpenLock(string directory, FileMode mode)
    {
        StandardCliLaunch.RealPath(Path.Combine(directory, "owner.lock"));
        var options = new FileStreamOptions { Mode = mode, Access = FileAccess.ReadWrite, Share = FileShare.None };
        if (mode == FileMode.CreateNew && !OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        return new(Path.Combine(directory, "owner.lock"), options);
    }
    private static FileStream OpenNew(string path)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        return new(path, options);
    }
    public void Dispose() => owner.Dispose();
    internal static InvalidDataException Invalid() => new("claude_recording_unconfirmed");
}
