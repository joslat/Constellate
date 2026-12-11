using System.Text.Json;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Issue 12 (11 December 2026): the line under a workspace's name counted the sessions holding an earlier revision of the
/// recorded run's rule only, so in a live workspace it always read 0, whatever had happened. It counts them for the rule that
/// changed.
/// </summary>
public sealed class LiveHeaderTests
{
    [Fact]
    public void TheStaleCountIsForTheRuleThatChangedWhateverItsKey()
    {
        var story = ReplayTests.Story().Events;
        // The recorded story with its rule under another key: the same rule, revisions and deliveries.
        var renamed = story.Select(item => item with
        {
            Payload = JsonSerializer.Deserialize<JsonElement>(item.Payload.GetRawText().Replace("import.checkpoint", "importer.resume", StringComparison.Ordinal))
        }).ToList();
        var original = ReplayDocument.FromAuthoredEvents(story);
        var live = ReplayDocument.FromAuthoredEvents(renamed);
        var compared = 0;
        foreach (var seq in story.Select(item => item.Seq))
        {
            var said = ReplayNarrative.For(original.At(seq)).Summary;
            if (!said.Contains("received an earlier revision", StringComparison.Ordinal)) continue;
            Assert.Equal(said, ReplayNarrative.For(live.At(seq)).Summary);
            compared++;
        }
        Assert.True(compared > 0, "The story never reaches the moment its rule changed.");
        // And the count there is not the 0 the old code always gave a live workspace.
        Assert.Contains(story.Select(item => ReplayNarrative.For(live.At(item.Seq)).Summary),
            said => said.Contains("received an earlier revision", StringComparison.Ordinal) && !said.Contains("· 0 sessions", StringComparison.Ordinal));
    }
}
