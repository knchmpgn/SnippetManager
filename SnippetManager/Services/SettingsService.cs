using System.IO;
using System.Text.Json;
using SnippetManager.Helpers;
using SnippetManager.Models;

namespace SnippetManager.Services;

public sealed class SettingsService
{
    private readonly string _filePath;

    public AppSettings Settings { get; private set; } = new();

    public SettingsService()
    {
        // Keep settings in a portable Data folder next to the executable.
        _filePath = AppPaths.SettingsFilePath;
        Load();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(_filePath,
                JsonSerializer.Serialize(Settings,
                    new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private void Load()
    {
        if (!File.Exists(_filePath)) return;
        try
        {
            var json = File.ReadAllText(_filePath);
            Settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new();
        }
        catch
        {
            Settings = new();
        }
    }
}
