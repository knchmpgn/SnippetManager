using System.Windows.Input;
using SnippetManager.Helpers;
using SnippetManager.Models;
using SnippetManager.Services;

namespace SnippetManager.ViewModels;

public sealed class SettingsViewModel : BaseViewModel
{
    private readonly SettingsService _svc;

    private string _display = string.Empty;
    public string HotkeyDisplay
    {
        get => _display;
        set => SetProp(ref _display, value);
    }

    private uint _mods;
    private uint _vk;

    private bool _listening;
    public bool Listening
    {
        get => _listening;
        set
        {
            SetProp(ref _listening, value);
            OnPropertyChanged(nameof(ListenPrompt));
        }
    }

    public string ListenPrompt =>
        _listening ? "Press a key combination..." : HotkeyDisplay;

    private bool _hideTrayIcon;
    public bool HideTrayIcon
    {
        get => _hideTrayIcon;
        set => SetProp(ref _hideTrayIcon, value);
    }

    private bool _startWithWindows;
    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetProp(ref _startWithWindows, value);
    }

    private PickerOpenPosition _pickerOpenPosition;
    public PickerOpenPosition PickerOpenPosition
    {
        get => _pickerOpenPosition;
        set => SetProp(ref _pickerOpenPosition, value);
    }

    private double _pickerWidth;
    public double PickerWidth
    {
        get => _pickerWidth;
        set => SetProp(ref _pickerWidth, value);
    }

    private double _pickerHeight;
    public double PickerHeight
    {
        get => _pickerHeight;
        set => SetProp(ref _pickerHeight, value);
    }

    public ICommand SaveCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand ResetPickerWindowCommand { get; }

    public event EventHandler<(uint Mods, uint Vk)>? Saved;

    public SettingsViewModel(SettingsService svc)
    {
        _svc = svc;
        _mods = svc.Settings.HotkeyModifiers;
        _vk = svc.Settings.HotkeyVirtualKey;
        _display = svc.Settings.HotkeyDisplayString;
        _hideTrayIcon = svc.Settings.HideTrayIcon;
        _startWithWindows = svc.Settings.StartWithWindows;
        _pickerOpenPosition = svc.Settings.PickerOpenPosition;
        _pickerWidth = svc.Settings.PickerWidth;
        _pickerHeight = svc.Settings.PickerHeight;

        SaveCommand = new RelayCommand(Save, () => _vk != 0);
        ResetCommand = new RelayCommand(ResetHotkey);
        ResetPickerWindowCommand = new RelayCommand(ResetPickerWindow);
    }

    public void ApplyCapture(uint mods, uint vk, string display)
    {
        _mods = mods;
        _vk = vk;
        HotkeyDisplay = display;
        Listening = false;
    }

    private void Save()
    {
        _svc.Settings.HotkeyModifiers = _mods;
        _svc.Settings.HotkeyVirtualKey = _vk;
        _svc.Settings.HotkeyDisplayString = HotkeyDisplay;
        _svc.Settings.HideTrayIcon = HideTrayIcon;
        _svc.Settings.StartWithWindows = StartWithWindows;
        _svc.Settings.PickerOpenPosition = PickerOpenPosition;
        _svc.Settings.PickerWidth = Math.Clamp(PickerWidth, 320, 900);
        _svc.Settings.PickerHeight = Math.Clamp(PickerHeight, 300, 900);
        _svc.Save();
        Saved?.Invoke(this, (_mods, _vk));
    }

    private void ResetHotkey()
    {
        ApplyCapture(
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
            0x56,
            "Ctrl + Alt + V");
    }

    private void ResetPickerWindow()
    {
        PickerOpenPosition = PickerOpenPosition.NearTextCursor;
        PickerWidth = 420;
        PickerHeight = 580;
    }
}
