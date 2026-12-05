using BeneathOresa.Modules;

internal static class SeedCommandTests
{
    public static void Run(Action<bool,string> check,string directory)
    {
        var path=Path.Combine(directory,"seed.json");
        var settings=new SeedSettings(path);
        var grammar=new CommandGrammar();
        SeedCommands.Register(grammar,settings);
        var exec=new CanonicalCommandExecutor(grammar);
        check(settings.NextSeed==null,"seed defaults to vanilla");
        check(exec.ExecuteDetailed("set seed 0").Success && settings.NextSeed==0,"zero seed accepted");
        check(new SeedSettings(path).NextSeed==0,"seed persistence");
        check(exec.ExecuteDetailed("set seed -2147483648").Success && settings.NextSeed==int.MinValue,"minimum seed");
        check(exec.ExecuteDetailed("set seed 2147483647").Success && settings.NextSeed==int.MaxValue,"maximum seed");
        foreach(var text in new[]{"2147483648","-2147483649","1.5","1e3","1,000","abc","1 2"})
            check(!exec.ExecuteDetailed("set seed "+text).Success && settings.NextSeed==int.MaxValue,"reject seed "+text);
        check(exec.Execute("get seed").Contains("2147483647"),"get seed");
        check(exec.Execute("status rng").Contains("unavailable"),"honest RNG status");
        check(exec.Execute("help seed").Contains("set seed"),"seed help");
        check(exec.ExecuteDetailed("clear seed").Success && new SeedSettings(path).NextSeed==null,"clear seed persistence");
        var badPath=Path.Combine(directory,"bad-seed.json");
        File.WriteAllText(badPath,"{}");
        try { _=new SeedSettings(badPath); check(false,"missing seed field"); }
        catch(InvalidDataException){check(true,"missing seed field");}
        File.WriteAllText(badPath,"{\"NextSeed\":0,\"NextSeed\":1}");
        try { _=new SeedSettings(badPath); check(false,"duplicate seed field"); }
        catch(InvalidDataException){check(true,"duplicate seed field");}
        var blocked=Path.Combine(directory,"blocked-seed");
        Directory.CreateDirectory(blocked);
        var blockedSettings=new SeedSettings(blocked);
        try { blockedSettings.SetNextSeed(5); check(false,"failed seed write"); }
        catch(IOException){check(blockedSettings.NextSeed==null,"failed seed write leaves configuration unchanged");}
    }
}
