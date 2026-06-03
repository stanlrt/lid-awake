namespace LidAwake;

/// <summary>
/// Minimal errors-only file logger. Appends a timestamped line to
/// <c>%LOCALAPPDATA%\lid-awake\log.txt</c>. Never throws — logging failures are swallowed.
/// </summary>
public static class ErrorLog
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "lid-awake",
        "log.txt");

    /// <summary>Appends one error line. Optionally includes exception detail.</summary>
    public static void Write(string message, Exception? exception = null)
    {
        try
        {
            string? dir = Path.GetDirectoryName(LogPath);
            if (dir is not null)
            {
                Directory.CreateDirectory(dir);
            }

            string detail = exception is null ? string.Empty : " :: " + exception;
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{detail}{Environment.NewLine}";
            File.AppendAllText(LogPath, line);
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
