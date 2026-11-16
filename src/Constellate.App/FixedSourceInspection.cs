using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.App;

internal sealed record FixedGenerationEvidence(FixedSourceApproval Approval, IReadOnlyList<RecordedEvent> Before, IReadOnlyList<RecordedEvent> After)
{
    public override string ToString() => "One private accepted Fixer generation";
}

/// <summary>Deliberate exact-source access. Possession is not proof that a human read these bytes.</summary>
public sealed class FixedSourceInspection
{
    internal LiveWorkspaceSession Owner { get; }
    internal FixedGenerationEvidence Evidence { get; }
    internal BaselineSourceVersion ImporterVersion { get; }
    internal BaselineSourceVersion ControlVersion { get; }
    [JsonIgnore] public BaselineInspectionSource Importer { get; }
    [JsonIgnore] public BaselineInspectionSource Control { get; }
    internal FixedSourceInspection(LiveWorkspaceSession owner, FixedGenerationEvidence evidence, BaselineSourceVersion importer, byte[] importerBytes,
        BaselineSourceVersion control, byte[] controlBytes)
    {
        Owner = owner; Evidence = evidence; ImporterVersion = importer; ControlVersion = control;
        Importer = new(importer, importerBytes); Control = new(control, controlBytes);
    }
    public override string ToString() => "One private fixed source inspection";
}
