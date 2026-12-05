using System.Text;
using System.Text.Json.Nodes;
using BeneathOresa.Model;
using BeneathOresa.Modules;

internal static class CheckpointTests
{
    private static bool Throws<T>(Action action) where T:Exception
    {
        try { action(); return false; } catch(T) { return true; }
    }

    public static void Run(Action<bool,string> check,string directory)
    {
        var path=Path.Combine(directory,"rng-journal.json");
        var j=new CheckpointJournal(path,"test-generator-v1");
        var old=Encoding.UTF8.GetBytes("native-save-A");
        var next=Encoding.UTF8.GetBytes("native-save-B");
        var partial=Encoding.UTF8.GetBytes("native-save-");
        var key=new RngKey("deck");
        var states=new Dictionary<RngKey,RngState>{{key,new(1,2,3,4)}};
        var a=j.Create(0,old,0,0,1,states);
        states[key]=new(5,6,7,8);
        var b=j.Create(0,next,0,0,2,states);
        check(j.Recover(old).Match==CheckpointMatch.Missing,"journal missing");
        j.Prepare(a);
        check(Throws<InvalidOperationException>(()=>new CheckpointJournal(path,"test-generator-v1").Prepare(b)),"journal concurrent prepare rejected");
        var first=j.Recover(old);
        check(first.Match==CheckpointMatch.RecoveredPrepared && first.Checkpoint!.MasterSeed==0 &&
              first.Checkpoint.Streams.Single().State==new RngState(1,2,3,4),"journal initial promotion");
        check(new CheckpointJournal(path,"test-generator-v1").Recover(old).Match==CheckpointMatch.Committed,"journal persisted commit");
        j.Prepare(b);
        check(j.Recover(old).Match==CheckpointMatch.Committed,"journal interruption before native write");
        j.Prepare(b);
        check(j.Recover(partial).Match==CheckpointMatch.Mismatch,"journal partial native write rejected");
        check(Throws<InvalidOperationException>(()=>j.Prepare(a)),"journal mismatch preserves prepared evidence");
        var recovered=j.Recover(next);
        check(recovered.Match==CheckpointMatch.RecoveredPrepared && recovered.Checkpoint!.Streams.Single().State==states[key],"journal interruption after native write");
        check(j.Recover(next).Match==CheckpointMatch.Committed,"journal recovered promotion persists");
        check(j.Recover(old).Match==CheckpointMatch.Mismatch,"journal stale native save rejected");
        j.Prepare(b);
        check(j.Recover(next).Match==CheckpointMatch.Committed,"journal identical checkpoint idempotent");
        check(Throws<InvalidOperationException>(()=>j.Prepare(b with {MasterSeed=123})),"journal ambiguous identical bytes rejected");
        check(new CheckpointJournal(path,"other-generator").Recover(next).Match==CheckpointMatch.Incompatible,"journal incompatible generator");
        check(Throws<NotSupportedException>(()=>j.Prepare(b with {AlgorithmVersion=99})),"journal incompatible algorithm");
        check(Throws<InvalidDataException>(()=>j.Prepare(b with {Streams=new[]{new RngStreamEntry(key,default)}})),"journal zero state rejected");
        check(Throws<InvalidDataException>(()=>j.Prepare(b with {Streams=new[]{b.Streams[0],b.Streams[0]}})),"journal duplicate stream rejected");
        check(Throws<InvalidDataException>(()=>j.Prepare(b with {Progress=99})),"journal invalid progress rejected");
        var valid=File.ReadAllText(path);
        File.WriteAllText(path,"{bad");
        check(j.Recover(next).Match==CheckpointMatch.Invalid,"journal malformed JSON rejected");
        var node=JsonNode.Parse(valid)!;
        node["Committed"]!.AsObject().Remove("MasterSeed");
        File.WriteAllText(path,node.ToJsonString());
        check(j.Recover(next).Match==CheckpointMatch.Invalid,"journal missing seed rejected");
        node=JsonNode.Parse(valid)!;
        node["Committed"]!["Streams"]![0]!["State"]!.AsObject().Remove("S0");
        File.WriteAllText(path,node.ToJsonString());
        check(j.Recover(next).Match==CheckpointMatch.Invalid,"journal missing state word rejected");
        node=JsonNode.Parse(valid)!;
        node["Committed"]!["SchemaVersion"]=99;
        File.WriteAllText(path,node.ToJsonString());
        check(j.Recover(next).Match==CheckpointMatch.Incompatible,"journal unsupported schema rejected");
        File.WriteAllText(path,valid);
        using(var held=new FileStream(path+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            check(Throws<IOException>(()=>j.Recover(next)),"journal exclusive lock");
        j.Clear();
        check(j.Recover(next).Match==CheckpointMatch.Missing,"journal clear");
        check(!Directory.EnumerateFiles(directory,"rng-journal.json.*.tmp").Any(),"journal temporary files cleaned");
    }
}
