using System.Windows.Forms;
using Microsoft.Win32;

namespace LidAwake;

/// <summary>
/// The application's only living object: owns the tray icon and its menu, wires the
/// left-click toggle, and keeps the displayed state in sync with the active power
/// scheme and the current power source. Contains all UI; delegates power logic to
/// <see cref="LidPolicy"/>, <see cref="PowerSource"/>, and <see cref="TogglePolicy"/>.
/// </summary>
public sealed class TrayAppContext : ApplicationContext
{
    private readonly LidPolicy _lid = new();
    private readonly PowerSource _power = new();
    private readonly TogglePolicy _toggle = new();
    private readonly StartupRegistration _startup = new();

    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;

    // Per-source radio items, indexed [source][action] for StayAwake/Sleep/Hibernate.
    private readonly Dictionary<PowerSourceKind, Dictionary<LidAction, ToolStripMenuItem>> _actionItems = new();
    private ToolStripMenuItem _runAtLoginItem = null!;

    private static readonly LidAction[] MenuActions =
    {
        LidAction.StayAwake, LidAction.Sleep, LidAction.Hibernate,
    };

    public TrayAppContext()
    {
        // Seed the toggle's remembered sleep action from each source's current value.
        foreach (PowerSourceKind source in new[] { PowerSourceKind.AC, PowerSourceKind.DC })
        {
            try
            {
                _toggle.Seed(source, _lid.Read(source));
            }
            catch (Exception ex)
            {
                ErrorLog.Write($"Failed to seed toggle policy for {source}", ex);
            }
        }

        _menu = BuildMenu();

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _notifyIcon.MouseClick += OnTrayMouseClick;
        _menu.Opening += (_, _) => RefreshMenuChecks();

        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        RefreshIcon();
    }

    private ContextMenuStrip BuildMenu()
    {
        ContextMenuStrip menu = new();

        menu.Items.Add(BuildSourceSubmenu("Plugged in", PowerSourceKind.AC));
        menu.Items.Add(BuildSourceSubmenu("On battery", PowerSourceKind.DC));
        menu.Items.Add(new ToolStripSeparator());

        _runAtLoginItem = new ToolStripMenuItem("Run at login", null, OnToggleRunAtLogin)
        {
            CheckOnClick = false,
        };
        menu.Items.Add(_runAtLoginItem);

        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitThread()));

        return menu;
    }

    private ToolStripMenuItem BuildSourceSubmenu(string text, PowerSourceKind source)
    {
        ToolStripMenuItem parent = new(text);
        Dictionary<LidAction, ToolStripMenuItem> items = new();

        foreach (LidAction action in MenuActions)
        {
            ToolStripMenuItem item = new(LabelFor(action))
            {
                Tag = action,
            };
            item.Click += (_, _) => SetAction(source, action);
            items[action] = item;
            parent.DropDownItems.Add(item);
        }

        _actionItems[source] = items;
        return parent;
    }

    private static string LabelFor(LidAction action) => action switch
    {
        LidAction.StayAwake => "Stay awake",
        LidAction.Sleep => "Sleep",
        LidAction.Hibernate => "Hibernate",
        _ => action.ToString(),
    };

    /// <summary>Left-click toggles the lid action for the current power source.</summary>
    private void OnTrayMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        PowerSourceKind source = _power.Current;
        try
        {
            LidAction current = _lid.Read(source);
            LidAction next = _toggle.NextForToggle(source, current);
            _lid.Write(source, next);
        }
        catch (Exception ex)
        {
            Fail("Couldn't change lid setting", ex);
            return;
        }

        RefreshIcon();
    }

    /// <summary>Menu radio click: set a specific action for a specific source.</summary>
    private void SetAction(PowerSourceKind source, LidAction action)
    {
        try
        {
            _lid.Write(source, action);
            _toggle.RememberMenuChoice(source, action);
        }
        catch (Exception ex)
        {
            Fail("Couldn't change lid setting", ex);
            return;
        }

        RefreshIcon();
    }

    private void OnToggleRunAtLogin(object? sender, EventArgs e)
    {
        try
        {
            if (_startup.IsEnabled())
            {
                _startup.Disable();
            }
            else
            {
                string? exe = Environment.ProcessPath;
                if (exe is null)
                {
                    Fail("Couldn't determine executable path for startup", null);
                    return;
                }

                _startup.Enable(exe);
            }
        }
        catch (Exception ex)
        {
            Fail("Couldn't update 'Run at login'", ex);
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        // StatusChange fires when AC/DC power source flips, which may change the displayed state.
        if (e.Mode == PowerModes.StatusChange)
        {
            RefreshIcon();
        }
    }

    /// <summary>Re-reads the active source's state and updates the tray icon + tooltip.</summary>
    private void RefreshIcon()
    {
        PowerSourceKind source = _power.Current;
        bool awake;
        try
        {
            awake = _lid.Read(source) == LidAction.StayAwake;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Failed to read lid setting for icon refresh", ex);
            awake = false;
        }

        _notifyIcon.Icon = Icons.Get(source, awake);

        string where = source == PowerSourceKind.AC ? "Plugged in" : "On battery";
        string what = awake ? "lid keeps awake" : "lid sleeps";
        _notifyIcon.Text = $"lid-awake — {where} · {what}";
    }

    /// <summary>Refreshes the menu's radio checkmarks and the Run-at-login check from live state.</summary>
    private void RefreshMenuChecks()
    {
        foreach ((PowerSourceKind source, Dictionary<LidAction, ToolStripMenuItem> items) in _actionItems)
        {
            LidAction current;
            try
            {
                current = _lid.Read(source);
            }
            catch (Exception ex)
            {
                ErrorLog.Write($"Failed to read lid setting for {source} menu", ex);
                continue;
            }

            foreach ((LidAction action, ToolStripMenuItem item) in items)
            {
                item.Checked = action == current;
            }
        }

        try
        {
            _runAtLoginItem.Checked = _startup.IsEnabled();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Failed to read 'Run at login' state", ex);
        }
    }

    private void Fail(string message, Exception? ex)
    {
        ErrorLog.Write(message, ex);
        _notifyIcon.ShowBalloonTip(5000, "lid-awake", message, ToolTipIcon.Error);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
        }

        base.Dispose(disposing);
    }
}
