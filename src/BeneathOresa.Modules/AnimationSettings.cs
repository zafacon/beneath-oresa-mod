using System.Text.Json;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public sealed class AnimationSettings : IAnimationState
{
    public static IReadOnlyList<AnimationDefinition> Definitions { get; } = Array.AsReadOnly(new[]
    {
        new AnimationDefinition(AnimationCategory.Cards, "cards", "card movement sequences and hand snap; partial"),
        new AnimationDefinition(AnimationCategory.CardSelection, "card-selection", "selection popup presentation; user verified"),
        new AnimationDefinition(AnimationCategory.Ammo, "ammo", "load/unload/fire display sequences; user verified"),
        new AnimationDefinition(AnimationCategory.CombatUi, "combat-ui", "victory label suppression; user verified"),
        new AnimationDefinition(AnimationCategory.Rewards, "rewards", "card/AQ/boss popup presentation and reward sequences; user verified"),
        new AnimationDefinition(AnimationCategory.Transitions, "transitions", "screen fades, minimap progression and roaming timeline; roaming user verified"),
        new AnimationDefinition(AnimationCategory.Menus, "menus", "menu deactivation delay; partial"),
        new AnimationDefinition(AnimationCategory.Startup, "startup", "startup logo, optional opening cinematic and menu swipe; user verified")
    });
    private readonly string path;
    private HashSet<AnimationCategory> disabled;
    public AnimationSettings(string path, bool legacyFastPacing)
    {
        this.path = path;
        disabled = legacyFastPacing ? Definitions.Select(d => d.Category).ToHashSet() : new();
        if (File.Exists(path))
        {
            var names = JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? throw new InvalidDataException("Invalid animation settings.");
            disabled = names.Select(n => Definitions.Single(d => d.Name == n).Category).ToHashSet();
        }
    }
    public bool IsEnabled(AnimationCategory category) => !disabled.Contains(category);
    public void SetEnabled(IReadOnlyCollection<AnimationCategory> categories, bool enabled)
    {
        var next = new HashSet<AnimationCategory>(disabled);
        foreach (var category in categories)
        {
            if (!Definitions.Any(d => d.Category == category)) throw new ArgumentException("Unknown animation category.");
            if (enabled) next.Remove(category); else next.Add(category);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Definitions.Where(d => next.Contains(d.Category)).Select(d => d.Name).ToArray(), new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, path, true);
        disabled = next;
    }
}
