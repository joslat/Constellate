using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace Constellate.App;

/// <summary>Six local operator pauses. Nothing here is a model tool, approval authority or source selector.</summary>
internal sealed class LiveCohortControl : IAsyncDisposable
{
    internal const int MaxCommandBytes = 65_536;
    private const int WindowsSharingViolation = unchecked((int)0x80070020);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
    private readonly string directory;
    private readonly string run = Guid.NewGuid().ToString("N");
    private readonly Dictionary<string, (FileStream Stream, byte[] Bytes)> consumed = new(StringComparer.Ordinal);
    private readonly List<object> receipts = [];
    private int stageNumber;
    internal string DirectoryPath => directory;
    internal string? Stage { get; private set; }
    internal IReadOnlyList<object> Receipts => receipts.AsReadOnly();

    internal LiveCohortControl(string runDirectory)
    {
        directory = Path.Combine(runDirectory, "cohort-control");
        LiveWorkspaceOptions.RequireRealDirectory(runDirectory);
        if (Path.Exists(directory)) throw new InvalidDataException("Cohort control must be fresh.");
        CreatePrivate(directory);
        CreatePrivate(Path.Combine(directory, "evidence"));
    }

    internal async Task<string?> WaitAsync(string stage, IReadOnlyDictionary<string, string>? bindings, CancellationToken ct)
    {
        await ValidateAsync(null, ct).ConfigureAwait(false);
        Stage = stage;
        var name = (++stageNumber).ToString("D2") + "-" + stage;
        var commandPath = Path.Combine(directory, name + ".command.json");
        if (Path.Exists(commandPath)) throw new InvalidDataException("A cohort command was prefilled.");
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        { ["run"] = run, ["stage"] = stage, ["nonce"] = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)), ["action"] = stage };
        if (bindings is not null) foreach (var binding in bindings) expected.Add(binding.Key, binding.Value);
        await WriteAsync(name + ".request.json", new { Expected = expected, TextRequired = stage == "approve", HumanOrigin = "not independently verified" }, ct).ConfigureAwait(false);
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            await ValidateAsync(commandPath, ct).ConfigureAwait(false);
            if (Path.Exists(commandPath))
            {
                RequirePrivateFile(commandPath);
                FileStream stream;
                try
                {
                    stream = new(commandPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
                }
                catch (IOException error) when (OperatingSystem.IsWindows() && error.HResult == WindowsSharingViolation)
                {
                    // A newly published command may still have a conflicting Windows handle.
                    await Task.Delay(PollInterval, ct).ConfigureAwait(false);
                    continue;
                }
                try
                {
                    var bytes = await ReadCommandAsync(stream, ct).ConfigureAwait(false);
                    var text = Decode(bytes, expected, stage == "approve");
                    consumed.Add(commandPath, (stream, bytes));
                    stream = null!; // The same original read handle remains owned until the whole run closes.
                    await WriteBytesAsync(name + ".accepted.bytes", bytes, ct).ConfigureAwait(false);
                    await WriteAsync(name + ".accepted.json", new { Stage = stage, Digest = Digest(bytes), Bytes = bytes.Length }, ct).ConfigureAwait(false);
                    receipts.Add(new { Stage = stage, Digest = Digest(bytes), Bytes = bytes.Length });
                    await ValidateAsync(null, ct).ConfigureAwait(false);
                    return text;
                }
                finally { if (stream is not null) await stream.DisposeAsync().ConfigureAwait(false); }
            }
            await Task.Delay(PollInterval, ct).ConfigureAwait(false);
        }
    }

    internal async Task ValidateAsync(string? current, CancellationToken ct)
    {
        RequirePrivateDirectory(directory);
        var paths = Directory.EnumerateFileSystemEntries(directory).Take(65).ToArray();
        if (paths.Length > 64) throw new InvalidDataException("Cohort control is oversized.");
        foreach (var path in paths.Where(path => Path.GetFileName(path).EndsWith(".command.json", StringComparison.OrdinalIgnoreCase)))
            if (!consumed.ContainsKey(path) && !string.Equals(path, current, StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected or future cohort command.");
        foreach (var pair in consumed)
        {
            RequirePrivateFile(pair.Key);
            var original = await ReadCommandAsync(pair.Value.Stream, ct).ConfigureAwait(false);
            await using var currentFile = new FileStream(pair.Key, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
            var currentBytes = await ReadCommandAsync(currentFile, ct).ConfigureAwait(false);
            if (!original.AsSpan().SequenceEqual(pair.Value.Bytes) || !currentBytes.AsSpan().SequenceEqual(pair.Value.Bytes))
                throw new InvalidDataException("An accepted cohort command changed.");
        }
    }

    internal static string? Decode(byte[] bytes, IReadOnlyDictionary<string, string> expected, bool textRequired)
    {
        if (bytes.Length is < 1 or > MaxCommandBytes) throw new InvalidDataException("Cohort command bounds exceeded.");
        var json = new UTF8Encoding(false, true).GetString(bytes);
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 4 });
        if (document.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException("A cohort command must be an object.");
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
            if (property.Value.ValueKind != JsonValueKind.String || !fields.TryAdd(property.Name, property.Value.GetString()!))
                throw new InvalidDataException("Duplicate or non-string cohort command field.");
        if (fields.Count != expected.Count + (textRequired ? 1 : 0) || expected.Any(pair => !fields.TryGetValue(pair.Key, out var value) || value != pair.Value))
            throw new InvalidDataException("Cohort command identity or fields changed.");
        if (!textRequired) return null;
        if (!fields.TryGetValue("text", out var text) || string.IsNullOrWhiteSpace(text) || text.Length > Constellate.Contracts.ContractLimits.MaxRevisionTextLength)
            throw new InvalidDataException("Explicit composer text is required.");
        _ = new UTF8Encoding(false, true).GetByteCount(text);
        return text;
    }

    private static async Task<byte[]> ReadCommandAsync(FileStream stream, CancellationToken ct)
    {
        if (stream.Length is < 1 or > MaxCommandBytes) throw new InvalidDataException("Cohort command bounds exceeded.");
        stream.Position = 0;
        var bytes = new byte[(int)stream.Length];
        await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (stream.Position != stream.Length) throw new InvalidDataException("Cohort command changed while reading.");
        return bytes;
    }

    internal async Task RequireSourceCopyAsync(string name, string digest, CancellationToken ct)
    {
        var path = Path.Combine(directory, "evidence", name);
        RequirePrivateFile(path);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
        if (stream.Length > 4 * 1024 * 1024) throw new InvalidDataException("Inspected source copy bounds exceeded.");
        var bytes = new byte[(int)stream.Length];
        await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (stream.Length != bytes.Length || Digest(bytes) != digest) throw new InvalidDataException("An inspected source copy changed.");
    }
    internal Task WriteAsync(string name, object value, CancellationToken ct) =>
        WriteBytesAsync(name, JsonSerializer.SerializeToUtf8Bytes(value, new JsonSerializerOptions(Constellate.Contracts.SceneEventJson.Options) { WriteIndented = true }), ct);

    internal async Task WriteBytesAsync(string name, byte[] bytes, CancellationToken ct)
    {
        if (bytes.Length > 32 * 1024 * 1024 || Path.IsPathRooted(name) || name.Split('/').Any(part => part is "" or "." or "..") || name.Contains('\\'))
            throw new InvalidDataException("Cohort export bounds exceeded.");
        var path = Path.Combine(directory, name);
        LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(path)!);
        await PublishAsync(path, bytes, ct).ConfigureAwait(false);
    }

    internal static async Task PublishAsync(string path, byte[] bytes, CancellationToken ct)
    {
        LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(path)!);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, ".tmp-" + Guid.NewGuid().ToString("N"));
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.Asynchronous | FileOptions.WriteThrough };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            await using (var stream = new FileStream(temporary, options))
            {
                await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
                await stream.FlushAsync(ct).ConfigureAwait(false); stream.Flush(true);
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite: false);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    internal static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));

    internal static void CreatePrivate(string path)
    {
        if (Path.Exists(path)) throw new InvalidDataException("A private cohort directory must be fresh.");
        if (OperatingSystem.IsWindows())
        {
            var sid = WindowsIdentity.GetCurrent().User!;
            var policy = new DirectorySecurity(); policy.SetOwner(sid); policy.SetAccessRuleProtection(true, false);
            policy.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(policy);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        RequirePrivateDirectory(path);
    }

    private static void RequirePrivateDirectory(string path)
    {
        LiveWorkspaceOptions.RequireRealDirectory(path);
        if (OperatingSystem.IsWindows())
        {
            var sid = WindowsIdentity.GetCurrent().User!;
            var policy = new DirectoryInfo(path).GetAccessControl();
            // Read raw null/absent DACL semantics before an empty ACE enumeration can hide unrestricted access.
            var raw = new RawSecurityDescriptor(policy.GetSecurityDescriptorBinaryForm(), 0);
            if (!raw.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclPresent) || raw.DiscretionaryAcl is null)
                throw new InvalidDataException("A non-null discretionary ACL is required.");
            var owner = policy.GetOwner(typeof(SecurityIdentifier));
            if (!policy.AreAccessRulesProtected || owner is null || owner.Value != sid.Value)
                throw new InvalidDataException("A private cohort directory is required.");
            foreach (FileSystemAccessRule rule in policy.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && rule.IdentityReference.Value != sid.Value)
                    throw new InvalidDataException("A private cohort directory is required.");
        }
        else if ((File.GetUnixFileMode(path) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
            throw new InvalidDataException("A private cohort directory is required.");
    }
    private static void RequirePrivateFile(string path)
    {
        LiveWorkspaceOptions.RequireRealDirectory(Path.GetDirectoryName(path)!);
        if (!File.Exists(path) || (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("A real cohort command file is required.");
        if (OperatingSystem.IsWindows())
        {
            var sid = WindowsIdentity.GetCurrent().User!;
            var policy = new FileInfo(path).GetAccessControl();
            // Read raw null/absent DACL semantics before an empty ACE enumeration can hide unrestricted access.
            var raw = new RawSecurityDescriptor(policy.GetSecurityDescriptorBinaryForm(), 0);
            if (!raw.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclPresent) || raw.DiscretionaryAcl is null)
                throw new InvalidDataException("A non-null discretionary ACL is required.");
            var owner = policy.GetOwner(typeof(SecurityIdentifier));
            if (owner is null || owner.Value != sid.Value)
                throw new InvalidDataException("A private cohort command is required.");
            foreach (FileSystemAccessRule rule in policy.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && rule.IdentityReference.Value != sid.Value)
                    throw new InvalidDataException("A private cohort command is required.");
        }
        else if ((File.GetUnixFileMode(path) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
            throw new InvalidDataException("A private cohort command is required.");
    }

    public async ValueTask DisposeAsync()
    {
        Exception? failure = null;
        foreach (var value in consumed.Values)
            try { await value.Stream.DisposeAsync().ConfigureAwait(false); } catch (Exception error) { failure ??= error; }
        if (failure is not null) throw new IOException("Cohort command handles did not close.", failure);
    }
}
