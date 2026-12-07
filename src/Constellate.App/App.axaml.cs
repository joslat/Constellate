using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class App : Application
{
    private readonly ReplayController? preparedController;
    private readonly string? startupError;
    private readonly DesktopOpening? opening;
    private readonly SmokeTest? smoke;

    public App() { }
    internal App(ReplayController? controller, string? error) { preparedController = controller; startupError = error; }
    internal App(DesktopOpening startup, SmokeTest? smokeTest = null) { opening = startup; smoke = smokeTest; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Composition seam: UI lifetime owns the window; a caller supplies the presentation clock.</summary>
    public static MainWindow CreateWindow(ReplayController controller) => new(controller);

    /// <summary>Uses an already connected in-process host/store; closing cancels only the borrowed connection's feed.</summary>
    public static MainWindow CreateConnectedWindow(LiveLedgerSession session) => new(session.Controller, session);

    /// <summary>The window owns only the borrowed feed; its caller retains the live workspace lifetime.</summary>
    public static MainWindow CreateLiveWindow(LiveWorkspaceSession session, CancellationToken cancellation = default) =>
        CreateLiveWindow(session, null, cancellation);

    /// <param name="settings">The app settings this window uses; <see cref="AppSettings.Current"/> when null.</param>
    internal static MainWindow CreateLiveWindow(LiveWorkspaceSession session, AppSettings? settings, CancellationToken cancellation = default)
    {
        var window = new MainWindow(session, settings);
        if (cancellation.CanBeCanceled)
        {
            CancellationTokenRegistration registration = default;
            // Only a ready window installs the callback; cancellation never creates a dispatcher during startup.
            window.Opened += (_, _) => registration = cancellation.Register(() => Dispatcher.UIThread.Post(window.Close));
            window.Closed += (_, _) => registration.Dispose();
        }
        return window;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The run log follows the UI thread's exceptions, the windows and the lifetime's end (docs/cross-platform/diagnostics.md).
            AppRunLog.Attach(desktop);
            desktop.MainWindow = opening is not null ? opening.CreateWindow(main => desktop.MainWindow = main) : preparedController is null
                ? CreateUnavailableWindow(startupError ?? "The replay was not prepared.") : CreateWindow(preparedController);
            smoke?.Start(() => desktop.MainWindow, code => desktop.Shutdown(code));
        }
        // On macOS the menu bar is the app's menu (rule 13); without one the framework names itself there.
        if (WindowPlatform.Current.UseNativeMenu) NativeMenu.SetMenu(this, CreateApplicationMenu());
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>The application menu of the macOS menu bar. The system adds Hide, Show All and Quit around it.</summary>
    internal static NativeMenu CreateApplicationMenu()
    {
        var about = new NativeMenuItem("About Constellate");
        about.Click += (_, _) => CreateAboutWindow().Show();
        var menu = new NativeMenu();
        menu.Items.Add(about);
        return menu;
    }

    internal static Window CreateAboutWindow()
    {
        var version = typeof(App).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "not reported";
        return new Window
        {
            Name = "AboutConstellate", Title = "About Constellate", Width = 420, Height = 180, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new TextBlock
            {
                Text = "Constellate\nVersion " + version + "\n\nA shared mind for coding agents, kept in a Relate store.",
                Margin = new Thickness(28), TextWrapping = Avalonia.Media.TextWrapping.Wrap
            }
        };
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
