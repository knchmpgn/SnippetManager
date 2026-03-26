namespace SnippetManager.Models;

public class TextSnippet
{
    public Guid     Id         { get; set; } = Guid.NewGuid();
    public string   Title      { get; set; } = string.Empty;
    public string   Content    { get; set; } = string.Empty;
    public int      SortOrder  { get; set; } = int.MaxValue;
    public DateTime CreatedAt  { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;

    public string Preview =>
        string.IsNullOrWhiteSpace(Content)
            ? string.Empty
            : Content.Split('\n', StringSplitOptions.RemoveEmptyEntries)[0].Trim();
}
