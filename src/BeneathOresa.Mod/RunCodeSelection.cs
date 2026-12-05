using BeneathOresa.Model;
using BeneathOresa.Modules;
using Il2Cpp;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

internal static class RunCodeSelection
{
    internal static RunTemplateAsset FindTemplate()
    {
        var objects=UnityEngine.Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<RunTemplateAsset>());
        return objects.Select(x=>x.TryCast<RunTemplateAsset>())
            .Single(x=>x!=null && x.name=="Regular")!;
    }

    internal static RunParams Resolve(RunCodeConfig config, RunTemplateAsset template)
    {
        _=RunCodeCodec.Encode(config);
        if(template==null || template.name!="Regular" || template.difficultyLevels.Count!=RunCodeCodec.DifficultyCount)
            throw new InvalidOperationException("Unsupported run template or difficulty catalog.");
        var pair=RunCodeCatalog.GetPair(config.Pair);
        HeroAsset? hero=null, companion=null;
        foreach(var asset in template.heroes.allHeroes)
            if((int)asset.type==pair.Hero)
            {
                if(hero!=null) throw new InvalidOperationException("Duplicate hero asset.");
                hero=asset;
            }
        foreach(var asset in template.heroes.allCompanions)
            if((int)asset.type==pair.Companion)
            {
                if(companion!=null) throw new InvalidOperationException("Duplicate companion asset.");
                companion=asset;
            }
        if(hero==null || companion==null || !hero.companions.Contains(companion.type))
            throw new InvalidOperationException("Encoded hero pair unavailable in installed template.");
        string missionName=RunCodeCatalog.GetExpedition(config.Expedition);
        MissionAsset? mission=null;
        foreach(var group in template.missions.missionsByLevel)
        foreach(var asset in group.missions)
            if(asset.name==missionName)
            {
                if(mission!=null) throw new InvalidOperationException("Duplicate expedition asset.");
                mission=asset;
            }
        if(mission==null) throw new InvalidOperationException("Encoded expedition absent from installed template.");
        var result=new RunParams();
        result.runTemplateAsset=template;
        result.heroAsset=hero;
        result.companionAsset=companion;
        result.InitializeDifficultyLevel(template.difficultyLevels.Count);
        result.SetDifficultyLevelIndex(config.Difficulty);
        result.SetMission(mission);
        return result;
    }

    internal static string? ValidateImport(RunCodeConfig config)
    {
        if(SceneManager.GetActiveScene().name!="Menu") return "Import requires the main menu.";
        try { _=Resolve(config,FindTemplate()); return null; }
        catch(Exception ex) { return "Run code unavailable: "+ex.Message; }
    }
}
