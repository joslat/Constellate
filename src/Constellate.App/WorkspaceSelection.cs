using Constellate.Store.Relate;

namespace Constellate.App;

internal sealed record WorkspaceSelection(string Checkout, GitWorkspaceLocation? Original)
{
    internal bool Create => Original is null;

    internal static async Task<WorkspaceSelection> OpenAsync(string folder, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(folder)) throw new IOException("Choose a local repository folder.");
        var location = await GitWorkspaceDiscovery.DiscoverAsync(folder, ct).ConfigureAwait(false);
        if (!SameCheckout(folder, location.Checkout)) throw new IOException("Choose the repository's root folder.");
        return new(location.Checkout, location);
    }

    internal static WorkspaceSelection New(string parent, string name)
    {
        if (!IsValidName(name)) throw new ArgumentException("Enter a workspace name that can be used as a local folder.");
        if (!Path.IsPathFullyQualified(parent)) throw new IOException("Choose a local parent folder.");
        var checkout = Path.Combine(Path.GetFullPath(parent), name);
        RequireNewCheckout(checkout);
        return new(checkout, Original: null);
    }

    internal void RequireMatches(GitWorkspaceLocation current)
    {
        if (!SameCheckout(Checkout, current.Checkout) || Original is { } original &&
            (!SameCheckout(original.GitDirectory, current.GitDirectory) || !SameCheckout(original.CommonDirectory, current.CommonDirectory)))
            throw new IOException("The selected Git checkout changed before it opened.");
    }

    internal static bool IsValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || name != name.Trim() || name.EndsWith('.') ||
            name.Any(char.IsControl) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
        return !Platform.Current.IsReservedName(name);
    }

    internal static string RequireNewCheckout(string checkout)
    {
        var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(checkout));
        var parent = Path.GetDirectoryName(fullPath) ?? throw new IOException("Choose a parent folder for the new workspace.");
        LiveWorkspaceOptions.RequireRealDirectory(parent);
        if (Path.Exists(fullPath) || new FileInfo(fullPath).LinkTarget is not null)
            throw new IOException("A file or folder already uses that workspace name.");
        return parent;
    }

    internal static bool SameCheckout(string first, string second) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
            Platform.Current.PathComparison);
}
