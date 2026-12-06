# The platform layer: one interface, one implementation per system

The strategy pattern: the system is identified once, at startup, and that picks one implementation of an
interface. Every caller depends on the interface, never on the system.

## Two interfaces, in two places

- **`IPlatform`, in `src/Shared/Platform/`,** for what every project needs: tools, folders, processes, links. It
  has no Avalonia dependency, so the mind host, the recorders and the store use it too.
- **`IWindowPlatform`, in `src/Constellate.App/Platform/`,** for what only the app needs: the window's own
  buttons, the title bar's free corner, the command key, the menu.

```csharp
namespace Constellate.Platform;

public enum SystemKind { Windows, MacOS, Linux }

public interface IPlatform
{
    SystemKind Kind { get; }
    string ExecutableName(string tool);                 // "dotnet.exe" on Windows, "dotnet" elsewhere
    IReadOnlyList<string> ToolFolders { get; }          // where FindTool looks after PATH, in order
    string? FindTool(string tool);                      // an absolute path, or null; never throws
    string AppDataFolder { get; }                       // LocalApplicationData
    string ProfileFolder { get; }                       // UserProfile / HOME
    void MakePrivate(string directory);                 // ACL on Windows, mode 700 elsewhere; verifies it
    IProcessTree Start(ProcessStartInfo start);         // job object on Windows, process group elsewhere
    bool CanCreateSymbolicLinks { get; }
    StringComparer PathComparer { get; }
}

public interface IProcessTree : IDisposable
{
    Process Root { get; }
    void StopAll();                                     // stops the root and everything it started
}

public static class Platform
{
    public static IPlatform Current { get; private set; } = Detect();

    // The one place where the system is identified (rule 1).
    private static IPlatform Detect() =>
        OperatingSystem.IsWindows() ? new WindowsPlatform() :
        OperatingSystem.IsMacOS() ? new MacPlatform() :
        OperatingSystem.IsLinux() ? new LinuxPlatform() :
        throw new PlatformNotSupportedException(
            "Constellate runs on Windows, macOS and Linux; this system is " + RuntimeInformation.OSDescription + ".");

    // Tests only: a fake platform for callers.
    internal static IDisposable UseForTests(IPlatform platform) { /* swaps Current, restores on Dispose */ }
}
```

```csharp
[SupportedOSPlatform("windows")]
internal sealed class WindowsPlatform : IPlatform { /* job objects, ACLs, the inheritance carrier, .exe */ }

internal abstract class UnixPlatform : IPlatform { /* process groups, chmod 700, '/' paths, shared tool folders */ }

[SupportedOSPlatform("macos")]
internal sealed class MacPlatform : UnixPlatform { /* Homebrew folders, Application Support */ }

[SupportedOSPlatform("linux")]
internal sealed class LinuxPlatform : UnixPlatform { /* XDG folders */ }
```

```csharp
namespace Constellate.App.Platform;

public interface IWindowPlatform
{
    bool DrawOwnWindowButtons { get; }                  // false on macOS: the traffic lights are the system's
    Thickness TitleBarSafeArea { get; }                 // the corner the system draws in (top left on macOS)
    KeyModifiers CommandModifier { get; }               // Meta on macOS, Control elsewhere
    bool UseNativeMenu { get; }                         // true on macOS
}
```

`IWindowPlatform` is chosen from `Platform.Current.Kind`, so the system is still identified only once.

## How a caller uses it

```csharp
// Before: a branch in the caller
var dotnet = RealFile(DotnetPath, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

// After: the caller asks
var dotnet = Platform.Current.FindTool("dotnet")
    ?? throw new ToolNotFoundException("dotnet", Platform.Current.ToolFolders);   // said on screen with the folders
```

## Adding a system, or changing one

One class. A new system is a new implementation and one line in `Detect`. Nothing else in the code changes,
because nothing else asks which system it is on.

## Tests

- **Callers:** with a fake platform (`Platform.UseForTests`), on any system.
- **Each implementation:** on its own system; the Windows class on Windows here, the Mac class on GitHub's macOS
  runner, each guarded so it is skipped with a reason elsewhere.
- **The architecture test** (rules 1, 3, 4): no `OperatingSystem.Is`, `.exe`, `cmd.exe`, `conhost`, or Windows
  native call outside `src/Shared/Platform/` and the files `WindowsPlatform` owns.
- **Every target compiles:** `dotnet build -r osx-arm64`, `-r osx-x64` and `-r linux-x64` on Windows.
