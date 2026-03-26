using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SnippetManager.Models;
using SnippetManager.ViewModels;
using Point           = System.Windows.Point;
using Rect            = System.Windows.Rect;
using DragEventArgs   = System.Windows.DragEventArgs;
using DragDropEffects = System.Windows.DragDropEffects;
using DataObject      = System.Windows.DataObject;
using MouseEventArgs  = System.Windows.Input.MouseEventArgs;

namespace SnippetManager.Views;

public partial class ManageWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly ManageViewModel _vm;

    // â”€â”€ Drag state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private Point        _dragStartPoint;
    private TextSnippet? _draggedSnippet;
    private Border?      _draggedBorder;
    private bool         _isDragging;
    private int          _dropTargetIndex = -1;

    private const double DragThreshold = 6.0;

    public ManageWindow()
    {
        InitializeComponent();

        _vm = new ManageViewModel(App.Current2.SnippetService);
        _vm.AddRequested  += OnAddRequested;
        _vm.EditRequested += OnEditRequested;
        DataContext = _vm;

        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);

        SnippetList.SizeChanged += (_, e) =>
            DropIndicator.Width = Math.Max(0, e.NewSize.Width);
    }

    // â”€â”€ Toolbar â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void Add_Click(object sender, RoutedEventArgs e) =>
        _vm.AddCommand.Execute(null);

    private void Settings_Click(object sender, RoutedEventArgs e) =>
        App.Current2.ShowSettingsWindow();

    // â”€â”€ CRUD â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void OnAddRequested(object? sender, EventArgs e)
    {
        var dlg = new EditSnippetWindow(EditSnippetViewModel.ForNew()) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            App.Current2.SnippetService.Add(dlg.ResultSnippet!);
            _vm.Reload();
        }
    }

    private void OnEditRequested(object? sender, TextSnippet snippet)
    {
        var dlg = new EditSnippetWindow(EditSnippetViewModel.ForEdit(snippet)) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            App.Current2.SnippetService.Update(dlg.ResultSnippet!);
            _vm.Reload();
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // Drag-and-drop
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    private void Card_MouseLeftButtonDown(object sender,
        System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not Border border) return;

        // Only start drag from the handle column (leftmost 36 px)
        if (e.GetPosition(border).X > 36) return;

        _dragStartPoint = e.GetPosition(SnippetList);
        _draggedBorder  = border;
        _draggedSnippet = border.DataContext as TextSnippet;
        _isDragging     = false;
    }

    private void Card_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedSnippet == null || e.LeftButton != MouseButtonState.Pressed) return;

        var delta = e.GetPosition(SnippetList) - _dragStartPoint;
        if (_isDragging ||
            !(Math.Abs(delta.X) > DragThreshold || Math.Abs(delta.Y) > DragThreshold)) return;

        _isDragging = true;
        if (_draggedBorder != null) _draggedBorder.Opacity = 0.45;

        DragDrop.DoDragDrop(
            SnippetList,
            new DataObject("TextSnippet", _draggedSnippet),
            DragDropEffects.Move);

        // Cleanup after drop (or cancel)
        if (_draggedBorder != null) _draggedBorder.Opacity = 1.0;
        HideDropIndicator();
        _draggedSnippet = null;
        _draggedBorder  = null;
        _isDragging     = false;
    }

    private void Card_MouseLeftButtonUp(object sender,
        System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_draggedBorder != null) _draggedBorder.Opacity = 1.0;
        _draggedSnippet = null;
        _draggedBorder  = null;
        _isDragging     = false;
    }

    private void SnippetList_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("TextSnippet"))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;

        var (idx, y)     = GetInsertionInfo(e.GetPosition(SnippetList).Y);
        _dropTargetIndex = idx;
        ShowDropIndicator(y);
    }

    private void SnippetList_DragLeave(object sender, DragEventArgs e) =>
        HideDropIndicator();

    private void SnippetList_Drop(object sender, DragEventArgs e)
    {
        HideDropIndicator();
        if (!e.Data.GetDataPresent("TextSnippet")) return;

        var dropped = e.Data.GetData("TextSnippet") as TextSnippet;
        if (dropped == null || _dropTargetIndex < 0) return;

        _vm.Reorder(dropped.Id, _dropTargetIndex);
        e.Handled = true;
    }

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private (int Index, double Y) GetInsertionInfo(double mouseY)
    {
        var items = _vm.Snippets;
        if (items.Count == 0) return (0, 0);

        for (int i = 0; i < items.Count; i++)
        {
            if (SnippetList.ItemContainerGenerator
                           .ContainerFromIndex(i) is not FrameworkElement el) continue;

            var b = el.TransformToAncestor(SnippetList)
                      .TransformBounds(new Rect(0, 0, el.ActualWidth, el.ActualHeight));

            if (mouseY < b.Top + b.Height / 2)
                return (i, b.Top);
        }

        // Below last item
        if (SnippetList.ItemContainerGenerator
                       .ContainerFromIndex(items.Count - 1) is FrameworkElement last)
        {
            var b = last.TransformToAncestor(SnippetList)
                        .TransformBounds(new Rect(0, 0, last.ActualWidth, last.ActualHeight));
            return (items.Count, b.Bottom);
        }

        return (items.Count, mouseY);
    }

    private void ShowDropIndicator(double y)
    {
        Canvas.SetTop(DropIndicator, y - 1);
        DropIndicator.Visibility = Visibility.Visible;
    }

    private void HideDropIndicator()
    {
        DropIndicator.Visibility = Visibility.Collapsed;
        _dropTargetIndex = -1;
    }
}
