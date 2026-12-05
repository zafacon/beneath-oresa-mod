namespace BeneathOresa.Model;

// V1 ordinal fields. Game asset mapping must be frozen before public release.
public readonly record struct RunCodeConfig(int Seed, int Expedition, int Pair, int Difficulty);
