using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

internal sealed record GitHubReviewedRetraction(string Repository, long RepositoryId, string Branch, int Number, string Head,
    string MergeCommit, long ReviewId, string ChangedBlob);

/// <summary>Read-only pull-request evidence from GitHub. Local Git must separately prove the merged bytes.</summary>
internal static class GitHubRetractionReview
{
    private const int PageSize = 100;
    private const int MaxResponseBytes = 8 * 1024 * 1024;
    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });

    internal static string RepositoryFromRemote(string remote)
    {
        foreach (var prefix in new[] { "https://github.com/", "git@github.com:", "ssh://git@github.com/" })
            if (remote.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var repository = remote[prefix.Length..];
                if (repository.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) repository = repository[..^4];
                var parts = repository.Split('/');
                if (parts.Length == 2 && Name(parts[0], 39) && Name(parts[1], 100)) return repository;
                break;
            }
        throw Refused("The owned Git checkout needs a GitHub origin for reviewed retractions.");

        static bool Name(string value, int limit) => value.Length > 0 && value.Length <= limit && value is not ("." or "..") &&
            value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.');
    }

    internal static async Task<long> RepositoryIdAsync(string repository, HttpClient? testClient, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            using var response = await GetAsync(testClient ?? Client, "https://api.github.com/repos/" + repository,
                ReadToken(testClient), deadline.Token).ConfigureAwait(false);
            var value = response.RootElement;
            var id = value.GetProperty("id").GetInt64();
            if (id <= 0 || !string.Equals(Text(value, "full_name"), repository, StringComparison.OrdinalIgnoreCase))
                throw Refused("GitHub's repository identity does not match the bound checkout.");
            return id;
        }
        catch (Exception error) when (Unavailable(error, ct))
        { throw Refused("The bound GitHub repository could not be verified."); }
    }

    internal static async Task<GitHubReviewedRetraction> VerifyAsync(RetractionReviewDestination destination, int number, string notePath,
        HttpClient? testClient, CancellationToken ct)
    {
        if (number <= 0 || destination.RepositoryId <= 0) throw Refused("A confirmed GitHub repository and pull request are required.");
        var (repository, branch) = destination.Target;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        var token = ReadToken(testClient);
        var client = testClient ?? Client;
        var endpoint = "https://api.github.com/repos/" + repository + "/pulls/" + number.ToString(CultureInfo.InvariantCulture);
        try
        {
            using var pull = await GetAsync(client, endpoint, token, deadline.Token).ConfigureAwait(false);
            var identity = PullIdentity(pull.RootElement, repository, branch, number);
            if (identity.RepositoryId != destination.RepositoryId)
                throw Refused("The pull request belongs to a different GitHub repository identity.");

            string? changedBlob = null;
            await foreach (var file in PagesAsync(client, endpoint + "/files", token, deadline.Token))
                if (Text(file, "filename") == notePath && Text(file, "status") is "added" or "modified")
                {
                    if (changedBlob is not null) throw Refused("The pull request reports conflicting versions of the review note.");
                    changedBlob = GitSha(Text(file, "sha"));
                }
            if (changedBlob is null) throw Refused("The pull request does not include the exact review note path.");
            var contents = "https://api.github.com/repos/" + repository + "/contents/" +
                string.Join('/', notePath.Split('/').Select(Uri.EscapeDataString)) + "?ref=" + identity.Head;
            using var reviewedNote = await GetAsync(client, contents, token, deadline.Token).ConfigureAwait(false);
            if (Text(reviewedNote.RootElement, "type") != "file" || Text(reviewedNote.RootElement, "path") != notePath ||
                GitSha(Text(reviewedNote.RootElement, "sha")) != changedBlob)
                throw Refused("The reviewed pull request head does not contain the exact note blob.");

            var decisions = new Dictionary<long, (long Id, string State, string? Commit, string? Login, DateTimeOffset At)>();
            await foreach (var review in PagesAsync(client, endpoint + "/reviews", token, deadline.Token))
            {
                var state = Text(review, "state");
                if (state is not ("APPROVED" or "CHANGES_REQUESTED" or "DISMISSED")) continue;
                if (review.GetProperty("user") is not { ValueKind: JsonValueKind.Object } user || Text(user, "type") != "User")
                    continue;
                var reviewer = user.GetProperty("id").GetInt64();
                if (reviewer <= 0 || reviewer == identity.Author) continue;
                var submitted = review.GetProperty("submitted_at").GetDateTimeOffset();
                if (submitted > identity.Merged && state == "APPROVED") continue;
                var reviewId = review.GetProperty("id").GetInt64();
                if (reviewId <= 0) throw Refused("GitHub returned an invalid review identity.");
                if (!decisions.TryGetValue(reviewer, out var older) || submitted > older.At || submitted == older.At && reviewId > older.Id)
                    decisions[reviewer] = (reviewId, state, Text(review, "commit_id"), Text(user, "login"), submitted);
            }
            foreach (var (reviewer, review) in decisions.Where(pair => pair.Value.State == "APPROVED" &&
                pair.Value.Commit == identity.Head).OrderBy(pair => pair.Value.Id))
            {
                if (reviewer != identity.PersonalOwner &&
                    !await CanReviewAsync(client, repository, reviewer, review.Login, token, deadline.Token).ConfigureAwait(false))
                    continue;
                using var recheck = await GetAsync(client, endpoint, token, deadline.Token).ConfigureAwait(false);
                if (PullIdentity(recheck.RootElement, repository, branch, number) != identity)
                    throw Refused("GitHub's pull request identity changed during verification.");
                return new(repository, identity.RepositoryId, branch, number, identity.Head, identity.Merge, review.Id, changedBlob);
            }
            throw Refused("No approving reviewer with verified repository authority covers the merged pull request head.");
        }
        catch (Exception error) when (Unavailable(error, ct))
        {
            throw Refused("GitHub review evidence is unavailable. Check the pull request and repository read access.");
        }
    }

    private static string? ReadToken(HttpClient? testClient) =>
        testClient is null ? Environment.GetEnvironmentVariable("CONSTELLATE_GITHUB_READ_TOKEN") : null;

    private static bool Unavailable(Exception error, CancellationToken outer) =>
        error is HttpRequestException or IOException or JsonException or KeyNotFoundException or FormatException or InvalidOperationException ||
        error is OperationCanceledException && !outer.IsCancellationRequested;

    private sealed record MergedPull(long RepositoryId, long Author, long? PersonalOwner, DateTimeOffset Merged, string Head, string Merge);

    private static MergedPull PullIdentity(JsonElement pull, string repository, string branch, int number)
    {
        var target = pull.GetProperty("base");
        var repo = target.GetProperty("repo");
        if (pull.GetProperty("number").GetInt32() != number || !pull.GetProperty("merged").GetBoolean() ||
            !string.Equals(Text(repo, "full_name"), repository, StringComparison.OrdinalIgnoreCase) || Text(target, "ref") != branch)
            throw Refused("The pull request is not merged into the bound GitHub branch.");
        var id = repo.GetProperty("id").GetInt64();
        var author = pull.GetProperty("user").GetProperty("id").GetInt64();
        var owner = repo.GetProperty("owner");
        var ownerId = owner.GetProperty("id").GetInt64();
        if (id <= 0 || author <= 0 || ownerId <= 0) throw Refused("GitHub returned an invalid repository or account identity.");
        return new(id, author, Text(owner, "type") == "User" ? ownerId : null, pull.GetProperty("merged_at").GetDateTimeOffset(),
            GitSha(Text(pull.GetProperty("head"), "sha")), GitSha(Text(pull, "merge_commit_sha")));
    }

    private static async Task<bool> CanReviewAsync(HttpClient client, string repository, long reviewer, string? login, string? token,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(login) || login.Length > 39 || login.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            return false;
        using var response = await GetAsync(client, "https://api.github.com/repos/" + repository + "/collaborators/" + login + "/permission",
            token, ct, allowMissing: true).ConfigureAwait(false);
        return response.RootElement.ValueKind == JsonValueKind.Object &&
            Text(response.RootElement, "permission") is "admin" or "write" &&
            response.RootElement.GetProperty("user").GetProperty("id").GetInt64() == reviewer;
    }

    private static async IAsyncEnumerable<JsonElement> PagesAsync(HttpClient client, string endpoint, string? token,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        for (var page = 1; page <= 30; page++)
        {
            using var response = await GetAsync(client, endpoint + "?per_page=100&page=" + page.ToString(CultureInfo.InvariantCulture), token, ct)
                .ConfigureAwait(false);
            var data = response.RootElement;
            var count = data.GetArrayLength();
            if (count > PageSize) throw Refused("GitHub returned an invalid review page.");
            foreach (var row in data.EnumerateArray()) yield return row;
            if (count < PageSize) yield break;
        }
        throw Refused("The pull request exceeds the available GitHub review evidence.");
    }

    private static async Task<JsonDocument> GetAsync(HttpClient client, string endpoint, string? token, CancellationToken ct, bool allowMissing = false)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.UserAgent.ParseAdd("Constellate");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (allowMissing && response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            return JsonDocument.Parse("null");
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength > MaxResponseBytes)
            throw Refused("GitHub review evidence is unavailable. Check the pull request and repository read access.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        return JsonDocument.Parse(await GitWorkspaceDiscovery.BoundedBytesAsync(stream, MaxResponseBytes, ct).ConfigureAwait(false));
    }

    private static string? Text(JsonElement value, string key) =>
        value.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;

    private static string GitSha(string? value) => value is { Length: 40 } && !value.AsSpan().ContainsAnyExcept("0123456789abcdef")
        ? value : throw Refused("GitHub returned an invalid commit or file identity.");

    private static MindStoreException Refused(string message) => new(MindStoreError.Conflict, message);
}
