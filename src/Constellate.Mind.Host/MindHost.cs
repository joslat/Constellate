using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;

namespace Constellate.Mind.Host;

/// <summary>An app-owned loopback host lifetime, using an injected workspace-bound ledger.</summary>
public sealed class MindHost : IAsyncDisposable
{
    private readonly WebApplication _application;
    private readonly object closeSync = new();
    private Task? close;
    public Uri Address { get; }
    public ComposerService Composer { get; }
    public EnteredResetBalanceService ResetBalances { get; }
    public RuleRetentionService RuleRetention { get; }
    /// <summary>The personal overlay (W5): owned application actions with no route and no tool.</summary>
    public PersonalOverlayService PersonalOverlay { get; }
    /// <summary>The owner's standing permission for the Overseer (7 December): owned application actions with no route and no tool.</summary>
    public OverseerPermissionService OverseerPermission { get; }
    public WorkspaceTaskService WorkspaceTasks { get; }
    public HandoffService? Handoffs { get; }
    public HostInteractionMemory? Memory { get; }
    private readonly EvidenceReadObservations evidenceReads;
    private readonly ClaudeSubagentObservations subagents;
    private readonly WorktreeObservations worktrees;
    private readonly MindDispatcher taskReceipts;
    private readonly ConcurrentDictionary<string, SourceRegistration> registrations;
    private readonly string workspace;
    /// <summary>Bounded historical MCP response construction facts; no client-receipt or durable-replay claim.</summary>
    public EvidenceReadSnapshot EvidenceReads => evidenceReads.Snapshot();

    private MindHost(WebApplication application, Uri address, ComposerService composer, EnteredResetBalanceService resetBalances,
        RuleRetentionService ruleRetention, WorkspaceTaskService workspaceTasks, EvidenceReadObservations evidenceReads, ClaudeSubagentObservations subagents,
        WorktreeObservations worktrees, HandoffService? handoffs, HostInteractionMemory? memory,
        MindDispatcher taskReceipts, ConcurrentDictionary<string, SourceRegistration> registrations, string workspace,
        PersonalOverlayService personalOverlay, OverseerPermissionService overseerPermission)
    {
        this.workspace = workspace;
        _application = application; Address = address; Composer = composer; ResetBalances = resetBalances; RuleRetention = ruleRetention;
        WorkspaceTasks = workspaceTasks;
        PersonalOverlay = personalOverlay;
        OverseerPermission = overseerPermission;
        this.taskReceipts = taskReceipts;
        this.registrations = registrations;
        this.evidenceReads = evidenceReads; this.subagents = subagents; this.worktrees = worktrees; Handoffs = handoffs; Memory = memory;
    }

