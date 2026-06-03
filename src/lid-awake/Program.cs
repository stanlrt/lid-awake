using System.Windows.Forms;

namespace LidAwake;

internal static class Program
{
    /// <summary>
    /// Entry point. Enforces a single instance via a named mutex (a second launch exits
    /// silently), then runs the tray app's message loop with no main window.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        using Mutex mutex = new(initiallyOwned: true, @"Local\lid-awake-singleton", out bool createdNew);
        if (!createdNew)
        {
            return; // Already running — silent exit.
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayAppContext());

        GC.KeepAlive(mutex);
    }
}
