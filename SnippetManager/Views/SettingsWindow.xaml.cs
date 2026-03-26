using System.Text;
using System.Windows;
using System.Windows.Input;
using SnippetManager.Helpers;
using SnippetManager.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox   = System.Windows.MessageBox;

namespace SnippetManager.Views;

public partial class SettingsWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly SettingsViewModel _vm;

    public SettingsWindow()
    {
        InitializeComponent();

        _vm = new SettingsViewModel(App.Current2.SettingsService);
        _vm.Saved += OnSaved;
        DataContext = _vm;

        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);
    }

    // â”€â”€ Hotkey capture â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void ListenBtn_Click(object sender, RoutedEventArgs e)
    {
        _vm.Listening     = true;
        ListenBtn.Content = "Waiting...";
        PreviewKeyDown   += OnPreviewKeyDownCapture;
    }

    private void OnPreviewKeyDownCapture(object sender, KeyEventArgs e)
    {
        e.Handled = true;

        // Resolve System key (e.g. Alt combinations report Key.System)
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Skip standalone modifier presses and wait for a real key
        if (IsModifierOnly(key)) return;

        // Build modifier mask.
        // IMPORTANT: check LWin/RWin via Keyboard.IsKeyDown because
        // Keyboard.Modifiers does not reliably include ModifierKeys.Windows.
        uint mods = 0;
        var mod = Keyboard.Modifiers;
        if (mod.HasFlag(ModifierKeys.Control))               mods |= NativeMethods.MOD_CONTROL;
        if (mod.HasFlag(ModifierKeys.Alt))                   mods |= NativeMethods.MOD_ALT;
        if (mod.HasFlag(ModifierKeys.Shift))                 mods |= NativeMethods.MOD_SHIFT;
        if (Keyboard.IsKeyDown(Key.LWin) ||
            Keyboard.IsKeyDown(Key.RWin))                    mods |= NativeMethods.MOD_WIN;

        // Require at least one modifier to avoid bare-key hotkeys
        if (mods == 0) return;

        uint   vk      = (uint)KeyInterop.VirtualKeyFromKey(key);
        string display = BuildDisplayString(mods, key);

        PreviewKeyDown   -= OnPreviewKeyDownCapture;
        ListenBtn.Content = "Change";

        _vm.ApplyCapture(mods, vk, display);
    }

    // â”€â”€ Save / Cancel â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void Save_Click(object sender, RoutedEventArgs e) { /* handled by SaveCommand */ }

    private void OnSaved(object? sender, (uint Mods, uint Vk) combo)
    {
        // Re-register hotkey
        App.Current2.HotkeyService.UnregisterHotkey();
        bool ok = App.Current2.HotkeyService.RegisterHotkey(combo.Mods, combo.Vk);

        if (!ok)
        {
            MessageBox.Show(
                "Could not register that hotkey - another application may be using it.\n" +
                "Try a different combination.",
                "Hotkey Conflict",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        // Apply Start-with-Windows registry entry
        App.Current2.ApplyStartWithWindows(_vm.StartWithWindows);

        // Apply tray icon visibility
        App.Current2.ApplyTrayIconVisibility(!_vm.HideTrayIcon);

        App.Current2.UpdateTrayTooltip();
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private static bool IsModifierOnly(Key key) => key is
        Key.LeftCtrl  or Key.RightCtrl  or
        Key.LeftAlt   or Key.RightAlt   or
        Key.LeftShift or Key.RightShift or
        Key.LWin      or Key.RWin       or
        Key.System    or Key.None;

    private static string BuildDisplayString(uint mods, Key key)
    {
        var sb = new StringBuilder();
        if ((mods & NativeMethods.MOD_CONTROL) != 0) sb.Append("Ctrl + ");
        if ((mods & NativeMethods.MOD_WIN)     != 0) sb.Append("Win + ");
        if ((mods & NativeMethods.MOD_ALT)     != 0) sb.Append("Alt + ");
        if ((mods & NativeMethods.MOD_SHIFT)   != 0) sb.Append("Shift + ");

        sb.Append(key switch
        {
            >= Key.F1 and <= Key.F24 => key.ToString(),
            Key.Space                => "Space",
            Key.Insert               => "Insert",
            Key.Delete               => "Delete",
            Key.Home                 => "Home",
            Key.End                  => "End",
            Key.PageUp               => "Page Up",
            Key.PageDown             => "Page Down",
            Key.OemSemicolon         => ";",
            Key.OemComma             => ",",
            Key.OemPeriod            => ".",
            Key.OemQuestion          => "/",
            Key.OemTilde             => "`",
            Key.OemOpenBrackets      => "[",
            Key.OemCloseBrackets     => "]",
            Key.OemPipe              => "\\",
            Key.OemQuotes            => "'",
            Key.OemMinus             => "-",
            Key.OemPlus              => "=",
            _                        => key.ToString(),
        });

        return sb.ToString();
    }
}
