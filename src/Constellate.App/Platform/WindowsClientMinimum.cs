using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace Constellate.App;

internal static class WindowsClientMinimum
{
    private const uint GetMinMaxInfo = 0x0024;
    private const uint NonClientDestroy = 0x0082;
    private const int StyleIndex = -16;
    private const uint CaptionAndResizeFrame = 0x00C40000;
    private const uint MinimizedOrMaximized = 0x21000000;
    private static readonly SubclassProcedure Callback = AdjustMinimum;

    internal static void Attach(Window window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393) ||
            window.TryGetPlatformHandle() is not { HandleDescriptor: "HWND", Handle: not 0 } platform) return;

        // Windows retains the reference until WM_NCDESTROY. Keep it valid even if the window is hidden.
        var owner = GCHandle.Alloc(window);
        if (!SetWindowSubclass(platform.Handle, Callback, 0, GCHandle.ToIntPtr(owner))) owner.Free();
    }

    private static nint AdjustMinimum(nint handle, uint message, nint wParam, nint lParam, nuint id, nint reference)
    {
        if (message == NonClientDestroy)
        {
            RemoveWindowSubclass(handle, Callback, id);
            try { return DefSubclassProc(handle, message, wParam, lParam); }
            finally { GCHandle.FromIntPtr(reference).Free(); }
        }

        var result = DefSubclassProc(handle, message, wParam, lParam);
        if (message != GetMinMaxInfo || lParam == 0 ||
            GCHandle.FromIntPtr(reference).Target is not Window { IsExtendedIntoWindowDecorations: true } window) return result;

        var style = GetWindowLong(handle, StyleIndex);
        if ((style & CaptionAndResizeFrame) != CaptionAndResizeFrame || (style & MinimizedOrMaximized) != 0) return result;

        // Avalonia 12.1.6 includes the ordinary caption in the tracking minimum, though its
        // extended client area only leaves the sides and bottom of the normal resize frame.
        var scale = window.RenderScaling;
        var frame = new NativeRect();
        if (!AdjustWindowRectExForDpi(ref frame, style, false, 0, (uint)Math.Round(scale * 96))) return result;
        var limits = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        limits.MinTrack.X = (int)Math.Ceiling(window.MinWidth * scale) + frame.Right - frame.Left;
        limits.MinTrack.Y = (int)Math.Ceiling(window.MinHeight * scale) + frame.Bottom;
        Marshal.StructureToPtr(limits, lParam, false);
        return result;
    }

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(nint handle, SubclassProcedure callback, nuint id, nint reference);

    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(nint handle, SubclassProcedure callback, nuint id);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint handle, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern uint GetWindowLong(nint handle, int index);

    [DllImport("user32.dll")]
    private static extern bool AdjustWindowRectExForDpi(ref NativeRect rectangle, uint style, bool menu, uint extendedStyle, uint dpi);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint SubclassProcedure(nint handle, uint message, nint wParam, nint lParam, nuint id, nint reference);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved, MaxSize, MaxPosition, MinTrack, MaxTrack;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }
}
