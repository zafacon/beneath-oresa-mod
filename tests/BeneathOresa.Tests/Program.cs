using BeneathOresa.Model;
using BeneathOresa.Modules;
using BeneathOresa.Interfaces.Console;

var directory = Path.Combine(Path.GetTempPath(), "oresa-tests-" + Guid.NewGuid());
var path = Path.Combine(directory, "animations.json");
int passed = 0;
void Check(bool result, string name) { if (!result) throw new Exception(name); passed++; Console.WriteLine("PASS " + name); }
try
{
    var settings = new AnimationSettings(path, true);
    var grammar = AnimationCommands.Create(settings);
    var executor = new CanonicalCommandExecutor(grammar);
    Check(!settings.IsEnabled(AnimationCategory.Cards), "legacy migration");
    Check(executor.ExecuteDetailed("enable animation cards").Success && settings.IsEnabled(AnimationCategory.Cards), "enable cards");
    Check(!settings.IsEnabled(AnimationCategory.CardSelection), "independent category");
    Check(new AnimationSettings(path, false).IsEnabled(AnimationCategory.Cards), "persistence");
    Check(!executor.ExecuteDetailed("disable animation 3d").Success && settings.IsEnabled(AnimationCategory.Cards), "reject 3D");
    Check(!executor.ExecuteDetailed("disable animation cards extra").Success && settings.IsEnabled(AnimationCategory.Cards), "reject extra args");
    Check(executor.ExecuteDetailed("disable animation all").Success && AnimationSettings.Definitions.All(d => !settings.IsEnabled(d.Category)), "disable all");
    Check(executor.ExecuteDetailed("enable animation all").Success && AnimationSettings.Definitions.All(d => settings.IsEnabled(d.Category)), "enable all");
    Check(executor.Execute("status animation").Contains("combat-ui: on | victory label suppression"), "truthful coverage");
    Check(executor.Execute("help animation").Contains("enable animation"), "shared help");
    var completion = new ConsoleCommandAssistance(grammar).Complete("disable animation card-s", 24);
    Check(completion.Text.Contains("card-selection"), "category completion");
    Check(!new AnimationSettings(Path.Combine(directory,"legacy-off.json"), false).IsEnabled(AnimationCategory.Cards) == false, "legacy off migration");
    Check(executor.ExecuteDetailed("disable animation ammo").Success && !settings.IsEnabled(AnimationCategory.Ammo) && settings.IsEnabled(AnimationCategory.Cards), "ammo independent");
    Check(executor.ExecuteDetailed("enable animation ammo").Success && settings.IsEnabled(AnimationCategory.Ammo), "restore ammo");
    Check(executor.ExecuteDetailed("disable animation startup").Success && !settings.IsEnabled(AnimationCategory.Startup) && settings.IsEnabled(AnimationCategory.Transitions), "startup independent");
    Check(executor.ExecuteDetailed("enable animation startup").Success && settings.IsEnabled(AnimationCategory.Startup), "restore startup");
    Check(executor.ExecuteDetailed("disable animation rewards").Success && !settings.IsEnabled(AnimationCategory.Rewards) && settings.IsEnabled(AnimationCategory.CardSelection), "reward independent");
    Check(executor.ExecuteDetailed("disable animation combat-ui").Success && !settings.IsEnabled(AnimationCategory.CombatUi), "victory domain");
    Check(executor.ExecuteDetailed("enable animation rewards").Success && settings.IsEnabled(AnimationCategory.Rewards) && !settings.IsEnabled(AnimationCategory.CombatUi), "reward restore independent of victory");
    Check(executor.ExecuteDetailed("disable animation card-hover").Success && !settings.IsEnabled(AnimationCategory.CardHover) && settings.IsEnabled(AnimationCategory.Cards), "hover independent of movement");
    Check(!new AnimationSettings(path, false).IsEnabled(AnimationCategory.CardHover), "hover persistence");
    Check(executor.ExecuteDetailed("disable animation cards").Success && !settings.IsEnabled(AnimationCategory.Cards), "accelerated movement category");
    Check(executor.ExecuteDetailed("enable animation card-hover").Success && settings.IsEnabled(AnimationCategory.CardHover) && !settings.IsEnabled(AnimationCategory.Cards), "movement independent of hover");
    Check(executor.ExecuteDetailed("disable animation tooltips").Success && !settings.IsEnabled(AnimationCategory.Tooltips) && settings.IsEnabled(AnimationCategory.CardHover), "tooltips independent of hover");
    Check(!new AnimationSettings(path, false).IsEnabled(AnimationCategory.Tooltips), "tooltip persistence");
    Check(executor.ExecuteDetailed("enable animation tooltips").Success && settings.IsEnabled(AnimationCategory.Tooltips) && !settings.IsEnabled(AnimationCategory.Cards), "tooltip restore independent of movement");
    Check(SelectionManeuverPolicy.Allows("NeutralCardF3RI", "H_Maneuver_01") && SelectionManeuverPolicy.Allows("NeutralCardF3RIUP", "H_Maneuver_01") && SelectionManeuverPolicy.Allows("NeutralCardF3RIDIG", "H_Maneuver_01"), "Ammo Trick variants");
    Check(SelectionManeuverPolicy.Allows("Faction1Card53", "H_Maneuver_01") && SelectionManeuverPolicy.Allows("Faction1Card53A", "H_Maneuver_01") && SelectionManeuverPolicy.Allows("Faction1Card53B", "H_Maneuver_01"), "End of Reign variants");
    Check(executor.ExecuteDetailed("disable animation enemy-attacks").Success && !settings.IsEnabled(AnimationCategory.EnemyAttacks) && settings.IsEnabled(AnimationCategory.SelectionManeuvers), "enemy attacks independent");
    Check(executor.ExecuteDetailed("enable animation enemy-attacks").Success && settings.IsEnabled(AnimationCategory.EnemyAttacks), "restore enemy attacks");
    Check(SelectionManeuverPolicy.Allows("Faction3Card37", "H_Maneuver_01"), "precog maneuver allowlist");
    Check(SelectionManeuverPolicy.Allows("NeutralCardH5MPUPA", "H_Maneuver_01"), "whispers maneuver allowlist");
    Check(!SelectionManeuverPolicy.Allows("Faction3Card37", "H_Fire_Quick_01"), "reject attacks on allowlisted card");
    Check(!SelectionManeuverPolicy.Allows("UnknownCard", "H_Maneuver_01"), "reject unreviewed cards");
    Check(SelectionManeuverPolicy.CardCount == 239, "shared maneuver inventory count");
    Check(SelectionManeuverPolicy.Allows("Faction1Card34", "H_Maneuver_01") &&
          SelectionManeuverPolicy.Allows("Faction2Starter2", "H_Maneuver_01") &&
          SelectionManeuverPolicy.Allows("Faction3Starter2", "H_Maneuver_01"), "shared maneuver coverage across factions");
    Check(!SelectionManeuverPolicy.Allows("Faction1Card43", "H_Maneuver_01") &&
          !SelectionManeuverPolicy.Allows("TeamworkHero8Card2", "H_Maneuver_01") &&
          !SelectionManeuverPolicy.Allows("TeamworkHero1Card1", "H_Maneuver_01"), "exclude nested timeline and wait");
    Check(SelectionManeuverPolicy.AllowsMarkers(1, 1, 1) &&
          !SelectionManeuverPolicy.AllowsMarkers(0, 1, 1) &&
          !SelectionManeuverPolicy.AllowsMarkers(2, 1, 1) &&
          !SelectionManeuverPolicy.AllowsMarkers(1, 2, 1) &&
          !SelectionManeuverPolicy.AllowsMarkers(1, 1, 0), "fail closed on unexpected maneuver markers");
    Check(executor.ExecuteDetailed("disable animation selection-maneuvers").Success && !settings.IsEnabled(AnimationCategory.SelectionManeuvers), "maneuver category independent");
    Check(!new AnimationSettings(path, false).IsEnabled(AnimationCategory.SelectionManeuvers), "maneuver persistence");
    Check(executor.ExecuteDetailed("enable animation selection-maneuvers").Success && settings.IsEnabled(AnimationCategory.SelectionManeuvers), "restore maneuvers");
    var consolePath = Path.Combine(directory, "console.json");
    Check(ConsolePreferences.Load(consolePath) == new ConsolePreferences(), "console default preferences");
    new ConsolePreferences(28,"midnight",false).Save(consolePath);
    Check(ConsolePreferences.Load(consolePath) == new ConsolePreferences(28,"midnight",false), "console preference roundtrip");
    new ConsolePreferences(900,"unknown",true).Save(consolePath);
    Check(ConsolePreferences.Load(consolePath) == new ConsolePreferences(40,"graphite",true), "console preference normalization");
    new ConsolePreferences(28,"midnight",false,55).Save(consolePath);
    Check(ConsolePreferences.Load(consolePath) == new ConsolePreferences(28,"midnight",false,55), "console opacity persistence");
    Check(new ConsolePreferences(BackgroundOpacity:-10).Normalize().BackgroundOpacity == 20
        && new ConsolePreferences(BackgroundOpacity:200).Normalize().BackgroundOpacity == 100, "console opacity bounds");
    File.WriteAllText(consolePath,"{\"FontSize\":25,\"Theme\":\"graphite\",\"Wrap\":true}");
    Check(ConsolePreferences.Load(consolePath).BackgroundOpacity == 100, "console old preferences default opaque");
    File.WriteAllText(consolePath,"invalid json");
    Check(ConsolePreferences.Load(consolePath) == new ConsolePreferences(), "console corrupt preferences fallback");
    RngTests.Run(Check);
    CheckpointTests.Run(Check,directory);
    SeedCommandTests.Run(Check,directory);
    RunCodeTests.Run(Check);
    RunConfigurationTests.Run(Check);
    RunCodeSaveTests.Run(Check,directory);
    Console.WriteLine($"{passed} tests passed");
}
finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
