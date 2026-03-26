using System.IO;

namespace SnippetManager.Helpers;

internal static class AppPaths
{
    internal static string DataDirectory
    {
        get
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "Data");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    internal static string SettingsFilePath => Path.Combine(DataDirectory, "settings.json");

    internal static string SnippetsFilePath => Path.Combine(DataDirectory, "snippets.json");
}