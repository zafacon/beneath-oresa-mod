using BeneathOresa.Model;

namespace BeneathOresa.Modules;

// Staging is deliberately separate from changing the game's native selections.
public sealed class RunCodeCommands
{
    private CommandCatalogService? catalog;
    private readonly RunConfigurationService state;
    public RunCodeCommands(RunConfigurationService? state=null) => this.state=state ?? new();
    public RunCodeConfig? Staged => state.Imported;

    public void Register(CommandGrammar grammar, Func<RunCodeConfig?> current, Func<RunCodeConfig,string?>? validateImport = null, Func<string>? selectionStatus = null, Action? clearSelection = null, CommandCatalogService? displayCatalog = null)
    {
        catalog=displayCatalog;
        grammar.RegisterDomain(new("run", "Share compact seeded run configurations."));
        var argument = new ArgumentDefinition("code", "Six case-sensitive Base62 characters",
            Validator: text => RunCodeCodec.TryDecode(text,out _) ? null : "Invalid six-character run code.");
        grammar.Register(new("inspect","run","Decode a run code without changing settings.",new[]{argument},
            Handler: invocation =>
            {
                RunCodeCodec.TryDecode(invocation.Arguments[0],out var config);
                return CommandOutcome.Ok(Describe(config));
            }));
        grammar.Register(new("export","run","Export the active seeded run configuration.",Array.Empty<ArgumentDefinition>(),
            Handler: _ =>
            {
                var config=current();
                return config is RunCodeConfig value
                    ? CommandOutcome.Ok(Describe(value))
                    : CommandOutcome.Failure("No active seeded run compatible with the compact format.");
            }));
        grammar.Register(new("import","run","Stage a code for the next confirmed new run.",new[]{argument},
            Handler: invocation =>
            {
                RunCodeCodec.TryDecode(invocation.Arguments[0],out var config);
                if (validateImport?.Invoke(config) is string error) return CommandOutcome.Failure(error);
                state.Import(config);
                return CommandOutcome.Ok(Describe(config)+"\nImported configuration staged; follow selection status.");
            }));
        grammar.Register(new("status","run","Show staged configuration.",Array.Empty<ArgumentDefinition>(),
            Handler: _ => CommandOutcome.Ok(Staged is RunCodeConfig config ? Describe(config)+"\n"+(selectionStatus?.Invoke() ?? "Staged for next new run.") : "No staged run configuration.")));
        grammar.Register(new("clear","run","Discard staged configuration.",Array.Empty<ArgumentDefinition>(),
            Handler: _ => { clearSelection?.Invoke(); state.ResetMenu(); return CommandOutcome.Ok("Staged run configuration cleared."); }));
    }

    public void Consume(RunCodeConfig config) { if (Staged == config) state.ResetMenu(); }

    public string Describe(RunCodeConfig config)
    {
        string code=RunCodeCodec.Encode(config);
        var pair=RunCodeCatalog.GetPair(config.Pair);
        string Name(string category,string id)
        {
            var match=catalog?.Resolve(category,id);
            return match?.Status==CatalogLookupStatus.Available ? match.Entity!.Name+" ("+id+")" : id;
        }
        return FormattableString.Invariant($"Run code: {code}\nSeed: {config.Seed}\nExpedition: {Name("expeditions",RunCodeCatalog.GetExpedition(config.Expedition))}\nHero: {Name("heroes","Hero"+pair.Hero)}\nCompanion: {Name("companions","Hero"+pair.Companion)}\nDifficulty: {config.Difficulty+1}\nPartial RNG integration; not a save or full replay.");
    }
}
