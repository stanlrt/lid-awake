using System.ComponentModel;
using System.Runtime.InteropServices;

namespace LidAwake;

/// <summary>
/// Reads and writes the active Windows power scheme's "lid close action" setting
/// via <c>powrprof.dll</c>. Each public call resolves the active scheme internally,
/// so callers never have to track scheme identity themselves.
/// </summary>
public sealed partial class LidPolicy
{
    /// <summary>
    /// SUB_BUTTONS power-settings subgroup, which contains the lid-close action.
    /// </summary>
    private static readonly Guid SubButtons = new("4f971e89-eebd-4455-a8de-9e59040e7347");

    /// <summary>
    /// The "lid close action" power setting within <see cref="SubButtons"/>.
    /// </summary>
    private static readonly Guid LidCloseAction = new("5ca83367-6e45-459f-a27b-476b1d01c936");

    /// <summary>
    /// Returns the GUID of the system's currently active power scheme.
    /// </summary>
    /// <returns>The active power scheme GUID.</returns>
    /// <exception cref="Win32Exception">Thrown when the underlying Win32 call fails.</exception>
    public Guid GetActiveScheme()
    {
        uint error = PowerGetActiveScheme(IntPtr.Zero, out IntPtr buffer);
        if (error != 0)
        {
            throw new Win32Exception((int)error, "PowerGetActiveScheme failed.");
        }

        try
        {
            return Marshal.PtrToStructure<Guid>(buffer);
        }
        finally
        {
            LocalFree(buffer);
        }
    }

    /// <summary>
    /// Reads the configured lid-close action for the given power source on the active scheme.
    /// </summary>
    /// <param name="source">Whether to read the AC (plugged-in) or DC (battery) value.</param>
    /// <returns>The configured <see cref="LidAction"/>.</returns>
    /// <exception cref="Win32Exception">Thrown when the underlying Win32 call fails.</exception>
    public LidAction Read(PowerSourceKind source)
    {
        Guid activeScheme = GetActiveScheme();

        uint error = source == PowerSourceKind.AC
            ? PowerReadACValueIndex(IntPtr.Zero, in activeScheme, in SubButtons, in LidCloseAction, out uint index)
            : PowerReadDCValueIndex(IntPtr.Zero, in activeScheme, in SubButtons, in LidCloseAction, out index);

        if (error != 0)
        {
            throw new Win32Exception((int)error, "Reading the lid-close action value failed.");
        }

        return (LidAction)index;
    }

    /// <summary>
    /// Writes the lid-close action for the given power source on the active scheme and
    /// re-activates the scheme so the change takes effect immediately.
    /// </summary>
    /// <param name="source">Whether to write the AC (plugged-in) or DC (battery) value.</param>
    /// <param name="action">The lid-close action to apply.</param>
    /// <exception cref="Win32Exception">Thrown when any underlying Win32 call fails.</exception>
    public void Write(PowerSourceKind source, LidAction action)
    {
        Guid activeScheme = GetActiveScheme();
        uint value = (uint)action;

        uint error = source == PowerSourceKind.AC
            ? PowerWriteACValueIndex(IntPtr.Zero, in activeScheme, in SubButtons, in LidCloseAction, value)
            : PowerWriteDCValueIndex(IntPtr.Zero, in activeScheme, in SubButtons, in LidCloseAction, value);

        if (error != 0)
        {
            throw new Win32Exception((int)error, "Writing the lid-close action value failed.");
        }

        // Writes do not take effect until the scheme is re-activated.
        error = PowerSetActiveScheme(IntPtr.Zero, in activeScheme);
        if (error != 0)
        {
            throw new Win32Exception((int)error, "Re-activating the power scheme failed.");
        }
    }

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerSetActiveScheme(IntPtr UserRootPowerKey, in Guid SchemeGuid);

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerReadACValueIndex(
        IntPtr RootPowerKey,
        in Guid SchemeGuid,
        in Guid SubGroupOfPowerSettingsGuid,
        in Guid PowerSettingGuid,
        out uint AcValueIndex);

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerReadDCValueIndex(
        IntPtr RootPowerKey,
        in Guid SchemeGuid,
        in Guid SubGroupOfPowerSettingsGuid,
        in Guid PowerSettingGuid,
        out uint DcValueIndex);

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerWriteACValueIndex(
        IntPtr RootPowerKey,
        in Guid SchemeGuid,
        in Guid SubGroupOfPowerSettingsGuid,
        in Guid PowerSettingGuid,
        uint AcValueIndex);

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerWriteDCValueIndex(
        IntPtr RootPowerKey,
        in Guid SchemeGuid,
        in Guid SubGroupOfPowerSettingsGuid,
        in Guid PowerSettingGuid,
        uint DcValueIndex);

    [LibraryImport("kernel32.dll")]
    private static partial IntPtr LocalFree(IntPtr hMem);
}
