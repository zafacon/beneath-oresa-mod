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
    RngTests.Run(Check);
    CheckpointTests.Run(Check,directory);
    SeedCommandTests.Run(Check,directory);
    RunCodeTests.Run(Check);
    RunConfigurationTests.Run(Check);
    RunCodeSaveTests.Run(Check,directory);
    Console.WriteLine($"{passed} tests passed");
}
finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
