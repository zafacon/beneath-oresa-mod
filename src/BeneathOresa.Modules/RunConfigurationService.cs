using BeneathOresa.Model;
using System.Security.Cryptography;

namespace BeneathOresa.Modules;

// Menu state is independent of gameplay RNG and persistent seed preferences.
public sealed class RunConfigurationService
{
    private readonly Func<int> generateSeed;
    private int? draftSeed;
    public RunCodeConfig? Imported { get; private set; }
    public RunCodeConfig? Draft { get; private set; }
    public RunCodeConfig? Confirmed { get; private set; }
    public RunCodeConfig? Active { get; private set; }
    public int? ConfirmedSeed { get; private set; }
    public RunConfigurationService(Func<int>? generateSeed=null)
        => this.generateSeed=generateSeed ?? (()=>RandomNumberGenerator.GetInt32(RunCodeCodec.SeedCount));

    public void BeginDraft(int? explicitSeed)
    {
        ResetMenu();
        draftSeed=explicitSeed ?? generateSeed();
    }

    public void Import(RunCodeConfig value)
    {
        _=RunCodeCodec.Encode(value);
        ResetMenu();
        Imported=value;
        draftSeed=value.Seed;
    }

    public int? DraftSeed => draftSeed;

    public RunCodeConfig? UpdateDraft(int expedition,int pair,int difficulty)
    {
        if(ConfirmedSeed!=null) return Confirmed;
        Draft=null;
        if(draftSeed is not int seed) return null;
        var value=new RunCodeConfig(seed,expedition,pair,difficulty);
        try { _=RunCodeCodec.Encode(value); }
        catch(ArgumentOutOfRangeException) { return null; }
        Draft=value;
        return Draft;
    }

    public bool Confirm(int expedition,int pair,int difficulty)
    {
        if(draftSeed==null || ConfirmedSeed!=null) return false;
        var draft=UpdateDraft(expedition,pair,difficulty);
        if((uint)expedition>=RunCodeCodec.ExpeditionCount ||
           (uint)pair>=RunCodeCodec.PairCount || (uint)difficulty>=RunCodeCodec.DifficultyCount) return false;
        if(Imported!=null && draft!=Imported) return false;
        Confirmed=draft;
        ConfirmedSeed=draftSeed;
        return true;
    }

    public bool Activate(RunCodeConfig? actual)
    {
        if(ConfirmedSeed==null || actual!=Confirmed) return false;
        Active=actual;
        ResetMenu();
        return true;
    }

    public void ResetMenu()
    {
        Imported=null; Draft=null; Confirmed=null;
        draftSeed=null; ConfirmedSeed=null;
    }

    public void RestoreActive(RunCodeConfig value) { _=RunCodeCodec.Encode(value); Active=value; ResetMenu(); }
    public void ClearActive()=>Active=null;
}
