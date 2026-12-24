namespace Gnab;

internal static class ErrorLog
{
    private const long MaxBytes = 1024 * 1024;

    /// <summary>
    /// Appends to %AppData%\Gnab\error.log. Past 1 MB the log rolls over to error.old.log, replacing the
    /// previous one, so a recurring error can't grow it forever.
    /// </summary>
    public static void Write(Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(AppInfo.DataFolder);
            var log = new FileInfo(Path.Combine(AppInfo.DataFolder, "error.log"));
            if (log.Exists && log.Length > MaxBytes)
            {
                File.Move(log.FullName, Path.Combine(AppInfo.DataFolder, "error.old.log"), overwrite: true);
            }

            File.AppendAllText(log.FullName, $"{DateTime.Now:u} {ex}\n\n");
        }
        catch
        {
            // Logging is best-effort; never let a logging failure cascade.
        }
    }
}
