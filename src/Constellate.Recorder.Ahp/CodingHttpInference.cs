using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using System.Net;

#pragma warning disable GHCP001 // Pinned public request routing and managed-permission policy.

namespace Constellate.Recorder.Ahp;

internal sealed record CodingHttpFacts(string RequestId, string? SessionId, string? AgentId,
    string? AgentInvocationId, string? ParentAgentId, string? InteractionType, CopilotRequestTransport Transport = CopilotRequestTransport.Http)
{
    public override string ToString() => "Private coding HTTP routing facts";
}

internal sealed class CodingHttpLease(string session, Func<bool> allowed, Action? denied = null, IReadOnlyList<string>? preparedMcpModelNames = null)
{
    private readonly object state = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly HashSet<Ownership> owners = [];
    private readonly Dictionary<string, (string Server, string Tool)> permissions = new(StringComparer.Ordinal);
    private readonly HashSet<string> permissionPending = new(StringComparer.Ordinal);
    private readonly List<CodingHttpFacts> routing = [];
    private TaskCompletionSource changed = PulseSource();
    private string? actor;
    private bool revoked;
    private int httpRequests, httpDenied, mcpDenied, mcpRequests, mcpAllowed;
    private CodingHttpFacts? last;
    private CodingMcpPermissionFacts? lastMcp;
    private int responses, nativeCancellations;
    private int? lastStatusCode;
    private CodingRoutingValueState lastStatusValue;
    private CodingHttpFaultStage firstFaultStage;
    private CodingHttpFaultCategory firstFaultCategory;
    private readonly string[]? preparedNames = CopyPreparedNames(preparedMcpModelNames);
    internal CodingInferenceFacts Facts
    { get { lock (state) return new(httpRequests, httpDenied, mcpDenied, last is null ? null : last.SessionId == session,
        last is null ? null : Valid(last.AgentId), last is null ? null : Valid(last.AgentInvocationId), last is null ? null : Valid(last.ParentAgentId))
        { AgentIdValue = ValueState(last?.AgentId), ParentAgentIdValue = ValueState(last?.ParentAgentId),
            McpRequests = mcpRequests, McpAllowed = mcpAllowed, LastMcpPermission = lastMcp,
            Http = new(responses, lastStatusCode, lastStatusValue, firstFaultStage, firstFaultCategory, nativeCancellations) }; } }
    internal int Outstanding { get { lock (state) return owners.Count; } }
    internal int PermissionOutstanding { get { lock (state) return permissionPending.Count; } }
    internal bool Active { get { lock (state) return !revoked; } }
    internal async Task<HttpResponseMessage> ForwardAsync(CodingHttpFacts facts, CancellationToken native,
        Func<CancellationToken, Task<HttpResponseMessage>> forward)
    {
        native.ThrowIfCancellationRequested();
        var permitted = allowed(); Ownership? owner = null;
        lock (state)
        {
            httpRequests++; last = facts;
            // Only the owned fixed-six/no-child coding route mints this lease. Null actor is scoped but unattributed.
            if (permitted && !revoked && facts.Transport == CopilotRequestTransport.Http && facts.SessionId == session && Valid(facts.RequestId) && Optional(facts.AgentId) &&
                facts.ParentAgentId is null && Optional(facts.AgentInvocationId) && Optional(facts.InteractionType) &&
                // Exact child identities documented by the pinned LlmInferenceHttpRequestStartRequest contract.
                facts.InteractionType is not ("conversation-subagent" or "conversation-sampling") &&
                (facts.AgentId is null || actor is null || actor == facts.AgentId) && routing.Count < 4096)
            { actor ??= facts.AgentId; routing.Add(facts); owner = new(this, native, lifetime.Token); owners.Add(owner); }
            else httpDenied++;
        }
        if (owner is null) { Deny(); throw new IOException("Inference routing was not authorized for the active owned context."); }
        HttpResponseMessage? response = null;
        try
        {
            // Register may invoke synchronously; admission retains the owner, but no lease monitor is held here.
            owner.ObserveCancellation();
            owner.Token.ThrowIfCancellationRequested();
            response = await forward(owner.Token);
            RecordResponse((int)response.StatusCode);
            if (!allowed()) { Deny(); throw new IOException("Inference authority was revoked."); }
            owner.Token.ThrowIfCancellationRequested();
            response.Content = new OwnedContent(response.Content, owner);
            owner.Attach(response); owner.Token.ThrowIfCancellationRequested();
            return response;
        }
        catch (Exception error)
        {
            RecordFault(CodingHttpFaultStage.Forward, CodingFailureDiagnostics.Fault(error));
            Deny();
            try { response?.Dispose(); }
            catch (Exception cleanupError) when (cleanupError is not OutOfMemoryException) { Deny(); }
            finally { owner.End(); }
            throw;
        }
    }
    internal bool PermitMcp(PermissionRequest request, PermissionInvocation invocation)
    {
        var permitted = allowed(); var result = false;
        lock (state)
        {
            mcpRequests++;
            var typed = request as PermissionRequestMcp;
            int? rawMatches = typed is null ? null : MindBridgeProtocol.Tools.Count(name => string.Equals(name, typed.ToolName, StringComparison.Ordinal));
            int? preparedMatches = typed is null ? null : preparedNames?.Count(name => string.Equals(name, typed.ToolName, StringComparison.Ordinal));
            var toolAllowed = rawMatches == 1 || preparedMatches == 1;
            if (permitted && !revoked && request.ManagedApprovalRequired != true && request is PermissionRequestMcp mcp &&
                invocation.SessionId == session && string.IsNullOrEmpty(invocation.ProgramToolCallId) &&
                mcp.ServerName == MindBridgeProtocol.ServerName && toolAllowed && Valid(mcp.ToolCallId))
            {
                var identity = (mcp.ServerName, mcp.ToolName);
                if (permissions.TryGetValue(mcp.ToolCallId!, out var prior) ? prior == identity && permissionPending.Contains(mcp.ToolCallId!) : permissions.Count < 4096)
                { permissions[mcp.ToolCallId!] = identity; permissionPending.Add(mcp.ToolCallId!); result = true; }
            }
            var active = permitted && !revoked;
            var sessionMatches = invocation.SessionId == session;
            var programAllowed = string.IsNullOrEmpty(invocation.ProgramToolCallId);
            var serverMatches = typed is null ? (bool?)null : typed.ServerName == MindBridgeProtocol.ServerName;
            var reason = result ? CodingMcpDenialReason.None
                : !active ? CodingMcpDenialReason.Inactive
                : request.ManagedApprovalRequired == true ? CodingMcpDenialReason.ManagedApproval
                : typed is null ? CodingMcpDenialReason.WrongKind
                : !sessionMatches ? CodingMcpDenialReason.SessionMismatch
                : !programAllowed ? CodingMcpDenialReason.ProgramOwnership
                : serverMatches != true ? CodingMcpDenialReason.ServerMismatch
                : !toolAllowed ? CodingMcpDenialReason.ToolMismatch
                : !Valid(typed.ToolCallId) ? CodingMcpDenialReason.InvalidToolCallId
                : permissions.TryGetValue(typed.ToolCallId!, out var priorPermission)
                    ? priorPermission == (typed.ServerName, typed.ToolName) ? CodingMcpDenialReason.CallAlreadyCompleted : CodingMcpDenialReason.CallIdentityConflict
                    : CodingMcpDenialReason.Capacity;
            if (result) mcpAllowed++; else mcpDenied++;
            lastMcp = new(reason, active, typed is not null, sessionMatches, programAllowed, request.ManagedApprovalRequired,
                serverMatches, rawMatches, preparedMatches, ValueState(typed?.ToolCallId));
        }
        if (!result) Deny(); return result;
    }
    internal void Observe(CodingNativeObservation value)
    {
        if (value.Kind != "tool.execution_complete" || !string.IsNullOrEmpty(value.AgentId) || !string.IsNullOrEmpty(value.ParentToolCallId) || value.ToolCallId is null) return;
        lock (state) { permissionPending.Remove(value.ToolCallId); Pulse(); }
    }
    internal async Task DrainAsync(CancellationToken ct)
    {
        while (true)
        {
            Task wait; lock (state) { if (owners.Count == 0 && permissionPending.Count == 0) return; wait = changed.Task; }
            await wait.WaitAsync(ct); ct.ThrowIfCancellationRequested();
        }
    }
    internal void Revoke() => Revoke(false);
    private void Revoke(bool failure)
    {
        Ownership[] current; lock (state) { if (revoked) return; revoked = true; current = owners.ToArray(); }
        if (failure) denied?.Invoke();
        try { lifetime.Cancel(); } catch (AggregateException) { denied?.Invoke(); }
        foreach (var owner in current) try { owner.CancelBody(); } catch (Exception error) when (error is not OutOfMemoryException) { denied?.Invoke(); }
    }
    private void Deny() => Revoke(true);
    private void RecordResponse(int status)
    {
        var numeric = CodingFailureDiagnostics.HttpStatus(status);
        lock (state) { responses++; lastStatusCode = numeric.Code; lastStatusValue = numeric.State; }
    }
    private void RecordFault(CodingHttpFaultStage stage, CodingHttpFaultCategory category, bool nativeCancellation = false)
    {
        lock (state)
        {
            // Revocation already owns expected cancellation/cleanup; diagnostics never reopen or change that decision.
            if (revoked) return;
            if (nativeCancellation) nativeCancellations++;
            if (firstFaultStage == CodingHttpFaultStage.NotReported) { firstFaultStage = stage; firstFaultCategory = category; }
        }
    }
    private void CleanupFailed() => denied?.Invoke();
    private static bool Valid(string? value) => value is { Length: > 0 and <= 256 } && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
    private static bool Optional(string? value) => value is null || Valid(value);
    private static CodingRoutingValueState ValueState(string? value) => value is null ? CodingRoutingValueState.NotReported
        : Valid(value) ? CodingRoutingValueState.Valid : CodingRoutingValueState.Invalid;
    private static string[]? CopyPreparedNames(IReadOnlyList<string>? names)
    {
        if (names is null) return null;
        if (names.Count != MindBridgeProtocol.Tools.Length || names.Distinct(StringComparer.Ordinal).Count() != MindBridgeProtocol.Tools.Length)
            throw new ArgumentException("Exactly four distinct validated MCP model names are required.");
        return [.. names];
    }
    private void End(Ownership owner) { lock (state) { owners.Remove(owner); Pulse(); } }
    private void Pulse() { var previous = changed; changed = PulseSource(); previous.TrySetResult(); }
    private static TaskCompletionSource PulseSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static async Task CopyBodyAsync(Stream input, Stream destination, Ownership owner, Ownership.ReadOperation operation, int bufferSize)
    {
        var buffer = new byte[bufferSize];
        while (true)
        {
            operation.Check(); var count = await input.ReadAsync(buffer, operation.Token); operation.Check();
            if (count == 0) { owner.End(); return; }
            await destination.WriteAsync(buffer.AsMemory(0, count), operation.Token); operation.Check();
        }
    }
    private sealed class Ownership
    {
        private readonly CodingHttpLease lease;
        private readonly CancellationTokenSource linked;
        private CancellationTokenRegistration cancelled;
        private readonly CancellationToken token;
        private readonly CancellationToken nativeToken;
        private readonly object sync = new();
        private HttpResponseMessage? response;
        private int reading;
        private bool closing, ended;
        internal CancellationToken Token => token;
        internal Ownership(CodingHttpLease lease, CancellationToken native, CancellationToken lifetime)
        { this.lease = lease; nativeToken = native; linked = CancellationTokenSource.CreateLinkedTokenSource(native, lifetime); token = linked.Token; }
        internal void ObserveCancellation() => cancelled = token.Register(Cancelled);
        internal void Attach(HttpResponseMessage value) { Volatile.Write(ref response, value); if (linked.IsCancellationRequested) CancelBody(); }
        private void Cancelled()
        {
            lease.RecordFault(Volatile.Read(ref response) is null ? CodingHttpFaultStage.Forward : CodingHttpFaultStage.Body,
                CodingHttpFaultCategory.Cancellation, nativeToken.IsCancellationRequested);
            Fail(); try { CancelBody(); } catch (Exception error) when (error is not OutOfMemoryException) { lease.CleanupFailed(); }
        }
        internal void Fail(Exception? error = null)
        { if (error is not null) lease.RecordFault(CodingHttpFaultStage.Body, CodingFailureDiagnostics.Fault(error)); lease.Deny(); }
        internal void CancelBody() => Volatile.Read(ref response)?.Dispose();
        internal ReadOperation Begin(CancellationToken caller = default)
        {
            token.ThrowIfCancellationRequested(); caller.ThrowIfCancellationRequested();
            lock (sync) { ObjectDisposedException.ThrowIf(closing, this); reading++; }
            try { return new(this, caller); } catch { Leave(); throw; }
        }
        private void Check()
        { token.ThrowIfCancellationRequested(); lock (sync) ObjectDisposedException.ThrowIf(closing, this); }
        internal void End()
        {
            lock (sync) { closing = true; if (ended || reading != 0) return; ended = true; }
            Release();
        }
        private void Leave()
        {
            lock (sync) { reading--; if (!closing || ended || reading != 0) return; ended = true; }
            Release();
        }
        private void Release()
        {
            lease.End(this); cancelled.Dispose(); linked.Dispose();
        }
        internal sealed class ReadOperation : IDisposable
        {
            private readonly Ownership owner;
            private readonly CancellationTokenSource linked;
            internal CancellationToken Token => linked.Token;
            internal ReadOperation(Ownership owner, CancellationToken caller)
            { this.owner = owner; linked = CancellationTokenSource.CreateLinkedTokenSource(owner.Token, caller); }
            internal void Check() { Token.ThrowIfCancellationRequested(); owner.Check(); }
            public void Dispose() { linked.Dispose(); owner.Leave(); }
        }
    }
    private sealed class OwnedContent : HttpContent
    {
        private readonly HttpContent inner;
        private readonly Ownership owner;
        internal OwnedContent(HttpContent inner, Ownership owner)
        { this.inner = inner; this.owner = owner; foreach (var header in inner.Headers) Headers.TryAddWithoutValidation(header.Key, header.Value); }
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => CopyAsync(stream, default);
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken ct) => CopyAsync(stream, ct);
        private async Task CopyAsync(Stream destination, CancellationToken ct)
        {
            try
            {
                using var operation = owner.Begin(ct);
                var input = await inner.ReadAsStreamAsync(operation.Token); operation.Check();
                await CopyBodyAsync(input, destination, owner, operation, 81920);
            }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        protected override Task<Stream> CreateContentReadStreamAsync() => OpenAsync(default);
        protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken ct) => OpenAsync(ct);
        private async Task<Stream> OpenAsync(CancellationToken ct)
        {
            try
            {
                using var operation = owner.Begin(ct);
                var stream = await inner.ReadAsStreamAsync(operation.Token); operation.Check(); return new OwnedStream(stream, owner);
            }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        protected override void Dispose(bool disposing)
        { try { if (disposing) inner.Dispose(); } catch (Exception error) { owner.Fail(error); throw; } finally { owner.End(); base.Dispose(disposing); } }
    }
    private sealed class OwnedStream(Stream inner, Ownership owner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count)
        {
            try
            {
                using var operation = owner.Begin(); operation.Check(); var size = inner.Read(buffer, offset, count); operation.Check();
                if (count > 0 && size == 0) owner.End(); return size;
            }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            try
            {
                using var operation = owner.Begin(ct); operation.Check(); var size = await inner.ReadAsync(buffer, operation.Token); operation.Check();
                if (buffer.Length > 0 && size == 0) owner.End(); return size;
            }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
        public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(destination); ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize);
            try { using var operation = owner.Begin(ct); await CopyBodyAsync(inner, destination, owner, operation, bufferSize); }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        public override void CopyTo(Stream destination, int bufferSize)
        {
            ArgumentNullException.ThrowIfNull(destination); ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize);
            try
            {
                using var operation = owner.Begin(); var buffer = new byte[bufferSize];
                while (true)
                {
                    operation.Check(); var count = inner.Read(buffer, 0, buffer.Length); operation.Check();
                    if (count == 0) { owner.End(); return; }
                    destination.Write(buffer, 0, count); operation.Check();
                }
            }
            catch (Exception error) { owner.Fail(error); owner.End(); throw; }
        }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing)
        { try { if (disposing) inner.Dispose(); } catch (Exception error) { owner.Fail(error); throw; } finally { owner.End(); base.Dispose(disposing); } }
    }
}

