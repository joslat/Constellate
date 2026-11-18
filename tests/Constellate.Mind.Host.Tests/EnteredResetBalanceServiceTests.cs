using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class EnteredResetBalanceServiceTests
{
    [Fact]
    public async Task CaptureDoesNotWriteAndOriginalAttemptRetriesItsExactReceipt()
    {
        var ledger = new LedgerDouble(); var service = new EnteredResetBalanceService(ledger, "workspace");
        var input = new ClaudeResetBalanceInput("weekly", long.MaxValue, "not-reported", null);
        var before = DateTimeOffset.UtcNow;
        var capture = service.Capture(input);
        Assert.Empty(ledger.Events);
        Assert.StartsWith("host:reset-balance:", capture.SourceId);
        Assert.InRange(capture.EnteredAt, before, DateTimeOffset.UtcNow);
        var first = await service.SaveAsync(capture);
        var retry = await service.SaveAsync(capture);
        Assert.Equal(first.Receipt, retry.Receipt);
        Assert.Equal(first.Event.Payload.GetRawText(), retry.Event.Payload.GetRawText());
        Assert.Single(ledger.Events);
        Assert.Equal(ProjectionDisposition.Applied, first.Metadata.Projection);
        Assert.Equal(long.MaxValue, first.Event.Payload.GetProperty("ResetBalance").GetProperty("count").GetInt64());
        Assert.Equal(capture.EnteredAt, first.Event.At);
        var anotherCapture = service.Capture(input with { Count = 0 });
        Assert.NotEqual(capture.SourceId, anotherCapture.SourceId);
        Assert.Single(ledger.Events);
    }

    [Fact]
    public async Task InvalidCaptureForeignWorkspaceAndCancelledSaveCannotWrite()
    {
        var ledger = new LedgerDouble(); var service = new EnteredResetBalanceService(ledger, "workspace");
        Assert.Throws<MindStoreException>(() => service.Capture(new("weekly", -1, "not-reported", null)));
        Assert.Throws<MindStoreException>(() => service.Capture(new("weekly", null, "non-expiring", null)));
        var attempt = service.Capture(new("weekly", 0, "non-expiring", null));
        var foreign = new EnteredResetBalanceService(ledger, "other-workspace");
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => foreign.SaveAsync(attempt))).Error);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SaveAsync(attempt, cancelled.Token));
        Assert.Empty(ledger.Events);
        Assert.Equal(0, ledger.Calls);
        await service.SaveAsync(service.Capture(new("fable", null, "not-reported", null)));
        Assert.Equal(System.Text.Json.JsonValueKind.Null,
            Assert.Single(ledger.Events).Event.Payload.GetProperty("ResetBalance").GetProperty("count").ValueKind);
    }

    [Fact]
    public async Task HostExposesOnlyInProcessSaveAndPublicEventsStayRaw()
    {
        const string token = "controlled-reset-observer-no-account";
        var ledger = new LedgerDouble();
        await using var host = await MindHost.StartAsync(ledger, new("workspace",
            [new(token, "observer", null, HarnessId.ClaudeCode, EventCapabilities.Words)]));
        var receipt = await host.ResetBalances.SaveAsync(host.ResetBalances.Capture(new("weekly", 2, "not-reported", null)));
        using var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.PostAsJsonAsync("events", receipt.Event with { Seq = 0, SourceId = "observer:claim" }, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options);
        Assert.Equal(ProjectionDisposition.RawOnly, raw!.Metadata.Projection);
        using var noRoute = await client.PostAsJsonAsync("reset-balances", new { count = 999 });
        Assert.Equal(HttpStatusCode.NotFound, noRoute.StatusCode);
        Assert.Throws<ArgumentException>(() => new SourceRegistration(token, "observer", null, HarnessId.ClaudeCode,
            EventCapabilities.EnteredResetBalances));
        Assert.Single(ledger.Events, item => item.Metadata.Projection == ProjectionDisposition.Applied);
    }
}
