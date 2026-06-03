namespace LidAwake;

/// <summary>
/// Pure decision logic for the left-click toggle. Holds, per power source, which
/// sleep-type action the toggle should restore when switching away from "stay awake".
/// No Win32 or UI dependencies, so it is unit-testable in isolation.
/// </summary>
public sealed class TogglePolicy
{
    private readonly Dictionary<PowerSourceKind, LidAction> _preferred = new()
    {
        [PowerSourceKind.AC] = LidAction.Sleep,
        [PowerSourceKind.DC] = LidAction.Sleep,
    };

    /// <summary>
    /// Initializes the remembered action for a source from the scheme's current value.
    /// A non-"stay awake" current value is remembered; "stay awake" leaves the default (Sleep).
    /// </summary>
    public void Seed(PowerSourceKind source, LidAction current)
    {
        if (current != LidAction.StayAwake)
        {
            _preferred[source] = current;
        }
    }

    /// <summary>
    /// Records the sleep-type action the user chose for a source via the right-click menu,
    /// so a later toggle restores it. Only Sleep and Hibernate are remembered.
    /// </summary>
    public void RememberMenuChoice(PowerSourceKind source, LidAction chosen)
    {
        if (chosen is LidAction.Sleep or LidAction.Hibernate)
        {
            _preferred[source] = chosen;
        }
    }

    /// <summary>The sleep-type action currently remembered for a source.</summary>
    public LidAction PreferredFor(PowerSourceKind source) => _preferred[source];

    /// <summary>
    /// The action a left-click toggle should apply: from "stay awake" go to the remembered
    /// sleep action; from any sleep action go back to "stay awake".
    /// </summary>
    public LidAction NextForToggle(PowerSourceKind source, LidAction current)
        => current == LidAction.StayAwake ? _preferred[source] : LidAction.StayAwake;
}