internal sealed class CodingHttpInferenceGate : CopilotRequestHandler
{
    private CodingHttpLease? active;
    private int unscopedPermissionDenials;
    internal int UnscopedPermissionDenials => Volatile.Read(ref unscopedPermissionDenials);
    internal void Set(CodingHttpLease? value) => Volatile.Write(ref active, value);
    internal bool Permit(PermissionRequest request, PermissionInvocation invocation)
    {
        var lease = Volatile.Read(ref active);
        if (lease is not null) return lease.PermitMcp(request, invocation);
        Interlocked.Increment(ref unscopedPermissionDenials); return false;
    }
    protected override Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, CopilotRequestContext context)
    {
        var lease = Volatile.Read(ref active);
        if (lease is null) return Task.FromException<HttpResponseMessage>(new IOException("Inference is disabled outside an owned execution."));
        var facts = new CodingHttpFacts(context.RequestId, context.SessionId, context.AgentId, context.AgentInvocationId, context.ParentAgentId, context.InteractionType, context.Transport);
        return lease.ForwardAsync(facts, context.CancellationToken,
            token => base.SendRequestAsync(request, new CopilotRequestContext(context) { CancellationToken = token }));
    }
    protected override Task<CopilotWebSocketHandler> OpenWebSocketAsync(CopilotRequestContext context) =>
        Task.FromException<CopilotWebSocketHandler>(new IOException("WebSocket inference is disabled for coding execution."));
}
