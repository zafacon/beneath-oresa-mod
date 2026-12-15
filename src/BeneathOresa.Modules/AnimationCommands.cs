using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public static class AnimationCommands
{
    public static CommandGrammar Create(IAnimationState state)
    {
        var grammar = new CommandGrammar();
        grammar.RegisterDomain(new("animation", "Control cosmetic animations, reviewed card maneuvers and optional experimental enemy attack playback."));
        var options = AnimationSettings.Definitions.Select(d => d.Name).Append("all").ToArray();
        foreach (var verb in new[] { "enable", "disable" })
        {
            bool enabled = verb == "enable";
            grammar.Register(new(verb, "animation", "Restore or suppress cosmetic animation playback.",
                new[] { new ArgumentDefinition("category", "Animation category", Completion: ArgumentCompletion.Literal, AllowedValues: options) },
                Handler: invocation =>
                {
                    string name = invocation.Arguments[0];
                    var categories = AnimationSettings.Definitions.Where(d => name.Equals("all", StringComparison.OrdinalIgnoreCase) || name.Equals(d.Name, StringComparison.OrdinalIgnoreCase)).Select(d => d.Category).ToArray();
                    if (categories.Length == 0) return CommandOutcome.Failure("Unknown category.");
                    state.SetEnabled(categories, enabled);
                    return CommandOutcome.Ok(name + ": animation " + (enabled ? "enabled" : "disabled") + " (saved; new playback only).");
                }));
        }
        foreach (var verb in new[] {"status", "list"})
            grammar.Register(new(verb, "animation", "List configured state and patch coverage.", Array.Empty<ArgumentDefinition>(),
                Handler: _ => CommandOutcome.Ok(string.Join(Environment.NewLine, AnimationSettings.Definitions.Select(d => $"{d.Name}: {(state.IsEnabled(d.Category) ? "on" : "off")} | {d.Coverage}")))));
        return grammar;
    }
}
