using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace BlackBoxes;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // one instance only
        using var mutex = new Mutex(true, "io.github.nikostzivas.blackboxes", out bool first);
        if (!first) return;

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, e) =>
        {
            // keep running; leave a trace for bug reports
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlackBoxes");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "error.log"), DateTime.Now + "\n" + e.Exception + "\n\n");
            }
            catch { }
            e.Handled = true;
        };

        var state = new AppState();
        var overlay = new OverlayManager(state);
        var monitor = new ContextMonitor(state, overlay);
        var scanner = new KeywordScanner(state);

        System.Windows.Forms.NotifyIcon? tray = null;
        MainWindow? panel = null;
        void Quit()
        {
            if (panel != null) panel.AllowClose = true;
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            state.Persist();
            app.Shutdown();
        }

        panel = new MainWindow(state, Quit);

        tray = new System.Windows.Forms.NotifyIcon
        {
            Text = AppInfo.Name,
            Icon = TryAppIcon() ?? System.Drawing.SystemIcons.Application,
            Visible = true
        };
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(L.T("tray.show"), null, (_, _) => panel!.Restore());
        menu.Items.Add(L.T("tray.quit"), null, (_, _) => Quit());
        tray.ContextMenuStrip = menu;
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left) panel!.Restore();
        };

        panel.Show();
        GC.KeepAlive(monitor);
        GC.KeepAlive(scanner);
        app.Run();
    }

    private static System.Drawing.Icon? TryAppIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            return path == null ? null : System.Drawing.Icon.ExtractAssociatedIcon(path);
        }
        catch
        {
            return null;
        }
    }
}
