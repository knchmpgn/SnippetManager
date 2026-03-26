using System.IO;
using System.Text.Json;
using SnippetManager.Helpers;
using SnippetManager.Models;

namespace SnippetManager.Services;

public sealed class SnippetService
{
    private readonly string _filePath;
    private List<TextSnippet> _snippets = [];

    public SnippetService()
    {
        _filePath = AppPaths.SnippetsFilePath;
        Load();
        NormaliseSortOrders();
    }

    // Ã¢â€â‚¬Ã¢â€â‚¬ Read Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    public IReadOnlyList<TextSnippet> GetAll() =>
        _snippets.OrderBy(s => s.SortOrder).ToList().AsReadOnly();

    // Ã¢â€â‚¬Ã¢â€â‚¬ Write Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    public void Add(TextSnippet snippet)
    {
        snippet.CreatedAt  = DateTime.Now;
        snippet.ModifiedAt = DateTime.Now;
        snippet.SortOrder  = _snippets.Count > 0 ? _snippets.Max(s => s.SortOrder) + 1 : 0;
        _snippets.Add(snippet);
        Save();
    }

    public void Update(TextSnippet snippet)
    {
        var idx = _snippets.FindIndex(s => s.Id == snippet.Id);
        if (idx < 0) return;
        snippet.ModifiedAt = DateTime.Now;
        snippet.SortOrder  = _snippets[idx].SortOrder;   // preserve order
        _snippets[idx]     = snippet;
        Save();
    }

    public void Delete(Guid id)
    {
        _snippets.RemoveAll(s => s.Id == id);
        NormaliseSortOrders();
        Save();
    }

    /// <summary>Moves the snippet with <paramref name="id"/> to <paramref name="newIndex"/>
    /// in the sorted list and renumbers all SortOrder values.</summary>
    public void Reorder(Guid id, int newIndex)
    {
        var sorted = GetAll().ToList();
        var item   = sorted.FirstOrDefault(s => s.Id == id);
        if (item == null) return;

        sorted.Remove(item);
        newIndex = Math.Clamp(newIndex, 0, sorted.Count);
        sorted.Insert(newIndex, item);

        for (int i = 0; i < sorted.Count; i++)
        {
            var match = _snippets.FirstOrDefault(s => s.Id == sorted[i].Id);
            if (match != null) match.SortOrder = i;
        }
        Save();
    }

    // Ã¢â€â‚¬Ã¢â€â‚¬ Persistence Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    private static readonly JsonSerializerOptions _jsonOpts = new() { WriteIndented = true };

    private void Load()
    {
        if (!File.Exists(_filePath)) { SeedDefaults(); return; }
        try
        {
            var json  = File.ReadAllText(_filePath);
            _snippets = JsonSerializer.Deserialize<List<TextSnippet>>(json, _jsonOpts) ?? [];
        }
        catch { _snippets = []; }
    }

    private void Save()
    {
        try { File.WriteAllText(_filePath, JsonSerializer.Serialize(_snippets, _jsonOpts)); }
        catch { }
    }

    private void NormaliseSortOrders()
    {
        var sorted = _snippets.OrderBy(s => s.SortOrder).ToList();
        for (int i = 0; i < sorted.Count; i++)
            sorted[i].SortOrder = i;
    }

    private void SeedDefaults()
    {
        _snippets =
        [
            new() { Title = "Email Greeting",  SortOrder = 0, Content = "Hi,\n\nThank you for reaching out. I hope this message finds you well.\n\nBest regards," },
            new() { Title = "Meeting Request", SortOrder = 1, Content = "Could we schedule a brief meeting to discuss this further? Please let me know your availability." },
            new() { Title = "Thank You",       SortOrder = 2, Content = "Thank you for your time and consideration. I really appreciate your prompt response." },
            new() { Title = "Follow-Up",       SortOrder = 3, Content = "I wanted to follow up on my previous message. Please let me know if you have any questions." },
            new() { Title = "Out of Office",   SortOrder = 4, Content = "I am currently out of the office and will return on [DATE]. For urgent matters please contact [NAME] at [EMAIL]." },
        ];
        Save();
    }
}
