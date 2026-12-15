namespace BeneathOresa.Model;

// Installed game 1.1.5: exact card IDs with the shared H_Maneuver_01
// sequence, one delegate root, no nested timeline or explicit WaitNode.
// Source: graph archive 889641957c09959a64a4b5efc2b4c4ccf18f5ee8.
// This is a speed-only allowlist, not proof that effects are cosmetic.
// Runtime also verifies the native action, actor, markers and director.
public static class SelectionManeuverPolicy
{
    public const double PlaybackSpeed = 3d;
    private static readonly HashSet<string> Cards = new(StringComparer.Ordinal)
    {
        "Faction1Card26B", "Faction1Card33", "Faction1Card33A", "Faction1Card33B",
        "Faction1Card34", "Faction1Card34A", "Faction1Card34B", "Faction1Card35",
        "Faction1Card35A", "Faction1Card35B", "Faction1Card36", "Faction1Card36A",
        "Faction1Card36B", "Faction1Card37", "Faction1Card37A", "Faction1Card37B",
        "Faction1Card38", "Faction1Card38A", "Faction1Card38B", "Faction1Card39",
        "Faction1Card39A", "Faction1Card39B", "Faction1Card40", "Faction1Card40A",
        "Faction1Card40B", "Faction1Card41", "Faction1Card41A", "Faction1Card41B",
        "Faction1Card46", "Faction1Card46A", "Faction1Card46B", "Faction1Card47",
        "Faction1Card47A", "Faction1Card47B", "Faction1Card48", "Faction1Card48A",
        "Faction1Card48B", "Faction1Card49", "Faction1Card49A", "Faction1Card49B",
        "Faction1Card50", "Faction1Card50A", "Faction1Card50B", "Faction1Card52",
        "Faction1Card52A", "Faction1Card52B", "Faction1Card53", "Faction1Card53A",
        "Faction1Card53B", "Faction1Card54", "Faction1Card54A", "Faction1Card54B",
        "Faction1Card55", "Faction1Card55A", "Faction1Card55B", "Faction1Card57B",
        "Faction1Card58", "Faction1Card58A", "Faction1Card58B", "Faction1Card59",
        "Faction1Card59A", "Faction1Card59B", "Faction1Card60", "Faction1Card60A",
        "Faction1Card60B", "Faction1Card61", "Faction1Card61A", "Faction1Card61B",
        "Faction1Starter2", "Faction1Starter2A", "Faction1Starter2B", "Faction2Card33",
        "Faction2Card33A", "Faction2Card33B", "Faction2Card34", "Faction2Card34A",
        "Faction2Card34B", "Faction2Card35", "Faction2Card35A", "Faction2Card35B",
        "Faction2Card36", "Faction2Card36A", "Faction2Card36B", "Faction2Card38",
        "Faction2Card38A", "Faction2Card38B", "Faction2Card39", "Faction2Card39A",
        "Faction2Card39B", "Faction2Card41", "Faction2Card41A", "Faction2Card41B",
        "Faction2Card44A", "Faction2Card44B", "Faction2Card45", "Faction2Card45A",
        "Faction2Card45B", "Faction2Card47", "Faction2Card47A", "Faction2Card47B",
        "Faction2Card48", "Faction2Card48A", "Faction2Card48B", "Faction2Card49",
        "Faction2Card49A", "Faction2Card49B", "Faction2Card50", "Faction2Card50A",
        "Faction2Card50B", "Faction2Card51", "Faction2Card51A", "Faction2Card51B",
        "Faction2Card52", "Faction2Card52A", "Faction2Card52B", "Faction2Card53",
        "Faction2Card53A", "Faction2Card53B", "Faction2Card56", "Faction2Card56A",
        "Faction2Card56B", "Faction2Card57", "Faction2Card57A", "Faction2Card57B",
        "Faction2Card58", "Faction2Card58A", "Faction2Card58B", "Faction2Card59",
        "Faction2Card59A", "Faction2Card59B", "Faction2Card60", "Faction2Card60A",
        "Faction2Card60B", "Faction2Card61", "Faction2Card61A", "Faction2Card61B",
        "Faction2Starter2", "Faction2Starter2A", "Faction2Starter2B", "Faction3Card33",
        "Faction3Card33A", "Faction3Card33B", "Faction3Card34", "Faction3Card34A",
        "Faction3Card34B", "Faction3Card35", "Faction3Card35A", "Faction3Card35B",
        "Faction3Card36", "Faction3Card36A", "Faction3Card36B", "Faction3Card37",
        "Faction3Card37A", "Faction3Card37B", "Faction3Card38", "Faction3Card38A",
        "Faction3Card38B", "Faction3Card39", "Faction3Card39A", "Faction3Card39B",
        "Faction3Card40", "Faction3Card40A", "Faction3Card40B", "Faction3Card44",
        "Faction3Card44A", "Faction3Card44B", "Faction3Card45", "Faction3Card45A",
        "Faction3Card45B", "Faction3Card48", "Faction3Card48A", "Faction3Card48B",
        "Faction3Card49", "Faction3Card49A", "Faction3Card49B", "Faction3Card51",
        "Faction3Card51A", "Faction3Card51B", "Faction3Card56", "Faction3Card56A",
        "Faction3Card56B", "Faction3Card59", "Faction3Card59A", "Faction3Card59B",
        "Faction3Card61", "Faction3Card61A", "Faction3Card61B", "Faction3Starter2",
        "Faction3Starter2A", "Faction3Starter2B", "Hero10Card1", "Hero10Card1A",
        "Hero10Card1B", "Hero10Card2", "Hero10Card2A", "Hero10Card2B",
        "Hero1Card2", "Hero1Card2A", "Hero1Card2B", "Hero2Card2",
        "Hero2Card2A", "Hero2Card2B", "Hero3Card2", "Hero3Card2A",
        "Hero3Card2B", "Hero8Card3", "Hero8Card3A", "Hero8Card3B",
        "Hero9Card2", "Hero9Card2A", "Hero9Card2B", "NeutralCardADA2",
        "NeutralCardANT115_0", "NeutralCardF3MP", "NeutralCardF3RI", "NeutralCardF3RIDIG",
        "NeutralCardF3RIUP", "NeutralCardF3SA", "NeutralCardH5MP", "NeutralCardH5MPUP",
        "NeutralCardH5MPUPA", "NeutralCardH5MPUPB", "NeutralCardMEB01", "NeutralCardMEB02",
        "NeutralCardMEB03", "NeutralCardMEB04", "NeutralCardMEB06", "NeutralCardMEB07",
        "NeutralCardMEB08", "NeutralCardMissionH4VAR2", "NeutralCardZS4", "NeutralCardZS5",
        "NeutralCardZS6", "TeamworkHero1Card2", "TeamworkHero3Card2", "TeamworkHero4Card2",
        "TeamworkHero4Card3", "TeamworkHero5Card2", "TeamworkHero6Card1",
    };

    public static int CardCount => Cards.Count;

    public static bool Allows(string cardAsset, string sequenceAsset) =>
        sequenceAsset == "H_Maneuver_01" && Cards.Contains(cardAsset);

    public static bool AllowsMarkers(int delegateRoots, int delegateMarkers, int skipMarkers) =>
        delegateRoots == 1 && delegateMarkers == 1 && skipMarkers == 1;
}
