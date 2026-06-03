using System.Runtime.InteropServices;

namespace LidAwake;

/// <summary>
/// Reports whether the machine is currently running on AC (mains) or DC (battery) power.
/// </summary>
public sealed partial class PowerSource
{
    /// <summary>
    /// Gets the current power source by querying the Win32 <c>GetSystemPowerStatus</c> API.
    /// If the query fails, the result is treated as unknown and reported conservatively as
    /// <see cref="PowerSourceKind.DC"/> (assume battery).
    /// </summary>
    public PowerSourceKind Current
    {
        get
        {
            if (!GetSystemPowerStatus(out SYSTEM_POWER_STATUS status))
            {
                // Query failed: be conservative and assume we are on battery.
                return PowerSourceKind.DC;
            }

            return MapAcLineStatus(status.ACLineStatus);
        }
    }

    /// <summary>
    /// Maps a raw Win32 <c>ACLineStatus</c> byte to a <see cref="PowerSourceKind"/>.
    /// </summary>
    /// <param name="acLineStatus">
    /// The <c>ACLineStatus</c> field from <c>SYSTEM_POWER_STATUS</c>:
    /// <c>1</c> = online (plugged in), <c>0</c> = offline (battery), <c>255</c> = unknown.
    /// </param>
    /// <returns>
    /// <see cref="PowerSourceKind.AC"/> when <paramref name="acLineStatus"/> is <c>1</c>;
    /// otherwise <see cref="PowerSourceKind.DC"/> (battery or unknown).
    /// </returns>
    public static PowerSourceKind MapAcLineStatus(byte acLineStatus) =>
        acLineStatus == 1 ? PowerSourceKind.AC : PowerSourceKind.DC;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }
}
