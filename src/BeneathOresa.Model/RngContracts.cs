namespace BeneathOresa.Model;

public readonly record struct RngState(int S0, int S1, int S2, int S3)
{
    public bool IsValid => (S0 | S1 | S2 | S3) != 0;
}

public readonly record struct RngKey(
    string Domain, int Chapter = -1, int Encounter = -1,
    string Warband = "", int Option = -1);

public interface IRngBackend
{
    RngState Capture();
    void Restore(RngState state);
    void Initialize(int seed);
}
