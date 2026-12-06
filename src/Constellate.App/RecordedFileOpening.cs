using System.Diagnostics;
using System.Security.Cryptography;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>What the file in the checkout is, compared with one recorded file version.</summary>
internal enum FileOnDisk { Same, Changed, NotComparable, Missing, Link, LinkedFolder, Unreadable }

/// <summary>
/// Opening the result an agent built: the file version's recorded path, resolved inside this machine's workspace
/// checkout, opened with the system's default program. A page is served instead, from the checkout on this computer only
/// (<see cref="WorkspacePageServer"/>), and the browser is opened at it: a browser refuses a page's module scripts from a
/// file. Constellate itself runs nothing an agent wrote: only pages, images, PDFs and text are offered, because a program,
/// a script or a shortcut would run when "opened", and the server only reads files and sends them. Each sentence says only
/// what was checked, and where.
/// </summary>
internal static class RecordedFileOpening
{
    internal const string NotComparable = "The recorded digest cannot be compared with the file on disk.";
    internal const string NotADocument = "Open is offered for pages, images, PDFs and text. This file type can run as a program, so Constellate does not open it.";
    internal const string NoCheckout = "Open is not offered: this window has no checkout of this workspace.";
    internal const string NotInThisCheckout = "Open is not offered: the recorded path is not written as a path relative to this checkout.";
    internal const string AuthoredPreview = "Open is not offered: the authored design preview has no files on disk.";
    internal const string Opened = "Opened with the system's default program.";
    internal const string OpenFailed = "The system could not open the file.";
    internal const string OpenTip = "Opens the file at this path in this checkout with the system's default program, when it still has the recorded " +
        "digest. A page is served from this checkout on this computer only and opens in your browser. Constellate itself runs nothing " +
        "an agent wrote; the browser runs the page's own scripts.";
    internal const string NotServed = "The page could not be served on this computer. Nothing was opened.";
    internal const string AnywayTip = "Opens the file at this path in this checkout as it is now, with the system's default program.";
    internal const string ServeAnywayTip = "Serves the page at this path in this checkout as it is now, on this computer only, and opens it in your browser.";

    internal static string Changed(string recordedPath) => "The file in this checkout at " + recordedPath + " differs from this recorded version.";
    internal static string NotFound(string recordedPath) => "Not found in this checkout at " + recordedPath + ".";
    internal static string Link(string recordedPath) => "In this checkout, " + recordedPath + " is a link. Constellate does not open links.";
    internal static string LinkedFolder(string recordedPath) =>
        "In this checkout, a folder on the way to " + recordedPath + " is a link. Constellate does not open files through links.";
    internal static string Unreadable(string recordedPath) => "The file in this checkout at " + recordedPath + " could not be read.";

    /// <summary>Kinds that open as documents with their default program. Everything else could run. SVG, XML and CSV are
    /// left out: their default programs can run what is inside them.</summary>
    private static readonly HashSet<string> Documents = new(StringComparer.OrdinalIgnoreCase)
    {
        ".html", ".htm", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".pdf",
        ".txt", ".md", ".json", ".yml", ".yaml", ".css", ".cs", ".ts", ".log"
    };

    internal static bool IsDocument(string recordedPath) => Documents.Contains(Path.GetExtension(recordedPath.Replace('\\', '/')));

    /// <summary>A page: served from the checkout and opened in the browser, so that it can load the files beside it.</summary>
    internal static bool IsPage(string recordedPath) => Path.GetExtension(recordedPath.Replace('\\', '/')) is var kind &&
        (kind.Equals(".html", StringComparison.OrdinalIgnoreCase) || kind.Equals(".htm", StringComparison.OrdinalIgnoreCase));

    /// <summary>The sentence for a page that was served and opened in the browser: what was compared, and what was sent as it
    /// is on disk.</summary>
    internal static string Served(Uri address, string recordedPath, FileOnDisk disk) =>
        "Served from this workspace on this computer only (" + address.AbsoluteUri + ") and opened in your browser. " + disk switch
        {
            FileOnDisk.Same => recordedPath + " matches its recorded version; the files it loads are served as they are on disk now.",
            FileOnDisk.Changed => recordedPath + " differs from its recorded version, so it is served as it is on disk now, as are the files it loads.",
            _ => "The recorded digest cannot be compared, so " + recordedPath + " is served as it is on disk now, as are the files it loads."
        };
    internal static string ServedNotOpened(Uri address) =>
        "Served from this workspace on this computer only (" + address.AbsoluteUri + "), but the system could not open your browser.";
    internal static string NotServable(string recordedPath) =>
        "Not served: a folder or file on the way to " + recordedPath + " has a name Constellate does not serve (one that starts with a dot, or holds a character such as * ? : or |).";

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

    /// <summary>Reads the file once and compares its SHA-256 with the recorded digest. A folder between the checkout and
    /// the file that is a link (a symbolic link or a junction) could lead out of the checkout, so it is reported and the
    /// file behind it is not read.</summary>
    internal static FileOnDisk Compare(string checkout, string path, string recordedDigest)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(checkout));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        for (var folder = Path.GetDirectoryName(Path.GetFullPath(path));
             folder is not null && !string.Equals(Path.TrimEndingDirectorySeparator(folder), root, comparison);
             folder = Path.GetDirectoryName(folder))
            if (new DirectoryInfo(folder).LinkTarget is not null) return FileOnDisk.LinkedFolder;
        var file = new FileInfo(path);
        if (file.LinkTarget is not null) return FileOnDisk.Link;
        if (!file.Exists) return FileOnDisk.Missing;
        if (!SceneEventValidation.IsFullSha256Digest(recordedDigest)) return FileOnDisk.NotComparable;
        using var stream = file.OpenRead();
        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(stream));
        return string.Equals(digest, recordedDigest, StringComparison.Ordinal) ? FileOnDisk.Same : FileOnDisk.Changed;
    }

    /// <summary>The sentence for what Compare found, when the file is not opened.</summary>
    internal static string Says(FileOnDisk disk, string recordedPath) => disk switch
    {
        FileOnDisk.Changed => Changed(recordedPath),
        FileOnDisk.NotComparable => NotComparable,
        FileOnDisk.Link => Link(recordedPath),
        FileOnDisk.LinkedFolder => LinkedFolder(recordedPath),
        FileOnDisk.Unreadable => Unreadable(recordedPath),
        _ => NotFound(recordedPath)
    };

    /// <summary>The one call to the shell: the system's default program for this file.</summary>
    internal static void OpenWithSystem(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
