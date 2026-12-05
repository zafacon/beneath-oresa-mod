using System.Globalization;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public static class SeedCommands
{
    private static bool Parse(string text, out int seed) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed);

    public static void Register(CommandGrammar grammar, ISeedSettings settings, Func<string>? integrationStatus = null)
    {
        grammar.RegisterDomain(new("seed", "Configure the seed for the next run."));
        if (!grammar.Domains.Any(d => d.Name == "rng"))
            grammar.RegisterDomain(new("rng", "Inspect seeded RNG capability."));
        grammar.Register(new("set","seed","Save a signed 32-bit seed for the next run.",
            new[]{new ArgumentDefinition("integer","Signed decimal 32-bit integer",
                Validator: text => Parse(text,out _) ? null : "Seed must be a signed 32-bit decimal integer.")},
            Handler: invocation =>
            {
                Parse(invocation.Arguments[0],out var seed);
                settings.SetNextSeed(seed);
                return CommandOutcome.Ok("Next seed: "+seed.ToString(CultureInfo.InvariantCulture)+
                    " (saved; next new run only).");
            }));
        grammar.Register(new("get","seed","Show configured next-run seed.",Array.Empty<ArgumentDefinition>(),
            Handler: _ => CommandOutcome.Ok("Next seed: "+Describe(settings))));
        grammar.Register(new("clear","seed","Configure vanilla RNG for the next run.",Array.Empty<ArgumentDefinition>(),
            Handler: _ =>
            {
                settings.SetNextSeed(null);
                return CommandOutcome.Ok("Next seed: unset (vanilla; saved).");
            }));
        grammar.Register(new("status","rng","Show configuration and actual integration status.",Array.Empty<ArgumentDefinition>(),
            Handler: _ => CommandOutcome.Ok("Next seed: "+Describe(settings)+
                Environment.NewLine+(integrationStatus?.Invoke() ?? "Gameplay integration: unavailable (standalone core only)."))));
    }

    private static string Describe(ISeedSettings settings) =>
        settings.NextSeed?.ToString(CultureInfo.InvariantCulture) ?? "unset (vanilla)";
}
