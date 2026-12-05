using BeneathOresa.Model;
using BeneathOresa.Modules;

internal static class RngTests
{
    private sealed class Backend : IRngBackend
    {
        public RngState State = new(111, 2, 3, 4);
        public bool FailInitialize;
        public bool FailCapture;
        public bool FailRestore;
        public RngState Capture() => FailCapture ? throw new InvalidOperationException("Injected capture failure") : State;
        public void Restore(RngState state) { if(FailRestore) throw new InvalidOperationException("Injected restore failure"); State=state; }
        public void Initialize(int seed)
        {
            State = new(seed, 2, 3, 4);
            if (FailInitialize) throw new InvalidOperationException("Injected failure");
        }
        public int Next()
        {
            State = State with { S0 = unchecked(State.S0 * 1664525 + 1013904223) };
            return State.S0;
        }
    }
    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; } catch (T) { return true; }
    }
    public static void Run(Action<bool, string> check)
    {
        var a = new RngKey("deck");
        var b = new RngKey("draft");
        var w = new RngKey("world");
        foreach (var (seed, key, expected) in new (int, RngKey, int)[] {
            (0,w,995538731),(123456,w,-1827644393),(123456,a,-633312142),
            (123456,b,-1416884125),(-1,w,2022551626),
            (int.MinValue,w,-34544133),(int.MaxValue,w,-1220402558),
            (123456,new("reward.card",0,2,"test-warband",0),-2073556824),
            (123456,new("reward.card",0,2,"test-warband",1),-867911559)
        }) check(SeedDerivation.Derive(seed,key)==expected, $"seed vector {seed}/{key.Domain}/{key.Option}");
        var backend = new Backend();
        var ambient = backend.State;
        var c = new RngCoordinator(backend,123456);
        int first, second, third;
        using(c.Enter(a)) {
            first=backend.Next();
            using(c.Enter(a)) second=backend.Next();
            third=backend.Next();
        }
        check(backend.State==ambient,"ambient restoration");
        var reference = new Backend();
        var rc = new RngCoordinator(reference,123456);
        using(rc.Enter(a)) check(reference.Next()==first && reference.Next()==second && reference.Next()==third,"same-key nesting");
        check(c.CaptureCheckpoint()[a]==rc.CaptureCheckpoint()[a],"same-key final state");
        var x = new Backend();
        var n = new RngCoordinator(x,123456);
        int n1,n2,n3,b1,b2;
        using(n.Enter(a)) {
            n1=x.Next();
            using(n.Enter(b)) {
                b1=x.Next();
                using(n.Enter(a)) n2=x.Next();
                b2=x.Next();
            }
            n3=x.Next();
        }
        check(n1==first && n2==second && n3==third,"A-B-A reentry");
        check(x.State==ambient,"nested ambient restoration");
        using(rc.Enter(b)) check(reference.Next()==b1 && reference.Next()==b2,"independent stream");
        check(n.CaptureCheckpoint()[b]==rc.CaptureCheckpoint()[b],"nested B final state");
        int r1,r2;
        var reward=new RngKey("reward.card",0,2,"test-warband",0);
        using(n.Enter(reward,true)) r1=x.Next();
        using(n.Enter(reward,true)) r2=x.Next();
        check(r1==r2 && !n.CaptureCheckpoint().ContainsKey(reward),"one-shot repeatability");
        check(Throws<InvalidOperationException>(()=>{using(n.Enter(a)){x.Next();throw new InvalidOperationException();}}) && x.State==ambient,"exception restoration");
        var snapshot=n.CaptureCheckpoint();
        var restored=new RngCoordinator(new Backend(),123456);
        restored.RestoreCheckpoint(snapshot);
        check(restored.CaptureCheckpoint()[a]==snapshot[a],"checkpoint roundtrip");
        check(Throws<ArgumentException>(()=>restored.RestoreCheckpoint(new Dictionary<RngKey,RngState>{{a,default}})) && restored.CaptureCheckpoint()[a]==snapshot[a],"invalid checkpoint transactional rejection");
        using(n.Enter(a)) check(Throws<InvalidOperationException>(()=>n.CaptureCheckpoint()),"active checkpoint rejection");
        var outer=n.Enter(a);
        var inner=n.Enter(b);
        check(Throws<InvalidOperationException>(()=>outer.Dispose()),"out-of-order disposal rejected");
        inner.Dispose(); outer.Dispose();
        check(x.State==ambient && n.IsFaulted,"LIFO recovery and fault marking");
        check(Task.Run(()=>Throws<InvalidOperationException>(()=>n.Enter(a))).GetAwaiter().GetResult(),"cross-thread rejection");
        var failing=new Backend{FailInitialize=true};
        var bad=new RngCoordinator(failing,1);
        check(Throws<InvalidOperationException>(()=>bad.Enter(a)) && bad.IsFaulted && failing.State==ambient,"initialization failure restoration");
        check(Throws<InvalidOperationException>(()=>bad.Enter(a)),"faulted coordinator rejection");
        var captureBackend=new Backend{FailCapture=true};
        var captureCoordinator=new RngCoordinator(captureBackend,1);
        check(Throws<InvalidOperationException>(()=>captureCoordinator.Enter(a)) && captureCoordinator.IsFaulted && captureBackend.State==ambient,"entry capture failure");
        var exitBackend=new Backend();
        var exitCoordinator=new RngCoordinator(exitBackend,1);
        var exitScope=exitCoordinator.Enter(a);
        exitBackend.FailCapture=true;
        check(Throws<InvalidOperationException>(()=>exitScope.Dispose()) && exitCoordinator.IsFaulted && exitBackend.State==ambient,"exit capture failure restores ambient");
        exitScope.Dispose();
        check(true,"failed exit disposal idempotent");
        var restoreBackend=new Backend();
        var restoreCoordinator=new RngCoordinator(restoreBackend,1);
        var restoreScope=restoreCoordinator.Enter(a);
        restoreBackend.FailRestore=true;
        check(Throws<InvalidOperationException>(()=>restoreScope.Dispose()) && restoreCoordinator.IsFaulted,"restore failure faults coordinator");
        restoreScope.Dispose();
        check(Throws<InvalidOperationException>(()=>restoreCoordinator.CaptureCheckpoint()),"faulted checkpoint rejected");
        var modeBackend=new Backend();
        var mode=new RngCoordinator(modeBackend,1);
        using(mode.Enter(a)) check(Throws<InvalidOperationException>(()=>mode.Enter(a,true)),"active mode mismatch rejected");
        check(Throws<InvalidOperationException>(()=>mode.Enter(a,true)),"persistent key one-shot rejected");
        check(Throws<ArgumentException>(()=>mode.Enter(default)),"invalid key rejected");
        var culture=System.Globalization.CultureInfo.CurrentCulture;
        try {
            System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo("tr-TR");
            check(SeedDerivation.Derive(123456,w)==-1827644393,"culture independent derivation");
        } finally { System.Globalization.CultureInfo.CurrentCulture=culture; }
        check(SeedDerivation.Derive(1,new("é",0,0,"漢",0))==SeedDerivation.Derive(1,new("é",0,0,"漢",0)),"UTF8 derivation repeatability");
        var vanilla=new RngCoordinator(x,null);
        using(vanilla.Enter(a)) check(x.State==ambient,"vanilla no-op");
    }
}
