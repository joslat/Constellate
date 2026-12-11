using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

[assembly: InternalsVisibleTo("Constellate.Recorder.Hooks.Tests")]

namespace Constellate.Recorder.Hooks;

public enum StandardCliHarness { ClaudeCode, Codex }

/// <summary>Trusted application input for one existing registration. It grants no host authority by itself.</summary>
public sealed class StandardCliBinding(Uri endpoint, string workspace, string session, string grant, string token)
{
    public string Workspace { get; } = workspace;
    public string Session { get; } = session;
    internal Uri Endpoint { get; } = endpoint;
    internal string Grant { get; } = grant;
    internal string Token { get; } = token;
    public override string ToString() => "One private CLI registration binding";
}

public sealed class StandardCliOptions(StandardCliHarness harness, string executable, string dotnetExecutable,
    string bridgeAssembly, string privateParent, string decisionKey, StandardCliBinding binding)
{
    public StandardCliHarness Harness { get; } = harness;
    internal string Executable { get; } = executable;
    internal string Dotnet { get; } = dotnetExecutable;
    internal string BridgeAssembly { get; } = bridgeAssembly;
    internal string PrivateParent { get; } = privateParent;
    internal string Key { get; } = decisionKey;
    internal StandardCliBinding Binding { get; } = binding;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(2);
    public int CaptureByteLimit { get; init; } = 1_048_576;
    [JsonIgnore] public ClaudeBitdeerRoute? BitdeerRoute { get; init; }
    internal IReadOnlyList<string> ExecutablePrefix { get; init; } = [];
    public override string ToString() => "One bounded standard-model CLI qualification";
}

/// <summary>Fresh owned files and fixed arguments only. Existing account auth remains with the vendor CLI.</summary>
public sealed class StandardCliLaunch
{
    internal const string ConnectionVariable = "CONSTELLATE_STANDARD_CONNECTION";
    internal const string TokenVariable = "CONSTELLATE_STANDARD_TOKEN";
    private readonly StandardCliOptions options;
    private readonly ClaudeCodingOptions? coding;
    private readonly ClaudeHandoffOptions? recipient;
    private readonly ClaudeBriefOptions? brief;
    private readonly bool schemaDiagnostic;
    private readonly bool taskIdJson;
    public string Directory { get; }
    public string WorkspaceDirectory { get; }
    internal string Configuration { get; }
    internal string Prompt => recipient?.TaskId ?? coding?.Prompt ?? (options.Harness == StandardCliHarness.Codex
        ? "Call the constellate server's read_decision tool once with exactly this JSON arguments object:\n" +
            JsonSerializer.Serialize(new { key = options.Key }) + "\nUse no other tools. Report the revision identifier from the returned packet."
        : "Read decision " + options.Key + " using the constellate read_decision tool. Use no other tools. Report the received revision identifier.");
    internal StandardCliOptions Options => options;
    internal ClaudeFileCapturePlan? FileCapture { get; private set; }
    internal ClaudeRootHookPlan? RootHooks { get; private set; }
    // The staged test-command guard refused and admitted as it must before the launch (ClaudeTestCommandHook.StartsAsync).
    private bool testGuardStarted;
    /// <summary>
    /// A coding session (a brief that may change files) with its hooks, whose test-command guard answered as it must: only it is
    /// offered Bash, for its tests (ClaudeTestCommands).
    /// </summary>
    internal bool RunsTests => brief?.MayRunTests == true && FileCapture is not null && testGuardStarted;
    /// <summary>A coding session that could have run its tests, started without Bash because its guard did not answer as it must.</summary>
    internal bool TestsOff => brief?.MayRunTests == true && !RunsTests;
    internal string Stdin => recipient is not null
        ? taskIdJson ? JsonSerializer.Serialize(recipient.TaskId) : recipient.TaskId
        : brief?.Brief ?? (coding?.Role == ClaudeCodingRole.Fixer ? coding.TaskId : Prompt + "\n");

