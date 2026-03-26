using System.Windows;
using System.Windows.Input;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SnippetManager.Views;

public partial class RenameDialog : Wpf.Ui.Controls.FluentWindow
{
    public string NewName => NameBox.Text.Trim();

    public RenameDialog(string currentName)
    {
        InitializeComponent();
        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);
        Loaded += (_, _) =>
        {
            NameBox.Text = currentName;
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(NewName))
            DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)  { Rename_Click(this, new()); e.Handled = true; }
        if (e.Key == Key.Escape) { DialogResult = false; e.Handled = true; }
    }
}
