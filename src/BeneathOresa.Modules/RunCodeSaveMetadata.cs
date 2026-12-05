using System.Text.Json;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

// Metadata only: never writes the game's save or claims to restore RNG streams.
public sealed class RunCodeSaveMetadata
{
    private readonly string path;
    private sealed record Entry(int Version,string Code,string Hash);
    private sealed record Journal(Entry? Current,Entry? Previous);
    public RunCodeSaveMetadata(string path) => this.path=Path.GetFullPath(path);

    private Journal Read() => File.Exists(path)
        ? JsonSerializer.Deserialize<Journal>(File.ReadAllBytes(path)) ?? new(null,null)
        : new(null,null);

    public void Prepare(RunCodeConfig config,byte[] expectedBytes)
    {
        var entry=new Entry(1,RunCodeCodec.Encode(config),CheckpointJournal.Fingerprint(expectedBytes));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var guard=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var old=Read();
        if(old.Current==entry) return;
        if(new[]{old.Current,old.Previous}.Any(e=>e!=null && e.Hash==entry.Hash && e.Code!=entry.Code))
            throw new InvalidDataException("Ambiguous native save identity.");
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(file,new Journal(entry,old.Current));
                file.Flush(true);
            }
            File.Move(temp,path,true);
        }
        finally { File.Delete(temp); }
    }

    public RunCodeConfig? Recover(byte[] bytes)
    {
        try
        {
            var journal=Read();
            string hash=CheckpointJournal.Fingerprint(bytes);
            var matches=new[]{journal.Current,journal.Previous}.Where(e=>e!=null && e.Hash==hash).Distinct().ToArray();
            if(matches.Length!=1 || matches[0]!.Version!=1 ||
               !RunCodeCodec.TryDecode(matches[0]!.Code,out var config)) return null;
            return config;
        }
        catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException)
        { return null; }
    }
}
