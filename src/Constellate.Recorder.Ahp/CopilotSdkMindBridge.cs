using GitHub.Copilot;
using System.Net;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

/// <summary>Trusted private launch inputs; never registration or observed-session evidence.</summary>
public sealed class CopilotMindBridgeLaunch
{
    internal string DotnetPath { get; }
    internal string HostDllPath { get; }
    internal Uri Endpoint { get; }
    internal string GrantId { get; }
    internal string Workspace { get; }
    internal string Session { get; }
    internal string Token { get; }
    public CopilotMindBridgeLaunch(string dotnetPath, string hostDllPath, Uri endpoint,
        string grantId, string workspace, string session, string token)
    {
        DotnetPath = dotnetPath; HostDllPath = hostDllPath; Endpoint = endpoint;
        GrantId = grantId; Workspace = workspace; Session = session; Token = token;
        Validate();
        DotnetPath = Path.GetFullPath(DotnetPath); HostDllPath = Path.GetFullPath(HostDllPath);
    }
    internal void Validate()
    {
        try
        {
            RealFile(DotnetPath, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
            RealFile(HostDllPath, "Constellate.Mind.Host.dll");
            if (Endpoint is null || !Endpoint.IsAbsoluteUri || Endpoint.Scheme != Uri.UriSchemeHttp ||
                !IPAddress.TryParse(Endpoint.Host.Trim('[', ']'), out var address) || !IPAddress.IsLoopback(address) ||
                Endpoint.AbsolutePath != "/mcp" || Endpoint.UserInfo.Length != 0 || Endpoint.Query.Length != 0 ||
                Endpoint.Fragment.Length != 0 || Endpoint.AbsoluteUri.Length > 2048) Invalid();
            foreach (var value in new[] { GrantId, Workspace, Session })
                if (string.IsNullOrWhiteSpace(value) || value.Length > 256 || value.Any(char.IsControl)) Invalid();
            if (Token is null || Token.Length is < 16 or > 8192 || Token.Any(char.IsWhiteSpace) || Token.Any(char.IsControl)) Invalid();
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        { throw new ArgumentException("Private Mind bridge launch inputs are invalid."); }
    }
    private static void RealFile(string path, string expectedName)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFileName(path) != expectedName || !File.Exists(path) ||
            (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) Invalid();
        MindBridgeProtocol.RequireRealDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    }
    private static void Invalid() => throw new ArgumentException("Private Mind bridge launch inputs are invalid.");
    public override string ToString() => "Private one-session Mind bridge launch";
}

public sealed record CopilotMindBridgeStatus(bool Attempted, bool StartAcknowledged, bool CatalogueVerified,
    bool StopAcknowledged, bool WasUncertain);
public sealed record CopilotMindBridgeFacts(bool Running, int ToolCount, IReadOnlyList<string> ToolNames);

internal static class MindBridgeProtocol
{
    internal const string ServerName = "constellate-private-mind";
    internal const string TokenVariable = "CONSTELLATE_MIND_BRIDGE_TOKEN";
    internal const string DescriptorName = "mind-bridge.connection.json";
    internal static readonly string[] Tools = ["read_decision", "list_decisions", "read_evidence", "propose_revision"];
    // StartServer accepts object; serializing the concrete SDK DTO omits its ignored Type getter.
    internal static JsonElement WireConfig(McpStdioServerConfig config) => JsonSerializer.SerializeToElement(new
    { type = "stdio", command = config.Command, args = config.Args, env = config.Env, cwd = config.WorkingDirectory, tools = config.Tools });
    internal static void RequireRealDirectory(string path)
    {
        for (var directory = new DirectoryInfo(path); directory is not null; directory = directory.Parent)
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The private Mind bridge paths must have no redirected ancestors.");
    }
}

public sealed partial class CopilotSdkEmptySessionLauncher
{
    private bool bridgeReserved, bridgeAttempted, bridgeCatalogueVerified, bridgeUncertain;
    private Task? bridgeStartResponse, bridgeStopResponse;
    private CopilotMindBridgeLaunch? bridgeLaunch;
    private string? bridgeDescriptor;
    internal CopilotMindBridgeStatus BridgeStatus
    {
        get
        {
            lock (state) return new(bridgeAttempted, bridgeStartResponse?.IsCompletedSuccessfully == true,
                bridgeCatalogueVerified, bridgeStopResponse?.IsCompletedSuccessfully == true, bridgeUncertain);
        }
    }
    internal async Task<CopilotMindBridgeFacts> AttachMindBridgeAsync(OwnedCopilotSdkEmptySession handle,
        CopilotMindBridgeLaunch launch, CancellationToken ct)
    {
        ThrowIfStopping();
        using var deadline = Deadline(ct, limits.OperationTimeout);
        await operations.WaitAsync(deadline.Token);
        try
        {
            RequireOwned(handle); ThrowIfStopping();
            if (Status.Deleted || !Status.BindingVerified)
                throw new InvalidOperationException("A verified, still-owned session is required for Mind attachment.");
            if (bridgeReserved) throw new InvalidOperationException("This owned session permits one private Mind bridge attempt; no retry or replacement.");
            bridgeReserved = true;
            bridgeLaunch = launch;
            try
            {
                ArgumentNullException.ThrowIfNull(bridgeLaunch);
                bridgeLaunch.Validate();
                await WriteMindBridgeDescriptorAsync(bridgeLaunch, deadline.Token);
                var config = new McpStdioServerConfig
                {
                    Command = bridgeLaunch.DotnetPath,
                    Args = [bridgeLaunch.HostDllPath, "bridge", "--connection", bridgeDescriptor!],
                    WorkingDirectory = workspace,
                    Tools = [.. MindBridgeProtocol.Tools],
                    Env = new Dictionary<string, string> { [MindBridgeProtocol.TokenVariable] = bridgeLaunch.Token }
                };
                lock (state)
                {
                    deadline.Token.ThrowIfCancellationRequested(); ThrowIfStopping();
                    bridgeAttempted = true;
                    // Retain the exact launch completion; a caller deadline never cancels it or authorizes retry.
                    bridgeStartResponse = runtime!.StartMindBridgeAsync(config, CancellationToken.None);
                }
                await bridgeStartResponse.WaitAsync(deadline.Token);
                deadline.Token.ThrowIfCancellationRequested(); ThrowIfStopping();
                var catalogue = await runtime!.ReadMindBridgeAsync(deadline.Token).WaitAsync(deadline.Token);
                if (!catalogue.Running || catalogue.Tools.Length != MindBridgeProtocol.Tools.Length ||
                    !catalogue.Tools.Order(StringComparer.Ordinal).SequenceEqual(MindBridgeProtocol.Tools.Order(StringComparer.Ordinal), StringComparer.Ordinal))
                    throw new IOException("The private Mind bridge catalogue did not match its approved tools.");
                lock (state)
                {
                    deadline.Token.ThrowIfCancellationRequested(); ThrowIfStopping();
                    bridgeCatalogueVerified = true;
                }
                return new(true, MindBridgeProtocol.Tools.Length, Array.AsReadOnly((string[])MindBridgeProtocol.Tools.Clone()));
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested)
            { MarkBridgeUncertain(); throw; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { MarkBridgeUncertain(); throw new IOException("The private Mind bridge attachment was not confirmed."); }
        }
        finally { operations.Release(); }
    }

    private async Task WriteMindBridgeDescriptorAsync(CopilotMindBridgeLaunch launch, CancellationToken ct)
    {
        MindBridgeProtocol.RequireRealDirectory(stateDirectory!);
        var path = Path.Combine(stateDirectory!, MindBridgeProtocol.DescriptorName);
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
            Share = FileShare.None, Options = FileOptions.Asynchronous };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await using var file = new FileStream(path, options);
        bridgeDescriptor = path; // Only our successful exclusive creation authorizes later deletion.
        var json = JsonSerializer.SerializeToUtf8Bytes(new { version = 1, endpoint = launch.Endpoint.AbsoluteUri,
            grantId = launch.GrantId, workspace = launch.Workspace, session = launch.Session,
            tokenVariable = MindBridgeProtocol.TokenVariable });
        await file.WriteAsync(json, ct);
    }

    private async Task StopMindBridgeCoreAsync()
    {
        if (bridgeStartResponse is null) return;
        try { await bridgeStartResponse; }
        catch (Exception error) when (error is not OutOfMemoryException) { MarkBridgeUncertain(); }
        try
        {
            lock (state) bridgeStopResponse ??= runtime!.StopMindBridgeAsync(CancellationToken.None);
            await bridgeStopResponse;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { MarkBridgeUncertain(); }
    }

    private void DeleteMindBridgeDescriptor()
    {
        if (bridgeDescriptor is null) return;
        MindBridgeProtocol.RequireRealDirectory(stateDirectory!);
        File.Delete(bridgeDescriptor);
        bridgeLaunch = null;
    }
    private void MarkBridgeUncertain()
    { lock (state) { bridgeUncertain = true; uncertain = true; } }
}
