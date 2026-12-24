namespace Gnab.UI;

public static class IconFactory
{
    public static Icon CreateTrayIcon()
    {
        using var stream = typeof(IconFactory).Assembly.GetManifestResourceStream("gnab.ico");
        return stream == null ? SystemIcons.Application : new Icon(stream);
    }
}
