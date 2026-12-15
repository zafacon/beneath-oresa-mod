namespace BeneathOresa.Model;

public enum AnimationCategory { Cards, CardSelection, Ammo, CombatUi, Rewards, Transitions, Menus, Startup, CardHover, Tooltips, SelectionManeuvers, EnemyAttacks }

public sealed record AnimationDefinition(AnimationCategory Category, string Name, string Coverage);

public interface IAnimationState
{
    bool IsEnabled(AnimationCategory category);
    void SetEnabled(IReadOnlyCollection<AnimationCategory> categories, bool enabled);
}
