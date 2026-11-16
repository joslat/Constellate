using System.Text.Json.Serialization;

namespace Constellate.App;

/// <summary>Exact local inspection access, separate from status. Possession is not proof that a human read it.</summary>
public sealed class BaselineInspection
{
    internal LiveWorkspaceSession Owner { get; }
    internal BaselineSourceVersion ImporterVersion { get; }
    internal BaselineSourceVersion ControlVersion { get; }
    [JsonIgnore] public BaselineInspectionSource Importer { get; }
    [JsonIgnore] public BaselineInspectionSource Control { get; }
    internal BaselineInspection(LiveWorkspaceSession owner, BaselineSourceVersion importer, byte[] importerBytes,
        BaselineSourceVersion control, byte[] controlBytes)
    {
        Owner = owner; ImporterVersion = importer; ControlVersion = control;
        Importer = new(importer, importerBytes); Control = new(control, controlBytes);
    }
    public override string ToString() => "One private baseline source inspection";
}

public sealed class BaselineInspectionSource
{
    private readonly byte[] bytes;
    public string ArtifactId { get; }
    public string SnapshotPath { get; }
    public string Digest { get; }
    public long CanonicalSequence { get; }
    internal BaselineInspectionSource(BaselineSourceVersion version, byte[] bytes)
    {
        ArtifactId = version.Source.ArtifactId; SnapshotPath = version.Source.SnapshotPath;
        Digest = version.Source.Digest; CanonicalSequence = version.Recorded.Event.Seq; this.bytes = bytes;
    }
    public byte[] GetVerifiedBytes() => (byte[])bytes.Clone();
    public override string ToString() => "One private inspected source version";
}
