using BeneathOresa.Model;
using BeneathOresa.Modules;
using UnityRandom = UnityEngine.Random;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

internal static class UnityRngDiagnostics
{
    internal static void Register(CommandGrammar grammar)
    {
        grammar.RegisterDomain(new("rng", "Native RNG diagnostics; no seeded gameplay yet."));
        grammar.Register(new("test", "rng", "Test native RNG state at the main menu.",
            Array.Empty<ArgumentDefinition>(), Handler: _ => Run()));
    }

    private static CommandOutcome Run()
    {
        var scene = SceneManager.GetActiveScene().name;
        // Refuse every scene except the explicitly identified main menu.
        if (!string.Equals(scene, "Menu", StringComparison.Ordinal))
            return CommandOutcome.Failure("RNG diagnostic refused outside Menu. Active scene: " + scene);
        var backend = new UnityRngBackend();
        var ambient = backend.Capture();
        int passed = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Native RNG diagnostic failed: " + label);
            passed++;
        }
        int Draw() => UnityRandom.Range(0, 1000000);
        int[] Sequence(int count) => Enumerable.Range(0, count).Select(_ => Draw()).ToArray();
        try
        {
            foreach (int seed in new[] { 0, 123456, -1, int.MinValue, int.MaxValue })
            {
                backend.Initialize(seed);
                var initial = backend.Capture();
                Check(initial.IsValid, "initial state");
                var sequence = Sequence(32);
                var end = backend.Capture();
                backend.Initialize(seed);
                Check(backend.Capture() == initial, "repeat initial state");
                Check(Sequence(32).SequenceEqual(sequence) && backend.Capture() == end, "repeat sequence");
                backend.Restore(initial);
                Check(backend.Capture() == initial && Sequence(32).SequenceEqual(sequence), "state roundtrip");
            }
            backend.Restore(ambient);
            var a = new RngKey("deck");
            var b = new RngKey("draft");
            var reference = new RngCoordinator(backend, 123456);
            int[] expectedA, expectedB;
            using (reference.Enter(a)) expectedA = Sequence(3);
            using (reference.Enter(b)) expectedB = Sequence(2);
            var actual = new RngCoordinator(backend, 123456);
            var actualA = new List<int>();
            var actualB = new List<int>();
            using (actual.Enter(a))
            {
                actualA.Add(Draw());
                using (actual.Enter(b))
                {
                    actualB.Add(Draw());
                    using (actual.Enter(a)) actualA.Add(Draw());
                    actualB.Add(Draw());
                }
                actualA.Add(Draw());
            }
            Check(actualA.SequenceEqual(expectedA), "nested A");
            Check(actualB.SequenceEqual(expectedB), "nested B");
            Check(actual.CaptureCheckpoint()[a] == reference.CaptureCheckpoint()[a], "A final state");
            Check(actual.CaptureCheckpoint()[b] == reference.CaptureCheckpoint()[b], "B final state");
            Check(backend.Capture() == ambient, "ambient after nested scope");
            var reward = new RngKey("reward.card", 0, 2, "diagnostic", 0);
            int[] r1, r2;
            using (actual.Enter(reward, true)) r1 = Sequence(16);
            using (actual.Enter(reward, true)) r2 = Sequence(16);
            Check(r1.SequenceEqual(r2), "repeatable reward");
            Check(!actual.CaptureCheckpoint().ContainsKey(reward), "one-shot state discarded");
            var restored = new RngCoordinator(backend, 123456);
            restored.RestoreCheckpoint(actual.CaptureCheckpoint());
            int[] c1, c2;
            using (actual.Enter(a)) c1 = Sequence(16);
            using (restored.Enter(a)) c2 = Sequence(16);
            Check(c1.SequenceEqual(c2), "checkpoint continuation");
            Check(backend.Capture() == ambient, "ambient after checkpoint");
        }
        finally
        {
            backend.Restore(ambient);
            Check(backend.Capture() == ambient, "final ambient restoration");
        }
        return CommandOutcome.Ok($"Native RNG diagnostic: {passed} checks passed; scene={scene}; ambient restored; no gameplay hooks.");
    }
}
