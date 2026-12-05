using BeneathOresa.Model;
using BeneathOresa.Modules;

internal static class RunCodeSaveTests
{
    internal static void Run(Action<bool,string> check,string directory)
    {
        var path=Path.Combine(directory,"run-code-test.json");
        var store=new RunCodeSaveMetadata(path);
        var a=new RunCodeConfig(123,1,2,3);
        var b=new RunCodeConfig(456,2,3,4);
        byte[] first={1,2,3}, second={4,5,6}, unknown={7,8,9};
        check(store.Recover(first)==null,"missing code metadata rejected");
        store.Prepare(a,first);
        check(new RunCodeSaveMetadata(path).Recover(first)==a,"code persists across store instances");
        check(store.Recover(unknown)==null,"unrelated native save rejected");
        store.Prepare(b,second);
        check(store.Recover(first)==a && store.Recover(second)==b,"previous and prepared save recover independently");
        bool rejected=false;
        try { store.Prepare(b,first); } catch(InvalidDataException) { rejected=true; }
        check(rejected && store.Recover(first)==a,"ambiguous native bytes rejected");
        store.Prepare(b,second);
        check(store.Recover(first)==a,"repeated prepare preserves previous entry");
        File.WriteAllText(path,"invalid");
        check(store.Recover(second)==null,"corrupt metadata rejected");
    }
}
