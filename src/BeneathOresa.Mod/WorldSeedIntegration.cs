using BeneathOresa.Model;
using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using Il2CppProceduralGeneration;
using MelonLoader;
using System.Security.Cryptography;
using System.Text;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

internal static class WorldSeedIntegration
{
    private static ISeedSettings? settings;
    private static int? pendingSeed;
    private static bool starting;
    private static RngCoordinator? activeCoordinator;
    private static Run? activeRun;
    private static RunCodeConfig? activeCode;
    internal static readonly RunConfigurationService Configuration=new();
    private static readonly RunCodeCommands runCodes=new(Configuration);
    private static RunCodeConfig? pendingCode;
    private static IntPtr activeController;
    private static string lastCleanup = "none";
    private static int identityMisses;
    internal static RunCodeConfig? CurrentCode
    {
        get
        {
            var controller=RunController._instance;
            var run=controller==null?null:controller.Run;
            return run!=null && activeRun!=null && run.Pointer==activeRun.Pointer &&
                controller!.Pointer==activeController ? activeCode : null;
        }
    }

    private static bool MatchesCode(Run run,RunCodeConfig config) =>
        run.template?.name=="Regular" && run.mission!=null && run.hero?.asset!=null &&
        run.teamwork?.companion!=null && RunCodeCatalog.FindExpedition(run.mission.name)==config.Expedition &&
        RunCodeCatalog.FindPair((int)run.hero.asset.type,(int)run.teamwork.companion.type)==config.Pair &&
        run.difficultyLevelIndex==config.Difficulty;

    internal static RunCodeConfig? CodeForSave(Run run)
    {
        if(activeRun!=null && activeRun.Pointer==run.Pointer && activeCode is RunCodeConfig value && MatchesCode(run,value)) return value;
        if(starting && generated && Configuration.Confirmed is RunCodeConfig confirmed && MatchesCode(run,confirmed)) return confirmed;
        return null;
    }

    internal static bool RestoreCode(RunController controller,Run run,RunCodeConfig config)
    {
        if(starting || activeRun!=null || !MatchesCode(run,config)) return false;
        activeRun=run; activeController=controller.Pointer; activeCode=config;
        Configuration.RestoreActive(config);
        return true;
    }
    internal static RngCoordinator? ActiveCoordinator
    {
        get
        {
            if (activeCoordinator == null || activeRun == null || activeCoordinator.IsFaulted) return null;
            var controller=RunController._instance;
            var current=controller == null ? null : controller.Run;
            return controller != null && controller.Pointer == activeController && current != null && current.Pointer == activeRun.Pointer ? activeCoordinator : null;
        }
    }
    internal static void ClearActive(string reason)
    {
        if (activeCoordinator != null || activeRun != null)
        {
            lastCleanup = reason;
            MelonLogger.Msg($"Seed lifecycle cleanup: {reason}; {DeckSeedIntegration.Status}");
        }
        activeCoordinator=null;
        activeRun=null;
        activeCode=null;
        Configuration.ClearActive();
        activeController=IntPtr.Zero;
        identityMisses=0;
        DeckSeedIntegration.Stop();
    }

    // Observe the actual controller/run, not a potentially shared native Reset body.
    // Never detach from inside a native shuffle callback.
    internal static void ObserveRun()
    {
        if (activeRun == null)
        {
            if(!starting && SceneManager.GetActiveScene().name!="Menu")
            {
                var controller=RunController._instance;
                if(controller!=null && controller.Run!=null) RunCodeSaveIntegration.Observe(controller,controller.Run);
            }
            return;
        }
        try
        {
            var controller=RunController._instance;
            var current=controller == null ? null : controller.Run;
            if (controller != null && controller.Pointer == activeController &&
                current != null && current.Pointer == activeRun.Pointer)
            {
                identityMisses=0;
                return;
            }
            // One transient missing reference during scene switching is not termination.
            // Callback identity checks independently prevent seeding a replacement run.
            if (++identityMisses < 2) return;
            ClearActive("observed run/controller identity changed or disappeared");
        }
        catch(Exception ex)
        {
            MelonLogger.Warning("Seed lifecycle observation failed: "+ex.Message);
            ClearActive("run identity observation failed");
        }
    }
    private static bool generated;
    private static string status = "World generation: ready; no seeded world generated this session.";
    internal static void Register(CommandGrammar grammar, ISeedSettings value)
    {
        SeedCommands.Register(grammar, value, () => status + "\n" + DeckSeedIntegration.Status + "\nLast lifecycle cleanup: " + lastCleanup + "\nOther gameplay RNG and seeded resume: unavailable.");
        grammar.RegisterDomain(new("world", "World-generation diagnostics."));
        grammar.Register(new("test", "world", "Test isolated world generation at the menu.",
            Array.Empty<ArgumentDefinition>(),
            Handler: _ => TestWorld()));
        var catalog=new CommandCatalogService(new GameCatalogAdapter());
        RunCatalogCommands.Register(grammar,catalog);
        runCodes.Register(grammar, () => CurrentCode, RunCodeMenuFlow.Queue, RunCodeMenuFlow.StatusText, RunCodeMenuFlow.Clear,catalog);
        settings = value;
    }

