using BeneathOresa.Model;
using BeneathOresa.Modules;

internal static class RunConfigurationTests
{
    internal static void Run(Action<bool,string> check)
    {
        int draws=0;
        var state=new RunConfigurationService(()=>++draws);
        state.BeginDraft(null);
        check(state.DraftSeed==1 && draws==1,"regular draft generates one compact seed");
        var first=state.UpdateDraft(0,0,0);
        var second=state.UpdateDraft(40,55,9);
        check(first?.Seed==second?.Seed && first!=second && draws==1,"selection changes retain draft seed");
        check(state.UpdateDraft(-1,0,0)==null && state.Draft==null,"invalid selection clears preview");
        check(!state.Confirm(-1,0,0),"invalid compact selection cannot confirm");
        check(state.Confirm(40,55,9) && state.Confirmed==second,"confirmation freezes draft");
        check(state.UpdateDraft(0,0,0)==second && !state.Confirm(0,0,0),"confirmed configuration immutable");
        check(!state.Activate(first) && state.Active==null,"activation rejects mismatched actual config");
        check(state.Activate(second) && state.Active==second && state.DraftSeed==null,"activation commits and clears draft");
        state.BeginDraft(-123);
        check(state.DraftSeed==-123 && state.UpdateDraft(0,0,0)==null,"legacy seed non-shareable");
        check(state.Confirm(0,0,0) && state.ConfirmedSeed==-123 && state.Activate(null),"legacy seed confirmation preserved");
        var imported=new RunCodeConfig(999,2,3,4);
        state.Import(imported);
        check(!state.Confirm(2,3,5) && state.Imported==imported,"import mismatch refused");
        check(state.Confirm(2,3,4) && state.Activate(imported),"import exact activation");
        state.Import(imported);
        state.ResetMenu();
        check(state.Imported==null && state.ConfirmedSeed==null && state.DraftSeed==null && state.Active==imported,"cancellation clears only menu state");
        var grammar=new CommandGrammar();
        var commands=new RunCodeCommands(state);
        commands.Register(grammar,()=>state.Active);
        var executor=new CanonicalCommandExecutor(grammar);
        check(executor.ExecuteDetailed("import run 000000").Success && state.Imported==new RunCodeConfig(0,0,0,0),"commands share import state");
        state.ResetMenu();
        check(commands.Staged==null && executor.Execute("status run").Contains("No staged"),"native cancellation visible to console");
        state.BeginDraft(null);
        check(state.DraftSeed==2 && draws==2,"new draft generates fresh seed");
    }
}
