namespace Gnab;

internal static class AppInfo
{
    /// <summary>
    /// Version string for display, e.g. "1.0.2". Read from the assembly rather than hardcoded so it
    /// always matches the &lt;Version&gt; in the csproj and can't silently drift from the release tag.
    /// The split strips build metadata the SDK appends (e.g. "1.0.2+9a3f2c1").
    /// </summary>
    public static string Version { get; } = Application.ProductVersion.Split('+')[0];

    /// <summary>%AppData%\Gnab, home of settings.json and error.log.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Gnab");
}
