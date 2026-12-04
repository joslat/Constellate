namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderSelectedSource(ArtifactNode? artifact)
    {
        ReadOnlyMemory<byte> bytes = default;
        long? sequence = null;
        if (artifact is not null)
        {
            bytes = _controller.Document.CapturedSource(artifact);
            if (bytes.IsEmpty && _workspace is { } owner)
                bytes = owner.RecordedCheckpointSource(artifact, _controller.Scene.Seq, out sequence);
        }

        if (_presentedFile.Equals((artifact, bytes))) return;
        if (_presentedFile.File != artifact) _detailsScroll.Offset = default;
        _presentedFile = (artifact, bytes);
        _fileSource.Children.Clear();
        _fileSource.IsVisible = artifact is not null;
        if (artifact is null) return;

        var name = Path.GetFileName(artifact.Path.Replace('\\', '/'));
        DetailTitle(name, _fileSource);
        if (name != artifact.Path) Detail(artifact.Path, literal: true, parent: _fileSource);
        if (bytes.IsEmpty)
        {
            Detail("Source code is unavailable for this file version.", name: "ArtifactSourceUnavailable", parent: _fileSource);
            return;
        }
        Section("RECORDED SOURCE", _fileSource);
        RenderSourceText("RecordedArtifactSource", bytes.Span, sequence, _fileSource);
    }
}
