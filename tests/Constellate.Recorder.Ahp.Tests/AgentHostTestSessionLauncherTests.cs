using System.IO.Pipes;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class AgentHostTestSessionLauncherTests
{
    [Fact]
    public async Task FailedInitializationReplyStillJoinsTheOriginalClientBeforeThePeerCloses()
    {
        await using var pair = await Pair.CreateAsync(new());
        var receiving = ReceiveAsync(pair.Server);
        var clientInitialization = pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var request = await receiving;
        Assert.Equal("initialize", Method(request));
        // A failed fake reply is not a settled client RPC: only the later controlled peer close settles it.
        var failedReply = Task.FromException(new IOException("controlled initialization reply failure"));
        var initializing = InitializeClientAsync(pair, failedReply, clientInitialization);
        try
        {
            Assert.Same(clientInitialization, pair.ClientInitialization);
            Assert.Same(failedReply, pair.ServerInitialization);
            Assert.False(clientInitialization.IsCompleted);
            Assert.False(initializing.IsCompleted);
        }
        finally
        {
            pair.Server.Abort();
            Assert.NotNull(await Record.ExceptionAsync(() => initializing.WaitAsync(pair.Timeout.Token)));
            Assert.NotNull(await Record.ExceptionAsync(() => clientInitialization.WaitAsync(pair.Timeout.Token)));
            Assert.True(pair.ServerInitialization!.IsCompleted); Assert.True(pair.ClientInitialization!.IsCompleted);
        }
        Assert.False(pair.Launcher.CreationAttempted);
    }

    [Fact]
    public async Task CreatesOneFreshSessionAndValidatesItsAdvertisedChatBeforePreparingPrivateBinding()
    {
        await using var pair = await Pair.CreateAsync();
        string? created = null;
        var server = Task.Run(async () =>
        {
            await InitializeAsync(pair);
            var request = await ReceiveAsync(pair.Server);
            Assert.Equal("createSession", Method(request));
            var parameters = request.GetProperty("params");
            created = parameters.GetProperty("channel").GetString()!;
            Assert.True(created.StartsWith("ahp-session:/", StringComparison.Ordinal) && Guid.TryParse(created[13..], out _));
            Assert.Equal("copilotcli", parameters.GetProperty("provider").GetString());
            Assert.Equal(pair.WorkspaceUri, Assert.Single(parameters.GetProperty("workingDirectories").EnumerateArray()).GetString());
            Assert.False(parameters.TryGetProperty("activeClient", out _));
            Assert.False(parameters.TryGetProperty("config", out _));
            await SendAsync(pair.Server, new { jsonrpc = "2.0", id = 999, method = "requestPermission", @params = new { secret = "must-never-be-approved" } });
            var refusal = await ReceiveAsync(pair.Server);
            Assert.Equal(-32601, refusal.GetProperty("error").GetProperty("code").GetInt32());
            await ReplyAsync(pair.Server, request, null);
            await AdvertiseAsync(pair, created, "valid");
            await CloseAsync(pair, created);
        });
        await pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var owned = await pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        var binding = await owned.ObserveBindingAsync(pair.Timeout.Token);
        Assert.Equal(created, binding.NativeSession);
        Assert.Equal("ahp-chat:/opaque-host-chat", binding.NativeChat);
        Assert.Equal("copilotcli", binding.Provider);
        Assert.Equal(pair.Workspace, binding.WorkingDirectory);
        Assert.StartsWith("copilot-ahp:", binding.Session);
        Assert.Equal("test-instance", binding.HostInstanceId);
        Assert.DoesNotContain(binding.NativeSession, binding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(binding.NativeSession, owned.ToString(), StringComparison.Ordinal);
        await owned.CloseAsync(pair.Timeout.Token);
        await owned.CloseAsync(pair.Timeout.Token);
        Assert.True(owned.IsClosed);
        await server;
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("workspace")]
    [InlineData("missing-workspace")]
    [InlineData("wrong-resource")]
    [InlineData("wrong-default")]
    [InlineData("peer-chat")]
    [InlineData("chat-provider")]
    [InlineData("chat-workspace")]
    [InlineData("turn")]
    [InlineData("active-turn")]
    [InlineData("missing-turns")]
    [InlineData("history-cursor")]
    [InlineData("steering-message")]
    [InlineData("queued-message")]
    [InlineData("invalid-queue")]
    [InlineData("catalogue-provider")]
    [InlineData("catalogue-workspace")]
    [InlineData("invalid-chat-provider")]
    public async Task UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp(string mismatch)
    {
        // This theory tests refusal and acknowledged cleanup, not a subsecond shutdown deadline.
        await using var pair = await Pair.CreateAsync(new()
        {
            CreationTimeout = TimeSpan.FromSeconds(2), OperationTimeout = TimeSpan.FromSeconds(2),
            ShutdownTimeout = TimeSpan.FromSeconds(2)
        });
        await InitializeClientAsync(pair);
        async Task RespondAsync()
        {
            var create = await ReceiveAsync(pair.Server);
            var resource = create.GetProperty("params").GetProperty("channel").GetString()!;
            await ReplyAsync(pair.Server, create, null);
            await AdvertiseAsync(pair, resource, mismatch);
            await CloseAsync(pair, resource);
        }
        async Task VerifyAsync()
        {
            var owned = await pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
            await Assert.ThrowsAsync<InvalidDataException>(() => owned.ObserveBindingAsync(pair.Timeout.Token));
            await owned.CloseAsync(pair.Timeout.Token);
            Assert.True(owned.IsClosed);
        }
        // Arm the peer receive directly, then retain both original lifetimes through failure and cleanup.
        var responding = RespondAsync();
        var verifying = VerifyAsync();
        await Task.WhenAll(responding, verifying);
    }

    [Theory]
    [InlineData("claude", true)]
    [InlineData("copilotcli", false)]
    public async Task MissingCopilotOrModernAddressingFailsBeforeAnyCreation(string provider, bool modern)
    {
        await using var pair = await Pair.CreateAsync();
        var server = InitializeAsync(pair, provider, modern);
        await Assert.ThrowsAsync<InvalidDataException>(() => pair.Launcher.InitializeAsync(pair.Timeout.Token));
        Assert.False(pair.Launcher.CreationAttempted);
        await server;
    }

    [Fact]
    public async Task ExistingIdentityRejectionNeverProducesAnOwnedHandleOrCleanupRequest()
    {
        await using var pair = await Pair.CreateAsync();
        var server = Task.Run(async () =>
        {
            await InitializeAsync(pair);
            var create = await ReceiveAsync(pair.Server);
            await SendAsync(pair.Server, new { jsonrpc = "2.0", id = create.GetProperty("id").GetInt64(),
                error = new { code = -32003, message = "private-existing-session-id" } });
        });
        await pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var error = await Assert.ThrowsAsync<AgentHostRpcException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        Assert.Equal(-32003, error.Code);
        Assert.DoesNotContain("private-existing", error.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.RecoverAsync(pair.Launcher.Attempt!, pair.Timeout.Token));
        Assert.True(pair.Launcher.Attempt!.Status.Rejected);
        await server;
        // Disposal has no owned handle and therefore cannot send disposeSession.
    }

    [Fact]
    public async Task CancelledCreationIsNotRetriedOrClaimedAsOwned()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        using var cancellation = new CancellationTokenSource();
        var creating = pair.Launcher.CreateAsync(pair.Workspace, cancellation.Token);
        Assert.Equal("createSession", Method(await ReceiveAsync(pair.Server)));
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        Assert.True(pair.Launcher.CreationAttempted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        await SendAsync(pair.Server, new { jsonrpc = "2.0", id = 2, error = new { code = -32003, message = "synthetic refusal" } });
    }

    [Fact]
    public async Task OriginalTicketPrecedesTheWriteAndRecoversOnlyItsPositivelyObservedEmptySession()
    {
        await using var pair = await Pair.CreateAsync();
        var (ticket, create, resource) = await UncertainAsync(pair);
        Assert.NotEqual(Guid.Empty, ticket.TicketId);
        Assert.Empty(typeof(AgentHostCreationAttempt).GetConstructors());
        Assert.DoesNotContain(resource, ticket.ToString(), StringComparison.Ordinal);
        Assert.True(ticket.Status.Attempted);
        Assert.True(ticket.Status.WasUncertain);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        // The original RPC still has its own correlation after the caller stopped waiting.
        await ReplyAsync(pair.Server, create, null);
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(pair, resource);
            await AdvertiseAsync(pair, resource, "valid");
            await CloseAsync(pair, resource);
        });
        var recovered = await pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token);
        Assert.NotNull(recovered);
        Assert.True(ticket.Status.Acknowledged);
        Assert.True(ticket.Status.CleanupAuthorityClaimed);
        Assert.True(ticket.Status.WasUncertain);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token));
        await recovered.CloseAsync(pair.Timeout.Token);
        Assert.True(ticket.Status.Closed);
        await server;
    }

    [Fact]
    public async Task MissingOriginalResourceKeepsUncertaintyAndNeverPermitsCreationRetry()
    {
        await using var pair = await Pair.CreateAsync();
        var (ticket, create, _) = await UncertainAsync(pair);
        var recovering = pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token);
        var list = await ReceiveAsync(pair.Server);
        Assert.Equal("listSessions", Method(list));
        await ReplyAsync(pair.Server, list, new { items = Array.Empty<object>() });
        Assert.Null(await recovering);
        Assert.True(ticket.Status.WasUncertain);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        await RefuseCreateAsync(pair, create);
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("workspace")]
    [InlineData("history-cursor")]
    [InlineData("active-turn")]
    [InlineData("invalid-cursor")]
    [InlineData("duplicate")]
    [InlineData("catalogue-chat")]
    public async Task RecoveryCannotMintCleanupForContradictoryOrNonemptyOriginalState(string mismatch)
    {
        await using var pair = await Pair.CreateAsync();
        var (ticket, create, resource) = await UncertainAsync(pair);
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(pair, resource, mismatch);
            if (mismatch is not ("provider" or "workspace" or "invalid-cursor" or "duplicate")) await AdvertiseAsync(pair, resource, mismatch);
            await RefuseCreateAsync(pair, create);
        });
        await Assert.ThrowsAsync<InvalidDataException>(() => pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token));
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        await server;
    }

    [Theory]
    [InlineData("instance")]
    [InlineData("path")]
    [InlineData("token")]
    public async Task AnotherAuthenticatedEndpointCannotUseTheOriginalTicket(string changed)
    {
        await using var original = await Pair.CreateAsync();
        var (ticket, create, _) = await UncertainAsync(original);
        var endpoint = new AgentHostEndpoint("editor", 123, changed == "instance" ? "other-instance" : "test-instance",
            "1.1.0", changed == "path" ? @"\\.\pipe\other" : @"\\.\pipe\synthetic",
            changed == "token" ? "another-private-token" : "synthetic-secret");
        await using var other = await Pair.CreateAsync(endpoint: endpoint);
        await InitializeClientAsync(other);
        await Assert.ThrowsAsync<InvalidOperationException>(() => other.Launcher.RecoverAsync(ticket, other.Timeout.Token));
        Assert.False(other.Launcher.CreationAttempted);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        await RefuseCreateAsync(original, create);
    }

    [Fact]
    public async Task SameEndpointReconnectCanUseTheOriginalTicketWithoutSendingAnotherCreate()
    {
        await using var original = await Pair.CreateAsync(new()
        { CreationTimeout = TimeSpan.FromSeconds(1), OperationTimeout = TimeSpan.FromSeconds(1), ShutdownTimeout = TimeSpan.FromMilliseconds(75) });
        var (ticket, _, resource) = await UncertainAsync(original);
        await original.Launcher.DisposeAsync();
        await using var reconnected = await Pair.CreateAsync();
        await InitializeClientAsync(reconnected);
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(reconnected, resource, workspaceUri: original.WorkspaceUri);
            await AdvertiseAsync(reconnected, resource, "valid", original.WorkspaceUri);
            await CloseAsync(reconnected, resource);
        });
        var recovered = await reconnected.Launcher.RecoverAsync(ticket, reconnected.Timeout.Token);
        Assert.NotNull(recovered);
        await recovered.CloseAsync(reconnected.Timeout.Token);
        await original.Launcher.DisposeAsync(); // No second handle or dispose can be minted.
        await server;
    }

    [Fact]
    public async Task AnUnsettledOriginalRpcCannotGrantCleanupBeforeALateCollisionRejection()
    {
        await using var pair = await Pair.CreateAsync();
        var (ticket, create, resource) = await UncertainAsync(pair);
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(pair, resource);
            await AdvertiseAsync(pair, resource, "valid");
        });
        var recovered = await pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token);
        await server;
        await RefuseCreateAsync(pair, create);
        Assert.Null(recovered);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
    }

    [Theory]
    [InlineData("{}", false)]
    [InlineData("{\"code\":null}", false)]
    [InlineData("{\"code\":\"private-collision-secret\"}", false)]
    [InlineData("{\"code\":2147483648}", false)]
    [InlineData("{\"code\":-2147483649}", false)]
    [InlineData("null", false)]
    [InlineData("\"private-collision-secret\"", false)]
    [InlineData("[]", false)]
    [InlineData("{}", true)]
    public async Task MalformedExplicitCreateErrorsCannotRecoverOrDisposeEvenWithExactPositiveSnapshots(string errorJson, bool holdCompletion)
    {
        await using var pair = await Pair.CreateAsync();
        var (ticket, create, resource) = await UncertainAsync(pair);
        var releaseCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (holdCompletion) ticket.SetResponse(HoldCompletionAsync(ticket.Response!, releaseCompletion.Task));
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(pair, resource);
            await AdvertiseAsync(pair, resource, "valid", beforeChatResponse: async () =>
            {
                using var error = JsonDocument.Parse(errorJson);
                await SendAsync(pair.Server, new { jsonrpc = "2.0", id = create.GetProperty("id").GetInt64(), error = error.RootElement });
                // Reader ordering does not settle every asynchronous RequestAsync continuation.
                // Await the actual retained error task before releasing the final positive snapshot.
                releaseCompletion.TrySetResult();
                await Assert.ThrowsAsync<InvalidDataException>(() => ticket.Response!.WaitAsync(pair.Timeout.Token));
            });
        });
        try { await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.RecoverAsync(ticket, pair.Timeout.Token)); }
        finally { releaseCompletion.TrySetResult(); }
        await server;
        Assert.True(ticket.Status.Rejected);
        Assert.False(ticket.Status.Acknowledged);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        var nextRequest = ReceiveAsync(pair.Server);
        await pair.Launcher.DisposeAsync();
        Assert.NotNull(await Record.ExceptionAsync(async () => await nextRequest)); // Transport ends without a disposeSession request.
        Assert.False(ticket.Status.Closed);
    }

    private static async Task<JsonElement> HoldCompletionAsync(Task<JsonElement> response, Task release)
    {
        try { return await response; }
        finally { await release; }
    }

    [Fact]
    public async Task DefaultTokenCreationHasAnInternalDeadlineAndShutdownRemainsBoundedWithoutAnAcknowledgement()
    {
        await using var pair = await Pair.CreateAsync(new()
        { CreationTimeout = TimeSpan.FromMilliseconds(75), OperationTimeout = TimeSpan.FromSeconds(1), ShutdownTimeout = TimeSpan.FromMilliseconds(75) });
        await InitializeClientAsync(pair);
        var creating = pair.Launcher.CreateAsync(pair.Workspace);
        Assert.Equal("createSession", Method(await ReceiveAsync(pair.Server)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating.WaitAsync(TimeSpan.FromSeconds(2)));
        var ticket = pair.Launcher.Attempt!;
        await pair.Launcher.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(ticket.Status.WasUncertain);
        Assert.False(ticket.Status.Acknowledged);
        Assert.False(ticket.Status.Closed);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
    }

    [Fact]
    public async Task ShutdownWithAnUnconfirmedCloseReleasesOnlyTheOriginalTicketsCleanupClaim()
    {
        await using var original = await Pair.CreateAsync(new()); // Successful setup uses ordinary limits, not the fault-triggering timer.
        await InitializeClientAsync(original);
        Assert.True(original.ClientInitialization!.IsCompletedSuccessfully);
        Assert.True(original.ServerInitialization!.IsCompletedSuccessfully);
        var receivingCreate = ReceiveAsync(original.Server);
        var creating = original.Launcher.CreateAsync(original.Workspace);
        var create = await receivingCreate;
        Assert.Equal("createSession", Method(create));
        var resource = create.GetProperty("params").GetProperty("channel").GetString()!;
        await ReplyAsync(original.Server, create, null);
        await creating;
        var ticket = original.Launcher.Attempt!;
        Assert.True(ticket.Status.Acknowledged);
        Assert.True(ticket.Status.CleanupAuthorityClaimed);
        var receivingClose = ReceiveAsync(original.Server);
        var disposing = original.Launcher.DisposeAsync().AsTask();
        Exception? failure;
        try
        {
            var close = await receivingClose;
            Assert.Equal("disposeSession", Method(close));
            Assert.Equal(resource, close.GetProperty("params").GetProperty("channel").GetString());
            // Lose this original response only after its exact request has been observed.
        }
        finally
        {
            original.Server.Abort();
            failure = await Record.ExceptionAsync(() => disposing); // Await the original cleanup, not merely a caller's deadline.
            original.ExpectedDisposalFailure = failure;
        }
        Assert.True(failure is IOException or WebSocketException, "The controlled peer close must settle the original cleanup with a transport failure.");
        Assert.True(ticket.Status.Acknowledged);
        Assert.True(ticket.Status.WasUncertain);
        Assert.False(ticket.Status.Closed);
        Assert.False(ticket.Status.CleanupAuthorityClaimed);
        await using var next = await Pair.CreateAsync();
        await InitializeClientAsync(next);
        var server = Task.Run(async () =>
        {
            await CatalogueAsync(next, resource, workspaceUri: original.WorkspaceUri);
            await AdvertiseAsync(next, resource, "valid", original.WorkspaceUri);
            await CloseAsync(next, resource);
        });
        var recovered = await next.Launcher.RecoverAsync(ticket, next.Timeout.Token);
        Assert.NotNull(recovered);
        await recovered.CloseAsync(next.Timeout.Token);
        await server;
        Assert.True(ticket.Status.Closed);
    }

    [Fact]
    public async Task ReverseRequestsAreCountedBySafeCategoryAndNeverApprovedOrEchoed()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        foreach (var method in new[] { "resourceRead", "resourceWrite", "requestPermission", "requestAuthentication", "secret-bearing-native-method" })
        {
            await SendAsync(pair.Server, new { jsonrpc = "2.0", id = 900, method, @params = new { secret = "never-print-this" } });
            var refusal = await ReceiveAsync(pair.Server);
            Assert.Equal(-32601, refusal.GetProperty("error").GetProperty("code").GetInt32());
        }
        var counters = pair.Launcher.ReverseRequests;
        Assert.Equal(new AgentHostReverseRequestCounts(5, 1, 1, 1, 1, 1), counters);
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(counters), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(AgentHostCreationAttempt Ticket, JsonElement Request, string Resource)> UncertainAsync(Pair pair)
    {
        await InitializeClientAsync(pair);
        using var cancellation = new CancellationTokenSource();
        var creating = pair.Launcher.CreateAsync(pair.Workspace, cancellation.Token);
        var create = await ReceiveAsync(pair.Server);
        Assert.Equal("createSession", Method(create));
        var ticket = pair.Launcher.Attempt;
        Assert.NotNull(ticket); // The ticket already exists when the server first sees the write.
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        return (ticket, create, create.GetProperty("params").GetProperty("channel").GetString()!);
    }

    private static async Task CatalogueAsync(Pair pair, string resource, string mismatch = "valid", string? workspaceUri = null)
    {
        var list = await ReceiveAsync(pair.Server);
        Assert.Equal("listSessions", Method(list));
        var chat = mismatch == "catalogue-chat" ? "ahp-chat:/different-catalogue-chat" : "ahp-chat:/opaque-host-chat";
        var item = new
        {
            resource, provider = mismatch == "provider" ? "claude" : "copilotcli",
            workingDirectories = new[] { mismatch == "workspace" ? "file:///another-workspace" : workspaceUri ?? pair.WorkspaceUri },
            defaultChat = chat, chats = new[] { new { resource = chat } }
        };
        var catalogue = new Dictionary<string, object?> { ["items"] = mismatch == "duplicate" ? new[] { item, item } : [item] };
        if (mismatch == "invalid-cursor") catalogue["nextCursor"] = 42;
        await ReplyAsync(pair.Server, list, catalogue);
    }

    private static Task RefuseCreateAsync(Pair pair, JsonElement create) => SendAsync(pair.Server,
        new { jsonrpc = "2.0", id = create.GetProperty("id").GetInt64(), error = new { code = -32003, message = "synthetic refusal" } });

    [Fact]
    public async Task ShutdownCancelsADefaultTokenCreationWaitAndStillCleansUpItsLateAcknowledgement()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        var creating = pair.Launcher.CreateAsync(pair.Workspace);
        var request = await ReceiveAsync(pair.Server);
        var resource = request.GetProperty("params").GetProperty("channel").GetString()!;
        var disposing = pair.Launcher.DisposeAsync().AsTask();
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating.WaitAsync(TimeSpan.FromMilliseconds(300)));
            await ReplyAsync(pair.Server, request, null);
            await CloseAsync(pair, resource);
            await disposing.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            if (!disposing.IsCompleted) pair.Server.Abort();
            try { await creating; } catch (Exception) { }
            try { await disposing; } catch (Exception) { }
        }
    }

    [Fact]
    public async Task DisposalWaitsForTheInflightCreationAndClosesItsHandleExactlyOnce()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        var creating = pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
        var create = await ReceiveAsync(pair.Server);
        var resource = create.GetProperty("params").GetProperty("channel").GetString()!;
        var disposing = pair.Launcher.DisposeAsync().AsTask();
        var secondDisposal = pair.Launcher.DisposeAsync().AsTask();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        await ReplyAsync(pair.Server, create, null);
        await CloseAsync(pair, resource);
        await Task.WhenAll(disposing, secondDisposal);
        Assert.True(pair.Launcher.Attempt!.Status.Closed);
    }

    private static async Task InitializeClientAsync(Pair pair, Task? serverInitialization = null, Task? clientInitialization = null)
    {
        var responding = serverInitialization ?? InitializeAsync(pair);
        pair.ServerInitialization = responding;
        var initializing = clientInitialization ?? pair.Launcher.InitializeAsync(pair.Timeout.Token);
        pair.ClientInitialization = initializing;
        await Task.WhenAll(responding, initializing); // Observe both original tasks even if the fake reply fails first.
    }

    private static async Task InitializeAsync(Pair pair, string provider = "copilotcli", bool modern = true)
    {
        var request = await ReceiveAsync(pair.Server);
        Assert.Equal("initialize", Method(request));
        Assert.Equal("ahp-root://", Assert.Single(request.GetProperty("params").GetProperty("initialSubscriptions").EnumerateArray()).GetString());
        await ReplyAsync(pair.Server, request, new
        {
            protocolVersion = "1.1.0", _meta = new Dictionary<string, object> { ["vscode.ahpSessionUris"] = modern },
            snapshots = new[] { new { resource = "ahp-root://", state = new { agents = new[] { new { provider } } } } }
        });
    }

    private static async Task AdvertiseAsync(Pair pair, string resource, string mismatch, string? workspaceUri = null,
        Func<Task>? beforeChatResponse = null)
    {
        const string chat = "ahp-chat:/opaque-host-chat";
        var state = new Dictionary<string, object?>
        {
            ["provider"] = mismatch == "provider" ? "claude" : "copilotcli", ["lifecycle"] = "ready",
            ["workingDirectories"] = new[] { mismatch == "workspace" ? "file:///unrelated-workspace" : workspaceUri ?? pair.WorkspaceUri },
            ["defaultChat"] = mismatch == "wrong-default" ? "ahp-chat:/another" : chat,
            ["chats"] = mismatch == "peer-chat" ? new[] { new { resource = chat }, new { resource = "ahp-chat:/peer" } }
                : [new { resource = chat }]
        };
        if (mismatch is "catalogue-provider" or "catalogue-workspace")
        {
            var summary = new Dictionary<string, object?> { ["resource"] = chat };
            if (mismatch == "catalogue-provider") summary["provider"] = "claude";
            else summary["workingDirectories"] = new[] { "file:///unrelated-workspace" };
            state["chats"] = new[] { summary };
        }
        if (mismatch == "missing-workspace") state.Remove("workingDirectories");
        var request = await ReceiveAsync(pair.Server);
        Assert.Equal("subscribe", Method(request));
        Assert.Equal(resource, request.GetProperty("params").GetProperty("channel").GetString());
        Assert.Equal(1, request.GetProperty("params").GetProperty("view").GetProperty("turns").GetInt32());
        await ReplyAsync(pair.Server, request, new { snapshot = new { resource = mismatch == "wrong-resource" ? "ahp-session:/someone-else" : resource, state } });
        if (mismatch is "provider" or "workspace" or "missing-workspace" or "wrong-resource" or "wrong-default" or "peer-chat" or "catalogue-provider" or "catalogue-workspace") return;
        request = await ReceiveAsync(pair.Server);
        Assert.Equal("subscribe", Method(request));
        Assert.Equal(chat, request.GetProperty("params").GetProperty("channel").GetString());
        var chatState = new Dictionary<string, object?> { ["turns"] = mismatch == "turn" ? new[] { new { id = "synthetic-turn" } } : [] };
        if (mismatch == "chat-provider") chatState["provider"] = "claude";
        if (mismatch == "chat-workspace") chatState["workingDirectories"] = new[] { "file:///another-workspace" };
        if (mismatch == "active-turn") chatState["activeTurn"] = new { id = "synthetic-active-turn" };
        if (mismatch == "missing-turns") chatState.Remove("turns");
        if (mismatch == "history-cursor") chatState["turnsNextCursor"] = "synthetic-history-cursor";
        if (mismatch == "steering-message") chatState["steeringMessage"] = new { text = "synthetic pending message" };
        if (mismatch == "queued-message") chatState["queuedMessages"] = new[] { new { text = "synthetic queued message" } };
        if (mismatch == "invalid-queue") chatState["queuedMessages"] = "invalid";
        if (mismatch == "invalid-chat-provider") chatState["provider"] = 42;
        if (beforeChatResponse is not null) await beforeChatResponse();
        await ReplyAsync(pair.Server, request, new { snapshot = new { resource = chat, state = chatState } });
    }

    private static async Task CloseAsync(Pair pair, string resource)
    {
        var close = await ReceiveAsync(pair.Server);
        Assert.Equal("disposeSession", Method(close));
        Assert.Equal(resource, close.GetProperty("params").GetProperty("channel").GetString());
        await ReplyAsync(pair.Server, close, null);
    }

    private static string? Method(JsonElement request) => request.GetProperty("method").GetString();
    private static async Task<JsonElement> ReceiveAsync(WebSocket socket)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var bytes = new MemoryStream();
        var buffer = new byte[4096];
        ValueWebSocketReceiveResult result;
        do { result = await socket.ReceiveAsync(buffer.AsMemory(), deadline.Token); bytes.Write(buffer, 0, result.Count); }
        while (!result.EndOfMessage);
        using var document = JsonDocument.Parse(bytes.ToArray());
        return document.RootElement.Clone();
    }

    private static Task SendAsync(WebSocket socket, object message) => socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(message),
        WebSocketMessageType.Text, true, CancellationToken.None);
    private static Task ReplyAsync(WebSocket socket, JsonElement request, object? result) => SendAsync(socket,
        new { jsonrpc = "2.0", id = request.GetProperty("id").GetInt64(), result });

    private sealed class Pair(AgentHostTestSessionLauncher launcher, WebSocket server, string workspace) : IAsyncDisposable
    {
        public AgentHostTestSessionLauncher Launcher { get; } = launcher;
        public WebSocket Server { get; } = server;
        public string Workspace { get; } = workspace;
        public string WorkspaceUri => new Uri(Workspace + Path.DirectorySeparatorChar).AbsoluteUri.TrimEnd('/');
        public CancellationTokenSource Timeout { get; } = new(TimeSpan.FromSeconds(10));
        public Task? ClientInitialization { get; set; }
        public Task? ServerInitialization { get; set; }
        public Exception? ExpectedDisposalFailure { get; set; }
        public static async Task<Pair> CreateAsync(AgentHostTestSessionLimits? limits = null, AgentHostEndpoint? endpoint = null)
        {
            var id = Guid.NewGuid().ToString("N");
            var workspace = Path.Combine(Path.GetTempPath(), "constellate-owned-ahp-tests-" + id);
            Directory.CreateDirectory(Path.Combine(workspace, ".git"));
            var pipeName = "co" + id[..8];
            var serverPipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            var clientPipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await Task.WhenAll(serverPipe.WaitForConnectionAsync(), clientPipe.ConnectAsync());
            endpoint ??= new AgentHostEndpoint("editor", 123, "test-instance", "1.1.0", @"\\.\pipe\synthetic", "synthetic-secret");
            limits ??= new() { CreationTimeout = TimeSpan.FromSeconds(2), OperationTimeout = TimeSpan.FromSeconds(2), ShutdownTimeout = TimeSpan.FromMilliseconds(500) };
            return new(new AgentHostTestSessionLauncher(WebSocket.CreateFromStream(clientPipe, false, null, System.Threading.Timeout.InfiniteTimeSpan), endpoint, limits: limits),
                WebSocket.CreateFromStream(serverPipe, true, null, System.Threading.Timeout.InfiniteTimeSpan), workspace);
        }
        public async ValueTask DisposeAsync()
        {
            try { await Launcher.DisposeAsync(); }
            catch (Exception error) when (ReferenceEquals(error, ExpectedDisposalFailure)) { } // Already asserted from this exact retained cleanup task.
            finally
            {
                Server.Dispose(); Timeout.Dispose();
                var temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var target = Path.GetFullPath(Workspace);
                if (target.StartsWith(temporaryRoot + "constellate-owned-ahp-tests-", StringComparison.OrdinalIgnoreCase))
                    Directory.Delete(target, recursive: true);
            }
        }
    }
}
