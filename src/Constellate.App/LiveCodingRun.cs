using System.Collections.ObjectModel;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;

namespace Constellate.App;

// The only controlled test seam is the coding lifetime. Store, host, HTTP and receipts stay real.
internal interface ILiveCodingRun : IAsyncDisposable
{
    Task CreateAsync(CancellationToken ct);
    Task StartRecordingAsync(CancellationToken ct);
    Task PrepareAsync(CancellationToken ct);
    Task<CodingExecutionFacts> ExecuteImporterOnceAsync(CancellationToken ct);
    Task<CodingExecutionFacts> ExecuteControlOnceAsync(CancellationToken ct);
    Task<CodingExecutionFacts> ExecuteProposerOnceAsync(string check, string artifact, CancellationToken ct);
    Task<CodingExecutionFacts> ExecuteFixerOnceAsync(CancellationToken ct);
    CodingExecutionFacts? ImporterExecution { get; }
    CodingExecutionFacts? ControlExecution { get; }
    CodingExecutionFacts? ProposerExecution { get; }
    CodingExecutionFacts? FixerExecution { get; }
    bool Prepared { get; }
    CodingRunStatus Status { get; }
    CodingRecordingStatus RecordingStatus { get; }
}

internal sealed class LiveCodingScope(CodingRole role, string session, string grant, string secret)
{
    internal CodingRole Role { get; } = role;
    internal string Session { get; } = session;
    internal string Grant { get; } = grant;
    internal string Secret { get; } = secret;
    internal SourceRegistration Registration { get; } = new(secret, grant, session, HarnessId.Copilot,
        EventCapabilities.Lifecycle | EventCapabilities.Files, canUseTools: true);
    public override string ToString() => "One private fixed coding scope";
}

internal sealed class LiveCodingInputs(string parentDirectory, string workspace, string taskId,
    IReadOnlyDictionary<CodingRole, LiveCodingScope> scopes, string dotnet, string hostDll, Uri hostAddress,
    CodingEventSink eventSink, LiveSourceSink sourceSink)
{
    internal string ParentDirectory { get; } = parentDirectory;
    internal string Workspace { get; } = workspace;
    internal string TaskId { get; } = taskId;
    internal IReadOnlyDictionary<CodingRole, LiveCodingScope> Scopes { get; } = new ReadOnlyDictionary<CodingRole, LiveCodingScope>(scopes.ToDictionary());
    internal CodingEventSink EventSink { get; } = eventSink;
    internal Uri HostAddress { get; } = hostAddress;
    internal LiveSourceSink SourceSink { get; } = sourceSink;
    internal CodingArtifactSink ArtifactSink { get; } = (observation, ct) => sourceSink(new(observation.Event,
        observation.SnapshotPath, observation.Digest, observation.ArtifactId), ct);
    internal CopilotMindBridgeLaunch Launch(CodingRole role)
    {
        var scope = Scopes[role];
        return new(dotnet, hostDll, new Uri(HostAddress, "mcp"), scope.Grant, Workspace, scope.Session, scope.Secret);
    }
    public override string ToString() => "One private live coding startup association";
}

/// <summary>Retains the original C owner and handles; none are offered to models, protocol data or callers.</summary>
internal sealed class LiveCodingRun(LiveCodingInputs inputs) : ILiveCodingRun
{
    private readonly CopilotCodingRun run = new(inputs.ParentDirectory, inputs.ArtifactSink);
    private IReadOnlyList<OwnedCodingContext> contexts = [];
    private IReadOnlyDictionary<CodingRole, CopilotMindBridgeLaunch> launches = new Dictionary<CodingRole, CopilotMindBridgeLaunch>();
    public CodingRunStatus Status => run.Status;
    public CodingRecordingStatus RecordingStatus => run.RecordingStatus;
    public bool Prepared => contexts.Count == 4 && contexts.All(context => context.Status.Prepared);
    public CodingExecutionFacts? ImporterExecution => Execution(CodingRole.Importer);
    public CodingExecutionFacts? ControlExecution => Execution(CodingRole.Control);
    public CodingExecutionFacts? ProposerExecution => Execution(CodingRole.Proposer);
    public CodingExecutionFacts? FixerExecution => Execution(CodingRole.Fixer);
    private CodingExecutionFacts? Execution(CodingRole role)
    {
        var facts = contexts.SingleOrDefault(context => context.Role == role)?.ExecutionStatus;
        return facts?.State == CodingExecutionState.NotStarted ? null : facts;
    }
    public Task<CodingExecutionFacts> ExecuteImporterOnceAsync(CancellationToken ct) =>
        run.ExecuteOnceAsync(contexts.Single(context => context.Role == CodingRole.Importer), BaselineInstructions.Importer(inputs.TaskId), ct);
    public Task<CodingExecutionFacts> ExecuteControlOnceAsync(CancellationToken ct) =>
        run.ExecuteOnceAsync(contexts.Single(context => context.Role == CodingRole.Control), BaselineInstructions.Control(inputs.TaskId), ct);
    public Task<CodingExecutionFacts> ExecuteProposerOnceAsync(string check, string artifact, CancellationToken ct)
    {
        var context = contexts.Single(context => context.Role == CodingRole.Proposer);
        run.BindProposerEvidence(context, check, artifact);
        return run.ExecuteOnceAsync(context, BaselineInstructions.Proposer(inputs.TaskId, check), ct);
    }
    public Task<CodingExecutionFacts> ExecuteFixerOnceAsync(CancellationToken ct) =>
        run.ExecuteOnceAsync(contexts.Single(context => context.Role == CodingRole.Fixer), BaselineInstructions.Fixer(inputs.TaskId), ct);
    public async Task CreateAsync(CancellationToken ct)
    {
        contexts = await run.CreateAsync(ct).ConfigureAwait(false);
        launches = contexts.ToDictionary(context => context.Role, context => inputs.Launch(context.Role));
    }
    public Task StartRecordingAsync(CancellationToken ct) => run.StartRecordingAsync(contexts.Select(context =>
        new CodingRecordingBinding(context, launches[context.Role], inputs.TaskId)).ToArray(), inputs.EventSink, ct);
    public async Task PrepareAsync(CancellationToken ct)
    {
        foreach (var context in contexts)
        {
            await context.PrepareMindAsync(launches[context.Role], ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
        }
        await run.FlushRecordingAsync(ct).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
    }
    public ValueTask DisposeAsync() => run.DisposeAsync();
}
