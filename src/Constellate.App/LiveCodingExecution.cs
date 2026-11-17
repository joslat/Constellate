using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>A trusted application selection, never inferred from event/model payload.</summary>
internal sealed record LiveCodingExecution(CodingExecutionFacts? Copilot, ClaudeCodingFacts? Claude);

public sealed partial class LiveWorkspaceSession
{
    private async Task<LiveCodingExecution> ExecuteCodingAsync(CodingRole role, CancellationToken ct, string? check = null, string? artifact = null)
    {
        if (claudeCoding is not null)
            return new(null, await claudeCoding.ExecuteOnceAsync(role, check, artifact, ct).ConfigureAwait(false));
        var facts = await (role switch
        {
            CodingRole.Importer => coding!.ExecuteImporterOnceAsync(ct),
            CodingRole.Control => coding!.ExecuteControlOnceAsync(ct),
            CodingRole.Proposer => coding!.ExecuteProposerOnceAsync(check!, artifact!, ct),
            CodingRole.Fixer => coding!.ExecuteFixerOnceAsync(ct),
            _ => throw new InvalidOperationException("Unknown fixed coding role.")
        }).ConfigureAwait(false);
        return new(facts, null);
    }

    private LiveCodingExecution Execution(CodingRole role) => new(coding is null ? null : role switch
    {
        CodingRole.Importer => coding.ImporterExecution, CodingRole.Control => coding.ControlExecution,
        CodingRole.Proposer => coding.ProposerExecution, CodingRole.Fixer => coding.FixerExecution,
        _ => throw new InvalidOperationException("Unknown fixed coding role.")
    }, claudeCoding?.Execution(role));
}
