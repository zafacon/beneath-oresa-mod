using BeneathOresa.Model;
using BeneathOresa.Modules;
using Il2Cpp;

namespace BeneathOresa.Mod;

// Read-only snapshot of installed assets, independent of profile availability.
internal sealed class GameCatalogAdapter : ICommandCatalogSource
{
    private EntityCatalog? catalog;
    internal string LastError { get; private set; } = "Not loaded.";
    public bool IsReady
    {
        get
        {
            try { catalog=Build(); LastError=""; return true; }
            catch(Exception ex) { catalog=null; LastError=ex.Message; return false; }
        }
    }

    public IReadOnlyList<CatalogEntity> List(string domain) =>
        catalog?.List(domain) ?? Array.Empty<CatalogEntity>();

    private static CatalogEntity HeroEntry(HeroAsset asset)
    {
        string id="Hero"+(int)asset.type;
        string name=L11N.Translate.HeroName(asset.type);
        if(string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Hero localization unavailable: "+id);
        return new(id,name,new[]{asset.name});
    }

    private static EntityCatalog Build()
    {
        var template=RunCodeSelection.FindTemplate();
        var result=new EntityCatalog();
        var heroes=new List<CatalogEntity>();
        var companions=new List<CatalogEntity>();
        foreach(var asset in template.heroes.allHeroes) heroes.Add(HeroEntry(asset));
        foreach(var asset in template.heroes.allCompanions) companions.Add(HeroEntry(asset));
        var missions=new List<CatalogEntity>();
        foreach(var group in template.missions.missionsByLevel)
        foreach(var asset in group.missions)
        {
            int index=RunCodeCatalog.FindExpedition(asset.name);
            if(index<0) throw new InvalidOperationException("Unknown expedition: "+asset.name);
            string name=asset.localizedName.ToString();
            if(string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Expedition localization unavailable: "+asset.name);
            missions.Add(new(asset.name,name,new[]{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}));
        }
        if(heroes.Count!=9 || companions.Count!=11 || missions.Count!=RunCodeCodec.ExpeditionCount ||
           template.difficultyLevels.Count!=RunCodeCodec.DifficultyCount)
            throw new InvalidOperationException("Installed catalog counts do not match V1.");
        result.Replace("heroes",heroes);
        result.Replace("companions",companions);
        result.Replace("expeditions",missions);
        var pairs=new List<CatalogEntity>();
        for(int i=0;i<RunCodeCatalog.PairCount;i++)
        {
            var pair=RunCodeCatalog.GetPair(i);
            var hero=heroes.Single(x=>x.Id=="Hero"+pair.Hero);
            var companion=companions.Single(x=>x.Id=="Hero"+pair.Companion);
            pairs.Add(new(i.ToString(System.Globalization.CultureInfo.InvariantCulture),hero.Name+" + "+companion.Name,new[]{hero.Id+"+"+companion.Id}));
        }
        result.Replace("pairs",pairs);
        result.Replace("difficulties",Enumerable.Range(1,RunCodeCodec.DifficultyCount)
            .Select(rank=>new CatalogEntity(rank.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "Difficulty "+rank,Array.Empty<string>())));
        return result;
    }
}
