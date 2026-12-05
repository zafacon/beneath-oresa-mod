using BeneathOresa.Model;
using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using Il2CppProgression.Data;
using MelonLoader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

// Driven on the Unity main thread. Never invokes WrapUpPhase or StartRun.
internal static class RunCodeMenuFlow
{
    private enum Step { Idle, Hub, Mission, Hero, Companion, Ready, Confirmed, Failed }
    private static Step step;
    private static RunParams? target;
    private static RunCodeConfig? config => WorldSeedIntegration.Configuration.Imported;
    private static RunParams? menuParams;
    private static CompanionPhase? readyPhase;
    private static int originalRank, originalDifficulty;
    private static HeroAsset? originalHero, originalCompanion;
    private static MissionAsset? originalMission;
    private static float deadline;
    private static int nextFrame;
    private static string detail="Idle.";
    private static readonly List<Action> restorePortraits=new();

    internal static string StatusText() => detail;
    private static bool Active(MenuSceneGenericPhase phase) =>
        phase!=null && phase.gameObject.activeInHierarchy && phase._isOpening && !phase._isClosing;

    private static T? Phase<T>() where T:MenuSceneGenericPhase
    {
        var items=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<T>());
        return items.Select(x=>x.TryCast<T>()).SingleOrDefault(x=>x!=null && Active(x));
    }

    internal static string? Queue(RunCodeConfig value)
    {
        if(SceneManager.GetActiveScene().name!="Menu") return "Import requires the main menu.";
        if(step!=Step.Idle && step!=Step.Failed) return "Clear the existing imported selection first.";
        try
        {
            if(SaveSystem.SaveExists()) return "Existing saved run; finish or abandon it through the native menu before importing.";
            if(Phase<HubPhase>()==null) return "Import requires the idle main menu (hub).";
            target=RunCodeSelection.Resolve(value,RunCodeSelection.FindTemplate());

            menuParams=null;
            step=Step.Hub;
            detail="Imported selection queued; close the console to proceed.";
            return null;
        }
        catch(Exception ex) { return "Run code unavailable: "+ex.Message; }
    }

    private static void Advance(Step next)
    {
        step=next;
        deadline=Time.realtimeSinceStartup+15f;
        nextFrame=Time.frameCount+2;
        detail="Selecting: "+next;
    }

    private static bool SameParams(RunParams? p) =>
        p!=null && menuParams!=null && p.Pointer==menuParams.Pointer;
    internal static bool Matches(RunParams p) =>
        target!=null && SameParams(p) &&
        p.runTemplateAsset==target.runTemplateAsset &&
        p.heroAsset==target.heroAsset && p.companionAsset==target.companionAsset &&
        p.Mission==target.Mission && p.DifficultyLevelIndex==target.DifficultyLevelIndex;

    private static void SelectPortrait(Component ui, HeroAsset asset, bool companion)
    {
        var portraits=ui.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<HeroPortraitUI>(),true);
        var portrait=portraits.Select(x=>x.TryCast<HeroPortraitUI>())
            .Single(x=>x!=null && x.gameObject.activeInHierarchy && x._progressionStage?.hero==asset)!;
        var original=portrait._progressionStage;
        var sprite=portrait._portrait.sprite;
        bool locked=portrait._locker.activeSelf;
        bool interactable=portrait._toggle.interactable;
        restorePortraits.Add(() =>
        {
            if(portrait==null) return;
            portrait._progressionStage=original;
            portrait._portrait.sprite=sprite;
            portrait._locker.SetActive(locked);
            portrait._toggle.interactable=interactable;
        });
        portrait._progressionStage=new HeroStage(asset,
            companion ? HeroPlayableStatus.PlayableAsCompanion | HeroPlayableStatus.ViewableAsCompanion :
                HeroPlayableStatus.PlayableAsHero | HeroPlayableStatus.ViewableAsHero,0);
        portrait._portrait.sprite=asset.portrait;
        portrait._locker.SetActive(false);
        portrait._toggle.interactable=true;
        // Native pointer-click path broadcasts the selection to the phase, UI and 3D preview.
        portrait.OnPointerClick(null);
        portrait.SetSelected(true);
    }

    internal static void Update()
    {
        if(step==Step.Idle || step==Step.Failed || step==Step.Confirmed) return;
        try
        {
            if(SceneManager.GetActiveScene().name!="Menu") { Fail("Menu exited before confirmation."); return; }
            if(step==Step.Ready)
            {
                if(!Active(readyPhase!)) { Fail("Confirmation screen left."); return; }
                if(!Matches(readyPhase!.runParams)) { Fail("Selection changed; imported code cancelled."); return; }
                return;
            }
            if(OresaConsoleOverlay.BlocksGameplayInput) return;
            if(step!=Step.Hub && Time.realtimeSinceStartup>deadline)
            { Fail("Native selection phase did not become ready."); return; }
            if(Time.frameCount<nextFrame) return;
            switch(step)
            {
                case Step.Hub:
                    var hub=Phase<HubPhase>() ?? throw new InvalidOperationException("Main menu no longer active.");
                    if(SaveSystem.SaveExists()) throw new InvalidOperationException("Existing saved run.");
                    Advance(Step.Mission);
                    hub.MoveOnToStartPhase();
                    break;
                case Step.Mission:
                    var mission=Phase<MissionPhase>();
                    if(mission==null) return;
                    menuParams=mission.runParams;
                    if(menuParams==null || menuParams.runTemplateAsset!=target!.runTemplateAsset)
                        throw new InvalidOperationException("Unexpected menu parameters.");
                    originalHero=menuParams.heroAsset;
                    originalCompanion=menuParams.companionAsset;
                    originalMission=menuParams.Mission;
                    originalRank=menuParams.UnlockedDifficultyLevel;
                    originalDifficulty=menuParams.DifficultyLevelIndex;
                    menuParams.InitializeDifficultyLevel(target.UnlockedDifficultyLevel);
                    menuParams.SetDifficultyLevelIndex(target.DifficultyLevelIndex);
                    // Native mission selection updates persistent overlay widgets and advances.
                    Advance(Step.Hero);
                    mission.OnMissionSelected(target.Mission);
                    break;
                case Step.Hero:
                    var hero=Phase<HeroPhase>();
                    if(hero==null) return;
                    if(!SameParams(hero.runParams)) throw new InvalidOperationException("Hero parameters changed.");
                    SelectPortrait(hero._heroPhaseUI,target!.heroAsset,false);
                    if(hero.runParams.heroAsset!=target.heroAsset) throw new InvalidOperationException("Native hero selection failed.");
                    Advance(Step.Companion);
                    hero.MoveOnToNextPhase();
                    break;
                case Step.Companion:
                    var companion=Phase<CompanionPhase>();
                    if(companion==null) return;
                    if(!SameParams(companion.runParams)) throw new InvalidOperationException("Companion parameters changed.");
                    SelectPortrait(companion._companionPhaseUI,target!.companionAsset,true);
                    if(!Matches(companion.runParams)) throw new InvalidOperationException("Native selections do not match code.");
                    readyPhase=companion;
                    step=Step.Ready;
                    detail="Ready: "+RunCodeCodec.Encode(config!.Value)+"; confirm using native companion screen.";
                    MelonLogger.Msg(detail);
                    break;
            }
        }
        catch(Exception ex) { Fail(ex.Message); }
    }

    // Confirmation is a user action in the native menu, not an automation action.
    internal static bool Confirm(CompanionPhase phase)
    {
        if(step==Step.Idle || step==Step.Failed) return WorldSeedIntegration.ConfirmDraft(phase.runParams);
        if(step!=Step.Ready || readyPhase==null || phase.Pointer!=readyPhase.Pointer || !Matches(phase.runParams))
        {
            Fail("Confirmation blocked: code selection is not ready or has changed.");
            return false;
        }
        if(!WorldSeedIntegration.ConfirmDraft(phase.runParams)) return false;
        step=Step.Confirmed;
        detail="Confirmed imported selection.";
        return true;
    }

    internal static bool AuthorizeStart(RunCodeConfig value,RunParams p) =>
        step==Step.Confirmed && config==value && Matches(p);

    internal static bool ReturnToHub(CompanionPhase phase)
    {
        if(step!=Step.Ready || config==null || readyPhase==null || phase.Pointer!=readyPhase.Pointer) return false;
        try
        {
            var hub=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<HubPhase>())
                .Select(x=>x.TryCast<HubPhase>()).Single(x=>x!=null)!;
            // Close the final phase and restore scoped changes before reopening the hub.
            phase.Close();
            Clear();
            foreach(var item in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MenuCharacterList>()))
            {
                var preview=item.TryCast<MenuCharacterList>();
                if(preview==null || !preview.gameObject.activeInHierarchy) continue;
                preview.OnCompanionPhaseActiveStatusChanged(false);
                preview.OnHeroPhaseActiveStatusChanged(false);
            }
            foreach(var item in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MenuOverlayUI>()))
            {
                var overlay=item.TryCast<MenuOverlayUI>();
                if(overlay!=null && overlay.gameObject.scene.IsValid()) overlay.Disable();
            }
            hub.Open();
            MelonLogger.Msg("Imported Back: restored selections and exited character preview.");
            return true;
        }
        catch(Exception ex)
        {
            MelonLogger.Warning("Imported Back failed: "+ex.Message);
            return false;
        }
    }

    internal static void Clear()
    {
        foreach(var restore in restorePortraits)
            try { restore(); } catch(Exception ex) { MelonLogger.Warning("Portrait restoration: "+ex.Message); }
        restorePortraits.Clear();
        if(menuParams!=null && originalRank>0 && step!=Step.Confirmed)
        {
            try
            {
                menuParams.InitializeDifficultyLevel(originalRank);
                menuParams.SetDifficultyLevelIndex(originalDifficulty);
                menuParams.heroAsset=originalHero;
                menuParams.companionAsset=originalCompanion;
                menuParams.Mission=originalMission;
            }
            catch(Exception ex) { MelonLogger.Warning("Difficulty restoration: "+ex.Message); }
        }
        originalRank=0; originalDifficulty=0;
        originalHero=null; originalCompanion=null; originalMission=null;
        target=null; menuParams=null; readyPhase=null;
        WorldSeedIntegration.Configuration.ResetMenu();
        step=Step.Idle; detail="Idle.";
    }

    private static void Fail(string reason)
    {
        Clear();
        step=Step.Failed;
        detail="Import failed: "+reason+" Clear run before trying again.";
        MelonLogger.Warning(detail);
    }
}

[HarmonyPatch(typeof(CompanionPhase),nameof(CompanionPhase.WrapUpPhase))]
internal static class ImportedConfirmationPatch
{
    private static bool Prefix(CompanionPhase __instance) => RunCodeMenuFlow.Confirm(__instance);
}

[HarmonyPatch(typeof(MissionPhase),nameof(MissionPhase.OpenPhase))]
internal static class RegularDraftPatch
{
    private static void Postfix(MissionPhase __instance) => WorldSeedIntegration.BeginDraft(__instance.runParams);
}

[HarmonyPatch(typeof(HubPhase),nameof(HubPhase.OpenPhase))]
internal static class DraftReturnToHubPatch
{
    private static void Postfix()
    {
        if(WorldSeedIntegration.Configuration.Imported==null)
            WorldSeedIntegration.Configuration.ResetMenu();
    }
}