    private StandardCliLaunch(StandardCliOptions options, string directory, ClaudeCodingOptions? coding = null,
        ClaudeHandoffOptions? recipient = null, bool schemaDiagnostic = false, bool taskIdJson = false, ClaudeBriefOptions? brief = null)
    {
        this.schemaDiagnostic = schemaDiagnostic; this.taskIdJson = taskIdJson;
        this.options = options; this.coding = coding; this.recipient = recipient; this.brief = brief; Directory = directory;
        WorkspaceDirectory = brief?.Checkout ?? recipient?.Checkout ?? Path.Combine(directory, "workspace");
        Configuration = Path.Combine(directory, "mcp.json");
    }

    public static Task<StandardCliLaunch> PrepareAsync(StandardCliOptions options, CancellationToken ct = default) => PrepareCoreAsync(options, null, ct);

    internal static Task<StandardCliLaunch> PrepareCodingAsync(ClaudeCodingOptions coding, CancellationToken ct)
    { coding.Validate(); return PrepareCoreAsync(coding.Launch, coding, ct); }

    internal static Task<StandardCliLaunch> PrepareBriefAsync(ClaudeBriefOptions brief, CancellationToken ct)
    { brief.Validate(); return PrepareCoreAsync(brief.Launch, null, ct, brief: brief); }

    internal static Task<StandardCliLaunch> PrepareRecipientAsync(ClaudeHandoffOptions recipient, CancellationToken ct)
    {
        recipient.Validate();
        if (recipient.JsonTaskId) _ = new UTF8Encoding(false, true).GetByteCount(recipient.TaskId);
        return PrepareCoreAsync(recipient.Launch, null, ct, recipient, taskIdJson: recipient.JsonTaskId);
    }

    internal static Task<StandardCliLaunch> PrepareSchemaDiagnosticAsync(ClaudeHandoffOptions recipient, string hooksAssembly, CancellationToken ct, bool taskIdJson = false)
    {
        recipient.Validate();
        if (recipient.FileObservations is not null) throw Invalid();
        if (taskIdJson) _ = new UTF8Encoding(false, true).GetByteCount(recipient.TaskId);
        return PrepareCoreAsync(recipient.Launch, null, ct, recipient, hooksAssembly, taskIdJson);
    }

