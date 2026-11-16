using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Constellate.App;

public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Composition seam: UI lifetime owns the window; a caller supplies the presentation clock.</summary>
    public static MainWindow CreateWindow(ReplayController controller) => new(controller);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = CreateStartupWindow(desktop.Args ?? []);
        base.OnFrameworkInitializationCompleted();
    }

    public static Window CreateStartupWindow(string[] args)
    {
        try
        {
                var eventsIndex = Array.IndexOf(args, "--events");
                if (eventsIndex >= 0 && eventsIndex + 1 >= args.Length)
                    throw new ArgumentException("--events requires a recording path.");
                var path = eventsIndex >= 0 ? args[eventsIndex + 1]
                    : Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl");
                var controller = new ReplayController(ReplayDocument.LoadAuthoredFixture(path));
                var momentIndex = Array.IndexOf(args, "--moment");
                if (momentIndex >= 0)
                {
                    if (momentIndex + 1 >= args.Length || !Enum.TryParse<StoryMoment>(args[momentIndex + 1], true, out var moment) || !Enum.IsDefined(moment))
                        throw new ArgumentException("--moment requires Waiting, Impact or Passing.");
                    controller.ShowMoment(moment);
                }
                return CreateWindow(controller);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or Constellate.Contracts.MindStoreException or ArgumentException)
        {
                return new Window
                {
                    Title = "Constellate — recording unavailable", Width = 680, Height = 240,
                    Content = new TextBlock { Text = "Recording unavailable\n\n" + error.Message,
                        Margin = new Thickness(32), TextWrapping = Avalonia.Media.TextWrapping.Wrap }
                };
        }
    }
}
