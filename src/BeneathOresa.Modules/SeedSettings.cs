using System.Text.Json;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public sealed class SeedSettings : ISeedSettings
{
    private readonly string path;
    public int? NextSeed { get; private set; }

    public SeedSettings(string path)
    {
        this.path = Path.GetFullPath(path);
        if (!File.Exists(this.path)) return;
        using var doc = JsonDocument.Parse(File.ReadAllBytes(this.path));
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            root.EnumerateObject().Count() != 1 ||
            !root.TryGetProperty("NextSeed", out var value))
            throw new InvalidDataException("Invalid seed settings.");
        if (value.ValueKind == JsonValueKind.Null) return;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var seed))
            throw new InvalidDataException("Invalid seed value.");
        NextSeed = seed;
    }

    public void SetNextSeed(int? seed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, new { NextSeed = seed });
                file.Flush(true);
            }
            File.Move(temp, path, true);
            NextSeed = seed;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
