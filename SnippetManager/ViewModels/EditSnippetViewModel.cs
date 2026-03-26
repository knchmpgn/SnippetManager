using SnippetManager.Models;

namespace SnippetManager.ViewModels;

public sealed class EditSnippetViewModel : BaseViewModel
{
    private string _title   = string.Empty;
    private string _content = string.Empty;

    public string Title
    {
        get => _title;
        set { SetProp(ref _title, value); OnPropertyChanged(nameof(CanSave)); }
    }

    public string Content
    {
        get => _content;
        set { SetProp(ref _content, value); OnPropertyChanged(nameof(CanSave)); }
    }

    public bool CanSave =>
        !string.IsNullOrWhiteSpace(Title) &&
        !string.IsNullOrWhiteSpace(Content);

    public bool IsEditing { get; private set; }

    private Guid _existingId    = Guid.NewGuid();
    private int  _existingOrder = int.MaxValue;

    public static EditSnippetViewModel ForNew() => new();

    public static EditSnippetViewModel ForEdit(TextSnippet s) => new()
    {
        Title          = s.Title,
        Content        = s.Content,
        IsEditing      = true,
        _existingId    = s.Id,
        _existingOrder = s.SortOrder,
    };

    public TextSnippet ToSnippet() => new()
    {
        Id         = _existingId,
        Title      = Title.Trim(),
        Content    = Content,
        SortOrder  = _existingOrder,
        ModifiedAt = DateTime.Now,
    };
}
