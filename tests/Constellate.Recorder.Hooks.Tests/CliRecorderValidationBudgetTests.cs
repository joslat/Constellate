using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class CliRecorderValidationBudgetTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public async Task NewReceiptsUseOnlyTheRequiredWholeJournalValidationBoundaries(int count)
    {
        var root = CliOutboxRecoveryTests.PrivateRun();
        var ledger = new ClaudeCaptureTests.RecordingSink();
        long validations = 0;
        await using (var recorder = new CliEventRecorder(root, "run:validation-budget",
            CliOutboxRecoveryTests.Binding(), ledger.Record, TimeSpan.FromSeconds(10),
            observeJournalValidation: value => validations = value.Entered))
        {
            for (var index = 0; index < count; index++)
            {
                var before = validations;
                var observed = CliOutboxRecoveryTests.Event("budget-" + index);
                var recorded = await recorder.RecordAsync(observed, ProjectionDisposition.Applied);
                Assert.Equal(observed.SourceId, recorded.Event.SourceId);
                Assert.InRange(validations - before, 1L, 3L);
            }
            Assert.True(recorder.ReceiptsConfirmed);
            Assert.Equal(count, ledger.Events.Count);
        }
        using var journal = await CliOutboxJournal.OpenAsync(root, CliOutboxRecoveryTests.Binding());
        var entries = await journal.ReadEntriesAsync();
        Assert.Equal(count, entries.Count);
        Assert.All(entries, entry => Assert.NotNull(entry.Receipt));
    }
}