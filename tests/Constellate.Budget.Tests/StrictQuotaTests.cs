using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Budget.Tests;

public sealed class StrictQuotaTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-11-16T12:00:00Z");
    private const string Window = """{"entitlementRequests":100,"usedRequests":20,"remainingPercentage":80,"isUnlimitedEntitlement":false,"overage":0,"overageAllowedWithExhaustedQuota":false,"usageAllowedWithExhaustedQuota":false,"resetDate":"2026-12-01T00:00:00Z"}""";
    private static string Result(string window = Window) => "{\"quotaSnapshots\":{\"runtime-defined-café🌟\":" + window + "}}";
    private static BudgetReading Parse(string json)
    { using var document = JsonDocument.Parse(json); return QuotaJson.Parse(document.RootElement, Now); }

    [Fact]
    public async Task PublicReaderReturnsUnavailableWhenPrivateStatePathIsAnExistingFile()
    {
        var path = Path.GetTempFileName();
        try
        {
            var reading = await StrictCopilotQuotaReader.ReadOwnedAsync(path);
            Assert.False(reading.Available); Assert.False(reading.FieldPresenceVerified);
            Assert.Empty(reading.Windows); Assert.Null(reading.AccountScope);
            Assert.DoesNotContain(path, JsonSerializer.Serialize(reading), StringComparison.Ordinal);
        }
        finally { File.Delete(path); }
    }

    /// <summary>
    /// In the app's process the quota runtime's token is registered with the run log before anything else is done with it, so
    /// no line the log writes can hold it (docs/cross-platform/diagnostics.md). The run log's slot is stood in for here; an
    /// existing file as the state folder stops the construction right after, without starting a runtime.
    /// </summary>
    [Fact]
    public void TheQuotaRuntimesTokenIsRegisteredWithTheRunLogAsItIsMade()
    {
        const string Slot = "Constellate.RunLog";
        var registered = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var previous = AppContext.GetData(Slot);
        var path = Path.GetTempFileName();
        AppContext.SetData(Slot, Tuple.Create<Func<int, bool>, Action<int, string, string, string, KeyValuePair<string, object?>[], Exception?>, Action<string>>(
            _ => false, (_, _, _, _, _, _) => { }, registered.Enqueue));
        try { Assert.ThrowsAny<IOException>(() => new SdkQuotaRuntime(path)); }
        finally { AppContext.SetData(Slot, previous); File.Delete(path); }
        Assert.Contains(registered, value => System.Text.RegularExpressions.Regex.IsMatch(value, "^[0-9A-F]{64}$"));
    }

    [Fact]
    public async Task PublicReaderHonorsPreCancellationBeforePrivateStatePathAccess()
    {
        // An existing file makes any accidental construction fail without starting a runtime.
        var path = Path.GetTempFileName();
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => StrictCopilotQuotaReader.ReadOwnedAsync(path, cancelled.Token));
            Assert.True(File.Exists(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task PublicReaderPreCancellationDoesNotCreateAStateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "constellate-quota-precancel-" + Guid.NewGuid().ToString("N"));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => StrictCopilotQuotaReader.ReadOwnedAsync(path, cancelled.Token));
            Assert.False(Directory.Exists(path));
        }
        finally { if (Directory.Exists(path)) Directory.Delete(path); }
    }

    [Fact]
    public async Task PublicReaderStillRejectsARelativeStatePathAsInvalidInput() =>
        await Assert.ThrowsAsync<ArgumentException>(() => StrictCopilotQuotaReader.ReadOwnedAsync("relative-private-state"));

    [Fact]
    public void RequiredLiteralValuesUnknownQuotaKeysAndInt64PrecisionSurviveStrictValidation()
    {
        var data = JsonNode.Parse(Window)!.AsObject();
        const long exact = 9_007_199_254_740_993;
        data["entitlementRequests"] = long.MaxValue; data["usedRequests"] = exact;
        data["futureExtension"] = new JsonObject { ["ignored"] = true };
        var reading = Parse(Result(data.ToJsonString()));
        Assert.True(reading.FieldPresenceVerified);
        Assert.False(reading.ResetSemanticsVerified);
        Assert.Null(reading.AccountScope);
        var window = Assert.Single(reading.Windows);
        Assert.Equal("runtime-defined-café🌟", window.Key);
        Assert.Equal(exact, window.UsedRequests);
        Assert.Equal(Now, reading.ReadAt);
        Assert.Equal(DateTimeOffset.Parse("2026-12-01T00:00:00Z"), window.ResetsAt);
        var gauge = BudgetPolicy.Gauge(reading, Now, TimeSpan.FromMinutes(5), reading);
        Assert.Null(gauge.AddedSinceStart);
        Assert.Null(gauge.UsableResetAt);
    }

    [Theory]
    [InlineData("entitlementRequests")]
    [InlineData("usedRequests")]
    [InlineData("remainingPercentage")]
    [InlineData("isUnlimitedEntitlement")]
    [InlineData("overage")]
    [InlineData("overageAllowedWithExhaustedQuota")]
    [InlineData("usageAllowedWithExhaustedQuota")]
    public void MissingOrNullConsumedFieldsNeverBecomeVerifiedDefaults(string field)
    {
        var data = JsonNode.Parse(Window)!.AsObject(); data.Remove(field);
        Assert.Throws<InvalidDataException>(() => Parse(Result(data.ToJsonString())));
        data[field] = null;
        Assert.Throws<InvalidDataException>(() => Parse(Result(data.ToJsonString())));
    }

    [Theory]
    [InlineData("usedRequests", "\"20\"")]
    [InlineData("usedRequests", "20.5")]
    [InlineData("usedRequests", "-1")]
    [InlineData("usedRequests", "9223372036854775808")]
    [InlineData("remainingPercentage", "101")]
    [InlineData("remainingPercentage", "-1")]
    [InlineData("isUnlimitedEntitlement", "0")]
    [InlineData("overage", "-1")]
    [InlineData("resetDate", "\"invalid-secret-do-not-echo\"")]
    public void WrongTypesAndBoundsFailClosedWithoutEchoingSourceContent(string field, string value)
    {
        var data = JsonNode.Parse(Window)!.AsObject(); data[field] = JsonNode.Parse(value);
        var error = Assert.Throws<InvalidDataException>(() => Parse(Result(data.ToJsonString())));
        Assert.DoesNotContain("secret", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void OptionalResetStaysUnknownAndExplicitUnlimitedZeroDoesNotProducePercentage()
    {
        var data = JsonNode.Parse(Window)!.AsObject(); data.Remove("resetDate");
        var missing = Parse(Result(data.ToJsonString()));
        Assert.Null(Assert.Single(missing.Windows).ResetsAt);
        var gauge = BudgetPolicy.Gauge(missing, Now, TimeSpan.FromMinutes(1));
        Assert.Equal(20, gauge.UsedPercentage); Assert.Null(gauge.UsableResetAt);
        data["resetDate"] = null; data["isUnlimitedEntitlement"] = true; data["entitlementRequests"] = 0;
        Assert.Equal(GaugeState.NotReported, BudgetPolicy.Gauge(Parse(Result(data.ToJsonString())), Now, TimeSpan.FromMinutes(1)).State);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"quotaSnapshots\":null}")]
    [InlineData("{\"quotaSnapshots\":[]}")]
    [InlineData("{\"quotaSnapshots\":{\"a\":null}}")]
    [InlineData("{\"quotaSnapshots\":{},\"quotaSnapshots\":{}}")]
    public void MissingMalformedOrDuplicateRootDataIsRefused(string json) =>
        Assert.Throws<InvalidDataException>(() => Parse(json));

    [Fact]
    public void DuplicateWindowMembersAndQuotaKeysAreRefused()
    {
        Assert.Throws<InvalidDataException>(() => Parse(Result(Window.Replace("\"usedRequests\":20", "\"usedRequests\":20,\"usedRequests\":0", StringComparison.Ordinal))));
        Assert.Throws<InvalidDataException>(() => Parse("{\"quotaSnapshots\":{\"a\":" + Window + ",\"a\":" + Window + "}}"));
    }

    [Fact]
    public void TooManyOrInvalidQuotaKeysAreRefusedInsteadOfClipped()
    {
        var snapshots = new JsonObject();
        for (var index = 0; index < 33; index++) snapshots["quota-" + index] = JsonNode.Parse(Window);
        Assert.Throws<InvalidDataException>(() => Parse(new JsonObject { ["quotaSnapshots"] = snapshots }.ToJsonString()));
        Assert.Throws<InvalidDataException>(() => Parse("{\"quotaSnapshots\":{\" \":" + Window + "}}"));
    }

    [Fact]
    public async Task SyntheticOwnedRuntimeUsesOnlyAuthenticatedConnectAndQuotaThenClosesItsSocket()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var owner = new FakeOwner();
        var server = owner.ServeAsync(async stream =>
        {
            var connect = await ReadRequestAsync(stream, deadline.Token);
            Assert.Equal("connect", connect.GetProperty("method").GetString());
            Assert.Equal(owner.Token, connect.GetProperty("params").GetProperty("token").GetString());
            Assert.Equal(1, connect.GetProperty("id").GetInt32());
            await SendAsync(stream, Ack(), deadline.Token, fragment: true);
            var quota = await ReadRequestAsync(stream, deadline.Token);
            Assert.Equal("account.getQuota", quota.GetProperty("method").GetString());
            Assert.Equal("{}", quota.GetProperty("params").GetRawText());
            await SendAsync(stream, Reply(2, Result()), deadline.Token, fragment: true);
            Assert.Equal(0, await stream.ReadAsync(new byte[1], deadline.Token));
        }, deadline.Token);
        var result = await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), deadline.Token);
        Assert.True(result.FieldPresenceVerified);
        Assert.Equal(20, Assert.Single(result.Windows).UsedRequests);
        Assert.Equal(1, owner.Starts); Assert.Equal(1, owner.Stops);
        await server;
    }

    [Theory]
    [InlineData("wrong-id")]
    [InlineData("error")]
    [InlineData("malformed-json")]
    [InlineData("duplicate-length")]
    [InlineData("missing-length")]
    [InlineData("overlong-header")]
    [InlineData("oversized")]
    [InlineData("truncated")]
    [InlineData("invalid-utf8")]
    [InlineData("bad-ack")]
    [InlineData("wrong-version")]
    [InlineData("wrong-protocol")]
    public async Task ProtocolFailuresReturnUnavailableAndAlwaysDisposeOwnedRuntime(string scenario)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var owner = new FakeOwner();
        var server = owner.ServeAsync(async stream =>
        {
            await ReadRequestAsync(stream, deadline.Token);
            if (scenario == "wrong-id") await SendAsync(stream, Ack(id: 99), deadline.Token);
            else if (scenario == "error") await SendAsync(stream, """{"jsonrpc":"2.0","id":1,"error":{"code":-32000,"message":"private-secret-do-not-echo"}}""", deadline.Token);
            else if (scenario == "malformed-json") await SendAsync(stream, "{private-secret", deadline.Token);
            else if (scenario == "duplicate-length") await stream.WriteAsync(Encoding.ASCII.GetBytes("Content-Length: 2\r\nContent-Length: 2\r\n\r\n{}"), deadline.Token);
            else if (scenario == "missing-length") await stream.WriteAsync(Encoding.ASCII.GetBytes("X-Test: 2\r\n\r\n{}"), deadline.Token);
            else if (scenario == "overlong-header") await stream.WriteAsync(Encoding.ASCII.GetBytes(new string('x', 4097)), deadline.Token);
            else if (scenario == "oversized") await stream.WriteAsync(Encoding.ASCII.GetBytes("Content-Length: 65537\r\n\r\n"), deadline.Token);
            else if (scenario == "truncated") await stream.WriteAsync(Encoding.ASCII.GetBytes("Content-Length: 5\r\n\r\n{}"), deadline.Token);
            else if (scenario == "invalid-utf8") await stream.WriteAsync(new byte[] { 67,111,110,116,101,110,116,45,76,101,110,103,116,104,58,32,49,13,10,13,10,255 }, deadline.Token);
            else if (scenario == "bad-ack") await SendAsync(stream, Reply(1, "{\"ok\":false,\"protocolVersion\":3,\"version\":\"1.0.109\"}"), deadline.Token);
            else if (scenario == "wrong-version") await SendAsync(stream, Reply(1, "{\"ok\":true,\"protocolVersion\":3,\"version\":\"unverified\"}"), deadline.Token);
            else await SendAsync(stream, Reply(1, "{\"ok\":true,\"protocolVersion\":99,\"version\":\"1.0.109\"}"), deadline.Token);
        }, deadline.Token);
        var result = await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), deadline.Token);
        Assert.False(result.Available); Assert.False(result.FieldPresenceVerified);
        Assert.Empty(result.Windows); Assert.Null(result.AccountScope);
        Assert.DoesNotContain(owner.Token, JsonSerializer.Serialize(result), StringComparison.Ordinal);
        Assert.Equal(1, owner.Stops);
        await server;
    }

    [Fact]
    public async Task ReverseRequestsAreRefusedAndNotificationsDoNotGrantCapabilities()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var owner = new FakeOwner();
        var server = owner.ServeAsync(async stream =>
        {
            await ReadRequestAsync(stream, deadline.Token);
            await SendAsync(stream, """{"jsonrpc":"2.0","id":"reverse","method":"permission.request","params":{"secret":"never approve"}}""", deadline.Token);
            var refused = await ReadRequestAsync(stream, deadline.Token);
            Assert.Equal("reverse", refused.GetProperty("id").GetString());
            Assert.Equal(-32601, refused.GetProperty("error").GetProperty("code").GetInt32());
            await SendAsync(stream, """{"jsonrpc":"2.0","method":"session.event","params":{"text":"not retained"}}""", deadline.Token);
            await SendAsync(stream, Ack(), deadline.Token);
            await ReadRequestAsync(stream, deadline.Token);
            await SendAsync(stream, Reply(2, Result()), deadline.Token);
        }, deadline.Token);
        Assert.True((await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), deadline.Token)).Available);
        await server;
    }

    [Fact]
    public async Task CoalescedFramesAreReadExactlyAndUnsolicitedFloodIsBounded()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        foreach (var flood in new[] { false, true })
        {
            var owner = new FakeOwner();
            var server = owner.ServeAsync(async stream =>
            {
                await ReadRequestAsync(stream, deadline.Token);
                const string notice = """{"jsonrpc":"2.0","method":"notice","params":{}}""";
                var messages = Enumerable.Repeat(notice, flood ? 32 : 1).Append(Ack());
                var frames = messages.SelectMany(Frame).ToArray();
                await stream.WriteAsync(frames, deadline.Token);
                if (flood) return;
                await ReadRequestAsync(stream, deadline.Token);
                await SendAsync(stream, Reply(2, Result()), deadline.Token);
            }, deadline.Token);
            var reading = await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), deadline.Token);
            Assert.Equal(!flood, reading.Available);
            Assert.Equal(1, owner.Stops);
            await server;
        }
    }

    [Fact]
    public async Task InternalDeadlineReturnsUnavailableAndCleansUpWithoutCallerCancellation()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var owner = new FakeOwner();
        var server = owner.ServeAsync(async stream =>
        {
            await ReadRequestAsync(stream, deadline.Token);
            Assert.Equal(0, await stream.ReadAsync(new byte[1], deadline.Token));
        }, deadline.Token);
        var result = await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), deadline.Token, TimeSpan.FromMilliseconds(500));
        Assert.False(result.Available); Assert.False(deadline.IsCancellationRequested);
        Assert.Equal(1, owner.Stops); await server;
    }

    [Fact]
    public async Task CancellationOfAnUnansweredRequestClosesTheSocketAndOwnedLifetime()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var cancel = new CancellationTokenSource();
        var owner = new FakeOwner();
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = owner.ServeAsync(async stream =>
        {
            await ReadRequestAsync(stream, deadline.Token); received.SetResult();
            Assert.Equal(0, await stream.ReadAsync(new byte[1], deadline.Token));
        }, deadline.Token);
        var reading = StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), cancel.Token);
        await received.Task.WaitAsync(deadline.Token); cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading);
        Assert.Equal(1, owner.Stops); await server;
    }

    [Fact]
    public async Task StartupAndCleanupFailuresArePrivateAndDisposeIsStillAttempted()
    {
        var owner = new FakeOwner { FailStart = true, FailStop = true };
        var reading = await StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), CancellationToken.None);
        Assert.False(reading.Available); Assert.Empty(reading.Windows);
        Assert.Equal(1, owner.Stops);
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(reading), StringComparison.Ordinal);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        owner = new FakeOwner { FailStop = true };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => StrictCopilotQuotaReader.ReadOwnedAsync(owner, new FixedTime(), cancelled.Token));
        Assert.Equal(1, owner.Stops);
    }

    private static string Reply(int id, string result) => "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + result + "}";
    private static string Ack(int id = 1) => Reply(id, "{\"ok\":true,\"protocolVersion\":3,\"version\":\"1.0.109\"}");
    private static async Task SendAsync(Stream stream, string json, CancellationToken ct, bool fragment = false)
    {
        var bytes = Frame(json);
        if (fragment) foreach (var value in bytes) await stream.WriteAsync(new[] { value }, ct);
        else await stream.WriteAsync(bytes, ct);
    }
    private static byte[] Frame(string json)
    {
        var body = Encoding.UTF8.GetBytes(json);
        return Encoding.ASCII.GetBytes("Content-Length: " + body.Length + "\r\n\r\n").Concat(body).ToArray();
    }
    private static async Task<JsonElement> ReadRequestAsync(Stream stream, CancellationToken ct)
    {
        var header = new StringBuilder(); var one = new byte[1];
        while (!header.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        { Assert.Equal(1, await stream.ReadAsync(one, ct)); header.Append((char)one[0]); Assert.True(header.Length < 1024); }
        var length = int.Parse(header.ToString().Split(':', '\r')[1].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        var body = new byte[length]; await stream.ReadExactlyAsync(body, ct);
        using var document = JsonDocument.Parse(body); return document.RootElement.Clone();
    }
    private sealed class FixedTime : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class FakeOwner : QuotaRuntimeOwner
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        public int Starts { get; private set; }
        public int Stops { get; private set; }
        public bool FailStart { get; init; }
        public bool FailStop { get; init; }
        public override string Token => "synthetic-private-transport-secret";
        public override int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        public FakeOwner() => listener.Start();
        public override Task StartAsync(CancellationToken ct)
        { ct.ThrowIfCancellationRequested(); Starts++; if (FailStart) throw new IOException("private-startup-secret"); return Task.CompletedTask; }
        public async Task ServeAsync(Func<Stream, Task> action, CancellationToken ct)
        { using var client = await listener.AcceptTcpClientAsync(ct); await action(client.GetStream()); }
        public override ValueTask DisposeAsync()
        { Stops++; listener.Stop(); if (FailStop) throw new IOException("private-cleanup-secret"); return ValueTask.CompletedTask; }
    }
}
