using System.Collections.ObjectModel;
using System.Windows.Input;
using SnippetManager.Helpers;
using SnippetManager.Models;
using SnippetManager.Services;

namespace SnippetManager.ViewModels;

public sealed class PickerViewModel : BaseViewModel
{
    private readonly SnippetService _svc;

    private string _search = string.Empty;
    public string Search
    {
        get => _search;
        set { SetProp(ref _search, value); ApplyFilter(); }
    }

    private ObservableCollection<TextSnippet> _items = [];
    public ObservableCollection<TextSnippet> Items
    {
        get => _items;
        private set
        {
            SetProp(ref _items, value);
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasItems));
        }
    }

    public bool IsEmpty  => _items.Count == 0;
    public bool HasItems => _items.Count > 0;

    public ICommand SelectCommand { get; }

    public event EventHandler<TextSnippet>? SnippetSelected;

    public PickerViewModel(SnippetService svc)
    {
        _svc          = svc;
        SelectCommand = new RelayCommand<TextSnippet>(s =>
        {
            if (s is not null) SnippetSelected?.Invoke(this, s);
        });
        Reload();
    }

    public void Reload()
    {
        _search = string.Empty;
        OnPropertyChanged(nameof(Search));
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        // GetAll() already returns pinned-first then by SortOrder
        var all = _svc.GetAll();
        var q   = _search.Trim();

        var filtered = string.IsNullOrEmpty(q)
            ? all
            : all.Where(s =>
                s.Title  .Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.Content.Contains(q, StringComparison.OrdinalIgnoreCase));

        Items = new ObservableCollection<TextSnippet>(filtered);
    }
}
