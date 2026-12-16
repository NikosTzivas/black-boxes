using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Threading;

namespace BlackBoxes;

/// <summary>
/// Polls the foreground window ~7x per second and publishes the app, window title and
/// virtual desktop into the AppState. No special permission is needed on Windows.
/// </summary>
internal sealed class ContextMonitor
{
    // Taskbar, Alt+Tab, Start menu: clicking them must NOT count as "left the app",
    // otherwise the boxes would disappear while the app is still on screen.
    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "TaskListThumbnailWnd", "TaskListOverlayWnd",
        "MultitaskingViewFrame", "XamlExplorerHostIslandWindow", "ForegroundStaging",
        "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "Windows.UI.Core.CoreWindow"
    };

    private readonly AppState _state;
    private readonly OverlayManager _overlay;
    private readonly DispatcherTimer _timer;

    private uint _lastPid;
    private string _lastProcess = "";
    private string _lastApp = "";

    public ContextMonitor(AppState state, OverlayManager overlay)
    {
        _state = state;
        _overlay = overlay;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(150)
        };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Tick();
    }

    private void Tick()
    {
        try
        {
            var hwnd = Native.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return;

            Native.GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == (uint)Environment.ProcessId) return;          // our own windows: keep context
            if (IgnoredClasses.Contains(Native.GetClass(hwnd))) return;

            if (pid != _lastPid) Resolve(pid);

            var title = Native.GetTitle(hwnd);
            string? effective;
            if (string.IsNullOrWhiteSpace(title))
                // a failed / empty read keeps the last known title of the same app
                effective = _state.Context.ProcessName == _lastProcess ? _state.Context.Title : null;
            else
                effective = title;

            _state.SetContext(new ForegroundContext(_lastProcess, _lastApp, effective));

            var desktop = Desktops.IdOf(hwnd);
            if (desktop != "" && desktop != _state.CurrentDesktop)
            {
                _state.SetDesktop(desktop);
                _overlay.MoveToDesktop(desktop);
            }
        }
        catch
        {
            // never let a monitoring hiccup crash the app
        }
    }

    private void Resolve(uint pid)
    {
        _lastPid = pid;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            _lastProcess = p.ProcessName;
            _lastApp = _lastProcess;
            try
            {
                var description = p.MainModule?.FileVersionInfo.FileDescription;
                if (!string.IsNullOrWhiteSpace(description)) _lastApp = description!;
            }
            catch
            {
                // elevated process: keep the plain process name
            }
        }
        catch
        {
            _lastProcess = "";
            _lastApp = "";
        }
    }
}
