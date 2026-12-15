using System.Text.Json;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public sealed class AnimationSettings : IAnimationState
{
    public static IReadOnlyList<AnimationDefinition> Definitions { get; } = Array.AsReadOnly(new[]
    {
        new AnimationDefinition(AnimationCategory.Cards, "cards", "card movement and counterattack charge feedback accelerated 3x; discard-to-hand return 5x; native callbacks retained"),
        new AnimationDefinition(AnimationCategory.CardSelection, "card-selection", "selection popup presentation; user verified"),
        new AnimationDefinition(AnimationCategory.Ammo, "ammo", "load/unload/fire display sequences; user verified"),
        new AnimationDefinition(AnimationCategory.CombatUi, "combat-ui", "victory label suppression; user verified"),
        new AnimationDefinition(AnimationCategory.Rewards, "rewards", "card/AQ/boss popup presentation and accelerated equipment sequences and initial boss reveal; boss button native"),
        new AnimationDefinition(AnimationCategory.Transitions, "transitions", "screen fades, encounter choice UI and consequence highlight, minimap progression and roaming timeline"),
        new AnimationDefinition(AnimationCategory.Menus, "menus", "menu deactivation delay and pause popup transitions"),
        new AnimationDefinition(AnimationCategory.Startup, "startup", "startup logo, optional opening cinematic and menu swipe; user verified"),
        new AnimationDefinition(AnimationCategory.CardHover, "card-hover", "instant hand hover layout and card/upgrade preview feedback; independent of movement"),
        new AnimationDefinition(AnimationCategory.Tooltips, "tooltips", "enemy name and keyword hover delays; simple tooltip fade acceleration"),
        new AnimationDefinition(AnimationCategory.SelectionManeuvers, "selection-maneuvers", "3x playback for 239 shared-maneuver card definitions; native timeline markers retained; expanded coverage experimental"),
        new AnimationDefinition(AnimationCategory.EnemyAttacks, "enemy-attacks", "experimental 2x enemy attack timeline playback; native impact and completion markers retained")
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
