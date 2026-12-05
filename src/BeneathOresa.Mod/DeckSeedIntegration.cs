using BeneathOresa.Model;
using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using Il2CppBrokenSpear.SDK;
using MelonLoader;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Il2CppInterop.Runtime.Injection;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

internal static class DeckSeedIntegration
{
    private static RngCoordinator? diagnostic;
    private static IntPtr diagnosticList;
    private static int hits;
    private static int diagnosticThread;
    private static int unrelatedHits;
    private static IntPtr cardMethod, otherMethod;
    private static Exception? callbackError;
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void NativeShuffle(IntPtr list, IntPtr method);
    private static readonly NativeShuffle callback = Forward;
    private static NativeShuffle? original;
    private static IDetour? detour;
    private static bool live;
    private static int liveHits;
    private static int? liveSeed;
    private static string? fault;
    private static IntPtr targetAddress;
    private static byte[]? originalBytes;
    internal static string Status => fault != null ? "Deck RNG: faulted; " + fault :
        live ? $"Deck RNG: active seed {liveSeed}; {liveHits} seeded shuffles (experimental)." :
        "Deck RNG: inactive; seeded new runs only.";

    private static void Attach()
    {
        if (detour != null) throw new InvalidOperationException("Shuffle detour already installed.");
        targetAddress=ResolveTarget();
        originalBytes=new byte[32];
        Marshal.Copy(targetAddress,originalBytes,0,originalBytes.Length);
        diagnosticThread=Environment.CurrentManagedThreadId;
        detour=Il2CppInterop.Runtime.Startup.Il2CppInteropRuntime.Instance.DetourProvider.Create(targetAddress,callback);
        original=detour.GenerateTrampoline<NativeShuffle>();
        detour.Apply();
    }

    private static void Detach()
    {
        if (detour == null) return;
        detour.Dispose();
        detour=null;
        var bytes=new byte[32];
        Marshal.Copy(targetAddress,bytes,0,bytes.Length);
        if (originalBytes==null || !originalBytes.SequenceEqual(bytes))
            throw new InvalidOperationException("Shuffle detour removal byte check failed; restart required.");
        original=null;
    }

    internal static bool Activate(int seed)
    {
        if (fault != null) return false;
        try
        {
            Attach();
            liveHits=0;
            liveSeed=seed;
            live=true;
            MelonLogger.Msg("Deck RNG activated for new run: seed "+seed);
            return true;
        }
        catch(Exception ex)
        {
            RecordFault(ex);
            Stop();
            return false;
        }
    }

    internal static void Stop()
    {
        live=false;
        liveSeed=null;
        try { Detach(); }
        catch(Exception ex) { RecordFault(ex); }
    }

    private static void RecordFault(Exception ex)
    {
        live=false;
        callbackError=ex;
        fault=ex.Message;
        try { MelonLogger.Error("Deck RNG disabled; run reproducibility invalid: "+ex); }
        catch { }
    }

    internal static void Register(CommandGrammar grammar, HarmonyLib.Harmony harmony)
    {
        grammar.RegisterDomain(new("deck", "Deck shuffle diagnostics."));
        grammar.Register(new("test","deck","Test temporary native shuffle detour at the menu.",
            Array.Empty<ArgumentDefinition>(),Handler:_=>Test()));
    }

