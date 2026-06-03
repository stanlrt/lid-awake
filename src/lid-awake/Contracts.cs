namespace LidAwake;

/// <summary>
/// Which power source the laptop is currently running on.
/// AC = plugged into mains; DC = running on battery.
/// </summary>
public enum PowerSourceKind
{
    /// <summary>Plugged into mains power.</summary>
    AC,

    /// <summary>Running on battery.</summary>
    DC,
}

/// <summary>
/// The action Windows takes when the laptop lid is closed, for a given power source.
/// Values match the Windows power-setting indices for the "lid close action" setting.
/// </summary>
public enum LidAction
{
    /// <summary>Do nothing — keep the laptop awake with the lid closed. (Windows labels this "Do nothing".)</summary>
    StayAwake = 0,

    /// <summary>Sleep.</summary>
    Sleep = 1,

    /// <summary>Hibernate.</summary>
    Hibernate = 2,

    /// <summary>Shut down. Not exposed in the UI; included for completeness.</summary>
    Shutdown = 3,
}
