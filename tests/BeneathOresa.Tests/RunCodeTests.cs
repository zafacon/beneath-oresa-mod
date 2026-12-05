using BeneathOresa.Model;
using BeneathOresa.Modules;

internal static class RunCodeTests
{
    public static void Run(Action<bool,string> check)
    {
        var grammar=new CommandGrammar();
        var commands=new RunCodeCommands();
        RunCodeConfig? current=null;
        commands.Register(grammar,()=>current);
        var executor=new CanonicalCommandExecutor(grammar);
        check(!executor.ExecuteDetailed("export run").Success,"no active run export refused");
        current=new RunCodeConfig(123456,40,55,9);
        var activeCode=RunCodeCodec.Encode(current.Value);
        check(executor.Execute("export run").Contains(activeCode),"export actual config");
        check(executor.Execute("inspect run "+activeCode).Contains("Hero10") && commands.Staged==null,"inspect has no side effects");
        check(executor.ExecuteDetailed("import run 00000a").Success &&
            commands.Staged==new RunCodeConfig(0,0,3,6) && current.Value.Seed==123456,"import staged case-sensitive config only");
        var before=commands.Staged;
        check(!executor.ExecuteDetailed("import run zzzzzz").Success && commands.Staged==before,"invalid import preserves staging");
        check(executor.Execute("status run").Contains("00000a"),"staged status");
        check(executor.ExecuteDetailed("clear run").Success && commands.Staged==null,"clear staged config");
        check(RunCodeCatalog.ExpeditionCount == RunCodeCodec.ExpeditionCount &&
            RunCodeCatalog.PairCount == RunCodeCodec.PairCount, "catalog radix counts");
        check(Enumerable.Range(0,RunCodeCatalog.ExpeditionCount).All(i =>
            RunCodeCatalog.FindExpedition(RunCodeCatalog.GetExpedition(i))==i), "mission catalog round trip");
        check(Enumerable.Range(0,RunCodeCatalog.PairCount).All(i =>
        {
            var pair=RunCodeCatalog.GetPair(i);
            return RunCodeCatalog.FindPair(pair.Hero,pair.Companion)==i;
        }), "ordered pair catalog round trip");
        check(RunCodeCatalog.GetPair(0)==(1,2) && RunCodeCatalog.GetPair(55)==(10,9) &&
            RunCodeCatalog.GetExpedition(0)=="Mission-0-01" &&
            RunCodeCatalog.GetExpedition(40)=="Mission-35", "frozen catalog boundary vectors");
        check(RunCodeCatalog.FindPair(7,6)==-1 && RunCodeCatalog.FindPair(11,3)==-1 &&
            RunCodeCatalog.FindPair(1,1)==-1 && RunCodeCatalog.FindExpedition("Unknown")==-1,
            "unknown and invalid asset combinations rejected");
        check(RunCodeCodec.SeedCount == 2473877, "compact seed capacity");
        check(RunCodeCodec.Encode(new(0,0,0,0)) == "000000", "zero code");
        check(RunCodeCodec.Encode(new(0,0,0,9)) == "000009", "alphabet order");
        check(RunCodeCodec.Encode(new(0,0,1,0)) == "00000A", "pair radix");
        var max = new RunCodeConfig(RunCodeCodec.SeedCount-1,40,55,9);
        check(RunCodeCodec.TryDecode(RunCodeCodec.Encode(max),out var decoded) && decoded == max, "maximum compact code");
        var codes = new HashSet<string>(StringComparer.Ordinal);
        bool valid = true;
        foreach (int seed in new[]{0,1,123456,RunCodeCodec.SeedCount-1})
        for(int e=0;e<41;e++)
        for(int p=0;p<56;p++)
        for(int d=0;d<10;d++)
        {
            var input = new RunCodeConfig(seed,e,p,d);
            var code = RunCodeCodec.Encode(input);
            valid &= code.Length==6 && codes.Add(code) && RunCodeCodec.TryDecode(code,out var output) && output==input;
        }
        check(valid && codes.Count==4*41*56*10,"exhaustive configuration round trip and uniqueness at four seeds");
        foreach(var code in new string?[]{null,"","00000","0000000","00000!"," 00000","zzzzzz","00000é"})
            check(!RunCodeCodec.TryDecode(code,out _),"reject malformed or unused code "+code);
        check(RunCodeCodec.TryDecode("00000a",out var lower) && RunCodeCodec.TryDecode("00000A",out var upper) && lower!=upper,"case-sensitive code");
        foreach(var bad in new RunCodeConfig[]{new(-1,0,0,0),new(RunCodeCodec.SeedCount,0,0,0),new(0,-1,0,0),new(0,41,0,0),new(0,0,-1,0),new(0,0,56,0),new(0,0,0,-1),new(0,0,0,10)})
        {
            bool rejected=false;
            try { RunCodeCodec.Encode(bad); }
            catch(ArgumentOutOfRangeException) { rejected=true; }
            check(rejected,"reject out-of-range config "+bad);
        }
    }
}