    private static IntPtr ResolveTarget()
    {
        var path=Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory,"GameAssembly.dll");
        using var file=File.OpenRead(path);
        using var sha=SHA256.Create();
        if(Convert.ToHexString(sha.ComputeHash(file)) !=
            "6B173C7C44ECCAF3E6CCDA78963B3B563C9E051F7F3B5C30CC77A0BE30B87E15")
            throw new NotSupportedException("Unrecognized GameAssembly build.");
        // Resolve generated method metadata, not a hardcoded absolute address.
        var store=typeof(ListExtensions).GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic)
            .Single(t=>t.Name.StartsWith("MethodInfoStoreGeneric_Shuffle_")).MakeGenericType(typeof(Card));
        var info=(IntPtr)store.GetField("Pointer",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!.GetValue(null)!;
        if(info==IntPtr.Zero) throw new InvalidOperationException("Missing shuffle MethodInfo.");
        var target=Marshal.ReadIntPtr(info);
        if(target==IntPtr.Zero) throw new InvalidOperationException("Missing shuffle native pointer.");
        return target;
    }

    private static void Forward(IntPtr list, IntPtr method)
    {
        // Do not change the native generic arguments or retry the original call.
        var trampoline=original!;
        IDisposable? scope=null;
        bool seeded=false;
        try
        {
            if(Environment.CurrentManagedThreadId==diagnosticThread)
            {
                if(diagnostic!=null)
                {
                    if(list==diagnosticList)
                    {
                        scope=diagnostic.Enter(new RngKey("deck"));
                        cardMethod=method;
                        hits++;
                    }
                    else { unrelatedHits++; otherMethod=method; }
                }
                else if(live && list!=IntPtr.Zero)
                {
                    var coordinator=WorldSeedIntegration.ActiveCoordinator;
                    if(coordinator!=null && SceneManager.GetActiveScene().name!="Menu" &&
                       ServiceLocator.Instance!=null)
                    {
                        var manager=ServiceLocator.CardManager;
                        var pile=manager==null ? null : manager.DrawPile;
                        var content=pile==null ? null : pile.Content;
                        if(content!=null && content.Pointer==list)
                        {
                            scope=coordinator.Enter(new RngKey("deck"));
                            seeded=true;
                        }
                    }
                }
            }
        }
        catch(Exception ex) { RecordFault(ex); }
        try
        {
            trampoline(list,method);
            if(seeded) liveHits++;
        }
        catch(Exception ex)
        {
            // Never retry a possibly partially mutated native collection.
            RecordFault(ex);
        }
        finally
        {
            try { scope?.Dispose(); }
            catch(Exception ex) { RecordFault(ex); }
        }
    }

    private static CommandOutcome Test()
    {
        if(SceneManager.GetActiveScene().name!="Menu" || detour!=null || fault!=null)
            return CommandOutcome.Failure("Deck diagnostic requires installed hook and idle Menu.");

        var backend=new UnityRngBackend();
        var ambient=backend.Capture();
        const int count = 12;
        // Native Card wrappers need not represent initialized gameplay cards:
        // Shuffle only reads/writes references. Allocate through the native GC.
        string[] Shuffle(int seed,bool perturb)
        {
            var go = new UnityEngine.GameObject("Oresa RNG diagnostic (inactive)");
            go.SetActive(false);
            try
            {
            var pile=go.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<CardDrawPile>()).Cast<CardDrawPile>();
            var list=pile.Content;
            if(list==null) throw new InvalidOperationException("Diagnostic draw-pile list unavailable.");
            var cards = new Card[count];
            for(int i=0;i<count;i++)
            {
                var ptr=Il2CppInterop.Runtime.IL2CPP.il2cpp_object_new(Il2CppInterop.Runtime.Il2CppClassPointerStore<Card>.NativeClassPtr);
                cards[i]=new Card(ptr);
                list.Add(cards[i]);
            }
            var original=Enumerable.Range(0,list.Count).Select(i=>list[i]).ToArray();
            diagnostic=new RngCoordinator(backend,seed);
            diagnosticList=list.Pointer;
            hits=0;
            if(perturb) for(int i=0;i<100;i++) UnityEngine.Random.Range(0,100);
            var before=backend.Capture();
            pile.Shuffle();
            if(hits!=1 || backend.Capture()!=before) throw new InvalidOperationException("Shuffle hook or ambient restoration failed.");
            var first=Enumerable.Range(0,list.Count).Select(i=>list[i]).Select(c=>Array.FindIndex(original,x=>x.Pointer==c.Pointer)).ToArray();
            pile.Shuffle();
            if(hits!=2 || backend.Capture()!=before) throw new InvalidOperationException("Second shuffle hook or restoration failed.");
            var second=Enumerable.Range(0,list.Count).Select(i=>list[i]).Select(c=>Array.FindIndex(original,x=>x.Pointer==c.Pointer)).ToArray();
            if(first.Distinct().Count()!=count || second.Distinct().Count()!=count || first.Contains(-1) || second.Contains(-1))
                throw new InvalidOperationException("Shuffle changed card membership.");
            GC.KeepAlive(cards);
            GC.KeepAlive(list);
            return new[]{string.Join(",",first),string.Join(",",second)};
            }
            finally { UnityEngine.Object.Destroy(go); }
        }
        try
        {
            diagnosticThread=Environment.CurrentManagedThreadId;
            callbackError=null;
            cardMethod=otherMethod=IntPtr.Zero;
            unrelatedHits=0;
            Attach();
            var a=Shuffle(123456,false);
            var b=Shuffle(123456,true);
            var c=Shuffle(123457,false);
            if(!a.SequenceEqual(b) || a.SequenceEqual(c)) throw new InvalidOperationException("Deck shuffle sequence mismatch.");
            // An unrelated reference-type instantiation must consume ambient RNG,
            // preserve its own membership and never enter the deck scope.
            var other = new Il2CppSystem.Collections.Generic.List<Il2CppSystem.Object>();
            var objects = new Il2CppSystem.Object[count];
            for (int i=0;i<count;i++)
            {
                objects[i]=new Il2CppSystem.Object();
                other.Add(objects[i]);
            }
            var beforeOther=backend.Capture();
            var beforeHits=hits;
            ListExtensions.Shuffle<Il2CppSystem.Object>(other.Cast<Il2CppSystem.Collections.Generic.IList<Il2CppSystem.Object>>());
            if (hits!=beforeHits || backend.Capture()==beforeOther ||
                !Enumerable.Range(0,other.Count).Select(i=>other[i].Pointer).ToHashSet().SetEquals(objects.Select(o=>o.Pointer)))
                throw new InvalidOperationException("Non-card generic shuffle isolation failed.");
            GC.KeepAlive(objects);
            GC.KeepAlive(other);
            if(callbackError!=null) throw new InvalidOperationException("Callback failed.",callbackError);
            if(unrelatedHits<1 || cardMethod==IntPtr.Zero || otherMethod==IntPtr.Zero || cardMethod==otherMethod)
                throw new InvalidOperationException("Shared native generic context not verified.");
            Detach();
            var previousHits=hits;
            var afterDetach=backend.Capture();
            ListExtensions.Shuffle<Il2CppSystem.Object>(other.Cast<Il2CppSystem.Collections.Generic.IList<Il2CppSystem.Object>>());
            if(hits!=previousHits || backend.Capture()==afterDetach)
                throw new InvalidOperationException("Post-detach native shuffle failed.");
            return CommandOutcome.Ok("Native draw-pile caller diagnostic passed: two advancing native shuffles reproduced after ambient perturbation; distinct seed differs; membership preserved; non-card shuffle retains original MethodInfo; detour removed.");
        }
        catch(Exception ex) { RecordFault(ex); return CommandOutcome.Failure(ex.ToString()); }
        finally
        {
            diagnostic=null;
            diagnosticList=IntPtr.Zero;
            try { Stop(); }
            finally { backend.Restore(ambient); }
        }
    }
}
