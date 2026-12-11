using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Constellate.App;

internal sealed partial class DesktopOpening
{
    private readonly TaskCompletionSource<WorkspaceSelection> workspace = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task<WorkspaceSelection>? discovery;
    private Func<string, Task>? chooseListedWorkspace;

    internal Task<WorkspaceSelection> WaitForWorkspaceAsync() => workspace.Task.WaitAsync(Cancellation);
    internal Task ChooseListedWorkspaceAsync(string checkout) => chooseListedWorkspace?.Invoke(checkout) ?? Task.CompletedTask;

    private Button AddWorkspacePicker(StackPanel body, Window shell, TextBlock status, Button cancel,
        Func<Window, string, Task<string?>> pickFolder)
    {
        var cancellation = Cancellation;
        var open = new Button { Name = "OpenWorkspace", Content = "Open Git repository…" };
        var name = new TextBox { Name = "NewWorkspaceName", MaxLength = 128, PlaceholderText = "New workspace name" };
        AutomationProperties.SetName(name, "New workspace name");
        var create = new Button { Name = "CreateWorkspace", Content = "Create workspace…", IsEnabled = false };
        var feedback = new TextBlock { Name = "WorkspaceChoiceStatus", Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
        var createRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8, Children = { name, create } };
        Grid.SetColumn(create, 1);
        var choices = new StackPanel { Spacing = 10, Children = { open, createRow, feedback } };
        body.Children.Add(choices);
        var choosing = false;
        var cleanupUnconfirmed = false;
        name.TextChanged += (_, _) =>
        {
            if (choosing) return;
            create.IsEnabled = WorkspaceSelection.IsValidName(name.Text ?? "");
            feedback.Text = create.IsEnabled || string.IsNullOrEmpty(name.Text) ? "" : "Use a local folder name such as Roadmap.";
        };
        open.Click += async (_, _) => await ChooseAsync(createNew: false);
        create.Click += async (_, _) => await ChooseAsync(createNew: true);
        chooseListedWorkspace = checkout => ChooseAsync(createNew: false, listedCheckout: checkout);
        name.KeyDown += async (_, key) =>
        {
            if (key.Key != Key.Enter || !create.IsEnabled) return;
            key.Handled = true;
            await ChooseAsync(createNew: true);
        };
        return open;

        async Task ChooseAsync(bool createNew, string? listedCheckout = null)
        {
            var workspaceName = name.Text ?? "";
            if (choosing || cleanupUnconfirmed || workspace.Task.IsCompleted || cancellation.IsCancellationRequested ||
                createNew && !WorkspaceSelection.IsValidName(workspaceName)) return;
            choosing = true;
            choices.IsEnabled = false;
            feedback.Text = "";
            try
            {
                var folder = listedCheckout ?? await pickFolder(shell, createNew ? "Choose where to create the workspace" : "Choose a Git repository");
                if (folder is null || cancellation.IsCancellationRequested || !shell.IsVisible) return;
                var selection = createNew ? WorkspaceSelection.New(folder, workspaceName)
                    : await (discovery = WorkspaceSelection.OpenAsync(folder, cancellation));
                if (cancellation.IsCancellationRequested || !shell.IsVisible) return;
                status.Text = "Opening " + Path.GetFileName(selection.Checkout) + "…";
                choices.IsVisible = false;
                cancel.Focus(NavigationMethod.Tab);
                workspace.TrySetResult(selection);
            }
            catch (Exception error) when (error.Data.Contains("Constellate.CleanupFailures/v1"))
            {
                cleanupUnconfirmed = true;
                feedback.Text = "Repository discovery did not close cleanly. Close this chooser and try again.";
                cancel.Focus(NavigationMethod.Tab);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                // A folder is read with Git: when Git itself does not answer, the chooser says so instead (GitCheck).
                feedback.Text = createNew ? "Choose an existing local parent folder and an unused workspace name."
                    : await GitCheck.SurelyMissingAsync(cancellation) ? GitCheck.WhatToDo : "Choose the root folder of a local Git repository.";
            }
            finally
            {
                choosing = false;
                if (!cleanupUnconfirmed && choices.IsVisible && shell.IsVisible)
                {
                    choices.IsEnabled = true;
                    create.IsEnabled = WorkspaceSelection.IsValidName(name.Text ?? "");
                    (createNew ? create : open).Focus(NavigationMethod.Tab);
                }
            }
        }
    }

    internal async Task JoinDiscoveryAsync()
    {
        if (discovery is not { } original) return;
        // Join the underlying Git discovery. Its UI continuation may be waiting on the stopped dispatcher.
        try { await original.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException && !error.Data.Contains("Constellate.CleanupFailures/v1")) { }
    }

    private static async Task<string?> PickLocalFolderAsync(Window shell, string title)
    {
        var folders = await shell.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        if (folders.Count == 0) return null;
        using var selected = folders.Single();
        return selected.TryGetLocalPath() ?? throw new IOException("The folder has no local path.");
    }
}
