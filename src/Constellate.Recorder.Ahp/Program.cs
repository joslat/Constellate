using System.Net.WebSockets;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length is < 1 or > 2 || (args.Length == 2 && (!int.TryParse(args[1], out var seconds) || seconds is < 0 or > 30)))
        {
            Console.Error.WriteLine("Usage: <VS-Code-user-data-directory> [passive-watch-seconds 0..30]");
            return 2;
        }
        var watchSeconds = args.Length == 2 ? int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 10;
        var endpoints = await LocalAgentHostRegistry.ReadAsync(args[0]);
        return await ProbeAsync(endpoints, watchSeconds, AgentHostReadClient.ConnectAsync, Console.Out);
    }

    internal static async Task<int> ProbeAsync(IReadOnlyList<AgentHostEndpoint> endpoints, int watchSeconds,
        Func<AgentHostEndpoint, CancellationToken, Task<AgentHostReadClient>> connect, TextWriter output)
    {
        output.WriteLine(JsonSerializer.Serialize(new { EndpointCount = endpoints.Count, Client = "Constellate read-only AHP spike 0.1.0" }));
        var completed = false;
        foreach (var endpoint in endpoints)
        {
            var stage = "connect";
            try
            {
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                await using var client = await connect(endpoint, deadline.Token);
                stage = "initialize";
                var initialized = await client.InitializeAsync(deadline.Token);
                stage = "listSessions";
                var catalogue = await client.ListSessionsAsync(ct: deadline.Token);
                var items = catalogue.GetProperty("items").EnumerateArray().ToArray();
                output.WriteLine(FormatCatalogueDiagnostics(endpoint, initialized, items,
                    catalogue.TryGetProperty("nextCursor", out var cursor) && cursor.ValueKind == JsonValueKind.String));
                if (watchSeconds == 0)
                {
                    completed = true;
                    continue;
                }

                stage = "subscribe-session";
                var session = items.Where(IsCopilot).OrderBy(item => (StatusFlags(item).GetValueOrDefault() & 64) != 0)
                    .ThenByDescending(item => (StatusFlags(item).GetValueOrDefault() & 8) != 0)
                    .FirstOrDefault();
                if (session.ValueKind != JsonValueKind.Object)
                {
                    output.WriteLine(JsonSerializer.Serialize(new
                    {
                        endpoint.ProcessId, Stage = stage, Outcome = "No Copilot session in the returned catalogue."
                    }));
                    continue;
                }

                using var subscriptionDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                var snapshot = await client.SubscribeAsync(session.GetProperty("resource").GetString()!, subscriptionDeadline.Token);
                var state = snapshot.GetProperty("snapshot").GetProperty("state");
                var chatCount = 0;
                var retainedTurns = 0;
                if (state.TryGetProperty("chats", out var chats) && chats.ValueKind == JsonValueKind.Array)
                {
                    foreach (var chat in chats.EnumerateArray().Take(3))
                    {
                        stage = "subscribe-chat";
                        var chatSnapshot = await client.SubscribeAsync(chat.GetProperty("resource").GetString()!, subscriptionDeadline.Token);
                        var chatState = chatSnapshot.GetProperty("snapshot").GetProperty("state");
                        if (chatState.TryGetProperty("turns", out var turns) && turns.ValueKind == JsonValueKind.Array) retainedTurns += turns.GetArrayLength();
                        chatCount++;
                    }
                }
                // Older hosts expose the main chat directly on the session channel.
                if (state.TryGetProperty("turns", out var legacyTurns) && legacyTurns.ValueKind == JsonValueKind.Array) retainedTurns += legacyTurns.GetArrayLength();
                var actions = new Dictionary<string, int>(StringComparer.Ordinal);
                stage = "passive-watch";
                using var watching = new CancellationTokenSource(TimeSpan.FromSeconds(watchSeconds));
                try
                {
                    await foreach (var notification in client.ReadNotificationsAsync(watching.Token))
                    {
                        var type = NotificationKind(notification);
                        actions[type] = actions.GetValueOrDefault(type) + 1;
                    }
                }
                catch (OperationCanceledException error) when (error.CancellationToken == watching.Token && watching.IsCancellationRequested) { }
                if (!watching.IsCancellationRequested) throw new EndOfStreamException("Agent Host watch ended before the requested interval.");
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    endpoint.ProcessId, PassiveWatchSeconds = watchSeconds, ChatChannels = chatCount,
                    SnapshotRetainedTurns = retainedTurns, LiveNotifications = actions,
                    TranscriptPrinted = false, PromptSent = false
                }));
                completed = true;
            }
            catch (Exception error) when (error is IOException or InvalidDataException or OperationCanceledException or
                JsonException or InvalidOperationException or KeyNotFoundException or WebSocketException or ArgumentException)
            {
                output.WriteLine(JsonSerializer.Serialize(new { endpoint.ProcessId, Stage = stage, Outcome = "read-only probe unavailable", ErrorType = error.GetType().Name }));
            }
        }
        return completed ? 0 : 1;
    }

    private static bool IsCopilot(JsonElement session) => session.TryGetProperty("provider", out var provider) &&
        provider.ValueKind == JsonValueKind.String && provider.GetString()!.Contains("copilot", StringComparison.OrdinalIgnoreCase);

    public static string FormatCatalogueDiagnostics(AgentHostEndpoint endpoint, JsonElement initialized, JsonElement[] items, bool moreSessions) =>
        JsonSerializer.Serialize(new
        {
            endpoint.ProcessId, AdvertisedProtocol = endpoint.ProtocolVersion,
            NegotiatedProtocol = initialized.TryGetProperty("protocolVersion", out var version) && version.ValueKind == JsonValueKind.String
                ? AgentHostEndpoint.SafeProtocolVersion(version.GetString()) : "not reported",
            SessionCount = items.Length, MoreSessions = moreSessions, CopilotSessions = items.Count(IsCopilot),
            CopilotStatuses = items.Where(IsCopilot).Select(item =>
                StatusFlags(item)?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not reported").ToArray()
        });

    private static int? StatusFlags(JsonElement session) => session.TryGetProperty("status", out var status) &&
        status.ValueKind == JsonValueKind.Number && status.TryGetInt32(out var flags) ? flags : null;

    private static string NotificationKind(JsonElement notification)
    {
        if (!notification.TryGetProperty("method", out var method) || method.GetString() != "action") return "other-notification";
        if (!notification.TryGetProperty("params", out var parameters) || !parameters.TryGetProperty("action", out var action) ||
            !action.TryGetProperty("type", out var type)) return "other-action";
        return type.GetString() switch
        {
            "chat/turnStarted" => "chat/turnStarted", "chat/turnComplete" => "chat/turnComplete",
            "chat/turnCancelled" => "chat/turnCancelled", "chat/toolCallStart" => "chat/toolCallStart",
            "chat/toolCallComplete" => "chat/toolCallComplete", "chat/inputRequested" => "chat/inputRequested",
            "chat/delta" => "chat/delta", _ => "other-action"
        };
    }
}
