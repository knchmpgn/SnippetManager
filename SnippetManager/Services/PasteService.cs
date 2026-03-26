using System.Runtime.InteropServices;
using System.Windows;
using SnippetManager.Helpers;
using Clipboard = System.Windows.Clipboard;

namespace SnippetManager.Services;

/// <summary>
/// Captures the active window/caret, then pastes a snippet into it.
/// </summary>
public sealed class PasteService
{
    private IntPtr _targetHwnd;
    private uint   _targetThreadId;

    // â”€â”€ Capture â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// Call immediately when the hotkey fires (before the picker appears).
    /// Snapshots the foreground window and its thread id.
    /// </summary>
    public void CaptureTargetWindow()
    {
        _targetHwnd     = NativeMethods.GetForegroundWindow();
        _targetThreadId = NativeMethods.GetWindowThreadProcessId(_targetHwnd, out _);
    }

    // â”€â”€ Paste â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// Sets the clipboard and synthesises Ctrl+V into the previously captured window.
    /// Must be called from the WPF UI thread.
    /// </summary>
    public async Task PasteTextAsync(string text)
    {
        if (_targetHwnd == IntPtr.Zero) return;

        // 1. Put text on the clipboard (must be on STA/UI thread â€” we are).
        Clipboard.SetText(text);

        // 2. Allow our process to steal the foreground despite Windows
        //    focus-lock rules, then briefly yield so the picker finishes hiding.
        NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY);
        await Task.Delay(80);

        // 3. Attach our input queue to the target thread so SetForegroundWindow
        //    is guaranteed to succeed regardless of the foreground lock.
        uint ownThread = NativeMethods.GetCurrentThreadId();
        bool attached  = _targetThreadId != 0
                      && _targetThreadId != ownThread
                      && NativeMethods.AttachThreadInput(ownThread, _targetThreadId, true);

        NativeMethods.SetForegroundWindow(_targetHwnd);

        if (attached)
            NativeMethods.AttachThreadInput(ownThread, _targetThreadId, false);

        // 4. Give the OS time to complete the window activation.
        await Task.Delay(120);

        // 5. Send Ctrl+V via SendInput (works for all standard apps).
        SendCtrlV();
    }

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static void SendCtrlV()
    {
        var inputs = new NativeMethods.INPUT[]
        {
            KeyDown(NativeMethods.VK_CONTROL),
            KeyDown(NativeMethods.VK_V),
            KeyUp  (NativeMethods.VK_V),
            KeyUp  (NativeMethods.VK_CONTROL),
        };
        NativeMethods.SendInput((uint)inputs.Length, inputs,
            Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static NativeMethods.INPUT KeyDown(ushort vk) => new()
    {
        Type = NativeMethods.INPUT_KEYBOARD,
        U    = new NativeMethods.InputUnion
        {
            Keyboard = new NativeMethods.KEYBDINPUT { VirtualKey = vk }
        }
    };

    private static NativeMethods.INPUT KeyUp(ushort vk) => new()
    {
        Type = NativeMethods.INPUT_KEYBOARD,
        U    = new NativeMethods.InputUnion
        {
            Keyboard = new NativeMethods.KEYBDINPUT
            {
                VirtualKey = vk,
                Flags      = NativeMethods.KEYEVENTF_KEYUP
            }
        }
    };
}
