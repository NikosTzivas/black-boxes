using System;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackBoxes;

/// <summary>Win32 calls used by the overlay and the context monitor.</summary>
internal static class Native
{
    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_LAYERED = 0x00080000;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);

    public static string GetTitle(IntPtr hWnd)
    {
        int n = GetWindowTextLength(hWnd);
        if (n <= 0) return "";
        var sb = new StringBuilder(n + 1);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string GetClass(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }
}

// MARK: - Virtual desktops
//
// IVirtualDesktopManager is a documented COM interface (Windows 10+). It can tell which
// virtual desktop a window lives on, and move windows OF OUR OWN PROCESS between desktops.
// Windows has no "show on all desktops" flag for ordinary windows, so the overlay windows
// are moved to the desktop the user is currently on.

[ComImport]
[Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVirtualDesktopManager
{
    [PreserveSig] int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, [MarshalAs(UnmanagedType.Bool)] out bool onCurrentDesktop);
    [PreserveSig] int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId);
    [PreserveSig] int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
}

[ComImport]
[Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a")]
internal class VirtualDesktopManagerClass
{
}

internal static class Desktops
{
    private static readonly IVirtualDesktopManager? Manager = Create();

    private static IVirtualDesktopManager? Create()
    {
        try { return (IVirtualDesktopManager)new VirtualDesktopManagerClass(); }
        catch { return null; }
    }

    /// <summary>Desktop id (GUID text) of a window, or "" when unknown.</summary>
    public static string IdOf(IntPtr hwnd)
    {
        if (Manager == null || hwnd == IntPtr.Zero) return "";
        try
        {
            if (Manager.GetWindowDesktopId(hwnd, out Guid id) == 0 && id != Guid.Empty)
                return id.ToString();
        }
        catch { }
        return "";
    }

    public static void Move(IntPtr hwnd, string desktopId)
    {
        if (Manager == null || !Guid.TryParse(desktopId, out Guid g)) return;
        try { Manager.MoveWindowToDesktop(hwnd, ref g); }
        catch { }
    }
}
