using Avalonia.Input;
using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private (string Id, long Navigation)? _awaitedFileCheck;

    private void VerifyRecordedFile(ArtifactNode artifact)
    {
        if (_workspace is not { } workspace || !workspace.CanVerifyFile(artifact)) return;
        _briefStatus = workspace.IsFileCheckRetry(artifact) ? "Confirming the original file check…" : "Reading the checkout file and comparing its digest…";
        _controller.SetView(ReplayView.Timeline);
        _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        var navigation = _controller.NavigationVersion;
        BeginLiveAction("Verifying the file version…", async ct =>
        {
            try
            {
                var check = await workspace.VerifyFileAsync(artifact, ct).ConfigureAwait(false);
                return () =>
                {
                    if (_controller.NavigationVersion == navigation)
                        _awaitedFileCheck = (check, navigation);
                    _briefStatus = "The file digest check was recorded.";
                };
            }
            catch (Exception error) when (error is not (OutOfMemoryException or OperationCanceledException))
            {
                return () => _briefStatus = workspace.IsFileCheckRetry(artifact)
                    ? "The receipt was unconfirmed. Retry to confirm the original measurement."
                    : "The checkout file could not be measured.";
            }
        });
    }

    private void RefreshFileCheck(ReplayScene scene)
    {
        if (_awaitedFileCheck is not { } awaited) return;
        if (awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive)
        { _awaitedFileCheck = null; return; }
        if (!scene.Checks.ContainsKey(awaited.Id)) return;
        _awaitedFileCheck = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive) return;
            RevealInspector();
            _controller.Select(awaited.Id, InspectorTab.Inspector);
        });
    }
}
