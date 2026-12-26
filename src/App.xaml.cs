using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace NightScreen;

public partial class App : Application
{
    Mutex? _single;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, "NightScreen.SingleInstance", out bool first);
        if (!first)
        {
            ShowRunningCopy();
            Shutdown();
            return;
        }
        var window = new MainWindow();
        SessionEnding += (_, _) => window.Restore();
        window.Show();
    }

    static void ShowRunningCopy()
    {
        foreach (var p in Process.GetProcessesByName("NightScreen"))
        {
            if (p.Id == Environment.ProcessId || p.MainWindowHandle == 0) continue;
            ShowWindow(p.MainWindowHandle, 9); // SW_RESTORE
            SetForegroundWindow(p.MainWindowHandle);
        }
    }

    [DllImport("user32.dll")] static extern bool ShowWindow(nint window, int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint window);
}
