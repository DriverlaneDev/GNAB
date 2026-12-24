using System.Runtime.InteropServices;

namespace Gnab.UI;

internal static class ForegroundHelper
{
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int processId);

    public static void ForceForeground(Form form)
    {
        form.Activate();
        SetForegroundWindow(form.Handle);
    }

    public static bool IsForegroundProcess(int processId)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var foregroundId);
        return foregroundId == processId;
    }
}
