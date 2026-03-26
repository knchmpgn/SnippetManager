using System.Windows.Interop;
using SnippetManager.Helpers;

namespace SnippetManager.Services;

/// <summary>
/// Registers a system-wide hotkey using a self-owned HWND_MESSAGE window
/// created via <see cref="HwndSource"/>. No external WPF window required.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    // Win32 constant for a message-only window parent
    private static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

    private const int HotkeyId = 0x3412;

    private HwndSource? _source;
    private bool        _registered;

    public event EventHandler? HotkeyPressed;

    /// <summary>
    /// Creates the internal message-only window. Call once from OnStartup.
    /// </summary>
    public void Initialize()
    {
        var param = new HwndSourceParameters("SnippetManager_HotkeyWindow")
        {
            ParentWindow        = HWND_MESSAGE,
            WindowStyle         = 0,
            ExtendedWindowStyle = 0,
            PositionX           = 0,
            PositionY           = 0,
            Width               = 0,
            Height              = 0,
        };

        _source = new HwndSource(param);
        _source.AddHook(WndProc);
    }

    /// <summary>Registers the hotkey. Returns false if another app owns it.</summary>
    public bool RegisterHotkey(uint modifiers, uint virtualKey)
    {
        if (_source == null) return false;

        UnregisterHotkey();
        _registered = NativeMethods.RegisterHotKey(
            _source.Handle,
            HotkeyId,
            modifiers | NativeMethods.MOD_NOREPEAT,
            virtualKey);
        return _registered;
    }

    public void UnregisterHotkey()
    {
        if (!_registered || _source == null) return;
        NativeMethods.UnregisterHotKey(_source.Handle, HotkeyId);
        _registered = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam,
                           IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterHotkey();
        _source?.RemoveHook(WndProc);
        _source?.Dispose();
        _source = null;
    }
}
