using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SnippetManager.Models;
using SnippetManager.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SnippetManager.Views;

public partial class PickerWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly PickerViewModel _vm;
    private readonly DispatcherTimer _sizeSaveTimer;
    private bool _suppressDeactivated;

    public PickerWindow()
    {
        InitializeComponent();

        _vm = new PickerViewModel(App.Current2.SnippetService);
        _vm.SnippetSelected += OnSnippetSelected;
        DataContext = _vm;

        _sizeSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(350)
        };
        _sizeSaveTimer.Tick += (_, _) => PersistPickerSize();

        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);
        Loaded += (_, _) => FocusSearch();
    }

    public void FocusSearch()
    {
        _vm.Reload();
        SearchBox.Clear();
        SearchBox.Focus();
    }

    private async void OnSnippetSelected(object? sender, TextSnippet snippet)
    {
        Hide();
        await App.Current2.PasteService.PasteTextAsync(snippet.Content);
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        if (!_suppressDeactivated)
            Hide();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || WindowState != WindowState.Normal)
            return;

        _sizeSaveTimer.Stop();
        _sizeSaveTimer.Start();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Hide();
                e.Handled = true;
                break;

            case Key.N when Keyboard.Modifiers == ModifierKeys.Control:
                OpenNewSnippet();
                e.Handled = true;
                break;

            case Key.Enter:
                var first = _vm.Items.FirstOrDefault();
                if (first is not null) OnSnippetSelected(this, first);
                e.Handled = true;
                break;
        }
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Down) return;

        if (SnippetList.ItemContainerGenerator.ContainerFromIndex(0) is UIElement el)
            el.Focus();
        e.Handled = true;
    }

    private void NewSnippet_Click(object sender, RoutedEventArgs e) =>
        OpenNewSnippet();

    private void Manage_Click(object sender, RoutedEventArgs e)
    {
        _suppressDeactivated = true;
        Hide();
        _suppressDeactivated = false;
        App.Current2.ShowManageWindow();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        _suppressDeactivated = true;
        Hide();
        _suppressDeactivated = false;
        App.Current2.ShowSettingsWindow();
    }

    private void OpenNewSnippet()
    {
        _suppressDeactivated = true;

        var dlg = new EditSnippetWindow(EditSnippetViewModel.ForNew())
        {
            Owner = this
        };
        bool? result = dlg.ShowDialog();

        _suppressDeactivated = false;

        if (result == true)
        {
            App.Current2.SnippetService.Add(dlg.ResultSnippet!);
            _vm.Reload();
        }
    }

    private void PersistPickerSize()
    {
        _sizeSaveTimer.Stop();

        var settings = App.Current2.SettingsService.Settings;
        settings.PickerWidth = Math.Clamp(ActualWidth, 320, 900);
        settings.PickerHeight = Math.Clamp(ActualHeight, 300, 900);
        App.Current2.SettingsService.Save();
    }
}
