namespace BeneathOresa.Model;

public interface ISeedSettings
{
    int? NextSeed { get; }
    void SetNextSeed(int? seed);
}