    private static async Task<StandardCliLaunch> PrepareCoreAsync(StandardCliOptions options, ClaudeCodingOptions? coding, CancellationToken ct,
        ClaudeHandoffOptions? recipient = null, string? diagnosticHooksAssembly = null, bool taskIdJson = false, ClaudeBriefOptions? brief = null)
    {
        ArgumentNullException.ThrowIfNull(options); ArgumentNullException.ThrowIfNull(options.Binding);
        if (taskIdJson && recipient is null) throw Invalid();
        if (!Enum.IsDefined(options.Harness) || options.Timeout < TimeSpan.FromMilliseconds(100) ||
            // An interactive brief (a chat) runs until its idle limit or its hard cap, which may be hours (8 December); every other run, three minutes.
            options.Timeout > (brief?.Interaction is not null ? ClaudeBriefOptions.LongestInteractiveRun : TimeSpan.FromMinutes(3)) ||
            options.CaptureByteLimit is < 1024 or > 4_194_304) throw Invalid();
        if (options.BitdeerRoute is not null && options.Harness != StandardCliHarness.ClaudeCode) throw Invalid();
        foreach (var file in new[] { options.Executable, options.Dotnet, options.BridgeAssembly })
            if (!Path.IsPathFullyQualified(file) || !File.Exists(file) || Path.GetExtension(file).Equals(".cmd", StringComparison.OrdinalIgnoreCase)) throw Invalid();
        SceneEventValidation.Identifier(options.Key); SceneEventValidation.Identifier(options.Binding.Workspace);
        SceneEventValidation.Identifier(options.Binding.Session); SceneEventValidation.Identifier(options.Binding.Grant);
        var endpoint = options.Binding.Endpoint;
        if (!endpoint.IsAbsoluteUri || endpoint.Scheme != "http" || !IPAddress.TryParse(endpoint.Host.Trim('[', ']'), out var ip) ||
            !IPAddress.IsLoopback(ip) || endpoint.AbsolutePath != "/mcp" || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 ||
            options.Binding.Token.Length is < 16 or > 8192 || options.Binding.Token.Any(char.IsWhiteSpace) || options.Binding.Token.Any(char.IsControl)) throw Invalid();
        if (!Path.IsPathFullyQualified(options.PrivateParent)) throw Invalid();
        RealPath(options.PrivateParent); System.IO.Directory.CreateDirectory(options.PrivateParent); RealPath(options.PrivateParent);
        var run = Path.Combine(options.PrivateParent, "standard-cli-" + Guid.NewGuid().ToString("N")); CreatePrivate(run);
        var selectedCheckout = recipient is not null || brief is not null;
        var launch = new StandardCliLaunch(options, run, coding, recipient, schemaDiagnostic: diagnosticHooksAssembly is not null, taskIdJson: taskIdJson, brief: brief);
        if (!selectedCheckout) CreatePrivate(launch.WorkspaceDirectory);
        await WriteAsync(Path.Combine(run, ".gitignore"), "*\n", ct);
        await WriteAsync(Path.Combine(run, "connection.json"), JsonSerializer.Serialize(new
        {
            version = 1, endpoint = endpoint.AbsoluteUri, grantId = options.Binding.Grant, workspace = options.Binding.Workspace,
            session = options.Binding.Session, tokenVariable = TokenVariable
        }), ct);
        var settings = selectedCheckout ? JsonSerializer.Serialize(new
        {
            disableAllHooks = true, enabledPlugins = new Dictionary<string, bool>(), autoMemoryEnabled = false,
            permissions = new { blockReadsOutsideWorkingDirectories = true, blockWritesOutsideWorkingDirectories = true, denyInsteadOfPrompting = true,
                deny = new[] { "Read(./.git/**)", "Edit(./.git/**)", "Read(./.relate/**)", "Edit(./.relate/**)", "Read(./.mind/**)", "Edit(./.mind/**)",
                    "Read(./.claude/**)", "Edit(./.claude/**)", "Read(./.codex/**)", "Edit(./.codex/**)", "Edit(./CLAUDE.md)", "Edit(./AGENTS.md)" } }
        }) : coding is null ? "{\"disableAllHooks\":true,\"enabledPlugins\":{},\"autoMemoryEnabled\":false}" : JsonSerializer.Serialize(new
        {
            disableAllHooks = true, enabledPlugins = new Dictionary<string, bool>(), autoMemoryEnabled = false,
            permissions = new
            {
                blockReadsOutsideWorkingDirectories = true, blockWritesOutsideWorkingDirectories = true, denyInsteadOfPrompting = true,
                deny = new[] { "Read(./.git/**)", "Edit(./.git/**)", "Edit(./FixtureApi.md)" }
            }
        });
        if (recipient?.FileObservations is not null || diagnosticHooksAssembly is not null)
        {
            if (recipient is null) throw Invalid();
            launch.FileCapture = diagnosticHooksAssembly is null
                ? await ClaudeFileCapturePlan.PrepareAsync(launch, recipient, ct)
                : await ClaudeFileCapturePlan.PrepareDiagnosticAsync(launch, recipient, diagnosticHooksAssembly, ct);
        }
        else if (brief?.FileCaptureAssembly is not null)
        {
            launch.FileCapture = await ClaudeFileCapturePlan.PrepareAsync(launch, brief, ct);
            // Bash is offered only once the staged guard has refused and admitted as it must: Claude Code runs a call anyway when
            // its hook is missing, crashes or times out (8 December). Otherwise the session starts with its file tools only.
            if (brief.MayRunTests)
                launch.testGuardStarted = await ClaudeTestCommandHook.StartsAsync(options.Dotnet, launch.FileCapture.HelperAssembly, OsEnvironment, ct);
        }
        // The bridge's own connection, and, for a session that may run its tests, its token by name: that session's Claude Code has
        // neither in its own environment (StartInfo), so no test inherits them, and the bridge has them only from here.
        var bridgeEnvironment = new Dictionary<string, string> { [ConnectionVariable] = Path.Combine(run, "connection.json") };
        if (launch.RunsTests) bridgeEnvironment[TokenVariable] = options.Binding.Token;
        var args = new[] { options.BridgeAssembly, coding is null && !selectedCheckout ? "bridge" : "bridge-owned", "--connection-env", ConnectionVariable };
        await WriteAsync(launch.Configuration, JsonSerializer.Serialize(new { mcpServers = new { constellate = new
        { command = options.Dotnet, args, env = bridgeEnvironment } } }), ct);
        if (launch.FileCapture is { } fileCapture)
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(settings)!.AsObject();
            node["disableAllHooks"] = false;
            node["hooks"] = fileCapture.Hooks();
            // A coding session may run its tests and nothing else: this guard on every Bash call, Claude Code's allow rules
            // (StartInfo) and its deny rules for the readers, shells and options it would otherwise let through (8 December,
            // ClaudeTestCommands).
            if (launch.RunsTests)
            {
                node["hooks"]!["PreToolUse"]!.AsArray().Add(fileCapture.TestCommandHook());
                var deny = node["permissions"]!["deny"]!.AsArray();
                foreach (var rule in ClaudeTestCommands.DenyRules) deny.Add(rule);
            }
            if (diagnosticHooksAssembly is not null)
            {
                node["alwaysThinkingEnabled"] = false;
                node["env"] = new System.Text.Json.Nodes.JsonObject
                { ["CLAUDE_CODE_DISABLE_THINKING"] = "1" };
            }
            settings = node.ToJsonString();
        }
        if (recipient?.RootHookObservations is not null)
        {
            launch.RootHooks = await ClaudeRootHookPlan.PrepareAsync(launch, recipient, ct);
            var node = System.Text.Json.Nodes.JsonNode.Parse(settings)!.AsObject(); node["disableAllHooks"] = false;
            var hooks = node["hooks"]?.AsObject() ?? new System.Text.Json.Nodes.JsonObject();
            if (node["hooks"] is null) node["hooks"] = hooks;
            foreach (var entry in launch.RootHooks.Hooks())
            {
                if (hooks[entry.Key] is System.Text.Json.Nodes.JsonArray existing)
                    foreach (var handler in entry.Value!.AsArray()) existing.Add(handler!.DeepClone());
                else hooks[entry.Key] = entry.Value!.DeepClone();
            }
            settings = node.ToJsonString();
        }
        await WriteAsync(Path.Combine(run, "settings.json"), settings, ct);
        if (launch.FileCapture is not null) await launch.FileCapture.SealAsync(ct);
        if (launch.RootHooks is not null) await launch.RootHooks.SealAsync(ct);
        if (!selectedCheckout) await launch.InitializeGitAsync(ct);
        if (coding is not null) await ClaudeSourceCapture.StageAsync(launch, coding, ct);
        return launch;
    }

    internal ProcessStartInfo StartInfo()
    {
        var start = new ProcessStartInfo(options.Executable)
        {
            WorkingDirectory = WorkspaceDirectory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = new UTF8Encoding(false, true), StandardErrorEncoding = new UTF8Encoding(false, true)
        };
        if (recipient is not null || brief is not null || coding?.Role == ClaudeCodingRole.Fixer) start.StandardInputEncoding = new UTF8Encoding(false, true);
        foreach (var arg in options.ExecutablePrefix) start.ArgumentList.Add(arg);
        void Add(params string[] args) { foreach (var arg in args) start.ArgumentList.Add(arg); }
        if (options.Harness == StandardCliHarness.ClaudeCode)
        {
            if (brief is not null)
            {
                RealPath(WorkspaceDirectory);
                Add("--print", "--output-format", "stream-json", "--verbose", "--model", brief.Model == ClaudeBriefModel.Haiku ? "haiku" : "sonnet",
                    "--effort", "low", "--restricted", "--setting-sources", "", "--settings", Path.Combine(Directory, "settings.json"),
                    "--strict-mcp-config", "--mcp-config", Configuration, "--tools", brief.RuleReadOnly ? "" : RunsTests ? "Read,Write,Edit,Bash" : "Read,Write,Edit",
                    "--allowedTools");
                // A session that does more than review rules may propose what the person states, and read evidence (W4).
                // Nothing here approves: only the person approves, in the composer.
                // With its hooks and its guard checked, it may run the project's tests and nothing else: Bash with the test
                // commands' allow rules only, the guard and the deny rules in its settings refusing the rest without a prompt
                // (8 December, ClaudeTestCommands).
                if (!brief.RuleReadOnly)
                {
                    Add("Read", "Write", "Edit");
                    if (RunsTests) Add([.. ClaudeTestCommands.AllowRules]);
                    Add("mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision");
                }
                Add("mcp__constellate__read_decision");
                if (brief.RuleReadOnly) Add("--disallowedTools", "mcp__constellate__propose_revision", "mcp__constellate__read_evidence");
                Add("--permission-mode", "manual", "--permission-prompts", "none", "--disable-slash-commands", "--no-chrome");
                // Unchanged without the owner's opt-in: the one flag that disables Claude Code's own session persistence.
                Add(ClaudeChatRetention.Arguments(brief.Retention));
                if (options.BitdeerRoute?.ClientLimitsEnabled == true) Add("--max-budget-usd", "0.25", "--max-turns", "8");
                if (brief.Interaction is not null) Add("--input-format", "stream-json", "--replay-user-messages");
                Add("--append-system-prompt", brief.PolicyFor(RunsTests));
            }
            else if (recipient is not null)
            {
                if (schemaDiagnostic) Add("--include-hook-events");
                Add("--print", "--output-format", "stream-json", "--verbose", "--model", "sonnet", "--effort", "low",
                    "--restricted", "--setting-sources", "", "--settings", Path.Combine(Directory, "settings.json"),
                    "--strict-mcp-config", "--mcp-config", Configuration, "--tools", recipient.AllowFileTools ? "Read,Write,Edit" : "", "--allowedTools");
                Add(ClaudeHandoffOptions.MindTools.Select(tool => "mcp__constellate__" + tool).ToArray());
                if (recipient.AllowFileTools) Add("Read", "Write", "Edit");
                Add("--disallowedTools", "mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision",
                    "--permission-mode", "manual", "--permission-prompts", "none", "--disable-slash-commands", "--no-chrome", "--no-session-persistence",
                    "--append-system-prompt", taskIdJson ? ClaudeHandoffOptions.JsonTaskIdPolicy : ClaudeHandoffOptions.Policy);
            }
            else if (coding is not null)
            {
                Add("--print", "--output-format", "stream-json", "--verbose", "--model", "sonnet", "--effort", "low",
                    "--restricted", "--setting-sources", "", "--settings", Path.Combine(Directory, "settings.json"),
                    "--strict-mcp-config", "--mcp-config", Configuration, "--tools", coding.Target is null ? "Read" : "Read,Write", "--allowedTools");
                Add(coding.MindTools.Select(tool => "mcp__constellate__" + tool).ToArray());
                Add("Read(./FixtureApi.md)");
                if (coding.FailedImporter is not null && coding.Target != "ImportBatch.cs") Add("Read(./ImportBatch.cs)");
                if (coding.Target is not null) Add("Read(./" + coding.Target + ")", "Edit(./" + coding.Target + ")"); // Write(path) does not match Claude file permissions.
                Add("--disallowedTools");
                Add(new[] { "read_decision", "list_decisions", "read_evidence", "propose_revision" }.Except(coding.MindTools)
                    .Select(tool => "mcp__constellate__" + tool).ToArray());
                Add("--permission-mode", "manual", "--permission-prompts", "none", "--disable-slash-commands", "--no-chrome", "--no-session-persistence");
                if (coding.Role == ClaudeCodingRole.Fixer) Add("--append-system-prompt", ClaudeCodingOptions.FixerPolicy);
            }
            else
            {
            Add("--print", "--output-format", "stream-json", "--verbose", "--model", "sonnet", "--effort", "low",
                "--restricted", "--setting-sources", "", "--settings", Path.Combine(Directory, "settings.json"),
                "--strict-mcp-config", "--mcp-config", Configuration, "--tools", "", "--allowedTools", "mcp__constellate__read_decision",
                "--disallowedTools", "mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision",
                "--permission-mode", "manual", "--permission-prompts", "none", "--disable-slash-commands", "--no-chrome", "--no-session-persistence");
            }
            if (brief is null && options.BitdeerRoute?.ClientLimitsEnabled == true) Add("--max-budget-usd", "0.25", "--max-turns", "8");
        }
        else
        {
            Add("exec", "--json", "--ephemeral", "--ignore-user-config", "--sandbox", "read-only", "--model", "gpt-6.1-sol");
            void Config(string key, object value) => Add("--config", key + "=" + JsonSerializer.Serialize(value));
            Config("model_reasoning_effort", "low"); Config("web_search", "disabled"); Config("project_doc_max_bytes", 0);
            foreach (var feature in new[] { "shell_tool", "apps", "plugins", "memories", "multi_agent", "hooks", "view_image", "goals" }) Config("features." + feature, false);
            Config("skills.bundled.enabled", false);
            Config("mcp_servers.constellate.command", options.Dotnet);
            Config("mcp_servers.constellate.args", new[] { options.BridgeAssembly, "bridge", "--connection-env", ConnectionVariable });
            Config("mcp_servers.constellate.env_vars", new[] { ConnectionVariable, TokenVariable });
            Config("mcp_servers.constellate.enabled_tools", new[] { "read_decision" }); Config("mcp_servers.constellate.required", true);
            Config("mcp_servers.constellate.tools.read_decision.approval_mode", "auto");
        }
        OsEnvironment(start);
        // What the test runners need, for the one session that may run them (ClaudeTestCommands.EnvironmentVariables), and Claude
        // Code's switch that keeps the credentials it holds (a route's, below) from every process it starts, the tests included
        // (ScrubVariable).
        if (RunsTests)
        {
            foreach (var name in ClaudeTestCommands.EnvironmentVariables)
                if (Environment.GetEnvironmentVariable(name) is { } value) start.Environment[name] = value;
            start.Environment[ClaudeTestCommands.ScrubVariable] = "1";
        }
        options.BitdeerRoute?.Apply(start);
        // A session that may run its tests gets neither its connection nor its token in Claude Code's own environment: its bridge is
        // given both in the private MCP configuration, and a test then finds neither the launch folder's path in what it inherits nor
        // the token in the environment of the Claude Code process that started it (the second independent check, 8 December).
        if (!RunsTests)
        {
            start.Environment[ConnectionVariable] = Path.Combine(Directory, "connection.json");
            start.Environment[TokenVariable] = options.Binding.Token;
        }
        return start;
    }

    // USER, LOGNAME and TMPDIR are what macOS needs to find a user's own things: Claude Code keeps its sign-in in the login
    // Keychain there, not in a file, and with HOME and PATH alone it reports "Not logged in" (the first live run on a Mac,
    // 11 December 2026: env -i HOME PATH claude auth status -> loggedIn false; with USER added -> true). None of the three is a secret.
    // DOTNET_ROOT and DOTNET_ROOT_X64 say where .NET is when it is not in the system's own folder: installed with dotnet-install.sh
    // into ~/.dotnet, as on that Mac and on GitHub's macOS and Linux runners. Without them a built .NET program the session runs
    // stops with "You must install .NET to run this application." (exit 131): the tests' stand-in Claude Code is one, which is why
    // the live-workspace tests failed on macOS in CI with "Live workspace cleanup was not fully confirmed."
    internal static readonly string[] OsEnvironmentNames =
        ["PATH", "SystemRoot", "WINDIR", "TEMP", "TMP", "TMPDIR", "USERPROFILE", "HOME", "USER", "LOGNAME", "APPDATA", "LOCALAPPDATA", "PROGRAMDATA", "CODEX_HOME",
            "DOTNET_ROOT", "DOTNET_ROOT_X64"];

    private static void OsEnvironment(ProcessStartInfo start)
    {
        start.Environment.Clear();
        foreach (var name in OsEnvironmentNames)
            if (Environment.GetEnvironmentVariable(name) is { } value) start.Environment[name] = value;
    }

    private async Task InitializeGitAsync(CancellationToken ct)
    {
        var empty = Path.Combine(Directory, "empty-template"); CreatePrivate(empty);
        var start = new ProcessStartInfo("git") { WorkingDirectory = WorkspaceDirectory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        OsEnvironment(start); start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = Platform.Current.NullDevice;
        foreach (var value in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false", "init", "--quiet", "--template=" + empty }) start.ArgumentList.Add(value);
        using var child = Process.Start(start) ?? throw Invalid();
        var stdoutCharacters = 0; var stderrCharacters = 0;
        async Task Drain(StreamReader reader, bool isStdout)
        {
            var buffer = new char[1024]; var total = 0; int read;
            while ((read = await reader.ReadAsync(buffer)) != 0)
            {
                total += read;
                if (isStdout) Volatile.Write(ref stdoutCharacters, total); else Volatile.Write(ref stderrCharacters, total);
                if (total > 8192) throw Invalid();
            }
        }
        var stdout = Drain(child.StandardOutput, true); var stderr = Drain(child.StandardError, false);
        var exit = child.WaitForExitAsync(); var settlement = Task.WhenAll(stdout, stderr, exit);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(TimeSpan.FromSeconds(10));
        InvalidDataException? firstFailure = null;
        var phase = "wait-for-original-exit-and-drains";
        // Fixed primitive reads are sequential observations, not an atomic process snapshot.
        void Attach(InvalidDataException failure, string boundary, string observedPhase, Exception? error)
        {
            void Put(string name, Func<object?> read)
            {
                try { failure.Data["GitInit." + boundary + "." + name] = read(); } catch { }
            }
            bool? exited = null; int? exitCode = null;
            try { exited = child.HasExited; } catch { }
            if (exited == true) try { exitCode = child.ExitCode; } catch { }
            Put("Phase", () => observedPhase);
            Put("Kind", () => error switch
            {
                null => null, OperationCanceledException => "cancelled", InvalidDataException => "invalid-data",
                IOException => "io", TimeoutException => "timeout",
                System.ComponentModel.Win32Exception => "process", _ => "other"
            });
            Put("IOExceptionHResult", () => error is IOException io ? io.HResult : null);
            Put("ChildExited", () => exited); Put("ExitCode", () => exitCode);
            Put("CallerCancelled", () => ct.IsCancellationRequested);
            Put("LinkedCancelled", () => deadline.IsCancellationRequested);
            Put("ExitTask", () => exit.Status.ToString()); Put("StdoutTask", () => stdout.Status.ToString());
            Put("StderrTask", () => stderr.Status.ToString()); Put("SettlementTask", () => settlement.Status.ToString());
            Put("StdoutCharacters", () => Volatile.Read(ref stdoutCharacters));
            Put("StderrCharacters", () => Volatile.Read(ref stderrCharacters));
        }
        void CarryFirst(InvalidDataException replacement)
        {
            if (firstFailure is null) return;
            foreach (var name in new[] { "Phase", "Kind", "IOExceptionHResult", "ChildExited", "ExitCode",
                "CallerCancelled", "LinkedCancelled", "ExitTask", "StdoutTask", "StderrTask", "SettlementTask",
                "StdoutCharacters", "StderrCharacters" })
            {
                try
                {
                    var value = firstFailure.Data["GitInit.First." + name];
                    if (value is null or string or bool or int) replacement.Data["GitInit.First." + name] = value;
                }
                catch { }
            }
        }
        try
        {
            await settlement.WaitAsync(deadline.Token);
            phase = "check-original-exit-code";
            if (child.ExitCode != 0) throw Invalid();
        }
        catch (Exception error)
        {
            var failure = Invalid(); try { Attach(failure, "First", phase, error); } catch { }
            firstFailure = failure; throw failure;
        }
        finally
        {
            try { if (!child.HasExited) child.Kill(entireProcessTree: true); } catch { }
            // Preserve/join the same original exit and streams; timeout does not mean they settled.
            try { await settlement; }
            catch (Exception error)
            {
                var failure = Invalid(); try { CarryFirst(failure); } catch { }
                try { Attach(failure, "Final", "after-original-settlement", error); } catch { }
                throw failure;
            }
            if (firstFailure is not null) try { Attach(firstFailure, "Final", "after-original-settlement", null); } catch { }
        }
    }
    internal static void RealPath(string path)
    {
        for (var current = Path.GetFullPath(path); current is not null; current = Path.GetDirectoryName(current))
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(current); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if ((attributes & FileAttributes.ReparsePoint) != 0) throw Invalid();
        }
    }

    internal static void CreatePrivate(string path)
    {
        RealPath(path); if (Path.Exists(path)) throw Invalid();
        Platform.Current.CreatePrivateDirectory(path);
        RealPath(path);
    }

    private static async Task WriteAsync(string path, string text, CancellationToken ct)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        Platform.Current.RestrictNewFile(options);
        await using var file = new FileStream(path, options);
        await file.WriteAsync(Encoding.UTF8.GetBytes(text), ct); await file.FlushAsync(ct);
    }
    private static InvalidDataException Invalid() => new("standard_cli_launch_invalid");
    public override string ToString() => "One fresh private CLI launch";
}
