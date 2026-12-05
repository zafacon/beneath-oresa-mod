using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public static class RunCodeCodec
{
    public const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    public const int Length = 6;
    public const int ExpeditionCount = 41;
    public const int PairCount = 56;
    public const int DifficultyCount = 10;
    public const long Capacity = 56800235584L; // 62^6
    public const int SeedCount = (int)(Capacity / (ExpeditionCount * PairCount * DifficultyCount));

    public static string Encode(RunCodeConfig config)
    {
        if ((uint)config.Seed >= SeedCount ||
            (uint)config.Expedition >= ExpeditionCount ||
            (uint)config.Pair >= PairCount ||
            (uint)config.Difficulty >= DifficultyCount)
            throw new ArgumentOutOfRangeException(nameof(config), "Run configuration is outside the compact code range.");

        long value = (((long)config.Seed * ExpeditionCount + config.Expedition)
            * PairCount + config.Pair) * DifficultyCount + config.Difficulty;
        var chars = new char[Length];
        for (int i = Length - 1; i >= 0; --i)
        {
            chars[i] = Alphabet[(int)(value % Alphabet.Length)];
            value /= Alphabet.Length;
        }
        return new string(chars);
    }

    public static bool TryDecode(string? code, out RunCodeConfig config)
    {
        config = default;
        if (code is null || code.Length != Length) return false;
        long value = 0;
        foreach (char c in code)
        {
            int digit = Alphabet.IndexOf(c);
            if (digit < 0) return false;
            value = value * Alphabet.Length + digit;
        }
        if (value >= (long)SeedCount * ExpeditionCount * PairCount * DifficultyCount)
            return false;
        int difficulty = (int)(value % DifficultyCount);
        value /= DifficultyCount;
        int pair = (int)(value % PairCount);
        value /= PairCount;
        int expedition = (int)(value % ExpeditionCount);
        value /= ExpeditionCount;
        config = new((int)value, expedition, pair, difficulty);
        return true;
    }
}
