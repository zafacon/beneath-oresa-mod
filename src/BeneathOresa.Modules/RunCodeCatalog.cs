namespace BeneathOresa.Modules;

// Frozen V1 ordering. Never sort/reindex this table based on a player's profile.
// Names are asset names, not localized UI labels or Unity instance IDs.
public static class RunCodeCatalog
{
    private static readonly string[] Expeditions =
    {
        "Mission-0-01", "Mission-0-02", "Mission-0-03",
        "Mission-0-04", "Mission-0-05", "Mission-0-06",
        "Mission-01", "Mission-02", "Mission-03", "Mission-04",
        "Mission-05", "Mission-06", "Mission-07", "Mission-08",
        "Mission-09", "Mission-10", "Mission-11", "Mission-12",
        "Mission-13", "Mission-14", "Mission-15", "Mission-16",
        "Mission-17", "Mission-18", "Mission-19", "Mission-20",
        "Mission-21", "Mission-22", "Mission-23", "Mission-24",
        "Mission-25", "Mission-26", "Mission-27", "Mission-28",
        "Mission-29", "Mission-30", "Mission-31", "Mission-32",
        "Mission-33", "Mission-34", "Mission-35"
    };
    private static readonly (int Hero, int Companion)[] Pairs =
    {
        (1,2),(1,3),(1,5),(1,6),(1,9),(1,10),
        (2,1),(2,3),(2,5),(2,6),(2,9),(2,10),
        (3,1),(3,2),(3,5),(3,6),(3,9),(3,10),(3,11),
        (4,2),(4,3),(4,5),(4,6),(4,9),(4,10),
        (5,2),(5,3),(5,4),(5,6),(5,9),(5,10),
        (6,2),(6,3),(6,4),(6,5),(6,7),(6,9),(6,10),
        (8,2),(8,3),(8,5),(8,6),(8,9),(8,10),
        (9,2),(9,3),(9,5),(9,6),(9,8),(9,10),
        (10,2),(10,3),(10,5),(10,6),(10,8),(10,9)
    };

    public static int ExpeditionCount => Expeditions.Length;
    public static int PairCount => Pairs.Length;
    public static int FindExpedition(string name) => Array.IndexOf(Expeditions, name);
    public static int FindPair(int hero, int companion) => Array.IndexOf(Pairs, (hero, companion));
    public static string GetExpedition(int index) => Expeditions[index];
    public static (int Hero, int Companion) GetPair(int index) => Pairs[index];
}
