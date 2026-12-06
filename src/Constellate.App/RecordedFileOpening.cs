using System.Diagnostics;
using System.Security.Cryptography;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>What the file on disk is, compared with one recorded file version.</summary>
internal enum FileOnDisk { Same, Changed, NotComparable, Missing, Link }

/// <summary>
/// Opening the result an agent built: the file version's recorded path, resolved inside this machine's workspace
/// checkout, opened with the system's default program. The app runs nothing an agent wrote: only pages, images, PDFs and
/// text open, because a program, a script or a shortcut would run when "opened".
/// </summary>
internal static class RecordedFileOpening
{
    internal const string Changed = "The file on disk has changed since this version was recorded.";
    internal const string NotComparable = "The recorded digest cannot be compared with the file on disk.";
    internal const string Missing = "The file is not on disk at its recorded path.";
    internal const string Link = "The file on disk is a link. Constellate does not open links.";
    internal const string NotADocument = "Open is offered for pages, images, PDFs and text. This file type can run as a program, so Constellate does not open it.";
    internal const string NotOnThisMachine = "Open is not offered: this recording's workspace is not on this machine.";
    internal const string AuthoredPreview = "Open is not offered: the authored design preview has no files on disk.";
    internal const string Opened = "Opened with the system's default program.";
    internal const string OpenFailed = "The system could not open the file.";

    /// <summary>Kinds that open as documents with their default program. Everything else could run.</summary>
    private static readonly HashSet<string> Documents = new(StringComparer.OrdinalIgnoreCase)
    {
        ".html", ".htm", ".svg", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".pdf",
        ".txt", ".md", ".csv", ".json", ".xml", ".yml", ".yaml", ".css", ".cs", ".ts", ".log"
    };

    internal static bool IsDocument(string recordedPath) => Documents.Contains(Path.GetExtension(recordedPath.Replace('\\', '/')));

    /// <summary>The recorded path inside the checkout, or null when it is not a plain relative path that stays inside it.</summary>
    internal static string? Locate(string checkout, string recordedPath)
    {
        if (string.IsNullOrWhiteSpace(recordedPath) || recordedPath.Contains('\\') || recordedPath.Contains(':') || Path.IsPathRooted(recordedPath))
            return null;
        var parts = recordedPath.Split('/');
        if (parts.Any(part => part is "" or "." or "..")) return null;
        var root = Path.GetFullPath(checkout);
        var full = Path.GetFullPath(Path.Combine([root, .. parts]));
        var inside = Path.GetRelativePath(root, full);
        return inside.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(inside) ? null : full;
    }

    /// <summary>Reads the file once and compares its SHA-256 with the recorded digest.</summary>
    internal static FileOnDisk Compare(string path, string recordedDigest)
    {
        var file = new FileInfo(path);
        if (!file.Exists) return FileOnDisk.Missing;
        if (file.LinkTarget is not null) return FileOnDisk.Link;
        if (!SceneEventValidation.IsFullSha256Digest(recordedDigest)) return FileOnDisk.NotComparable;
        using var stream = file.OpenRead();
        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(stream));
        return string.Equals(digest, recordedDigest, StringComparison.Ordinal) ? FileOnDisk.Same : FileOnDisk.Changed;
    }

    /// <summary>The one call to the shell: the system's default program for this file.</summary>
    internal static void OpenWithSystem(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
