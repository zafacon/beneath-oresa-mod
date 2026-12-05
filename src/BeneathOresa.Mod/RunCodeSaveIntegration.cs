using BeneathOresa.Model;
using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using System.Text;

namespace BeneathOresa.Mod;

internal static class RunCodeSaveIntegration
{
    private static RunCodeSaveMetadata? metadata;
    private static RunCodeConfig? resumeCandidate;
    internal static void Initialize(string directory) =>
        metadata=new(Path.Combine(directory,"run-code-save.json"));

    // Exact native serialization input, before the asynchronous write. Never
    // associate an arbitrary file observed after a write with the active run.
    internal static void Prepare(string path,Il2CppSystem.Object data)
    {
        try
        {
            if(metadata==null || !string.Equals(Path.GetFileName(path),"game.data",StringComparison.OrdinalIgnoreCase)) return;
            var save=data.TryCast<SaveData>();
            var controller=RunController._instance;
            var run=controller==null?null:controller.Run;
            if(save?.runData==null || run==null || WorldSeedIntegration.CodeForSave(run) is not RunCodeConfig config) return;
            // Verify the serialized snapshot against a fresh extraction of the identified run.
            var extracted=new SaveData(run);
            extracted.runData=new RunDataExtractor().Extract(run);
            if(JsonUtility.ToJson(extracted)!=JsonUtility.ToJson(save)) return;
            string json=JsonUtility.ToJson(data);
            string encrypted=SerializationManager.EncryptDecrypt(json);
            metadata.Prepare(config,new UTF8Encoding(false).GetBytes(encrypted));
        }
        catch(Exception ex) { MelonLogger.Warning("Run code save metadata unavailable: "+ex.Message); }
    }

    internal static void BeforeLoad()
    {
        resumeCandidate=null;
        try
        {
            if(metadata==null) return;
            var path=SaveSystem.FullPath("game.data");
            if(File.Exists(path)) resumeCandidate=metadata.Recover(File.ReadAllBytes(path));
        }
        catch(Exception ex) { MelonLogger.Warning("Run code resume metadata unavailable: "+ex.Message); }
    }

    internal static void Observe(RunController controller,Run run)
    {
        if(resumeCandidate is not RunCodeConfig config) return;
        resumeCandidate=null;
        if(WorldSeedIntegration.RestoreCode(controller,run,config))
            MelonLogger.Msg("Restored run code "+RunCodeCodec.Encode(config)+"; RNG continuation not restored.");
    }

    internal static void CancelLoad()=>resumeCandidate=null;
}

[HarmonyPatch(typeof(SerializationManager),nameof(SerializationManager.SerializeAsync))]
internal static class RunCodeSavePatch
{
    private static void Prefix(string path,Il2CppSystem.Object data)=>RunCodeSaveIntegration.Prepare(path,data);
}

[HarmonyPatch(typeof(RunController),nameof(RunController.LoadRun))]
internal static class RunCodeLoadPatch
{
    private static void Prefix()=>RunCodeSaveIntegration.BeforeLoad();
}
