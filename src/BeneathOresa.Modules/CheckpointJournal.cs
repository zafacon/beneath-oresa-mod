using System.Security.Cryptography;
using System.Text.Json;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

// Owns only the journal and its lock. Native save bytes are supplied by the caller.
public sealed class CheckpointJournal
{
    public const int SchemaVersion = 1;
    private readonly string path;
    private readonly string generatorIdentity;
    private sealed record Journal(RngCheckpoint? Committed, RngCheckpoint? Prepared);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public CheckpointJournal(string path, string generatorIdentity)
    {
        this.path = Path.GetFullPath(path);
        if (string.IsNullOrWhiteSpace(generatorIdentity)) throw new ArgumentException("Generator identity required.");
        this.generatorIdentity = generatorIdentity;
    }

    public static string Fingerprint(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public RngCheckpoint Create(int seed, ReadOnlySpan<byte> expectedNativeBytes,
        int chapter, int encounter, int progress, IReadOnlyDictionary<RngKey,RngState> streams)
    {
        var entries = streams.OrderBy(x => x.Key.Domain, StringComparer.Ordinal)
            .ThenBy(x => x.Key.Chapter).ThenBy(x => x.Key.Encounter)
            .ThenBy(x => x.Key.Warband, StringComparer.Ordinal).ThenBy(x => x.Key.Option)
            .Select(x => new RngStreamEntry(x.Key,x.Value)).ToArray();
        var cp = new RngCheckpoint(SchemaVersion, SeedDerivation.Version, generatorIdentity,
            seed, Fingerprint(expectedNativeBytes), chapter, encounter, progress, entries);
        Validate(cp);
        return cp;
    }

    // Only one prepared native write at a time, across journal instances/processes.
    public void Prepare(RngCheckpoint checkpoint)
    {
        Validate(checkpoint);
        using var guard = Lock();
        var journal = Read();
        if (journal.Prepared is not null)
            throw new InvalidOperationException("A native save is already prepared; reconcile it first.");
        if (journal.Committed is { } old && old.SaveFingerprint == checkpoint.SaveFingerprint)
        {
            // Identical native bytes cannot distinguish two different RNG checkpoints.
            if (!Equivalent(old, checkpoint))
                throw new InvalidOperationException("Identical save bytes have different RNG metadata.");
            return;
        }
        Write(new Journal(journal.Committed, checkpoint));
    }

    public CheckpointRecovery Recover(ReadOnlySpan<byte> nativeBytes)
    {
        using var guard = Lock();
        Journal journal;
        try { journal = Read(); }
        catch (NotSupportedException e) { return new(CheckpointMatch.Incompatible, Error:e.Message); }
        catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
        { return new(CheckpointMatch.Invalid, Error:e.Message); }
        if (journal.Committed is null && journal.Prepared is null) return new(CheckpointMatch.Missing);
        var hash = Fingerprint(nativeBytes);
        if (journal.Prepared is { } prepared && prepared.SaveFingerprint == hash)
        {
            Write(new Journal(prepared,null));
            return new(CheckpointMatch.RecoveredPrepared,prepared);
        }
        if (journal.Committed is { } committed && committed.SaveFingerprint == hash)
        {
            // Call only when no native write is still in flight.
            if (journal.Prepared is not null) Write(new Journal(committed,null));
            return new(CheckpointMatch.Committed,committed);
        }
        return new(CheckpointMatch.Mismatch, Error:"Native save does not match either journal checkpoint.");
    }

    public void Clear()
    {
        using var guard = Lock();
        File.Delete(path);
    }

    private FileStream Lock()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    }

    private Journal Read()
    {
        if (!File.Exists(path)) return new(null,null);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        Require(doc.RootElement,"Committed","Prepared");
        foreach (var name in new[]{"Committed","Prepared"})
        {
            var cp=doc.RootElement.GetProperty(name);
            if(cp.ValueKind==JsonValueKind.Null) continue;
            Require(cp,"SchemaVersion","AlgorithmVersion","GeneratorIdentity","MasterSeed","SaveFingerprint","Chapter","Encounter","Progress","Streams");
            if(cp.GetProperty("Streams").ValueKind!=JsonValueKind.Array) throw new InvalidDataException("Invalid streams.");
            foreach(var entry in cp.GetProperty("Streams").EnumerateArray())
            {
                Require(entry,"Key","State");
                Require(entry.GetProperty("Key"),"Domain","Chapter","Encounter","Warband","Option");
                Require(entry.GetProperty("State"),"S0","S1","S2","S3");
            }
        }
        var journal=doc.RootElement.Deserialize<Journal>(Json) ?? throw new InvalidDataException("Empty journal.");
        if(journal.Committed is not null) Validate(journal.Committed);
        if(journal.Prepared is not null) Validate(journal.Prepared);
        if(journal.Committed is { } a && journal.Prepared is { } b && a.SaveFingerprint==b.SaveFingerprint && !Equivalent(a,b))
            throw new InvalidDataException("Ambiguous checkpoint fingerprint.");
        return journal;
    }

    private static void Require(JsonElement element, params string[] names)
    {
        if(element.ValueKind!=JsonValueKind.Object) throw new InvalidDataException("Expected object.");
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var property in element.EnumerateObject())
            if(!seen.Add(property.Name)) throw new InvalidDataException("Duplicate metadata field.");
        foreach(var name in names)
            if(!seen.Contains(name)) throw new InvalidDataException("Missing metadata field: "+name);
    }

    private void Validate(RngCheckpoint cp)
    {
        ArgumentNullException.ThrowIfNull(cp);
        if(cp.SchemaVersion!=SchemaVersion || cp.AlgorithmVersion!=SeedDerivation.Version || cp.GeneratorIdentity!=generatorIdentity)
            throw new NotSupportedException("Incompatible RNG checkpoint version or generator.");
        if(cp.SaveFingerprint is null || cp.SaveFingerprint.Length!=64 ||
           cp.SaveFingerprint.Any(c=>!(c>='0' && c<='9' || c>='A' && c<='F')) ||
           cp.Chapter<0 || cp.Encounter<0 || cp.Progress<0 || cp.Progress>4 || cp.Streams is null)
            throw new InvalidDataException("Invalid checkpoint metadata.");
        var keys=new HashSet<RngKey>();
        foreach(var entry in cp.Streams)
        {
            if(entry is null) throw new InvalidDataException("Null stream.");
            SeedDerivation.ArgumentExceptionIfInvalid(entry.Key);
            if(!entry.State.IsValid || !keys.Add(entry.Key)) throw new InvalidDataException("Invalid or duplicate stream.");
        }
    }

    private static bool Equivalent(RngCheckpoint a,RngCheckpoint b) =>
        a with { Streams=Array.Empty<RngStreamEntry>() } == b with { Streams=Array.Empty<RngStreamEntry>() }
        && a.Streams.Length==b.Streams.Length && a.Streams.ToHashSet().SetEquals(b.Streams);

    private void Write(Journal journal)
    {
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(file,journal,Json);
                file.Flush(flushToDisk:true);
            }
            File.Move(temp,path,true);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }
}
