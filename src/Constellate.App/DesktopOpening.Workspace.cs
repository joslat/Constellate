using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Constellate.App;

internal sealed partial class DesktopOpening
{
    private readonly TaskCompletionSource<WorkspaceSelection> workspace = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Task<WorkspaceSelection> WaitForWorkspaceAsync() => workspace.Task.WaitAsync(Cancellation);

    private Button AddWorkspacePicker(StackPanel body, Window shell, TextBlock status, Button cancel,
        Func<Window, string, Task<string?>> pickFolder)
    {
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
        name.TextChanged += (_, _) =>
        {
            if (choosing) return;
            create.IsEnabled = WorkspaceSelection.IsValidName(name.Text ?? "");
            feedback.Text = create.IsEnabled || string.IsNullOrEmpty(name.Text) ? "" : "Use a local folder name such as Roadmap.";
        };
        open.Click += async (_, _) => await ChooseAsync(createNew: false);
        create.Click += async (_, _) => await ChooseAsync(createNew: true);
        name.KeyDown += async (_, key) =>
        {
            if (key.Key != Key.Enter || !create.IsEnabled) return;
            key.Handled = true;
            await ChooseAsync(createNew: true);
        };
        return open;

        async Task ChooseAsync(bool createNew)
        {
            var workspaceName = name.Text ?? "";
            if (choosing || workspace.Task.IsCompleted || Cancellation.IsCancellationRequested ||
                createNew && !WorkspaceSelection.IsValidName(workspaceName)) return;
            choosing = true;
            choices.IsEnabled = false;
            feedback.Text = "";
            try
            {
                var folder = await pickFolder(shell, createNew ? "Choose where to create the workspace" : "Choose a Git repository");
                if (folder is null || Cancellation.IsCancellationRequested || !shell.IsVisible) return;
                var selection = createNew ? WorkspaceSelection.New(folder, workspaceName)
                    : await WorkspaceSelection.OpenAsync(folder, Cancellation);
                if (Cancellation.IsCancellationRequested || !shell.IsVisible) return;
                status.Text = "Opening " + Path.GetFileName(selection.Checkout) + "…";
                choices.IsVisible = false;
                cancel.Focus(NavigationMethod.Tab);
                workspace.TrySetResult(selection);
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested) { }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                feedback.Text = createNew ? "Choose an existing local parent folder and an unused workspace name."
                    : "Choose the root folder of a local Git repository.";
            }
            finally
            {
                choosing = false;
                if (choices.IsVisible && shell.IsVisible)
                {
                    choices.IsEnabled = true;
                    create.IsEnabled = WorkspaceSelection.IsValidName(name.Text ?? "");
                    (createNew ? create : open).Focus(NavigationMethod.Tab);
                }
            }
        }
    }

    private static async Task<string?> PickLocalFolderAsync(Window shell, string title)
    {
        var folders = await shell.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        if (folders.Count == 0) return null;
        using var selected = folders.Single();
        return selected.TryGetLocalPath() ?? throw new IOException("The folder has no local path.");
    }
}
