using Constellate.Contracts;
using GitHub.Copilot;
using Microsoft.Extensions.AI;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

#pragma warning disable GHCP001 // Reject attributed child actors using the pinned experimental SDK field.

namespace Constellate.Recorder.Ahp;

internal sealed class CodingSourceWorkspace
{
    private const int MaxSourceBytes = 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly CopilotSdkSandbox files;
    private readonly CodingArtifactSink sink;
    private readonly TimeSpan timeout;
    private readonly SemaphoreSlim operations = new(1, 1);
    private readonly CancellationTokenSource stopping = new();
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly Dictionary<CodingSourceFile, string> heads = [];
    private string? pending;
    private readonly string journal;
    internal CodingSourceWorkspace(CopilotSdkSandbox files, CodingArtifactSink sink, TimeSpan timeout)
    {
        this.files = files; this.sink = sink; this.timeout = timeout;
        MindBridgeProtocol.RequireRealDirectory(files.Workspace); MindBridgeProtocol.RequireRealDirectory(files.State);
        journal = Path.Combine(files.State, "source-observations");
        if (Directory.Exists(journal)) MindBridgeProtocol.RequireRealDirectory(journal);
        else Directory.CreateDirectory(journal);
    }
    internal async Task<string> ReadAsync(CodingRole role, string nativeSession, Func<bool> ready, CodingSourceFile file,
        ToolInvocation invocation, CancellationToken ct)
    {
        using var deadline = Deadline(ct);
        await operations.WaitAsync(deadline.Token);
        try
        {
            deadline.Token.ThrowIfCancellationRequested(); Validate(role, nativeSession, ready, file, invocation, write: false);
            var path = WorkingPath(file);
            if (new FileInfo(path).Length > MaxSourceBytes) throw new IOException("The coding source is too large.");
            var bytes = await File.ReadAllBytesAsync(path, deadline.Token);
            deadline.Token.ThrowIfCancellationRequested();
            if (bytes.Length > MaxSourceBytes) throw new IOException("The coding source is too large.");
            return Utf8.GetString(bytes);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DecoderFallbackException)
        { throw new IOException("The owned coding source could not be read."); }
        finally { operations.Release(); }
    }
    internal async Task<CodingSourceResult> WriteAsync(CodingRole role, string nativeSession, string workspace, string session,
        Func<bool> ready, CodingSourceFile file, string content, ToolInvocation invocation, CancellationToken ct)
    {
        using var deadline = Deadline(ct);
        await operations.WaitAsync(deadline.Token);
        try
        {
            deadline.Token.ThrowIfCancellationRequested(); Validate(role, nativeSession, ready, file, invocation, write: true);
            var bytes = Utf8.GetBytes(content);
            if (bytes.Length is 0 or > MaxSourceBytes) throw new InvalidOperationException("Coding source size is invalid.");
            var key = Hash(Utf8.GetBytes(nativeSession + "\0" + invocation.ToolCallId));
            var digest = "sha256:" + Hash(bytes);
            if (pending is not null && pending != key)
                throw new InvalidOperationException("Resolve the earlier coding write recording before another write.");
            if (!entries.TryGetValue(key, out var entry))
            {
                _ = WorkingPath(file);
                pending = key;
                entry = new(file, digest);
                entries.Add(key, entry);
                entry.Writing = WriteOnceAsync(key, entry, workspace, session, bytes);
            }
            else if (entry.File != file || entry.Digest != digest)
                throw new InvalidOperationException("A coding tool-call identity cannot change its target or content.");
            CodingFileObservation observation;
            try
            {
                observation = await entry.Writing!.WaitAsync(deadline.Token);
                deadline.Token.ThrowIfCancellationRequested();
                await VerifySnapshotAsync(observation, deadline.Token);
                deadline.Token.ThrowIfCancellationRequested();
                if (!entry.Recorded)
                {
                    if (entry.Recording?.IsFaulted == true || entry.Recording?.IsCanceled == true) entry.Recording = null;
                    entry.Recording ??= sink(observation, CancellationToken.None);
                    var receipt = await entry.Recording.WaitAsync(deadline.Token);
                    deadline.Token.ThrowIfCancellationRequested();
                    ValidateReceipt(observation.Event, receipt);
                    entry.Recorded = true; heads[file] = observation.ArtifactId; pending = null;
                }
                return new(observation.ArtifactId, observation.Digest);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested) { throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { throw new IOException("The exact coding artifact recording is unconfirmed."); }
        }
        finally { operations.Release(); }
    }
    private async Task<CodingFileObservation> WriteOnceAsync(string key, Entry entry, string workspace, string session, byte[] bytes)
    {
        MindBridgeProtocol.RequireRealDirectory(journal);
        var manifest = Path.Combine(journal, key + ".json");
        await WriteNewAsync(manifest, JsonSerializer.SerializeToUtf8Bytes(new { phase = "prepared", target = entry.File.ToString(), entry.Digest }));
        var snapshot = Path.Combine(journal, key + ".cs");
        await WriteNewAsync(snapshot, bytes);
        var temporary = Path.Combine(journal, key + ".working");
        await WriteNewAsync(temporary, bytes);
        var target = WorkingPath(entry.File);
        File.Move(temporary, target, overwrite: true);
        if ("sha256:" + Hash(await File.ReadAllBytesAsync(target)) != entry.Digest)
            throw new IOException("The actual coding write could not be verified.");
        var artifact = "coding:" + key + ":" + entry.Digest;
        var value = new { id = artifact, path = Path.GetFileName(target), digest = entry.Digest };
        var payload = heads.TryGetValue(entry.File, out var previous)
            ? JsonSerializer.SerializeToElement(new { Artifact = value, SUPERSEDES = previous })
            : JsonSerializer.SerializeToElement(new { Artifact = value });
        var observed = new SceneEvent(0, "coding:file:" + key, DateTimeOffset.UtcNow, workspace, session,
            HarnessId.Copilot, SceneKind.FileWritten, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        var observation = new CodingFileObservation(observed, snapshot, entry.Digest, artifact);
        var completed = Path.Combine(journal, key + ".written.json");
        await WriteNewAsync(completed, JsonSerializer.SerializeToUtf8Bytes(observed, SceneEventJson.Options));
        return observation;
    }
    private string WorkingPath(CodingSourceFile file)
    {
        MindBridgeProtocol.RequireRealDirectory(files.Workspace);
        var path = Path.Combine(files.Workspace, file == CodingSourceFile.ImportBatch ? "ImportBatch.cs" : "SummaryExport.cs");
        if (new FileInfo(path).LinkTarget is not null) throw new IOException("The coding target must not be redirected.");
        if (File.Exists(path) || Directory.Exists(path))
            if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw new IOException("The coding target must be a real owned source file.");
        return path;
    }
    private void Validate(CodingRole role, string nativeSession, Func<bool> ready, CodingSourceFile file, ToolInvocation invocation, bool write)
    {
        if (stopping.IsCancellationRequested || !ready() || !Enum.IsDefined(role) || !Enum.IsDefined(file) ||
            invocation.SessionId != nativeSession || string.IsNullOrWhiteSpace(invocation.ToolCallId) ||
            invocation.ToolCallId.Length > 256 || invocation.ToolCallId.Any(char.IsControl) || !string.IsNullOrEmpty(invocation.AgentId) ||
            invocation.ToolName != (write ? "write_source" : "read_source"))
            throw new InvalidOperationException("The coding source invocation is not authorized.");
        var permitted = role == CodingRole.Control ? file == CodingSourceFile.SummaryExport : file == CodingSourceFile.ImportBatch;
        if (!permitted || (write && role == CodingRole.Proposer))
            throw new InvalidOperationException("The coding role cannot access that source target.");
    }
    private static void ValidateReceipt(SceneEvent expected, RecordedEvent actual)
    {
        if (actual.Receipt.SourceId != expected.SourceId || actual.Event.SourceId != expected.SourceId ||
            actual.Receipt.Workspace != expected.Workspace || actual.Receipt.Seq <= 0 || actual.Event.Seq != actual.Receipt.Seq ||
            string.IsNullOrWhiteSpace(actual.Receipt.Id) || actual.Metadata.Projection != ProjectionDisposition.Applied ||
            actual.Event.How != Observed.Observed || SceneEventJson.CanonicalContent(expected, Observed.Observed) !=
            SceneEventJson.CanonicalContent(actual.Event, Observed.Observed))
            throw new IOException("The coding artifact receipt did not match the exact observation.");
    }
    private static async Task VerifySnapshotAsync(CodingFileObservation observation, CancellationToken ct)
    {
        MindBridgeProtocol.RequireRealDirectory(Path.GetDirectoryName(observation.SnapshotPath)!);
        if (new FileInfo(observation.SnapshotPath).Length > MaxSourceBytes ||
            (File.GetAttributes(observation.SnapshotPath) & FileAttributes.ReparsePoint) != 0 ||
            "sha256:" + Hash(await File.ReadAllBytesAsync(observation.SnapshotPath, ct)) != observation.Digest)
            throw new IOException("The coding artifact snapshot changed.");
    }
    private static async Task WriteNewAsync(string path, byte[] bytes)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
            Options = FileOptions.Asynchronous };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await using var file = new FileStream(path, options);
        await file.WriteAsync(bytes); await file.FlushAsync(); file.Flush(flushToDisk: true);
    }
    private static string Hash(byte[] value) => Convert.ToHexStringLower(SHA256.HashData(value));
    private CancellationTokenSource Deadline(CancellationToken ct)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct, stopping.Token); deadline.CancelAfter(timeout); return deadline;
    }
    internal void StopWaiting() => stopping.Cancel();
    internal async Task DrainAsync(CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(entries.Values.Select(entry => (Task?)entry.Recording ?? entry.Writing!).ToArray()).WaitAsync(ct);
            ct.ThrowIfCancellationRequested();
            if (pending is not null) throw new IOException("Coding source recording remains unconfirmed.");
        }
        finally { operations.Release(); }
    }
    private sealed class Entry(CodingSourceFile file, string digest)
    {
        internal CodingSourceFile File { get; } = file;
        internal string Digest { get; } = digest;
        internal Task<CodingFileObservation>? Writing;
        internal Task<RecordedEvent>? Recording;
        internal bool Recorded;
    }
}

internal sealed class CodingSourceTools(CodingSourceWorkspace files, CodingRole role, string nativeSession, Func<bool> ready)
{
    private CopilotMindBridgeLaunch? registration;
    internal void BindRegistration(CopilotMindBridgeLaunch launch)
    {
        if (registration is not null) throw new InvalidOperationException("The coding registration is already fixed.");
        registration = launch;
    }
    internal IReadOnlyList<AIFunctionDeclaration> Definitions =>
    [
        CopilotTool.DefineTool(ReadAsync, new() { SkipPermission = true }, new() { Name = "read_source" }),
        CopilotTool.DefineTool(WriteAsync, new() { SkipPermission = true }, new() { Name = "write_source" })
    ];
    internal Task<string> ReadAsync(CodingSourceFile file, ToolInvocation invocation, CancellationToken ct) =>
        files.ReadAsync(role, nativeSession, ready, file, invocation, ct);
    internal Task<CodingSourceResult> WriteAsync(CodingSourceFile file, string content, ToolInvocation invocation, CancellationToken ct)
    {
        if (registration is null) throw new InvalidOperationException("The coding registration is not bound.");
        return files.WriteAsync(role, nativeSession, registration.Workspace, registration.Session, ready, file, content, invocation, ct);
    }
}
