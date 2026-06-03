using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace LidAwake;

/// <summary>
/// Produces and caches the four tray-icon states keyed by
/// <c>(<see cref="PowerSourceKind"/> source, bool awake)</c>.
/// Color encodes lid/sleep state (green = awake, red = sleep) and shape encodes
/// the power source (triangle = AC, circle = DC). Each combination is built once
/// and cached so GDI handles are not leaked on repeated calls.
/// </summary>
public static partial class Icons
{
    /// <summary>Color used when the laptop is kept awake on lid-close.</summary>
    private static readonly Color AwakeColor = Color.FromArgb(46, 204, 113);

    /// <summary>Color used when the laptop is allowed to sleep.</summary>
    private static readonly Color SleepColor = Color.FromArgb(231, 76, 60);

    /// <summary>
    /// Cache of the four built icons, keyed by power source and awake state.
    /// Built once in the static constructor.
    /// </summary>
    private static readonly Dictionary<(PowerSourceKind Source, bool Awake), Icon> Cache;

    /// <summary>
    /// Builds and caches all four icon states. Override <c>.ico</c> files in the
    /// <c>Resources</c> folder next to the executable are used when present;
    /// otherwise a runtime placeholder is drawn.
    /// </summary>
    static Icons()
    {
        Cache = new Dictionary<(PowerSourceKind, bool), Icon>
        {
            [(PowerSourceKind.AC, true)] = Build(PowerSourceKind.AC, awake: true),
            [(PowerSourceKind.DC, true)] = Build(PowerSourceKind.DC, awake: true),
            [(PowerSourceKind.AC, false)] = Build(PowerSourceKind.AC, awake: false),
            [(PowerSourceKind.DC, false)] = Build(PowerSourceKind.DC, awake: false),
        };
    }

    /// <summary>
    /// Returns the cached tray icon for the given power source and lid/awake state.
    /// </summary>
    /// <param name="source">The current power source (AC = plugged in, DC = battery).</param>
    /// <param name="awake">
    /// <see langword="true"/> if the laptop is kept awake on lid-close (green);
    /// <see langword="false"/> if it is allowed to sleep (red).
    /// </param>
    /// <returns>The shared, cached <see cref="Icon"/> for that combination.</returns>
    public static Icon Get(PowerSourceKind source, bool awake) => Cache[(source, awake)];

    /// <summary>
    /// Builds a single icon state: loads an override <c>.ico</c> if present next to
    /// the executable, otherwise draws a runtime placeholder.
    /// </summary>
    private static Icon Build(PowerSourceKind source, bool awake)
    {
        string name = (awake, source) switch
        {
            (true, PowerSourceKind.AC) => "awake-ac",
            (true, PowerSourceKind.DC) => "awake-dc",
            (false, PowerSourceKind.AC) => "sleep-ac",
            _ => "sleep-dc",
        };

        // The Resources folder may not exist; guard the lookup with File.Exists.
        string path = Path.Combine(AppContext.BaseDirectory, "Resources", name + ".ico");
        if (File.Exists(path))
        {
            return new Icon(path);
        }

        return DrawPlaceholder(source, awake);
    }

    /// <summary>
    /// Draws a 32x32 placeholder icon: a filled triangle for AC or a filled
    /// ellipse for DC, colored green (awake) or red (sleep).
    /// </summary>
    private static Icon DrawPlaceholder(PowerSourceKind source, bool awake)
    {
        Color color = awake ? AwakeColor : SleepColor;

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var brush = new SolidBrush(color);
            if (source == PowerSourceKind.AC)
            {
                // Triangle (apex up) inset slightly from the 32x32 bounds.
                Point[] triangle =
                [
                    new Point(16, 2),
                    new Point(30, 30),
                    new Point(2, 30),
                ];
                g.FillPolygon(brush, triangle);
            }
            else
            {
                // Circle inset slightly from the 32x32 bounds.
                g.FillEllipse(brush, 2, 2, 28, 28);
            }
        }

        // Handle dance: Bitmap.GetHicon() creates a GDI icon handle that the caller
        // owns. Icon.FromHandle wraps that handle WITHOUT taking ownership, so the
        // wrapper must not outlive the handle. To produce a self-contained, cacheable
        // Icon we Clone() the wrapper (the clone owns its own internal copy), then
        // DestroyIcon() the temporary handle to avoid leaking it. The bitmap/graphics
        // are disposed by the using blocks above.
        IntPtr hicon = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(hicon).Clone();
        }
        finally
        {
            DestroyIcon(hicon);
        }
    }

    /// <summary>
    /// Releases the temporary GDI icon handle produced by <see cref="Bitmap.GetHicon"/>.
    /// </summary>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr hIcon);
}
