namespace Gnab;

internal static class ErrorLog
{
    /// <summary>Appends to %AppData%\Gnab\error.log.</summary>
    public static void Write(Exception? ex)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Gnab");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "error.log"), $"{DateTime.Now:u} {ex}\n\n");
        }
        catch
        {
            // Logging is best-effort; never let a logging failure cascade.
        }
    }
}
