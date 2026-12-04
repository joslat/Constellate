using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private CancellationTokenSource? _sourceRead;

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

        if (_presentedFile.File == artifact && (bytes.IsEmpty || _presentedFile.Bytes.Equals(bytes))) return;
        _sourceRead?.Cancel();
        _sourceRead = null;
        if (_presentedFile.File != artifact) _detailsScroll.Offset = default;
        if (!bytes.IsEmpty || artifact is null)
        {
            ShowSelectedSource(artifact, !bytes.IsEmpty ? bytes : null, sequence);
            return;
        }
        var observed = _controller.Document.Records.FirstOrDefault(record => record.Event.Seq == artifact.ObservationSequence);
        if (_workspace is { } workspace && observed?.Event is { Kind: SceneKind.FileWritten, Harness: HarnessId.ClaudeCode } file &&
            file.SourceId.StartsWith("cli:file:", StringComparison.Ordinal))
        {
            ShowSelectedSource(artifact, null, null, loading: true);
            _sourceRead = CancellationTokenSource.CreateLinkedTokenSource(_windowLifetime.Token);
            _ = LoadOwnedSourceAsync(workspace, observed, artifact, _sourceRead);
        }
        else ShowSelectedSource(artifact, null, null);
    }

    private async Task LoadOwnedSourceAsync(LiveWorkspaceSession workspace, RecordedEvent observation, ArtifactNode artifact,
        CancellationTokenSource read)
    {
        using (read)
        {
            try
            {
                byte[]? bytes;
                try
                {
                    bytes = await Task.Run(() => workspace.ReadOwnedFileSourceAsync(observation, artifact.Id, read.Token), read.Token);
                }
                catch (OperationCanceledException) when (read.IsCancellationRequested) { return; }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException) { bytes = null; }
                if (_windowClosed || !ReferenceEquals(_sourceRead, read)) return;
                ShowSelectedSource(artifact, bytes is null ? null : new ReadOnlyMemory<byte>(bytes), observation.Event.Seq);
            }
            finally { if (ReferenceEquals(_sourceRead, read)) _sourceRead = null; }
        }
    }

    private void ShowSelectedSource(ArtifactNode? artifact, ReadOnlyMemory<byte>? bytes, long? sequence, bool loading = false)
    {
        _presentedFile = (artifact, bytes ?? default);
        _fileSource.Children.Clear();
        _fileSource.IsVisible = artifact is not null;
        if (artifact is null) return;

        var name = Path.GetFileName(artifact.Path.Replace('\\', '/'));
        DetailTitle(name, _fileSource);
        if (name != artifact.Path) Detail(artifact.Path, literal: true, parent: _fileSource);
        if (loading)
        {
            Detail("Loading recorded source…", name: "ArtifactSourceLoading", parent: _fileSource);
            return;
        }
        if (bytes is null)
        {
            Detail("Source code is unavailable for this file version.", name: "ArtifactSourceUnavailable", parent: _fileSource);
            return;
        }
        Section("RECORDED SOURCE", _fileSource);
        RenderSourceText("RecordedArtifactSource", bytes.Value.Span, sequence, _fileSource);
    }
}
