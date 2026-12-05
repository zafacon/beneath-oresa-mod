using BeneathOresa.Model;

namespace BeneathOresa.Modules;

// Main-thread synchronous scopes only. No Unity dependency.
public sealed class RngCoordinator
{
    private readonly IRngBackend backend;
    private readonly int? seed;
    private readonly int ownerThread = Environment.CurrentManagedThreadId;
    private readonly Dictionary<RngKey, RngState> streams = new();
    private readonly Stack<Scope> stack = new();
    private readonly Dictionary<RngKey, Slot> active = new();
    private RngState ambient;
    public bool IsFaulted { get; private set; }

    public RngCoordinator(IRngBackend backend, int? seed)
    {
        this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
        this.seed = seed;
    }

    private sealed class Slot
    {
        public RngKey Key { get; }
        public bool OneShot { get; }
        public RngState State { get; set; }
        public Slot(RngKey key, bool oneShot) => (Key, OneShot) = (key, oneShot);
    }

    private sealed class Scope : IDisposable
    {
        private readonly RngCoordinator owner;
        public Slot Slot { get; }
        public bool Disposed { get; set; }
        public Scope(RngCoordinator owner, Slot slot) => (this.owner, Slot) = (owner, slot);
        public void Dispose()
        {
            if (Disposed) return;
            owner.Exit(this);
        }
    }

    private sealed class Noop : IDisposable
    {
        public static readonly Noop Instance = new();
        public void Dispose() { }
    }

    public IDisposable Enter(RngKey key, bool oneShot = false)
    {
        CheckThread();
        if (seed is null) return Noop.Instance;
        CheckHealthy();
        SeedDerivation.ArgumentExceptionIfInvalid(key);
        var previous = stack.Count == 0 ? null : stack.Peek().Slot;
        var exists = active.TryGetValue(key, out var slot);
        if (oneShot && streams.ContainsKey(key))
            throw new InvalidOperationException("Persistent RNG key cannot be used as one-shot.");
        if (exists && slot!.OneShot != oneShot)
            throw new InvalidOperationException("Cannot change mode of active RNG key.");
        slot ??= new Slot(key, oneShot);
        if (!ReferenceEquals(previous, slot))
        {
            RngState saved;
            try { saved = CaptureValid(); }
            catch { IsFaulted = true; throw; }
            if (previous is null) ambient = saved;
            else previous.State = saved;
            try
            {
                if (exists) backend.Restore(slot.State);
                else if (!oneShot && streams.TryGetValue(key, out var state)) backend.Restore(state);
                else backend.Initialize(SeedDerivation.Derive(seed.Value, key));
                slot.State = CaptureValid();
            }
            catch
            {
                IsFaulted = true;
                backend.Restore(saved);
                throw;
            }
        }
        if (!exists) active.Add(key, slot);
        var scope = new Scope(this, slot);
        stack.Push(scope);
        return scope;
    }

    private void Exit(Scope scope)
    {
        CheckThread();
        if (stack.Count == 0 || !ReferenceEquals(stack.Peek(), scope))
        {
            IsFaulted = true;
            throw new InvalidOperationException("RNG scopes must exit in LIFO order.");
        }
        var slot = scope.Slot;
        stack.Pop();
        scope.Disposed = true;
        var previous = stack.Count == 0 ? null : stack.Peek().Slot;
        if (ReferenceEquals(previous, slot)) return;
        try
        {
            slot.State = CaptureValid();
            if (!stack.Any(s => ReferenceEquals(s.Slot, slot)) && !slot.OneShot)
                streams[slot.Key] = slot.State;
        }
        catch { IsFaulted = true; throw; }
        finally
        {
            if (!stack.Any(s => ReferenceEquals(s.Slot, slot))) active.Remove(slot.Key);
            try { backend.Restore(previous is null ? ambient : previous.State); }
            catch { IsFaulted = true; throw; }
        }
    }

    public IReadOnlyDictionary<RngKey, RngState> CaptureCheckpoint()
    {
        CheckIdle();
        return new Dictionary<RngKey, RngState>(streams);
    }

    public void RestoreCheckpoint(IReadOnlyDictionary<RngKey, RngState> states)
    {
        CheckIdle();
        ArgumentNullException.ThrowIfNull(states);
        var copy = new Dictionary<RngKey, RngState>();
        foreach (var (key, state) in states)
        {
            SeedDerivation.ArgumentExceptionIfInvalid(key);
            if (!state.IsValid) throw new ArgumentException("Invalid RNG state.");
            copy.Add(key, state);
        }
        streams.Clear();
        foreach (var (key, state) in copy) streams.Add(key, state);
    }

    private RngState CaptureValid()
    {
        var state = backend.Capture();
        return state.IsValid ? state : throw new InvalidOperationException("Invalid backend RNG state.");
    }
    private void CheckThread()
    {
        if (Environment.CurrentManagedThreadId != ownerThread)
            throw new InvalidOperationException("RNG coordinator used off owner thread.");
    }
    private void CheckHealthy()
    {
        if (IsFaulted) throw new InvalidOperationException("RNG coordinator faulted.");
    }
    private void CheckIdle()
    {
        CheckThread();
        CheckHealthy();
        if (stack.Count != 0) throw new InvalidOperationException("Active RNG scopes.");
    }
}
