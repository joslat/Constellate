using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Constellate.App;

/// <summary>
/// Serves one workspace checkout over HTTP on this computer only, so that a page the agents built can load its own module
/// scripts, which a browser refuses from a file. It listens on 127.0.0.1 alone, on a free port, and only reads files and
/// sends them: the page's code runs in the person's browser, never in Constellate. Read-only: GET and HEAD. A requested path
/// is decoded, then each of its names must be one listed in its folder: none may be empty, "." or "..", start with a dot
/// (.git, .relate, .mind, .env), hold a backslash, a colon or a character a file name cannot hold, or be a link (a symbolic
/// link or a junction, which could lead out of the checkout). Only files are sent; no folder is listed. A request must name
/// this server as its host, so a page elsewhere cannot reach it under another name.
/// </summary>
internal sealed class WorkspacePageServer : IDisposable
{
    private const int HeadLimit = 16 * 1024, Connections = 32;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);
    private readonly TcpListener listener;
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim open = new(Connections);
    private readonly Task accepting;

    /// <summary>The checkout this server reads from, as a full path.</summary>
    internal string Root { get; }
    /// <summary>Where it listens: 127.0.0.1 and the port the system gave it.</summary>
    internal IPEndPoint Endpoint { get; }
    /// <summary>Completes when the server has stopped accepting connections.</summary>
    internal Task Stopped => accepting;

    private WorkspacePageServer(string root, TcpListener listener)
    {
        Root = root;
        this.listener = listener;
        Endpoint = (IPEndPoint)listener.LocalEndpoint;
        accepting = AcceptAsync();
    }

    /// <summary>Starts serving a checkout on 127.0.0.1, on a port the system chooses.</summary>
    internal static WorkspacePageServer Start(string checkout)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(checkout));
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("The checkout is not a folder on this computer.");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return new WorkspacePageServer(root, listener);
    }

    /// <summary>The address of a recorded path relative to the checkout, or null when this server would refuse it.</summary>
    internal Uri? Address(string recordedPath)
    {
        var segments = recordedPath.Split('/');
        if (!segments.All(Allowed)) return null;
        return new Uri("http://127.0.0.1:" + Endpoint.Port.ToString(CultureInfo.InvariantCulture) + "/" +
            string.Join('/', segments.Select(Uri.EscapeDataString)));
    }

    public void Dispose()
    {
        if (lifetime.IsCancellationRequested) return;
        lifetime.Cancel();
        listener.Stop();
    }

    private async Task AcceptAsync()
    {
        while (!lifetime.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                await open.WaitAsync(lifetime.Token).ConfigureAwait(false);
                client = await listener.AcceptTcpClientAsync(lifetime.Token).ConfigureAwait(false);
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException or SocketException) { break; }
            _ = Task.Run(() => ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        try
        {
            using (client)
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
            {
                deadline.CancelAfter(RequestTimeout);
                if (client.Client.RemoteEndPoint is not IPEndPoint { Address: var from } || !IPAddress.IsLoopback(from)) return;
                var stream = client.GetStream();
                await RespondAsync(stream, await ReadHeadAsync(stream, deadline.Token).ConfigureAwait(false), deadline.Token).ConfigureAwait(false);
                client.Client.Shutdown(SocketShutdown.Send);
            }
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or SocketException or ObjectDisposedException) { }
        finally { open.Release(); }
    }

    private async Task RespondAsync(NetworkStream stream, string? head, CancellationToken ct)
    {
        if (head is null) { await SendAsync(stream, 400, body: true, ct).ConfigureAwait(false); return; }
        var lines = head.Split("\r\n");
        var request = lines[0].Split(' ');
        if (request.Length != 3 || !request[2].StartsWith("HTTP/1.", StringComparison.Ordinal))
        { await SendAsync(stream, 400, body: true, ct).ConfigureAwait(false); return; }
        var (method, target) = (request[0], request[1]);
        var body = method != "HEAD";
        if (method is not ("GET" or "HEAD")) { await SendAsync(stream, 405, body, ct).ConfigureAwait(false); return; }
        var host = lines.Skip(1).Select(line => line.Split(':', 2)).Where(pair => pair.Length == 2 &&
            string.Equals(pair[0].Trim(), "Host", StringComparison.OrdinalIgnoreCase)).Select(pair => pair[1].Trim()).ToArray();
        if (host.Length != 1) { await SendAsync(stream, 400, body, ct).ConfigureAwait(false); return; }
        var port = Endpoint.Port.ToString(CultureInfo.InvariantCulture);
        if (!string.Equals(host[0], "127.0.0.1:" + port, StringComparison.Ordinal) &&
            !string.Equals(host[0], "localhost:" + port, StringComparison.OrdinalIgnoreCase))
        { await SendAsync(stream, 403, body, ct).ConfigureAwait(false); return; }
        // A request a browser makes on behalf of another site (an embedded script, image or frame) is refused; with the
        // Cross-Origin-Resource-Policy header below, another page cannot read the workspace's files through this server.
        if (lines.Skip(1).Select(line => line.Split(':', 2)).Any(pair => pair.Length == 2 &&
            string.Equals(pair[0].Trim(), "Sec-Fetch-Site", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(pair[1].Trim(), "cross-site", StringComparison.OrdinalIgnoreCase)))
        { await SendAsync(stream, 403, body, ct).ConfigureAwait(false); return; }
        var (path, status) = Resolve(Root, target);
        if (path is null) { await SendAsync(stream, status, body, ct).ConfigureAwait(false); return; }
        FileStream file;
        try { file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 64 * 1024, useAsync: true); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { await SendAsync(stream, error is FileNotFoundException or DirectoryNotFoundException ? 404 : 403, body, ct).ConfigureAwait(false); return; }
        await using (file)
        {
            await stream.WriteAsync(Head(200, ContentType(path), file.Length), ct).ConfigureAwait(false);
            if (body) await file.CopyToAsync(stream, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The file a request target names inside the checkout, or null with the status that refuses it: 400 for a target that is
    /// not a path, 403 for a path that is refused, 404 for one that names no file (a folder is never listed).
    /// </summary>
    internal static (string? Path, int Status) Resolve(string root, string target)
    {
        if (target.Length == 0 || target[0] != '/') return (null, 400);
        var end = target.IndexOfAny(['?', '#']);
        var raw = end < 0 ? target[1..] : target[1..end];
        string decoded;
        try { decoded = Uri.UnescapeDataString(raw); }
        catch (UriFormatException) { return (null, 400); }
        if (decoded.Length == 0) return (null, 404);
        var segments = decoded.Split('/');
        if (!segments.All(Allowed)) return (null, 403);
        try
        {
            var folder = new DirectoryInfo(root);
            for (var index = 0; index < segments.Length; index++)
            {
                // Each name must be one its folder lists: a short alias (GIT~1), a trailing dot or a device name is not.
                if (Entry(folder, segments[index]) is not { } entry) return (null, 404);
                if (entry.Name.StartsWith('.') || entry.LinkTarget is not null) return (null, 403);
                if (index < segments.Length - 1)
                {
                    if (entry is not DirectoryInfo next) return (null, 404);
                    folder = next;
                    continue;
                }
                if (entry is not FileInfo file) return (null, 404);
                var inside = Path.GetRelativePath(Path.GetFullPath(root), file.FullName);
                return inside.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(inside) ? (null, 403) : (file.FullName, 200);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return (null, 404); }
        return (null, 404);
    }

    /// <summary>A name the server may follow: not empty, not "." or "..", not hidden, no separator, colon or character a
    /// file name cannot hold on any system.</summary>
    private static bool Allowed(string name) => name.Length > 0 && name[0] != '.' &&
        !name.Any(character => character < ' ' || character is '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|');

    /// <summary>The entry of a folder with this name: the one listed under it exactly, or else, where the file system ignores
    /// case and finds it, the one listed under it in another case.</summary>
    private static FileSystemInfo? Entry(DirectoryInfo folder, string name)
    {
        FileSystemInfo? folded = null;
        var matches = 0;
        foreach (var entry in folder.EnumerateFileSystemInfos())
        {
            if (string.Equals(entry.Name, name, StringComparison.Ordinal)) return entry;
            if (string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)) { folded = entry; matches++; }
        }
        return matches == 1 && Path.Exists(Path.Combine(folder.FullName, name)) ? folded : null;
    }

    internal static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" or ".htm" => "text/html; charset=utf-8",
        ".js" or ".mjs" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" => "image/jpeg",
        ".wasm" => "application/wasm",
        ".txt" => "text/plain; charset=utf-8",
        ".md" => "text/markdown; charset=utf-8",
        _ => "application/octet-stream"
    };

    private static async Task<string?> ReadHeadAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[HeadLimit];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), ct).ConfigureAwait(false);
            if (read == 0) return null;
            var from = Math.Max(0, length - 3);
            length += read;
            var end = buffer.AsSpan(from, length - from).IndexOf("\r\n\r\n"u8);
            if (end >= 0) return Encoding.Latin1.GetString(buffer, 0, from + end);
        }
        return null;
    }

    private static async Task SendAsync(NetworkStream stream, int status, bool body, CancellationToken ct)
    {
        var words = Encoding.UTF8.GetBytes(Reason(status) + "\n");
        await stream.WriteAsync(Head(status, "text/plain; charset=utf-8", words.Length), ct).ConfigureAwait(false);
        if (body) await stream.WriteAsync(words, ct).ConfigureAwait(false);
    }

    private static byte[] Head(int status, string type, long length) => Encoding.ASCII.GetBytes(
        "HTTP/1.1 " + status.ToString(CultureInfo.InvariantCulture) + " " + Reason(status) + "\r\n" +
        "Content-Type: " + type + "\r\n" +
        "Content-Length: " + length.ToString(CultureInfo.InvariantCulture) + "\r\n" +
        (status == 405 ? "Allow: GET, HEAD\r\n" : "") +
        "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nCross-Origin-Resource-Policy: same-origin\r\nConnection: close\r\n\r\n");

    private static string Reason(int status) => status switch
    {
        200 => "OK",
        403 => "Forbidden",
        404 => "Not Found",
        405 => "Method Not Allowed",
        _ => "Bad Request"
    };
}