    public static async Task<MindHost> StartAsync(IMindStore store, MindHostOptions options, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        options.Validate();
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var sources = options.Sources.ToArray();
        var home = options.WorktreeHome is null ? null : await WorktreeObservationBinding.DiscoverHomeAsync(options.WorktreeHome, ct).ConfigureAwait(false);
        foreach (var source in sources.Where(source => source.WorktreeObserver is not null))
            await source.WorktreeObserver!.ValidateAsync(home!, ct).ConfigureAwait(false);
        var worktrees = new WorktreeObservations(store, options.Workspace, sources, home);
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });
        builder.Logging.ClearProviders(); // Captured text, bearer secrets and provider exceptions never enter request logs.
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(IPAddress.Loopback, options.Port);
            server.Limits.MaxRequestBodySize = ContractLimits.MaxIngressBytes;
        });
        var handoffs = options.Handoff is null ? null : new HandoffService(store, options.Workspace, options.Handoff, sources);
        var dispatcher = new MindDispatcher(store, options.Workspace, handoffs);
        var subagents = new ClaudeSubagentObservations(store, dispatcher, options.Workspace, sources);
        var evidenceReads = new EvidenceReadObservations();
        var helpers = new HelperAdapter(store, dispatcher, options.Workspace);
        var registry = new ConcurrentDictionary<string, SourceRegistration>(
            sources.Select(source => KeyValuePair.Create(source.Owner, source)), StringComparer.Ordinal);
        SourceRegistration Caller(ClaimsPrincipal? principal, bool allowScopedTools = false)
        {
            var registration = principal?.Identity?.IsAuthenticated == true &&
                principal.FindFirstValue(ClaimTypes.NameIdentifier) is { } owner && registry.TryGetValue(owner, out var found)
                    ? found : throw new MindStoreException(MindStoreError.Unauthorized, "Authentication is required.");
            if (!allowScopedTools && handoffs?.IsRecipient(registration) == true)
                throw new MindStoreException(MindStoreError.Forbidden, "This recipient can use only its hand-over read tools.");
            if (!allowScopedTools && registration.OwnedTask is not null)
                throw new MindStoreException(MindStoreError.Forbidden, "This session can use only its scoped read tools.");
            return registration;
        }

        builder.Services.AddMcpServer()
            .WithHttpTransport(transport => transport.SessionMode = HttpServerSessionMode.Stateless)
            .WithListToolsHandler((request, cancellation) =>
            {
                var caller = Caller(request.User, allowScopedTools: true);
                if (!caller.CanUseTools) throw new MindStoreException(MindStoreError.Forbidden, "Agent tools are unavailable.");
                return ValueTask.FromResult(new ListToolsResult { Tools = caller.RuleReadOnly ? AgentTools.RuleReadDefinitions
                    : caller.OwnedTask is not null ? caller.CanPropose ? AgentTools.Definitions : AgentTools.WorkspaceTaskDefinitions
                    : handoffs?.IsRecipient(caller) == true ? AgentTools.HandoffDefinitions : AgentTools.Definitions });
            })
            .WithCallToolHandler(async (request, cancellation) =>
            {
                try
                {
                    var caller = Caller(request.User, allowScopedTools: true);
                    var parameters = request.Params ?? throw new MindStoreException(MindStoreError.InvalidInput, "Tool arguments are required.");
                    var arguments = JsonSerializer.SerializeToElement(parameters.Arguments ?? new Dictionary<string, JsonElement>());
                    var result = await dispatcher.CallAsync(caller, parameters.Name, arguments, cancellation);
                    var response = McpResult(result);
                    if (parameters.Name == "read_evidence")
                        evidenceReads.Record(options.Workspace, caller, WireInput.Text(arguments, "check"), result, cancellation);
                    return response;
                }
                catch (MindStoreException error) { return McpResult(new { error = error.Code }, true); }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
                catch (Exception) { return McpResult(new { error = "store_unavailable" }, true); }
            });

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            try
            {
                if (!(IPAddress.TryParse(context.Request.Host.Host, out var hostAddress) && IPAddress.IsLoopback(hostAddress)) &&
                    !string.Equals(context.Request.Host.Host, "localhost", StringComparison.OrdinalIgnoreCase))
                    throw new MindStoreException(MindStoreError.Forbidden, "A loopback host is required.");
                if (context.Request.Headers.Origin.Count > 0 &&
                    (!Uri.TryCreate(context.Request.Headers.Origin.ToString(), UriKind.Absolute, out var origin) || !origin.IsLoopback))
                    throw new MindStoreException(MindStoreError.Forbidden, "Origin is unavailable.");
                var authorization = context.Request.Headers.Authorization.ToString();
                if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    throw new MindStoreException(MindStoreError.Unauthorized, "Authentication is required.");
                var hash = SHA256.HashData(Encoding.UTF8.GetBytes(authorization[7..]));
                var source = registry.Values.FirstOrDefault(s => CryptographicOperations.FixedTimeEquals(s.TokenHash, hash))
                    ?? throw new MindStoreException(MindStoreError.Unauthorized, "Authentication is required.");
                if (context.Request.Path.StartsWithSegments("/mcp") && !source.CanUseTools)
                    throw new MindStoreException(MindStoreError.Forbidden, "Agent tools are unavailable.");
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, source.Owner)], "registered-bearer"));
                await next(context);
            }
            catch (MindStoreException error) { await ErrorAsync(context, error.Error); }
            catch (BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
            { await ErrorAsync(context, MindStoreError.PayloadTooLarge); }
            catch (JsonException) { await ErrorAsync(context, MindStoreError.InvalidInput); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { context.Abort(); }
            catch (Exception) { await ErrorAsync(context, MindStoreError.StoreUnavailable); }
        });

        app.MapPost("/tools/{name}", async (string name, HttpContext context) =>
        {
            var caller = Caller(context.User, allowScopedTools: true);
            var arguments = WireInput.Parse(await BodyAsync(context));
            return Results.Json(await dispatcher.CallAsync(caller, name, arguments, context.RequestAborted), SceneEventJson.Options);
        });
        app.MapPost("/events", async (HttpContext context) =>
        {
            var caller = Caller(context.User);
            var observed = SceneEventJson.Deserialize(await BodyAsync(context));
            return Results.Json(await dispatcher.RecordAsync(caller, observed, context.RequestAborted), SceneEventJson.Options);
        });
        app.MapPost("/hooks/claude/subagents", async (HttpContext context) =>
        {
            var caller = Caller(context.User);
            return Results.Json(await subagents.ObserveAsync(caller, WireInput.Parse(await BodyAsync(context)), context.RequestAborted), SceneEventJson.Options);
        });
        app.MapPost("/hooks/claude/stop", async Task<IResult> (HttpContext context) =>
            Results.Json(await worktrees.StopAsync(Caller(context.User), WireInput.Parse(await BodyAsync(context)), context.RequestAborted)));
        app.MapPost("/checks", async (HttpContext context) =>
        {
            var caller = Caller(context.User);
            var payload = WireInput.Parse(await BodyAsync(context));
            return Results.Json(await dispatcher.CheckAsync(caller, payload, context.RequestAborted), SceneEventJson.Options);
        });
        app.MapPost("/projects/{project}/profile", async (string project, HttpContext context) =>
        {
            Caller(context.User);
            return Results.Json(await helpers.ProfileAsync(project, WireInput.Parse(await BodyAsync(context)), context.RequestAborted));
        });
        app.MapPost("/projects/{project}/recall", async (string project, HttpContext context) =>
            Results.Json(await helpers.RecallAsync(Caller(context.User), project, WireInput.Parse(await BodyAsync(context)), context.RequestAborted)));
        app.MapPost("/projects/{project}/remember", async (string project, HttpContext context) =>
            Results.Json(await helpers.RememberAsync(Caller(context.User), project, WireInput.Parse(await BodyAsync(context)), context.RequestAborted), statusCode: 202));
        app.MapMcp("/mcp");
        HostInteractionMemory? memory = null;
        try
        {
            await app.StartAsync(ct);
            var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
            memory = options.Memory is null ? null : new HostInteractionMemory(store, options.Workspace, options.Memory);
            ct.ThrowIfCancellationRequested();
            var address = new Uri(addresses.Addresses.Single());
            // The port and the counts only: a source's token never enters the log.
            RunLog.Info("host", "started", "The mind host is listening on this machine.", ("port", address.Port), ("sources", sources.Length),
                ("handover", handoffs is not null), ("memory", memory is not null), ("ms", RunLog.Since(started)));
            return new MindHost(app, address, new ComposerService(store, options.Workspace, options.ComposerHarness),
                new EnteredResetBalanceService(store, options.Workspace), new RuleRetentionService(store, options.Workspace), new WorkspaceTaskService(store, options.Workspace),
                evidenceReads, subagents, worktrees, handoffs, memory, dispatcher, registry, options.Workspace,
                new PersonalOverlayService(store, options.Workspace), new OverseerPermissionService(store, options.Workspace));
        }
        catch (Exception error)
        {
            if (error is OperationCanceledException && ct.IsCancellationRequested)
                RunLog.Info("host", "start-cancelled", "The mind host's start was cancelled.", ("ms", RunLog.Since(started)));
            else RunLog.Error("host", "start-failed", "The mind host did not start.", error, ("ms", RunLog.Since(started)));
            try { if (handoffs is not null) await handoffs.DisposeAsync(); }
            finally
            {
                try { await app.DisposeAsync(); }
                finally { if (memory is not null) await memory.CloseAsync(); }
            }
            throw;
        }
    }

    /// <summary>Trusted application observation of positive original-root closure. Never a hook/model route or active-count heuristic.</summary>
    public Task<RecordedEvent?> ObserveSubagentRootClosedAsync(SourceRegistration observer, DateTimeOffset observedAt, CancellationToken ct = default) =>
        subagents.RootClosedAsync(observer, observedAt, ct);

    /// <summary>Trusted in-process Git observation only. It neither opens another store nor issues a delivery.</summary>
    public Task<RecordedEvent> ObserveWorktreeAsync(SourceRegistration observer, CancellationToken ct = default) => worktrees.ObserveAsync(observer, ct);

    /// <summary>Mint the process's rule-reader credentials only after the host confirms the original task receipt.</summary>
    public async Task<WorkspaceTaskSession> OpenTaskSessionAsync(WorkspaceTaskAttempt attempt, CancellationToken ct = default, bool ruleReadOnly = false)
    {
        RecordedEvent receipt;
        try { receipt = await WorkspaceTasks.SaveAsync(attempt, ct).ConfigureAwait(false); }
        catch (MindStoreException error) when (error.Error == MindStoreError.StoreUnavailable && !ct.IsCancellationRequested)
        {
            receipt = await WorkspaceTasks.SaveAsync(attempt, ct).ConfigureAwait(false);
        }
        ct.ThrowIfCancellationRequested();
        // The owner name follows the session: a task's first session has the task's identity; a continuing one, its own.
        var identity = attempt.SessionId["session:".Length..];
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        RunLog.Redact(secret);
        var source = new SourceRegistration(secret, "workspace-task:" + identity, attempt.SessionId,
            HarnessId.ClaudeCode, canUseTools: true) { OwnedTask = attempt.TaskId, RuleReadOnly = ruleReadOnly, CanPropose = !ruleReadOnly };
        if (!registrations.TryAdd(source.Owner, source))
            throw new MindStoreException(MindStoreError.Conflict, "The task session is already open.");
        return new WorkspaceTaskSession(receipt.Event.Workspace, source, secret, taskReceipts,
            () => registrations.TryRemove(KeyValuePair.Create(source.Owner, source)));
    }

    /// <summary>
    /// Trusted in-process continuation of an owned task session that the ledger already holds: a fresh rule-reader credential
    /// under the session's original owner name. It records nothing, creates no session and saves no task. The store still
    /// decides, event by event, whether that session exists, is open and can take another command.
    /// </summary>
    public WorkspaceTaskSession ReopenTaskSession(string taskId, string sessionId, bool ruleReadOnly = false)
    {
        const string prefix = "task:", sessionPrefix = "session:";
        if (taskId is null || !taskId.StartsWith(prefix, StringComparison.Ordinal) || !Guid.TryParseExact(taskId[prefix.Length..], "N", out _) ||
            sessionId is null || !sessionId.StartsWith(sessionPrefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(sessionId[sessionPrefix.Length..], "N", out _))
            throw new MindStoreException(MindStoreError.InvalidInput, "An owned task and session identity are required.");
        var identity = sessionId[sessionPrefix.Length..];
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        RunLog.Redact(secret);
        var source = new SourceRegistration(secret, "workspace-task:" + identity, sessionId,
            HarnessId.ClaudeCode, canUseTools: true) { OwnedTask = taskId, RuleReadOnly = ruleReadOnly, CanPropose = !ruleReadOnly };
        if (!registrations.TryAdd(source.Owner, source))
            throw new MindStoreException(MindStoreError.Conflict, "The task session is already open.");
        return new WorkspaceTaskSession(workspace, source, secret, taskReceipts,
            () => registrations.TryRemove(KeyValuePair.Create(source.Owner, source)));
    }

    private static CallToolResult McpResult(object value, bool error = false)
    {
        var json = JsonSerializer.SerializeToElement(value, SceneEventJson.Options);
        return new CallToolResult { IsError = error, Content = [new TextContentBlock { Text = json.GetRawText() }], StructuredContent = json.ValueKind == JsonValueKind.Object ? json : null };
    }

    internal static async Task<string> BodyAsync(HttpContext context)
    {
        if (!context.Request.HasJsonContentType()) throw new MindStoreException(MindStoreError.InvalidInput, "JSON input is required.");
        using var body = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await context.Request.Body.ReadAsync(buffer, context.RequestAborted)) > 0)
        {
            if (body.Length + count > ContractLimits.MaxIngressBytes)
                throw new MindStoreException(MindStoreError.PayloadTooLarge, "Request exceeds its bound.");
            body.Write(buffer, 0, count);
        }
        try { return new UTF8Encoding(false, true).GetString(body.ToArray()); }
        catch (DecoderFallbackException) { throw new MindStoreException(MindStoreError.InvalidInput, "JSON input must be UTF-8."); }
    }

    private static async Task ErrorAsync(HttpContext context, MindStoreError error)
    {
        if (context.Response.HasStarted) { context.Abort(); return; }
        context.Response.StatusCode = error switch
        {
            MindStoreError.InvalidInput => 400, MindStoreError.Unauthorized => 401, MindStoreError.Forbidden => 403,
            MindStoreError.NotFound => 404, MindStoreError.Conflict => 409, MindStoreError.PayloadTooLarge => 413,
            MindStoreError.DataIntegrityError => 500, _ => 503
        };
        await context.Response.WriteAsJsonAsync(new { error = new MindStoreException(error, "Request failed.").Code }, context.RequestAborted);
    }

    public ValueTask DisposeAsync()
    {
        lock (closeSync)
        {
            if (close is null)
            {
                var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                close = Task.Run(async () =>
                {
                    await published.Task.ConfigureAwait(false);
                    RunLog.Info("host", "stopping", "The mind host is stopping.", ("port", Address.Port));
                    var memoryClose = Memory?.CloseAsync();
                    try { if (Handoffs is not null) await Handoffs.DisposeAsync(); }
                    finally
                    {
                        try
                        {
                            try { await _application.StopAsync(); }
                            finally { await _application.DisposeAsync(); }
                        }
                        finally { if (memoryClose is not null) await memoryClose.ConfigureAwait(false); }
                    }
                });
                published.SetResult();
            }
            return new(close);
        }
    }
}
