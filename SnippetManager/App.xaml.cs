using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using Microsoft.Win32;
using SnippetManager.Helpers;
using SnippetManager.Models;
using SnippetManager.Services;
using SnippetManager.Views;

namespace SnippetManager;

public partial class App : System.Windows.Application
{
    internal SnippetService SnippetService { get; private set; } = null!;
    internal SettingsService SettingsService { get; private set; } = null!;
    internal HotkeyService HotkeyService { get; private set; } = null!;
    internal PasteService PasteService { get; private set; } = null!;

    private PickerWindow? _pickerWindow;
    private ManageWindow? _manageWindow;

    private NotifyIcon _trayIcon = null!;

    private const string RegistryRunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string RegistryAppName = "SnippetManager";
    private const double MinPickerWidth = 320;
    private const double MinPickerHeight = 300;
    private const double MaxPickerSize = 900;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var systemTheme = Wpf.Ui.Appearance.ApplicationThemeManager.GetSystemTheme();
        var appTheme = systemTheme == Wpf.Ui.Appearance.SystemTheme.Dark
            ? Wpf.Ui.Appearance.ApplicationTheme.Dark
            : Wpf.Ui.Appearance.ApplicationTheme.Light;
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(appTheme);

        Wpf.Ui.Appearance.ApplicationAccentColorManager.Apply(
            System.Windows.Media.Color.FromRgb(15, 15, 15),
            appTheme,
            false);

        SnippetService = new SnippetService();
        SettingsService = new SettingsService();
        PasteService = new PasteService();
        HotkeyService = new HotkeyService();

        HotkeyService.Initialize();
        HotkeyService.HotkeyPressed += OnHotkeyPressed;

        var s = SettingsService.Settings;
        bool ok = HotkeyService.RegisterHotkey(s.HotkeyModifiers, s.HotkeyVirtualKey);

        SetupTrayIcon();

