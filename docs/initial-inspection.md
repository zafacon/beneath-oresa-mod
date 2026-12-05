# Initial inspection — 2026-12-05

## Installed build
- Host: archlinux; Steam app 1803400, build 17385018.
- Game: /home/downloads/SteamLibrary/steamapps/common/Beneath Oresa
- Unity 2022.3.7f1, Windows x64 IL2CPP, metadata header version 29.
- GameAssembly.dll SHA256: 6b173c7c44eccaf3e6ccda78963b3b563c9e051f7f3b5c30cc77a0be30b87e15
- global-metadata.dat SHA256: 2c83869097df24586e32a143dec0377496ca9f8156edbafe5d309f3db5b5fe76
- No standard loader installation visible. Existing Proton save directories include profile.data and logs; contents not modified.
- Cpp2IL 2022.1.0+b5ad444b82267cb1e4b88b8b373c008105bdea52 extracted dummy assemblies successfully, mapping 111307 method definitions across the application. Local monodis type, method and field indexes are ignored by Git.

## Static API candidates (Assembly-CSharp)
- RunController.StartRun(RunParams), LoadRun(), EncounterCompleted(), ChapterCompleted(), Reset(), victory/defeat getters.
- RunFactory.Build(RunParams), SetupHero, SetupTeamwork, SetupDeck, SetupDifficultyLevels, SetupMission.
- RunParams: runTemplateAsset, heroAsset, companionAsset, DifficultyLevelIndex, Mission. No explicit seed field identified.
- ProceduralGeneration.Engine.GenerateRun(), EncounterGenerator.GenerateEncounter(bool), MapGenerator.GenerateMap().
- SeedSystem.Generate(): int; Apply(int); Revert(); private UnityEngine.Random.State initialState. Call sites and scope unknown.
- RunTemplateAsset contains chapter configs/templates, encounters, warbands, card/equipment/hero/faction collections, difficulty levels and missions.
- MissionAsset.runRules contains RunRuleAsset entries; rules expose activation and comes-into-play behaviours and optional card.
- CardRewardSystem.Get and EquipmentRewardSystem.GetRegular/GetBoss are reward candidates.
- RunData has deck, hero, teamwork, equipment, difficulty, mission/template asset IDs, mode and chapter/encounter indices. Meaning of mode not established.
- SaveSystem.SaveGame, LoadGameAsync, ClearSave, SaveProfile, LoadProfileAsync. Keep vanilla saves isolated.
- GameoverScore and GameOverUI are scoring/UI candidates; Teamwork.CurrentScore is not assumed to be tournament score.

## Next steps
Trace native call sites for SeedSystem and RunFactory, inspect menu and game-over flow, and identify asset IDs and save lifecycle. Establish read-only runtime probes in a separate development copy before modifying behavior. Test seed reproducibility including rewards and resume; signatures alone do not establish determinism. Define mod feature requirements before implementing behavior. No new gameplay mode or external service is assumed.

## Reference principles
Use game-independent contracts, game-specific adapters, explicit capability availability, requested/applied/verified distinction, staged packaging, and isolated tests. Roguebook Mirror is a technical reference only; scheduling, leaderboards and an external service are not project requirements. No code copied from sibling repos.
