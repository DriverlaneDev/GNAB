using System.Runtime.InteropServices;
using Gnab.Settings;

namespace Gnab.Hotkeys;

public sealed class HotkeyManager : NativeWindow, IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int WmHotkey = 0x0312;

    private readonly Dictionary<int, Action> _actions = new();

    public HotkeyManager() => CreateHandle(new CreateParams());

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && _actions.TryGetValue(m.WParam.ToInt32(), out var action))
        {
            action();
        }

        base.WndProc(ref m);
    }

    // A bare NativeWindow swallows anything thrown inside WndProc (only Control forwards it), so
    // without this a failure in a hotkey-triggered capture vanishes without even being logged.
    protected override void OnThreadException(Exception e) => Application.OnThreadException(e);

    /// <summary>
    /// Registers a hotkey under a caller-supplied stable id. Reusing the same id on a later call
    /// replaces any previous registration for that id (this is how RegisterHotKey behaves for a
    /// given hWnd+id pair), so re-registration is safe even if a prior UnregisterHotKey silently failed.
    /// </summary>
    public bool Register(int id, HotkeyCombo combo, Action action)
    {
        if (!RegisterHotKey(Handle, id, (uint)combo.Modifiers, (uint)combo.Key)) return false;
        _actions[id] = action;
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _actions.Keys)
        {
            UnregisterHotKey(Handle, id);
        }

        _actions.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
