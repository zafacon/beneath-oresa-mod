using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public static class RunCatalogCommands
{
    public static void Register(CommandGrammar grammar, CommandCatalogService catalog)
    {
        foreach(var domain in new[]{"heroes","companions","expeditions","pairs","difficulties"})
        {
            grammar.RegisterDomain(new(domain,"Installed run configuration catalog."));
            grammar.Register(new("list",domain,"List installed "+domain+".",Array.Empty<ArgumentDefinition>(),
                Handler: _ => catalog.List(domain) is { } items
                    ? CommandOutcome.Ok(domain+" ("+items.Count+"):\n"+string.Join("\n",items.Select(x=>x.Id+" | "+x.Name)))
                    : CommandOutcome.Failure("Catalog unavailable.")));
        }
        foreach(var (domain,category) in new[]{("hero","heroes"),("companion","companions"),("expedition","expeditions")})
        {
            grammar.RegisterDomain(new(domain,"Inspect a catalog entity."));
            grammar.Register(new("inspect",domain,"Resolve by name or ID.",
                new[]{new ArgumentDefinition("name","Localized name or stable ID",Completion:ArgumentCompletion.FreeForm,
                    CompletionProvider:()=>catalog.CompletionNames(category))},
                Handler: invocation =>
                {
                    var result=catalog.Resolve(category,invocation.Arguments[0]);
                    if(result.Status!=CatalogLookupStatus.Available)
                        return CommandOutcome.Failure(result.Status==CatalogLookupStatus.Ambiguous
                            ? "Ambiguous name: "+string.Join(", ",result.Matches!.Select(x=>x.Id))
                            : "Catalog lookup: "+result.Status);
                    var entity=result.Entity!;
                    string text=entity.Name+" ("+entity.Id+")";
                    if(domain=="hero" || domain=="companion")
                    {
                        var matches=catalog.List("pairs");
                        var related=matches?.Where(x=>x.Aliases.Any(a=>domain=="hero"
                            ? a.StartsWith(entity.Id+"+",StringComparison.Ordinal)
                            : a.EndsWith("+"+entity.Id,StringComparison.Ordinal))).Select(x=>x.Name);
                        if(related!=null) text+="\nCompatible pairs:\n"+string.Join("\n",related);
                    }
                    return CommandOutcome.Ok(text);
                }));
        }
    }
}
