using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Constellate.App;

public sealed partial class App : Application
{
    private readonly ReplayController? preparedController;
    private readonly string? startupError;

    public App() { }
    internal App(ReplayController? controller, string? error) { preparedController = controller; startupError = error; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Composition seam: UI lifetime owns the window; a caller supplies the presentation clock.</summary>
    public static MainWindow CreateWindow(ReplayController controller) => new(controller);

    /// <summary>Uses an already connected in-process host/store; closing cancels only the borrowed connection's feed.</summary>
    public static MainWindow CreateConnectedWindow(LiveLedgerSession session) => new(session.Controller, session);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = preparedController is null
                ? CreateUnavailableWindow(startupError ?? "The replay was not prepared.") : CreateWindow(preparedController);
        base.OnFrameworkInitializationCompleted();
    }

    public static Window CreateUnavailableWindow(string error)
    {
        return new Window
        {
            Title = "Constellate — recording unavailable", Width = 680, Height = 240,
            Content = new TextBlock { Text = "Recording unavailable\n\n" + error,
                Margin = new Thickness(32), TextWrapping = Avalonia.Media.TextWrapping.Wrap }
        };
    }
}