    internal static void BeginDraft(RunParams p)
    {
        if(settings==null || p?.runTemplateAsset?.name!="Regular" || Configuration.Imported!=null) return;
        if(Configuration.DraftSeed==null) Configuration.BeginDraft(settings.NextSeed);
    }

    internal static RunCodeConfig? Preview(RunParams p)
    {
        if(p?.runTemplateAsset?.name!="Regular" || p.heroAsset==null || p.companionAsset==null || p.Mission==null) return null;
        return Configuration.UpdateDraft(RunCodeCatalog.FindExpedition(p.Mission.name),
            RunCodeCatalog.FindPair((int)p.heroAsset.type,(int)p.companionAsset.type),p.DifficultyLevelIndex);
    }

    internal static bool ConfirmDraft(RunParams p)
    {
        if(settings==null || p?.runTemplateAsset?.name!="Regular") return true;
        BeginDraft(p);
        if(p.heroAsset==null || p.companionAsset==null || p.Mission==null) return false;
        return Configuration.Confirm(RunCodeCatalog.FindExpedition(p.Mission.name),
            RunCodeCatalog.FindPair((int)p.heroAsset.type,(int)p.companionAsset.type),p.DifficultyLevelIndex);
    }

    internal static void Begin(RunController controller, RunParams runParams)
    {
        RunCodeSaveIntegration.CancelLoad();
        pendingCode=null;
        if(runCodes.Staged is RunCodeConfig staged)
        {
            if(!RunCodeMenuFlow.AuthorizeStart(staged,runParams))
                throw new InvalidOperationException("Imported run was not confirmed with matching native selections. Clear run or reimport.");
            pendingCode=staged;
            MelonLogger.Msg("Applying imported run code: "+RunCodeCodec.Encode(staged));
        }
        ClearActive("new StartRun");
        starting = true;
        generated = false;
        pendingSeed = pendingCode?.Seed ?? Configuration.ConfirmedSeed ?? settings?.NextSeed;
        status = pendingSeed is null ? "World generation: vanilla new run." : "World generation: pending.";
    }

    internal static void End(RunController controller, Exception? error)
    {
        if (pendingSeed is not null && (!generated || error is not null))
        {
            status = "World generation: failed or hook not reached; run not verified.";
            MelonLogger.Warning(status);
        }
        if (error == null && generated && pendingSeed is int seed)
        {
            activeRun=controller == null ? null : controller.Run;
            activeController=controller == null ? IntPtr.Zero : controller.Pointer;
            if (activeRun != null)
            {
                activeCoordinator=new RngCoordinator(new UnityRngBackend(),seed);
                if (!DeckSeedIntegration.Activate(seed)) ClearActive("deck activation failed");
                else
                {
                    try
                    {
                        var run=activeRun;
                        if (run.template?.name=="Regular" && run.mission!=null &&
                            run.hero?.asset!=null && run.teamwork?.companion!=null)
                        {
                            int expedition=RunCodeCatalog.FindExpedition(run.mission.name);
                            int pair=RunCodeCatalog.FindPair((int)run.hero.asset.type,(int)run.teamwork.companion.type);
                            var config=new RunCodeConfig(seed,expedition,pair,run.difficultyLevelIndex);
                            string code=RunCodeCodec.Encode(config);
                            activeCode=config;
                            Configuration.Activate(config);
                            if(pendingCode is RunCodeConfig requested)
                            {
                                if(config==requested) { runCodes.Consume(requested); RunCodeMenuFlow.Clear(); }
                                else MelonLogger.Error("Imported run configuration mismatch; reproducibility invalid.");
                            }
                            MelonLogger.Msg("Experimental run code: "+code);
                        }
                    }
                    catch(Exception ex) { MelonLogger.Warning("Compact run export unavailable: "+ex.Message); }
                }
            }
        }
        if(error==null && generated) Configuration.ResetMenu();
        starting = false;
        pendingSeed = null;
        pendingCode = null;
    }

