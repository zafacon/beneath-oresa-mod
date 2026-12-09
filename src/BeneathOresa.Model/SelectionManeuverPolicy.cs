namespace BeneathOresa.Model;

// Only asset pairs inspected as selection-related maneuver cards. Unknown
// cards, sequence assets, attacks and generic timelines fail closed.
public static class SelectionManeuverPolicy
{
    public const double PlaybackSpeed = 3d;
    public static bool Allows(string cardAsset, string sequenceAsset) =>
        sequenceAsset == "H_Maneuver_01" && cardAsset is
        "Faction3Card37" or "Faction3Card37A" or "Faction3Card37B" or
        "Faction3Card40" or "Faction3Card40A" or "Faction3Card40B" or
        "NeutralCardH5MP" or "NeutralCardH5MPUP" or "NeutralCardH5MPUPA" or "NeutralCardH5MPUPB";
}
