using System.Diagnostics;
using Gnab.Settings;
using Gnab.UI;

namespace Gnab.Editing;

public enum EditorLaunchResult
{
    Launched,
    NotConfigured,
    Failed
}

public static class EditorLauncher
{
    public static EditorLaunchResult OpenBlank(AppSettings settings)
    {
        if (settings.Editor == EditorChoice.None ||
            (settings.Editor == EditorChoice.Custom && string.IsNullOrWhiteSpace(settings.CustomEditorPath)))
        {
            return EditorLaunchResult.NotConfigured;
        }

        Process? process;
        try
        {
            var target = settings.Editor switch
            {
                EditorChoice.Paint => "mspaint.exe",
                EditorChoice.Photos => "ms-photos:",
                _ => settings.CustomEditorPath
            };
            process = Process.Start(new ProcessStartInfo(target)
            {
                UseShellExecute = true,
                // Windows can look for a bare name like mspaint.exe in the current folder first, which could
                // be a downloads folder holding an impostor. Paint has no fixed path to use instead (it's a
                // Store app now), so search from System32, which only an administrator can write to.
                WorkingDirectory = Path.IsPathFullyQualified(target) ? "" : Environment.SystemDirectory
            });
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex);
            return EditorLaunchResult.Failed;
        }

        // Null means Windows handed the request to an already-running app (normal for Photos): it did
        // open, there's just no process to paste into.
        if (process == null) return EditorLaunchResult.Launched;

        var thread = new Thread(() => PasteIntoWindow(process))
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return EditorLaunchResult.Launched;
    }

    private static void PasteIntoWindow(Process process)
    {
        using (process)
        {
            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(10);
                var handle = IntPtr.Zero;
                while (DateTime.UtcNow < deadline)
                {
                    process.Refresh();
                    if (process.HasExited) return;

                    handle = process.MainWindowHandle;
                    if (handle != IntPtr.Zero) break;

                    Thread.Sleep(150);
                }

                if (handle == IntPtr.Zero) return;

                Thread.Sleep(400);
                ForegroundHelper.SetForegroundWindow(handle);
                Thread.Sleep(150);

                // Windows can refuse the focus change, or the user may have clicked elsewhere. Pasting anyway
                // would drop the screenshot into whatever has focus, e.g. an open chat.
                if (ForegroundHelper.IsForegroundProcess(process.Id)) SendKeys.SendWait("^v");
            }
            catch
            {
                // Best-effort: if the target app never gets focus or ignores the paste, the user still has
                // the image on the clipboard to paste manually.
            }
        }
    }
}