    internal static IDisposable? EnterWorld()
    {
        if (!starting || pendingSeed is not int seed) return null;
        return new RngCoordinator(new UnityRngBackend(), seed).Enter(new RngKey("world"), true);
    }

    internal static void Complete(Run run)
    {
        if (!starting || pendingSeed is not int seed) return;
        generated = true;
        status = $"World generation: seed {seed}; fingerprint {Fingerprint(run)}. Partial seeding only.";
        MelonLogger.Msg(status);
    }

    private static string Fingerprint(Run run)
    {
        // Use serialized world fields, not object identity.
        var b = new StringBuilder();
        void Add(string? s) { s ??= ""; b.Append(s.Length).Append(':').Append(s).Append(';'); }
        foreach (var chapter in run.chapters)
        {
            Add(chapter.biome); Add(chapter.introArea); Add(chapter.gameoverArea); Add(((int)chapter.tier).ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var encounter in chapter.encounters)
            {
                Add(encounter.Asset?.name); Add(encounter.warband?.name); Add(encounter.warband2?.name); Add(encounter.area);
                Add(((int)encounter.heroStartZone).ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (encounter.foeStartZones != null)
                    foreach(var zone in encounter.foeStartZones) Add(((int)zone).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Add(encounter.minimapData?.pathVerticalShift.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Add(encounter.minimapData?.pathBreakPoint.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Add("end-encounter");
            }
            Add("end-chapter");
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.ToString())));
    }

    private static CommandOutcome TestWorld()
    {
        if(SceneManager.GetActiveScene().name != "Menu" || starting)
            return CommandOutcome.Failure("World diagnostic requires idle Menu scene.");
        // Loaded assets only; do not invoke RunController.StartRun or SaveSystem.
        var templates = UnityEngine.Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<RunTemplateAsset>());
        var template = templates.Select(x=>x.TryCast<RunTemplateAsset>()).FirstOrDefault(x=>x!=null && x.name=="Regular");
        if(template==null) return CommandOutcome.Failure("Regular run template is not loaded.");
        var backend = new UnityRngBackend();
        var ambient = backend.Capture();
        string Generate(int seed)
        {
            starting = true;
            generated = false;
            pendingSeed = seed;
            var before = backend.Capture();
            try
            {
                var run = new Engine(template).GenerateRun();
                if (!generated) throw new InvalidOperationException("Native world-generation hook was not reached.");
                if (backend.Capture() != before) throw new InvalidOperationException("World-generation scope did not restore ambient RNG.");
                return Fingerprint(run);
            }
            finally { starting = false; pendingSeed = null; generated = false; }
        }
        var previousStatus = status;
        try
        {
            var a=Generate(123456);
            for(int i=0;i<100;i++) UnityEngine.Random.Range(0,100);
            var b=Generate(123456);
            var c=Generate(123457);
            if(a!=b || a==c) return CommandOutcome.Failure($"World diagnostic mismatch: {a} / {b} / {c}");
            return CommandOutcome.Ok($"World diagnostic passed: same seed {a}; different seed {c}; no run started.");
        }
        finally { status = previousStatus; backend.Restore(ambient); }
    }
}

[HarmonyPatch(typeof(RunController), nameof(RunController.StartRun))]
internal static class WorldRunStartPatch
{
    private static void Prefix(RunController __instance, RunParams runParams) => WorldSeedIntegration.Begin(__instance, runParams);
    private static void Finalizer(RunController __instance, Exception? __exception) => WorldSeedIntegration.End(__instance, __exception);
}

[HarmonyPatch(typeof(Engine), nameof(Engine.GenerateRun))]
internal static class WorldGenerationPatch
{
    private static void Prefix(out IDisposable? __state) => __state = WorldSeedIntegration.EnterWorld();
    private static void Postfix(Run __result) => WorldSeedIntegration.Complete(__result);
    private static void Finalizer(IDisposable? __state) => __state?.Dispose();
}

// Reset/LoadRun are deliberately not patched: lifecycle is observed using
// controller and run identity, avoiding false cleanup from shared native bodies.
