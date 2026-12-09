using System.Text.Json;

namespace BeneathOresa.Interfaces.Console;

/// <summary>Local presentation preferences, separate from game settings and session state.</summary>
public sealed record ConsolePreferences(int FontSize = 23, string Theme = "graphite", bool Wrap = true, int BackgroundOpacity = 100)
{
    public ConsolePreferences Normalize() => this with
    {
        FontSize = Math.Clamp(FontSize, 14, 40),
        BackgroundOpacity = Math.Clamp(BackgroundOpacity, 20, 100),
        Theme = Theme is "graphite" or "midnight" or "light" ? Theme : "graphite"
    };

    public static ConsolePreferences Load(string path)
    {
        try
        {
            return (File.Exists(path) ? JsonSerializer.Deserialize<ConsolePreferences>(File.ReadAllText(path)) : null)
                ?.Normalize() ?? new();
        }
        catch (Exception) { return new(); }
    }

    public void Save(string path)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".console-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(Normalize(), new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
