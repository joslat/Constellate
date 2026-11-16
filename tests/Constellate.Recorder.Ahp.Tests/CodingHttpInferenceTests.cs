using GitHub.Copilot;
using Xunit;

#pragma warning disable GHCP001 // Exercise the pinned public program-ownership permission guard.

namespace Constellate.Recorder.Ahp.Tests;

public sealed class CodingHttpInferenceTests
{
    [Theory]
    [InlineData(200)] [InlineData(401)] [InlineData(429)] [InlineData(503)] [InlineData(777)]
    public async Task HttpFailureDiagnosticsKeepObservedStatusWithoutChangingForwardingOrLeakingFaultText(int status)
    {
        var lease = new CodingHttpLease("native", () => true);
        using (await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage((System.Net.HttpStatusCode)status)))) { }
        Assert.True(lease.Active);
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts, default,
            _ => Task.FromException<HttpResponseMessage>(new IOException("private-secret-forward-fault"))));
        var observed = lease.Facts.Http; Assert.Equal(1, observed.Responses);
        Assert.Equal(status < 600 ? status : (int?)null, observed.LastStatusCode);
        Assert.Equal(status < 600 ? CodingRoutingValueState.Valid : CodingRoutingValueState.Invalid, observed.LastStatusValue);
        Assert.Equal(CodingHttpFaultStage.Forward, observed.FirstFaultStage); Assert.Equal(CodingHttpFaultCategory.Io, observed.FirstFaultCategory);
        Assert.DoesNotContain("private-secret", System.Text.Json.JsonSerializer.Serialize(lease.Facts), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("forward", CodingHttpFaultStage.Forward, CodingHttpFaultCategory.Io)]
    [InlineData("async", CodingHttpFaultStage.Body, CodingHttpFaultCategory.Io)]
    [InlineData("copy", CodingHttpFaultStage.Body, CodingHttpFaultCategory.Io)]
    [InlineData("http", CodingHttpFaultStage.Forward, CodingHttpFaultCategory.HttpRequest)]
    [InlineData("other", CodingHttpFaultStage.Forward, CodingHttpFaultCategory.Other)]
    public async Task HttpFailureDiagnosticsClassifyLocallyObservedFaultsWithoutChangingTheFailureLatch(string mode, CodingHttpFaultStage stage, CodingHttpFaultCategory category)
    {
        var failures = 0; var lease = new CodingHttpLease("native", () => true, () => failures++);
        if (mode is "async" or "copy")
        {
            using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage
            { Content = new StreamContent(new UncooperativeStream(false, () => throw new IOException("private-secret-body-fault"))) }));
            using var destination = new MemoryStream(); await Assert.ThrowsAnyAsync<Exception>(() => ReadBody(response, mode, destination));
        }
        else
        {
            Exception error = mode switch { "http" => new HttpRequestException("private-secret-http-fault"), "other" => new InvalidOperationException("private-secret-other"), _ => new IOException("private-secret-forward-fault") };
            await Assert.ThrowsAnyAsync<Exception>(() => lease.ForwardAsync(Facts, default, _ => Task.FromException<HttpResponseMessage>(error)));
        }
        Assert.False(lease.Active); Assert.True(failures > 0); Assert.Equal(0, lease.Outstanding);
        Assert.Equal(stage, lease.Facts.Http.FirstFaultStage); Assert.Equal(category, lease.Facts.Http.FirstFaultCategory);
        Assert.DoesNotContain("private-secret", lease.Facts.Http.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task HttpFailureDiagnosticsDistinguishPlannedRevocationFromUnexpectedNativeCancellation(bool unexpected)
    {
        using var native = new CancellationTokenSource(); var failures = 0;
        var lease = new CodingHttpLease("native", () => true, () => failures++);
        using var response = await lease.ForwardAsync(Facts, native.Token, _ => Task.FromResult(new HttpResponseMessage { Content = new StringContent("synthetic") }));
        if (unexpected) native.Cancel(); else lease.Revoke();
        Assert.Equal(unexpected ? 1 : 0, failures); Assert.False(lease.Active);
        Assert.Equal(unexpected ? 1 : 0, lease.Facts.Http.UnexpectedNativeCancellations);
        Assert.Equal(unexpected ? CodingHttpFaultStage.Body : CodingHttpFaultStage.NotReported, lease.Facts.Http.FirstFaultStage);
        Assert.Equal(unexpected ? CodingHttpFaultCategory.Cancellation : CodingHttpFaultCategory.NotReported, lease.Facts.Http.FirstFaultCategory);
    }

    [Fact]
    public async Task HttpFailureDiagnosticsRetainTheFirstCancellationWhenAnAdmittedBodyLaterFaults()
    {
        using var native = new CancellationTokenSource(); var lease = new CodingHttpLease("native", () => true);
        var body = new UncooperativeStream(true, () => throw new IOException("private-secret-later-fault"));
        using var response = await lease.ForwardAsync(Facts, native.Token, _ => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }));
        using var destination = new MemoryStream(); var reading = ReadBody(response, "async", destination);
        try
        {
            await body.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); native.Cancel(); Assert.Equal(1, lease.Outstanding);
            var first = lease.Facts.Http; Assert.Equal(CodingHttpFaultCategory.Cancellation, first.FirstFaultCategory);
            body.Release.TrySetResult(); await Assert.ThrowsAsync<IOException>(() => reading);
            Assert.Equal(first, lease.Facts.Http); Assert.Equal(0, lease.Outstanding);
        }
        finally { body.Release.TrySetResult(); try { await reading; } catch (Exception) { } }
    }

    [Fact]
    public async Task ScopedNullActorRequestsDoNotInventAnActorOrResetAnAlreadyPinnedActor()
    {
        var failures = 0; var lease = new CodingHttpLease("native", () => true, () => failures++);
        foreach (var actor in new string?[] { null, "root-trajectory", null, "root-trajectory" })
            (await lease.ForwardAsync(Facts with { AgentId = actor }, default, _ => Task.FromResult(new HttpResponseMessage()))).Dispose();
        Assert.Equal(0, failures); Assert.Equal(4, lease.Facts.HttpRequests);
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { AgentId = "conflicting" }, default,
            _ => Task.FromResult(new HttpResponseMessage())));
        Assert.False(lease.Active); Assert.Equal(1, failures);
    }

    [Theory]
    [InlineData("")] [InlineData(" ")] [InlineData("parent")] [InlineData("\u0001parent")]
    public async Task AnySuppliedParentRejectsTheRootOnlyRouteIncludingEmptyValues(string parent)
    {
        var lease = new CodingHttpLease("native", () => true); var forwarded = 0;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { ParentAgentId = parent }, default,
            _ => { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
        Assert.Equal(0, forwarded); Assert.False(lease.Active);
        Assert.Equal(parent == "parent" ? CodingRoutingValueState.Valid : CodingRoutingValueState.Invalid, lease.Facts.ParentAgentIdValue);
    }

    [Theory]
    [InlineData("conversation-subagent", true)] [InlineData("conversation-sampling", true)]
    [InlineData("conversation-subagent", false)] [InlineData("conversation-sampling", false)]
    public async Task PinnedKnownChildClassificationsCannotUseAnUnqualifiedRoute(string classification, bool actorReported)
    {
        var lease = new CodingHttpLease("native", () => true); var forwarded = 0;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { InteractionType = classification, AgentId = actorReported ? Facts.AgentId : null }, default,
            _ => { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
        Assert.Equal(0, forwarded); Assert.False(lease.Active);
    }

    [Theory]
    [InlineData(null, 0)] [InlineData("root-trajectory", 1)] [InlineData("", 2)] [InlineData("\u0001private-secret", 2)]
    [InlineData(" ", 2)] [InlineData("overlong", 2)]
    public async Task HttpTypedActorDiagnosticsDistinguishNullValidAndInvalidWithoutExposingValues(string? actor, int expected)
    {
        if (actor == "overlong") actor = new string('x', 257);
        var lease = new CodingHttpLease("native", () => true);
        if (actor is null or "root-trajectory")
            (await lease.ForwardAsync(Facts with { AgentId = actor }, default, _ => Task.FromResult(new HttpResponseMessage()))).Dispose();
        else await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { AgentId = actor }, default, _ => Task.FromResult(new HttpResponseMessage())));
        var json = System.Text.Json.JsonSerializer.SerializeToElement(lease.Facts);
        Assert.Equal(expected, json.GetProperty("AgentIdValue").GetInt32());
        Assert.Equal(0, json.GetProperty("ParentAgentIdValue").GetInt32());
        Assert.DoesNotContain("root-trajectory", json.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("private-secret", json.GetRawText(), StringComparison.Ordinal); lease.Revoke();
    }

    [Theory]
    [InlineData(null)] [InlineData("other")]
    public async Task NullActorNeverAuthorizesAnUnscopedOrForeignSession(string? session)
    {
        var lease = new CodingHttpLease("native", () => true); var forwarded = 0;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { SessionId = session, AgentId = null }, default,
            _ => { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
        Assert.Equal(0, forwarded);
    }

    [Fact]
    public async Task NullActorCannotBypassTheProductionAdmissionPredicateOrRevocation()
    {
        var admitting = false; var lease = new CodingHttpLease("native", () => admitting); var forwarded = 0;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { AgentId = null }, default,
            _ => { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
        admitting = true;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { AgentId = null }, default,
            _ => { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
        Assert.Equal(0, forwarded);
    }

    [Fact]
    public async Task HttpCancellationDuringAdmissionNotifiesOutsideTheLeaseLockWhileStatusAndEventsProgress()
    {
        using var native = new CancellationTokenSource(); using var readerReady = new ManualResetEventSlim();
        using var notification = new ManualResetEventSlim(); using var readerDone = new ManualResetEventSlim();
        var attemptSync = new object(); var blocked = false; var forwarded = 0;
        var lease = new CodingHttpLease("native", () => { native.Cancel(); return true; }, () =>
        {
            notification.Set();
            if (!readerDone.Wait(TimeSpan.FromSeconds(3))) { blocked = true; return; }
            lock (attemptSync) { } // The real attempt callback also takes the attempt/status monitor.
        });
        var reader = Task.Run(() =>
        {
            lock (attemptSync)
            {
                readerReady.Set();
                if (!notification.Wait(TimeSpan.FromSeconds(3))) return;
                _ = lease.Facts;
                lease.Observe(new(CodingRole.Importer, Guid.NewGuid(), DateTimeOffset.UtcNow, "tool.execution_complete", null, "call", null, null, null));
                readerDone.Set();
            }
        });
        try
        {
            Assert.True(readerReady.Wait(TimeSpan.FromSeconds(3)));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lease.ForwardAsync(Facts, native.Token, _ =>
            { forwarded++; return Task.FromResult(new HttpResponseMessage()); }));
            await reader.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.False(blocked); Assert.True(readerDone.IsSet); Assert.Equal(0, forwarded); Assert.Equal(0, lease.Outstanding);
        }
        finally { notification.Set(); readerDone.Set(); lease.Revoke(); await reader.WaitAsync(TimeSpan.FromSeconds(3)); }
    }

    [Theory]
    [InlineData("async")] [InlineData("sync")] [InlineData("copy")] [InlineData("stream-copy")] [InlineData("stream-copy-sync")]
    public async Task HttpHeldBodyCannotPublishAfterRevocationOrReleaseItsOwnerBeforeTheReadSettles(string mode)
    {
        var lease = new CodingHttpLease("native", () => true); var body = new UncooperativeStream(true);
        using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }));
        using var destination = new MemoryStream(); var reading = ReadBody(response, mode, destination);
        try
        {
            await body.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); lease.Revoke();
            Assert.Equal(1, lease.Outstanding); Assert.False(reading.IsCompleted);
            body.Release.TrySetResult(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading);
            Assert.Equal(0, destination.Length); Assert.Equal(0, lease.Outstanding);
        }
        finally { body.Release.TrySetResult(); try { await reading; } catch (Exception) { } }
    }

    [Theory]
    [InlineData("async")] [InlineData("sync")] [InlineData("copy")] [InlineData("stream-copy")] [InlineData("stream-copy-sync")]
    public async Task HttpCompletedBodyReadMustRecheckRevocationBeforeReturningBytes(string mode)
    {
        var lease = new CodingHttpLease("native", () => true); var body = new UncooperativeStream(false, lease.Revoke);
        using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }));
        using var destination = new MemoryStream();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadBody(response, mode, destination));
        Assert.Equal(0, destination.Length); Assert.Equal(0, lease.Outstanding);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task HttpZeroLengthReadIsNotAnEndOfBodyObservation(bool asynchronous)
    {
        var lease = new CodingHttpLease("native", () => true); var body = new ObservedStream(); body.WriteByte(1); body.Position = 0;
        using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }));
        using var stream = await response.Content.ReadAsStreamAsync();
        if (asynchronous) Assert.Equal(0, await stream.ReadAsync(Memory<byte>.Empty)); else Assert.Equal(0, stream.Read([], 0, 0));
        Assert.Equal(1, lease.Outstanding); lease.Revoke(); Assert.True(body.Disposed); Assert.Equal(0, lease.Outstanding);
    }

    [Theory]
    [InlineData("forward")] [InlineData("async")] [InlineData("sync")] [InlineData("copy")] [InlineData("native-cancel")]
    public async Task HttpKnownFailureLatchesUnavailableInsteadOfLookingLikeHealthyDrain(string mode)
    {
        var failures = 0; var lease = new CodingHttpLease("native", () => true, () => failures++); using var native = new CancellationTokenSource();
        if (mode == "forward") await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts, default, _ => Task.FromException<HttpResponseMessage>(new IOException("synthetic"))));
        else
        {
            var body = new UncooperativeStream(false, () => throw new IOException("synthetic"));
            using var response = await lease.ForwardAsync(Facts, native.Token, _ => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }));
            if (mode == "native-cancel") native.Cancel();
            else
            {
                using var destination = new MemoryStream();
                var error = await Assert.ThrowsAnyAsync<Exception>(() => ReadBody(response, mode, destination));
                Assert.True(error is IOException or HttpRequestException);
            }
        }
        Assert.False(lease.Active); Assert.True(failures > 0); Assert.Equal(0, lease.Outstanding);
    }

    [Fact]
    public async Task McpParentOnlyCompletionCannotSettleTheRootPermissionOwner()
    {
        var lease = new CodingHttpLease("native", () => true); Assert.True(lease.PermitMcp(Mcp(), new() { SessionId = "native" }));
        var parsed = SessionEvent.FromJson(System.Text.Json.JsonSerializer.Serialize(new { id = Guid.NewGuid(), timestamp = DateTimeOffset.UtcNow,
            type = "tool.execution_complete", data = new { toolCallId = "call", parentToolCallId = "parent-only", success = true } }));
        var complete = CodingNativeCapture.Capture(CodingRole.Importer, parsed); Assert.Equal("parent-only", complete.ParentToolCallId);
        lease.Observe(complete); Assert.Equal(1, lease.PermissionOutstanding);
        lease.Observe(complete with { ParentToolCallId = null }); await lease.DrainAsync(default); lease.Revoke();
    }

    private static async Task ReadBody(HttpResponseMessage response, string mode, Stream destination)
    {
        if (mode == "copy") { await response.Content.CopyToAsync(destination); return; }
        var stream = await response.Content.ReadAsStreamAsync(); var buffer = new byte[1];
        if (mode == "stream-copy") { await stream.CopyToAsync(destination); return; }
        if (mode == "stream-copy-sync") { await Task.Run(() => stream.CopyTo(destination)); return; }
        if (mode == "sync") Assert.InRange(await Task.Run(() => stream.Read(buffer, 0, 1)), 0, 1);
        else Assert.InRange(await stream.ReadAsync(buffer), 0, 1);
    }

    [Theory]
    [InlineData("copy")] [InlineData("stream-copy")] [InlineData("stream-copy-sync")]
    public async Task HttpCopyRetainsAnAlreadyAdmittedDestinationWriteUntilItActuallySettles(string mode)
    {
        var lease = new CodingHttpLease("native", () => true);
        using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage { Content = new StringContent("bytes") }));
        using var destination = new HeldDestination(); var copying = ReadBody(response, mode, destination);
        try
        {
            await destination.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); lease.Revoke();
            Assert.Equal(1, lease.Outstanding); Assert.False(copying.IsCompleted);
            destination.Release.TrySetResult(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => copying);
            Assert.Equal(0, lease.Outstanding);
        }
        finally { destination.Release.TrySetResult(); try { await copying; } catch (Exception) { } }
    }

    private static CodingHttpFacts Facts => new("request", "native", "root-trajectory", "invocation", null, "reported-classification");
    private static PermissionRequestMcp Mcp(bool managed = false) => new()
    { ServerName = MindBridgeProtocol.ServerName, ToolName = "read_decision", ToolCallId = "call", ToolTitle = "display only", ReadOnly = true, ManagedApprovalRequired = managed };

    [Theory]
    [InlineData("session")] [InlineData("agent")] [InlineData("parent")] [InlineData("request")] [InlineData("transport")]
    public async Task HttpLeaseRejectsMissingOrForeignRoutingBeforeForwarding(string invalid)
    {
        var lease = new CodingHttpLease("native", () => true); var facts = Facts;
        facts = invalid switch { "session" => facts with { SessionId = "foreign" }, "agent" => facts with { AgentId = "" },
            "parent" => facts with { ParentAgentId = "child-parent" }, "transport" => facts with { Transport = CopilotRequestTransport.WebSocket }, _ => facts with { RequestId = "" } };
        var calls = 0;
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(facts, default, _ => { calls++; return Task.FromResult(new HttpResponseMessage()); }));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task HttpDiagnosticsKeepOnlyFixedReportChecksAndNoPrivateRoutingStrings()
    {
        var lease = new CodingHttpLease("private-native", () => true);
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { SessionId = "private-secret-foreign" }, default,
            _ => Task.FromResult(new HttpResponseMessage())));
        var facts = lease.Facts; Assert.Equal(1, facts.HttpRequests); Assert.Equal(1, facts.HttpDenied); Assert.False(facts.SdkMappedSessionMatches);
        Assert.DoesNotContain("private", System.Text.Json.JsonSerializer.Serialize(facts), StringComparison.Ordinal);
        Assert.DoesNotContain("root-trajectory", facts.ToString(), StringComparison.Ordinal); lease.Revoke();
    }

    [Fact]
    public async Task HttpLeaseOwnsBodyAndLinkedCancellationAfterHeaders()
    {
        var lease = new CodingHttpLease("native", () => true); CancellationToken forwarded = default;
        var body = new ObservedStream();
        var response = await lease.ForwardAsync(Facts, default, token =>
        { forwarded = token; return Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }); });
        Assert.Equal(1, lease.Outstanding); Assert.False(forwarded.IsCancellationRequested);
        lease.Revoke(); Assert.True(forwarded.IsCancellationRequested); Assert.True(body.Disposed);
        Assert.Equal(0, lease.Outstanding); response.Dispose();
    }

    [Fact]
    public async Task HttpLeaseRejectsAndDisposesLateHeadersAfterRevocation()
    {
        var lease = new CodingHttpLease("native", () => true); var headers = new TaskCompletionSource<HttpResponseMessage>();
        var sending = lease.ForwardAsync(Facts, default, _ => headers.Task); lease.Revoke();
        var body = new ObservedStream(); headers.SetResult(new() { Content = new StreamContent(body) });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sending); Assert.True(body.Disposed); Assert.Equal(0, lease.Outstanding);
    }

    [Fact]
    public async Task HttpRootActorAndInvocationIdentityAreIndependent()
    {
        var lease = new CodingHttpLease("native", () => true);
        (await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage()))).Dispose();
        (await lease.ForwardAsync(Facts with { AgentInvocationId = "another-invocation" }, default, _ => Task.FromResult(new HttpResponseMessage()))).Dispose();
        await Assert.ThrowsAsync<IOException>(() => lease.ForwardAsync(Facts with { AgentId = "other-actor" }, default, _ => Task.FromResult(new HttpResponseMessage())));
        lease.Revoke();
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void McpManagedMarkerCannotBeClearedByAMissingOrBenignDerivedPrompt(bool projectedPrompt)
    {
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: PreparedNames);
        var invocation = new PermissionInvocation { SessionId = "native" };
        if (projectedPrompt) invocation.PromptRequest = new PermissionPromptRequestRead
        { Intention = "display projection", Path = "synthetic", ManagedApprovalRequired = false };
        var request = Mcp(true); request.ToolName = PreparedNames[0];
        Assert.False(lease.PermitMcp(request, invocation)); lease.Revoke();
        Assert.Equal(CodingMcpDenialReason.ManagedApproval, Permission(lease).Reason);
        Assert.True(Permission(lease).ManagedApprovalRequired);
    }

    [Theory]
    [InlineData("server", false)] [InlineData("tool", false)] [InlineData("call", false)] [InlineData("session", false)] [InlineData("program", false)]
    [InlineData("server", true)] [InlineData("tool", true)] [InlineData("call", true)] [InlineData("session", true)] [InlineData("program", true)]
    public void McpRequiresTheExactInternalIdentityAndOwnedActiveScope(string invalid, bool modelName)
    {
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: PreparedNames); var request = Mcp(); var invocation = new PermissionInvocation { SessionId = "native" };
        if (modelName) request.ToolName = PreparedNames[0];
        if (invalid == "server") request.ServerName = "another-server";
        if (invalid == "tool") request.ToolName = "model_facing_alias";
        if (invalid == "call") request.ToolCallId = null;
        if (invalid == "session") invocation.SessionId = "foreign";
        if (invalid == "program") invocation.ProgramToolCallId = "program";
        Assert.False(lease.PermitMcp(request, invocation)); lease.Revoke();
        var expected = invalid switch
        {
            "server" => CodingMcpDenialReason.ServerMismatch, "tool" => CodingMcpDenialReason.ToolMismatch,
            "call" => CodingMcpDenialReason.InvalidToolCallId, "session" => CodingMcpDenialReason.SessionMismatch,
            _ => CodingMcpDenialReason.ProgramOwnership
        };
        Assert.Equal(expected, Permission(lease).Reason); Assert.Equal(1, lease.Facts.McpRequests); Assert.Equal(0, lease.Facts.McpAllowed);
    }

    [Fact]
    public async Task McpCallIdentityStaysImmutableAfterItsObservedCompletion()
    {
        var lease = new CodingHttpLease("native", () => true); var request = Mcp(); var invocation = new PermissionInvocation { SessionId = "native" };
        Assert.True(lease.PermitMcp(request, invocation)); Assert.Equal(1, lease.PermissionOutstanding);
        lease.Observe(new(CodingRole.Importer, Guid.NewGuid(), DateTimeOffset.UtcNow, "tool.execution_complete", null, "call", null, null, null));
        await lease.DrainAsync(default); request.ToolName = "read_evidence";
        Assert.False(lease.PermitMcp(request, invocation)); lease.Revoke();
        Assert.Equal(CodingMcpDenialReason.CallIdentityConflict, Permission(lease).Reason);
    }

    [Fact]
    public async Task HttpBodyEndOfStreamSettlesOwnershipWithoutWaitingForAResponseDispose()
    {
        var lease = new CodingHttpLease("native", () => true);
        using var response = await lease.ForwardAsync(Facts, default, _ => Task.FromResult(new HttpResponseMessage { Content = new StringContent("bytes") }));
        await using var stream = await response.Content.ReadAsStreamAsync(); var buffer = new byte[16];
        Assert.Equal(5, await stream.ReadAsync(buffer)); Assert.Equal(1, lease.Outstanding);
        Assert.Equal(0, await stream.ReadAsync(buffer)); Assert.Equal(0, lease.Outstanding); lease.Revoke();
    }

    [Fact]
    public async Task HttpCleanupFailureStillSettlesTheOriginalForwardOwnerAndRevokesAuthority()
    {
        using var native = new CancellationTokenSource(); var failures = 0;
        var lease = new CodingHttpLease("native", () => true, () => failures++);
        await Assert.ThrowsAnyAsync<Exception>(() => lease.ForwardAsync(Facts, native.Token, _ =>
        { native.Cancel(); return Task.FromResult(new HttpResponseMessage { Content = new StreamContent(new ThrowingDisposeStream()) }); }));
        Assert.Equal(0, lease.Outstanding); Assert.False(lease.Active); Assert.True(failures > 0);
    }

    [Fact]
    public async Task McpChildCompletionCannotSettleTheRootPermissionOwner()
    {
        var lease = new CodingHttpLease("native", () => true);
        Assert.True(lease.PermitMcp(Mcp(), new() { SessionId = "native" }));
        var complete = new CodingNativeObservation(CodingRole.Importer, Guid.NewGuid(), DateTimeOffset.UtcNow,
            "tool.execution_complete", null, "call", null, null, null) { AgentId = "child" };
        lease.Observe(complete); Assert.Equal(1, lease.PermissionOutstanding);
        lease.Observe(complete with { AgentId = null }); await lease.DrainAsync(default);
        Assert.Equal(0, lease.PermissionOutstanding); lease.Revoke();
    }

    [Fact]
    public async Task HttpCompletedHeadersCannotPublishAfterSynchronousNativeCancellation()
    {
        using var native = new CancellationTokenSource(); var lease = new CodingHttpLease("native", () => true); var body = new ObservedStream();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lease.ForwardAsync(Facts, native.Token, _ =>
        { native.Cancel(); return Task.FromResult(new HttpResponseMessage { Content = new StreamContent(body) }); }));
        Assert.True(body.Disposed); Assert.Equal(0, lease.Outstanding); lease.Revoke();
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void McpManagedApprovalMarkerAlwaysDeniesAutomaticPermission(bool managed)
    {
        var lease = new CodingHttpLease("native", () => true);
        Assert.Equal(!managed, lease.PermitMcp(Mcp(managed), new() { SessionId = "native" }));
        Assert.Equal(managed ? CodingMcpDenialReason.ManagedApproval : CodingMcpDenialReason.None, Permission(lease).Reason);
        Assert.Equal(1, lease.Facts.McpRequests); Assert.Equal(managed ? 0 : 1, lease.Facts.McpAllowed);
        lease.Revoke();
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PermissionDiagnosticsDescribeInactiveOrWrongKindWithoutChangingTheDenial(bool inactive)
    {
        var lease = new CodingHttpLease("native", () => !inactive);
        PermissionRequest request = inactive ? Mcp() : new PermissionRequestRead { Intention = "synthetic", Path = "private-secret-path" };
        Assert.False(lease.PermitMcp(request, new() { SessionId = "native" }));
        Assert.Equal(inactive ? CodingMcpDenialReason.Inactive : CodingMcpDenialReason.WrongKind, Permission(lease).Reason);
        Assert.Equal(1, lease.Facts.McpRequests); Assert.Equal(0, lease.Facts.McpAllowed);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PermissionDiagnosticsKeepPendingRetriesAllowedAndCompletedCallIdentityDenied(bool modelName)
    {
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: PreparedNames); var request = Mcp(); var invocation = new PermissionInvocation { SessionId = "native" };
        if (modelName) request.ToolName = PreparedNames[0];
        Assert.True(lease.PermitMcp(request, invocation)); Assert.True(lease.PermitMcp(request, invocation)); Assert.Equal(1, lease.PermissionOutstanding);
        lease.Observe(new(CodingRole.Importer, Guid.NewGuid(), DateTimeOffset.UtcNow, "tool.execution_complete", null, "call", null, null, null));
        Assert.False(lease.PermitMcp(request, invocation)); Assert.Equal(CodingMcpDenialReason.CallAlreadyCompleted, Permission(lease).Reason);
        Assert.Equal(3, lease.Facts.McpRequests); Assert.Equal(2, lease.Facts.McpAllowed); Assert.Equal(1, lease.Facts.McpDenied);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PermissionDiagnosticsReportTheExistingCallCapacityWithoutGrantingTheOverflow(bool modelName)
    {
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: PreparedNames); var request = Mcp(); var invocation = new PermissionInvocation { SessionId = "native" };
        if (modelName) request.ToolName = PreparedNames[0];
        for (var index = 0; index < 4096; index++) { request.ToolCallId = "call-" + index; Assert.True(lease.PermitMcp(request, invocation)); }
        request.ToolCallId = "overflow"; Assert.False(lease.PermitMcp(request, invocation));
        Assert.Equal(CodingMcpDenialReason.Capacity, Permission(lease).Reason); Assert.Equal(4097, lease.Facts.McpRequests);
        Assert.Equal(4096, lease.Facts.McpAllowed); Assert.Equal(1, lease.Facts.McpDenied);
    }

    private static CodingMcpPermissionFacts Permission(CodingHttpLease lease) => Assert.IsType<CodingMcpPermissionFacts>(lease.Facts.LastMcpPermission);

    [Fact]
    public void PermissionDiagnosticsNeverSerializeNativePayloadsOrPrivatelyPreparedNames()
    {
        string[] names = ["private_secret_one", "private_secret_two", "private_secret_three", "private_secret_four"];
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: names);
        var request = Mcp(); request.ServerName = "private-secret-server"; request.ToolName = names[0];
        request.ToolTitle = "private-secret-title"; request.ToolCallId = "\u0001private-secret-call"; request.ManagedApprovalRequired = null;
        request.Args = System.Text.Json.JsonSerializer.SerializeToElement(new { token = "private-secret-argument" });
        Assert.False(lease.PermitMcp(request, new() { SessionId = "private-secret-session", ProgramToolCallId = "private-secret-program",
            PromptRequest = new PermissionPromptRequestRead { Intention = "private-secret-intention", Path = "private-secret-path" } }));
        var facts = Permission(lease); Assert.False(facts.SessionMatches); Assert.False(facts.ProgramScopeAllowed); Assert.False(facts.ServerMatches);
        Assert.Null(facts.ManagedApprovalRequired); Assert.Equal(0, facts.RawToolMatches); Assert.Equal(1, facts.PreparedModelNameMatches);
        Assert.Equal(CodingRoutingValueState.Invalid, facts.ToolCallIdValue);
        var json = System.Text.Json.JsonSerializer.Serialize(lease.Facts);
        Assert.DoesNotContain("private-secret", json, StringComparison.Ordinal); Assert.DoesNotContain("private_secret", json, StringComparison.Ordinal);
        Assert.DoesNotContain("private-secret", lease.Facts.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("private_secret", lease.Facts.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void PermissionNamesFreezeExactlyFourDistinctPreparedNamesWithoutAdmittingLaterMutation()
    {
        string[] names = ["reported_one", "reported_two", "reported_three", "reported_four"];
        var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: names);
        names[0] = "mutated"; var request = Mcp(); request.ToolName = "reported_one";
        Assert.True(lease.PermitMcp(request, new() { SessionId = "native" }));
        Assert.Equal(CodingMcpDenialReason.None, Permission(lease).Reason); Assert.Equal(1, Permission(lease).PreparedModelNameMatches);
        request.ToolName = names[0]; Assert.False(lease.PermitMcp(request, new() { SessionId = "native" }));
        Assert.Equal(CodingMcpDenialReason.ToolMismatch, Permission(lease).Reason); Assert.Equal(0, Permission(lease).PreparedModelNameMatches);
        Assert.Throws<ArgumentException>(() => new CodingHttpLease("native", () => true, preparedMcpModelNames: [.. names, "read_source", "write_source"]));
        Assert.Throws<ArgumentException>(() => new CodingHttpLease("native", () => true, preparedMcpModelNames: ["same", "same", "same", "same"]));
    }

    private static string[] PreparedNames => ["reported_one", "reported_two", "reported_three", "reported_four"];

    [Theory]
    [InlineData(0, false)] [InlineData(1, false)] [InlineData(2, false)] [InlineData(3, false)]
    [InlineData(0, true)] [InlineData(1, true)] [InlineData(2, true)] [InlineData(3, true)]
    public void PermissionNamesAdmitAllFourRawOrExactlyPreparedModelSpellings(int index, bool modelName)
    {
        var names = PreparedNames; var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: names);
        var request = Mcp(); request.ToolName = modelName ? names[index] : MindBridgeProtocol.Tools[index];
        request.ManagedApprovalRequired = null;
        Assert.True(lease.PermitMcp(request, new() { SessionId = "native" }));
        var facts = Permission(lease); Assert.Equal(CodingMcpDenialReason.None, facts.Reason);
        Assert.Equal(modelName ? 0 : 1, facts.RawToolMatches); Assert.Equal(modelName ? 1 : 0, facts.PreparedModelNameMatches);
        Assert.Equal(1, lease.Facts.McpAllowed); Assert.Equal(0, lease.Facts.McpDenied);
        Assert.DoesNotContain(request.ToolName, System.Text.Json.JsonSerializer.Serialize(lease.Facts), StringComparison.Ordinal);
        lease.Revoke();
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(false, true)] [InlineData(true, true)]
    public void PermissionNamesCannotNormalizeChangedWireIdentityForAnOriginalCall(bool modelFirst, bool completed)
    {
        var names = PreparedNames; var lease = new CodingHttpLease("native", () => true, preparedMcpModelNames: names);
        var request = Mcp(); request.ToolName = modelFirst ? names[0] : "read_decision";
        var invocation = new PermissionInvocation { SessionId = "native" };
        Assert.True(lease.PermitMcp(request, invocation));
        if (completed) lease.Observe(new(CodingRole.Importer, Guid.NewGuid(), DateTimeOffset.UtcNow, "tool.execution_complete", null, "call", null, null, null));
        request.ToolName = modelFirst ? "read_decision" : names[0];
        Assert.False(lease.PermitMcp(request, invocation));
        Assert.Equal(CodingMcpDenialReason.CallIdentityConflict, Permission(lease).Reason); Assert.False(lease.Active);
    }

    [Theory]
    [InlineData("unprepared")] [InlineData("revoked")] [InlineData("unvalidated")] [InlineData("unknown")]
    [InlineData("previous-preparation")] [InlineData("case")]
    public void PermissionNamesNeverGrantOutsideTheOriginalPreparedAssociationAndActiveLifetime(string invalid)
    {
        var admitting = invalid != "unprepared";
        var lease = new CodingHttpLease("native", () => admitting, preparedMcpModelNames: invalid == "unvalidated" ? null : PreparedNames);
        if (invalid == "revoked") lease.Revoke();
        var request = Mcp(); request.ToolName = invalid switch
        { "unknown" => "unreported_name", "previous-preparation" => "previous_preparation_one", "case" => "REPORTED_ONE", _ => PreparedNames[0] };
        Assert.False(lease.PermitMcp(request, new() { SessionId = "native" }));
        Assert.Equal(invalid is "unprepared" or "revoked" ? CodingMcpDenialReason.Inactive : CodingMcpDenialReason.ToolMismatch, Permission(lease).Reason);
        Assert.Equal(0, lease.Facts.McpAllowed);
    }

    private sealed class ObservedStream : MemoryStream
    {
        internal bool Disposed;
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }
    private sealed class ThrowingDisposeStream : MemoryStream
    {
        protected override void Dispose(bool disposing) { base.Dispose(disposing); throw new IOException("synthetic disposal failure"); }
    }
    private sealed class UncooperativeStream(bool held, Action? returning = null) : Stream
    {
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool returned;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count)
        { Entered.TrySetResult(); if (held) Release.Task.GetAwaiter().GetResult(); returning?.Invoke(); if (returned || count == 0) return 0; returned = true; buffer[offset] = 1; return 1; }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        { Entered.TrySetResult(); if (held) await Release.Task; returning?.Invoke(); if (returned || buffer.Length == 0) return 0; returned = true; buffer.Span[0] = 1; return 1; }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { } // Deliberately does not interrupt an admitted native read.
    }
    private sealed class HeldDestination : MemoryStream
    {
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override void Write(byte[] buffer, int offset, int count)
        { Entered.TrySetResult(); Release.Task.GetAwaiter().GetResult(); base.Write(buffer, offset, count); }
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        { Entered.TrySetResult(); await Release.Task; base.Write(buffer.Span); }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) => WriteAsync(buffer.AsMemory(offset, count), ct).AsTask();
    }
}
