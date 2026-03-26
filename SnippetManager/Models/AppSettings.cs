namespace SnippetManager.Models;

public enum PickerOpenPosition
{
    NearTextCursor = 0,
    NearMouseCursor = 1,
    CenterScreen = 2,
    TopLeft = 3,
    TopRight = 4,
    BottomLeft = 5,
    BottomRight = 6
}

/// <summary>User preferences saved to Data\\settings.json next to the executable.</summary>
public class AppSettings
{
    // Default: Ctrl + Alt + V
    public uint   HotkeyModifiers     { get; set; } = 0x0002 | 0x0001;
    public uint   HotkeyVirtualKey    { get; set; } = 0x56;
    public string HotkeyDisplayString { get; set; } = "Ctrl + Alt + V";

    /// <summary>When true the system tray icon is hidden (app is only accessible via hotkey).</summary>
    public bool HideTrayIcon { get; set; } = false;

    /// <summary>When true a registry run-key launches the app at Windows logon.</summary>
    public bool StartWithWindows { get; set; } = false;

    /// <summary>Controls where the snippet picker opens when the hotkey is pressed.</summary>
    public PickerOpenPosition PickerOpenPosition { get; set; } = PickerOpenPosition.NearTextCursor;

    /// <summary>The width of the picker window in WPF device-independent pixels.</summary>
    public double PickerWidth { get; set; } = 420;

    /// <summary>The height of the picker window in WPF device-independent pixels.</summary>
    public double PickerHeight { get; set; } = 580;
}
