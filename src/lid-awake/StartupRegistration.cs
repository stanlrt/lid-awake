using Microsoft.Win32;

namespace LidAwake;

/// <summary>
/// Manages the application's "run at Windows login" entry under the per-user
/// Run key (<c>HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run</c>).
/// No administrative privileges are required.
/// </summary>
public sealed class StartupRegistration
{
    /// <summary>
    /// Relative path (under <see cref="Registry.CurrentUser"/>) to the per-user Run key.
    /// </summary>
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// Name of the registry value that holds this application's startup command.
    /// </summary>
    private const string ValueName = "lid-awake";

    /// <summary>
    /// Determines whether the "run at login" entry is currently registered.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the Run-key value exists; otherwise <see langword="false"/>.
    /// </returns>
    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        if (key is null)
        {
            return false;
        }

        return key.GetValue(ValueName) is not null;
    }

    /// <summary>
    /// Registers the application to run at Windows login by writing the
    /// executable path to the per-user Run key.
    /// </summary>
    /// <param name="exePath">
    /// The full path to the executable to launch at login. The path is wrapped in
    /// double quotes so that paths containing spaces are handled correctly.
    /// </param>
    public void Enable(string exePath)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        key.SetValue(ValueName, $"\"{exePath}\"", RegistryValueKind.String);
    }

    /// <summary>
    /// Removes the "run at login" entry if it exists. Does nothing if the entry
    /// (or the Run key itself) is absent; no exception is thrown for a missing value.
    /// </summary>
    public void Disable()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key is null)
        {
            return;
        }

        key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