        if (!ok)
            ShowBalloon("SnippetManager",
                $"Could not register hotkey {s.HotkeyDisplayString}.\n" +
                "Another app may be using it. Change it in Settings.",
                ToolTipIcon.Warning);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        PasteService.CaptureTargetWindow();
        ShowPickerWindow();
    }

    internal void ShowPickerWindow()
    {
        if (_pickerWindow == null || !_pickerWindow.IsLoaded)
            _pickerWindow = new PickerWindow();

        var settings = SettingsService.Settings;
        var pickerWidth = Math.Clamp(settings.PickerWidth, MinPickerWidth, MaxPickerSize);
        var pickerHeight = Math.Clamp(settings.PickerHeight, MinPickerHeight, MaxPickerSize);
        var (wx, wy) = CalculatePickerPosition(settings.PickerOpenPosition, pickerWidth, pickerHeight);

        _pickerWindow.Width = pickerWidth;
        _pickerWindow.Height = pickerHeight;
        _pickerWindow.Left = wx;
        _pickerWindow.Top = wy;
        _pickerWindow.Show();
        _pickerWindow.Activate();
        _pickerWindow.FocusSearch();
    }

    private static (double X, double Y) CalculatePickerPosition(
        PickerOpenPosition openPosition,
        double pickerWidth,
        double pickerHeight)
    {
        NativeMethods.GetCursorPos(out var cursorPoint);

        bool gotCaret = false;
        int anchorX = cursorPoint.X;
        int anchorY = cursorPoint.Y;

        if (openPosition == PickerOpenPosition.NearTextCursor)
            gotCaret = TryGetCaretAnchor(out anchorX, out anchorY);

        var screenPoint = openPosition == PickerOpenPosition.NearTextCursor && gotCaret
            ? new System.Drawing.Point(anchorX, anchorY)
            : new System.Drawing.Point(cursorPoint.X, cursorPoint.Y);
        var screen = Screen.FromPoint(screenPoint);
        var wa = screen.WorkingArea;

        double dpiScale = 1.0;
        try
        {
            using var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            dpiScale = g.DpiX / 96.0;
        }
        catch { }

        double waDipLeft = wa.Left / dpiScale;
        double waDipTop = wa.Top / dpiScale;
        double waDipRight = wa.Right / dpiScale;
        double waDipBottom = wa.Bottom / dpiScale;

        double ax = anchorX / dpiScale;
        double ay = anchorY / dpiScale;

        double wx;
        double wy;

        if (openPosition == PickerOpenPosition.CenterScreen)
        {
            wx = waDipLeft + ((waDipRight - waDipLeft - pickerWidth) / 2);
            wy = waDipTop + ((waDipBottom - waDipTop - pickerHeight) / 2);
        }
        else if (openPosition is PickerOpenPosition.TopLeft
            or PickerOpenPosition.TopRight
            or PickerOpenPosition.BottomLeft
            or PickerOpenPosition.BottomRight)
        {
            wx = openPosition is PickerOpenPosition.TopRight or PickerOpenPosition.BottomRight
                ? waDipRight - pickerWidth
                : waDipLeft;

            wy = openPosition is PickerOpenPosition.BottomLeft or PickerOpenPosition.BottomRight
                ? waDipBottom - pickerHeight
                : waDipTop;
        }
        else
        {
            if (ay + pickerHeight <= waDipBottom)
                wy = ay;
            else if (ay - pickerHeight >= waDipTop)
                wy = ay - pickerHeight;
            else
                wy = waDipBottom - pickerHeight;

            wx = ax;
            if (wx + pickerWidth > waDipRight)
                wx = waDipRight - pickerWidth;
            if (wx < waDipLeft)
                wx = waDipLeft;
        }

        if (wy + pickerHeight > waDipBottom)
            wy = waDipBottom - pickerHeight;
        if (wy < waDipTop)
            wy = waDipTop;

        return (wx, wy);
    }

    private static bool TryGetCaretAnchor(out int anchorX, out int anchorY)
    {
        anchorX = 0;
        anchorY = 0;

        var fgWnd = NativeMethods.GetForegroundWindow();
        if (fgWnd == IntPtr.Zero)
            return false;

        uint threadId = NativeMethods.GetWindowThreadProcessId(fgWnd, out _);
        var gti = new NativeMethods.GUITHREADINFO
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.GUITHREADINFO>()
        };

        if (!NativeMethods.GetGUIThreadInfo(threadId, ref gti) || gti.hwndCaret == IntPtr.Zero)
            return false;

        var topLeft = new NativeMethods.POINT
        {
            X = gti.rcCaret.Left,
            Y = gti.rcCaret.Top
        };
        var bottomLeft = new NativeMethods.POINT
        {
            X = gti.rcCaret.Left,
            Y = gti.rcCaret.Bottom
        };

        NativeMethods.ClientToScreen(gti.hwndCaret, ref topLeft);
        NativeMethods.ClientToScreen(gti.hwndCaret, ref bottomLeft);

        if (topLeft.X <= -9999 || topLeft.Y <= -9999 || gti.rcCaret.Bottom <= gti.rcCaret.Top)
            return false;

        anchorX = topLeft.X;
        anchorY = bottomLeft.Y + 4;
        return true;
    }

    internal void ShowManageWindow()
    {
        if (_manageWindow == null || !_manageWindow.IsLoaded)
            _manageWindow = new ManageWindow();
        _manageWindow.Show();
        _manageWindow.Activate();
    }

    internal void ShowSettingsWindow()
    {
        var w = new SettingsWindow();
        w.Show();
        w.Activate();
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new NotifyIcon
        {
            Text = "SnippetManager",
            Icon = LoadAppIcon(),
            Visible = !SettingsService.Settings.HideTrayIcon,
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Snippet Picker", null, (_, _) => ShowPickerWindow());
        menu.Items.Add("Manage Snippets", null, (_, _) => ShowManageWindow());
        menu.Items.Add("Settings", null, (_, _) => ShowSettingsWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => ShowPickerWindow();
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/app.ico");
            var streamInfo = GetResourceStream(uri);
            if (streamInfo != null)
                return new Icon(streamInfo.Stream);
        }
        catch { }

        return BuildFallbackIcon();
    }

    private static Icon BuildFallbackIcon()
    {
        using var bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = System.Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(System.Drawing.Color.Transparent);

        using var path = new GraphicsPath();
        const int R = 7;
        var rc = new Rectangle(1, 1, 30, 30);
        path.AddArc(rc.Left, rc.Top, R * 2, R * 2, 180, 90);
        path.AddArc(rc.Right - R * 2, rc.Top, R * 2, R * 2, 270, 90);
        path.AddArc(rc.Right - R * 2, rc.Bottom - R * 2, R * 2, R * 2, 0, 90);
        path.AddArc(rc.Left, rc.Bottom - R * 2, R * 2, R * 2, 90, 90);
        path.CloseFigure();

        using var bg = new SolidBrush(System.Drawing.Color.FromArgb(0, 103, 192));
        g.FillPath(bg, path);
        using var font = new System.Drawing.Font("Segoe UI", 9f,
            System.Drawing.FontStyle.Bold, GraphicsUnit.Point);
        g.DrawString("{ }", font, System.Drawing.Brushes.White, 2f, 8f);
        return Icon.FromHandle(bmp.GetHicon());
    }

    internal void UpdateTrayTooltip() =>
        _trayIcon.Text = "SnippetManager";

    internal void ApplyTrayIconVisibility(bool visible) =>
        _trayIcon.Visible = visible;

    internal void ApplyStartWithWindows(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryRunKey, writable: true);
            if (key == null) return;
            if (enable)
            {
                var exePath = Environment.ProcessPath
                           ?? Path.Combine(AppContext.BaseDirectory,
                               AppDomain.CurrentDomain.FriendlyName + ".exe");
                key.SetValue(RegistryAppName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(RegistryAppName, throwOnMissingValue: false);
            }
        }
        catch { }
    }

    private void ShowBalloon(string title, string msg, ToolTipIcon icon) =>
        _trayIcon?.ShowBalloonTip(4000, title, msg, icon);

    private void ExitApp()
    {
        HotkeyService.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        HotkeyService?.Dispose();
        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }

        base.OnExit(e);
    }

    internal static App Current2 => (App)Current;
}
