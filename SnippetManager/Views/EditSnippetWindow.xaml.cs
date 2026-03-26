using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using SnippetManager.Models;
using SnippetManager.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SnippetManager.Views;

public partial class EditSnippetWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly EditSnippetViewModel _vm;

    public TextSnippet? ResultSnippet { get; private set; }

    public EditSnippetWindow(EditSnippetViewModel vm)
    {
        InitializeComponent();
        _vm         = vm;
        DataContext = vm;
        TitleBarControl.Title = vm.IsEditing ? "Edit Snippet" : "New Snippet";
        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);

        if (vm.IsEditing)
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Loaded += (_, _) => TitleBox.Focus();
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Loaded += OnNewSnippetWindowLoaded;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.CanSave) return;
        ResultSnippet = _vm.ToSnippet();
        DialogResult  = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            { DialogResult = false; e.Handled = true; }
        else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            { Save_Click(this, new RoutedEventArgs()); e.Handled = true; }
    }

    private void OnNewSnippetWindowLoaded(object sender, RoutedEventArgs e)
    {
        const double margin = 16;

        var ownerHandle = Owner is not null
            ? new WindowInteropHelper(Owner).Handle
            : IntPtr.Zero;
        var screen = ownerHandle != IntPtr.Zero
            ? Screen.FromHandle(ownerHandle)
            : Screen.PrimaryScreen;

        if (screen is not null)
        {
            var workingArea = screen.WorkingArea;
            Left = workingArea.Right - ActualWidth - margin;
            Top = workingArea.Bottom - ActualHeight - margin;
        }

        TitleBox.Focus();
    }
}
