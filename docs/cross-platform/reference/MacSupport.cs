// MacSupport.cs - drop into the Avalonia desktop project.
//
// 1) MacSupport.FixPathForGuiLaunch();      -> first line of Program.Main
// 2) MacSupport.RunSmokeTestIfRequested(d);  -> end of App.OnFrameworkInitializationCompleted,
//                                               after desktop.MainWindow is assigned.
//
// The smoke test is what the GitHub Actions workflow runs on a real Mac:
//   MyApp --smoke-test <outDir>
// It waits for the UI to render, saves a PNG of the main window (rendered by the
// app itself, so no Screen Recording permission is needed), writes diagnostics,
// writes result.txt ("OK" or "FAIL ..."), and exits.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

public static class MacSupport
{
    /// <summary>
    /// Apps started from Finder/Dock get a minimal PATH (/usr/bin:/bin:/usr/sbin:/sbin),
    /// so CLIs installed via Homebrew/npm (gh, node, claude, codex, copilot) are "not found".
    /// This asks the user's login shell for the real PATH and adds common tool folders.
    /// </summary>
    public static void FixPathForGuiLaunch()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var parts = new List<string>();
        var shellPath = TryGetLoginShellPath();
        if (!string.IsNullOrWhiteSpace(shellPath)) parts.AddRange(shellPath.Split(':'));

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        parts.AddRange(new[]
        {
            "/opt/homebrew/bin", "/opt/homebrew/sbin", "/usr/local/bin",
            Path.Combine(home, ".local", "bin"),
            Path.Combine(home, ".npm-global", "bin"),
            Path.Combine(home, ".dotnet", "tools"),
        });
        parts.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(':'));

        var merged = string.Join(':', parts.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct());
        Environment.SetEnvironmentVariable("PATH", merged);
    }

    private static string? TryGetLoginShellPath()
    {
        try
        {
            var shell = Environment.GetEnvironmentVariable("SHELL");
            if (string.IsNullOrEmpty(shell) || !File.Exists(shell)) shell = "/bin/zsh";
            var psi = new ProcessStartInfo(shell)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            // -i -l so both .zprofile (Homebrew) and .zshrc (nvm etc.) are read
            psi.ArgumentList.Add("-ilc");
            psi.ArgumentList.Add("printf '__PATH__%s' \"$PATH\"");
            using var p = Process.Start(psi);
            if (p == null) return null;
            var output = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(3000)) { try { p.Kill(); } catch { } return null; }
            var idx = output.LastIndexOf("__PATH__", StringComparison.Ordinal);
            return idx >= 0 ? output[(idx + 8)..].Trim() : null;
        }
        catch { return null; }
    }

    /// <summary>Use for config, caches, logs. Never write inside the .app bundle (it breaks the signature).</summary>
    public static string AppDataDir(string appName)
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), // ~/Library/Application Support on macOS
            appName);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void RunSmokeTestIfRequested(IClassicDesktopStyleApplicationLifetime desktop,
                                               double secondsToRender = 8)
    {
        var args = desktop.Args ?? Array.Empty<string>();
        var i = Array.IndexOf(args, "--smoke-test");
        if (i < 0) return;

        var outDir = i + 1 < args.Length ? args[i + 1] : Path.Combine(Path.GetTempPath(), "smoke");
        Directory.CreateDirectory(outDir);

        void Finish(string result, int exitCode)
        {
            File.WriteAllText(Path.Combine(outDir, "result.txt"), result + Environment.NewLine);
            desktop.Shutdown(exitCode);
        }

        // Catch crashes that happen while the UI is rendering
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            File.WriteAllText(Path.Combine(outDir, "result.txt"), "FAIL unhandled: " + e.ExceptionObject);

        DispatcherTimer.RunOnce(() =>
        {
            try
            {
                File.WriteAllText(Path.Combine(outDir, "diagnostics.txt"), Diagnostics());

                var window = desktop.MainWindow ?? throw new InvalidOperationException("MainWindow is null");
                var size = window.Bounds.Size;
                if (size.Width < 1 || size.Height < 1) throw new InvalidOperationException("MainWindow has zero size");

                using var bmp = new RenderTargetBitmap(new PixelSize((int)size.Width, (int)size.Height));
                bmp.Render(window);
                bmp.Save(Path.Combine(outDir, "mainwindow.png"));

                Finish($"OK {size.Width}x{size.Height}", 0);
            }
            catch (Exception ex)
            {
                Finish("FAIL " + ex, 1);
            }
        }, TimeSpan.FromSeconds(secondsToRender));
    }

    private static string Diagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"OS:           {RuntimeInformation.OSDescription}");
        sb.AppendLine($"Arch:         {RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($".NET:         {RuntimeInformation.FrameworkDescription}");
        sb.AppendLine($"BaseDir:      {AppContext.BaseDirectory}");
        sb.AppendLine($"AppData:      {Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)}");
        sb.AppendLine($"PATH:         {Environment.GetEnvironmentVariable("PATH")}");
        foreach (var tool in new[] { "git", "gh", "node", "claude", "codex", "copilot" })
            sb.AppendLine($"which {tool,-8} {Which(tool) ?? "(not found)"}");
        return sb.ToString();
    }

    private static string? Which(string tool) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Select(d => Path.Combine(d, tool))
            .FirstOrDefault(File.Exists);
}
