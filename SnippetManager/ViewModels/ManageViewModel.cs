using System.Collections.ObjectModel;
using System.Windows.Input;
using SnippetManager.Helpers;
using SnippetManager.Models;
using SnippetManager.Services;

namespace SnippetManager.ViewModels;

public sealed class ManageViewModel : BaseViewModel
{
    private readonly SnippetService _svc;

    private ObservableCollection<TextSnippet> _snippets = [];
    public ObservableCollection<TextSnippet> Snippets
    {
        get => _snippets;
        private set => SetProp(ref _snippets, value);
    }

    public ICommand AddCommand    { get; }
    public ICommand EditCommand   { get; }
    public ICommand DeleteCommand { get; }

    public event EventHandler?              AddRequested;
    public event EventHandler<TextSnippet>? EditRequested;

    public ManageViewModel(SnippetService svc)
    {
        _svc = svc;

        AddCommand = new RelayCommand(() =>
            AddRequested?.Invoke(this, EventArgs.Empty));

        EditCommand = new RelayCommand<TextSnippet>(s =>
        {
            if (s is not null) EditRequested?.Invoke(this, s);
        });

        DeleteCommand = new RelayCommand<TextSnippet>(s =>
        {
            if (s is null) return;
            _svc.Delete(s.Id);
            Reload();
        });

        Reload();
    }

    public void Reload() =>
        Snippets = new ObservableCollection<TextSnippet>(_svc.GetAll());

    public void Reorder(Guid id, int newIndex)
    {
        _svc.Reorder(id, newIndex);
        Reload();
    }
}
