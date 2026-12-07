using System.ComponentModel;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private CancellationTokenSource? _sourceRead;
    private Func<string?>? _checkoutSource;
    private WorkspacePageServer? _pageServer;

    /// <summary>The one call to the shell, with a file's path or a served page's address. Tests replace it; the app runs
    /// nothing an agent wrote through it.</summary>
    internal Action<string> OpenWithShell { get; set; } = RecordedFileOpening.OpenWithSystem;
    /// <summary>The server of this window's checkout while it runs: started by the first Open of a page, reused, stopped when
    /// the window closes or its checkout changes.</summary>
    internal WorkspacePageServer? PageServer => _pageServer;
    /// <summary>This machine's checkout of the workspace, or null when the window has none (a recording, a preview).</summary>
    internal Func<string?> WorkspaceCheckout
    {
        get => _checkoutSource ?? (() => _workspace?.CheckoutLocation.Checkout);
        set => _checkoutSource = value;
    }
    /// <summary>Completes when the latest Open has compared the file on disk and, if it may, handed it to the shell.</summary>
    internal Task FileOpenCompletion { get; private set; } = Task.CompletedTask;
    /// <summary>What the latest Open found, for the file version and the selection it was pressed in. A live refresh draws the
    /// Inspector again; the line stays until the owner selects something else.</summary>
    private (string Artifact, long Navigation, string Text, bool Anyway)? _fileOpenNote;
    /// <summary>The Open row the Inspector shows now: the line and "Open anyway" under the selected file version.</summary>
    private (string Artifact, TextBlock Note, Button Anyway)? _fileOpenRow;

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
        _fileSource.Children.Add(FileOpenRow(artifact));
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

    /// <summary>"Open" on a file version: the file at its recorded path in this checkout, with the system's default
    /// program, when it still has the recorded digest. Otherwise the screen says what it found there and, for a file that
    /// differs, offers to open it anyway. Not offered where this window has no checkout of the workspace, for a recorded
    /// path that is not a path inside the checkout, nor for a file type that could run as a program.</summary>
    private Control FileOpenRow(ArtifactNode artifact)
    {
        var panel = new StackPanel { Name = "RecordedFileOpen", Spacing = 6 };
        var note = new TextBlock { Name = "RecordedFileOpenNote", FontSize = 12, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
        var checkout = WorkspaceCheckout();
        var reason = checkout is null
            ? _controller.Document.Origin == ReplayOrigin.AuthoredFixture ? RecordedFileOpening.AuthoredPreview : RecordedFileOpening.NoCheckout
            : RecordedFileOpening.Locate(checkout, artifact.Path) is null ? RecordedFileOpening.NotInThisCheckout
            : !RecordedFileOpening.IsDocument(artifact.Path) ? RecordedFileOpening.NotADocument : null;
        if (reason is not null)
        {
            note.Text = reason;
            panel.Children.Add(note);
            return panel;
        }
        (string Artifact, long Navigation, string Text, bool Anyway)? kept =
            _fileOpenNote is { } found && found.Artifact == artifact.Id && found.Navigation == _controller.NavigationVersion ? found : null;
        note.Text = kept?.Text;
        note.IsVisible = kept is not null;
        var open = new Button { Name = "OpenRecordedFile", Content = "Open" };
        var anyway = new Button { Name = "OpenRecordedFileAnyway", Content = "Open anyway", IsVisible = kept?.Anyway == true };
        anyway.Classes.Add("quiet");
        ToolTip.SetTip(open, RecordedFileOpening.OpenTip);
        ToolTip.SetTip(anyway, RecordedFileOpening.IsPage(artifact.Path) ? RecordedFileOpening.ServeAnywayTip : RecordedFileOpening.AnywayTip);
        open.Click += (_, _) => FileOpenCompletion = OpenRecordedFileAsync(artifact, note, anyway, force: false);
        anyway.Click += (_, _) => FileOpenCompletion = OpenRecordedFileAsync(artifact, note, anyway, force: true);
        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { open, anyway } });
        panel.Children.Add(note);
        _fileOpenRow = (artifact.Id, note, anyway);
        return panel;
    }

    private async Task OpenRecordedFileAsync(ArtifactNode artifact, TextBlock note, Button anyway, bool force)
    {
        var pressedIn = _controller.NavigationVersion;
        // The checkout is read again: nothing is looked for, and nothing is said about the file, without one.
        var checkout = WorkspaceCheckout();
        var path = checkout is null ? null : RecordedFileOpening.Locate(checkout, artifact.Path);
        FileOnDisk? disk = null;
        if (checkout is not null && path is not null)
        {
            try { disk = await Task.Run(() => RecordedFileOpening.Compare(checkout, path, artifact.Digest)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { disk = FileOnDisk.Unreadable; }
        }
        if (_windowClosed) return;
        var open = disk == FileOnDisk.Same || force && disk is FileOnDisk.Changed or FileOnDisk.NotComparable;
        string text;
        if (open && RecordedFileOpening.IsPage(artifact.Path)) text = OpenServedPage(checkout!, artifact.Path, disk!.Value);
        else if (open)
        {
            try { OpenWithShell(path!); text = RecordedFileOpening.Opened; }
            catch (Exception error) when (error is Win32Exception or InvalidOperationException or IOException or PlatformNotSupportedException)
            { text = RecordedFileOpening.OpenFailed; }
        }
        else text = disk is { } found ? RecordedFileOpening.Says(found, artifact.Path)
            : checkout is null ? RecordedFileOpening.NoCheckout : RecordedFileOpening.NotInThisCheckout;
        var offerAnyway = !open && disk is FileOnDisk.Changed or FileOnDisk.NotComparable;
        _fileOpenNote = (artifact.Id, pressedIn, text, offerAnyway);
        // The Inspector may have been drawn again while the file was compared (the recorded source arrived, or the ledger grew):
        // the line goes under the file as it is shown now, while it is still the selection Open was pressed in.
        if (pressedIn == _controller.NavigationVersion && _fileOpenRow is { } shown && shown.Artifact == artifact.Id)
            (note, anyway) = (shown.Note, shown.Anyway);
        note.Text = text;
        note.IsVisible = true;
        anyway.IsVisible = offerAnyway;
    }

    /// <summary>A page is served from this window's checkout, on this computer only, and the browser is opened at it. The
    /// server only reads files and sends them; the page's own scripts run in the browser.</summary>
    private string OpenServedPage(string checkout, string recordedPath, FileOnDisk disk)
    {
        Uri? address;
        try
        {
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(checkout));
            // A window serves one checkout: another checkout stops the server of the first.
            if (_pageServer is { } running && !string.Equals(running.Root, root, StringComparison.Ordinal)) StopPageServer();
            _pageServer ??= WorkspacePageServer.Start(root);
            address = _pageServer.Address(recordedPath);
        }
        catch (Exception error) when (error is SocketException or IOException or UnauthorizedAccessException) { return RecordedFileOpening.NotServed; }
        if (address is null) return RecordedFileOpening.NotServable(recordedPath);
        try { OpenWithShell(address.AbsoluteUri); }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or IOException or PlatformNotSupportedException)
        { return RecordedFileOpening.ServedNotOpened(address); }
        return RecordedFileOpening.Served(address, recordedPath, disk);
    }

    private void StopPageServer()
    {
        _pageServer?.Dispose();
        _pageServer = null;
    }
}
