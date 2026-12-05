using BeneathOresa.Model;
using UnityRandom = UnityEngine.Random;

namespace BeneathOresa.Mod;

// Deliberately not registered with Harmony or OresaMod yet.
// Construct and use only on the Unity main thread.
internal sealed class UnityRngBackend : IRngBackend
{
    private readonly int ownerThread = Environment.CurrentManagedThreadId;

    public RngState Capture()
    {
        CheckThread();
        var state = UnityRandom.state;
        return new RngState(state.s0, state.s1, state.s2, state.s3);
    }

    public void Restore(RngState state)
    {
        CheckThread();
        if (!state.IsValid)
            throw new ArgumentException("Invalid all-zero RNG state.", nameof(state));
        UnityRandom.state = new UnityRandom.State
        {
            s0 = state.S0,
            s1 = state.S1,
            s2 = state.S2,
            s3 = state.S3
        };
    }

    public void Initialize(int seed)
    {
        CheckThread();
        UnityRandom.InitState(seed);
    }

    private void CheckThread()
    {
        if (Environment.CurrentManagedThreadId != ownerThread)
            throw new InvalidOperationException("Unity RNG backend accessed off its owner thread.");
    }
}
