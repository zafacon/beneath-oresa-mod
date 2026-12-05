
namespace BeneathOresa.Model;

public sealed record RngStreamEntry(
    RngKey Key,
    RngState State);

public sealed record RngCheckpoint(
    int SchemaVersion,
    int AlgorithmVersion,
    string GeneratorIdentity,
    int MasterSeed,
    string SaveFingerprint,
    int Chapter,
    int Encounter,
    int Progress,
    RngStreamEntry[] Streams);

public enum CheckpointMatch { Missing, Committed, RecoveredPrepared, Mismatch, Invalid, Incompatible }
public sealed record CheckpointRecovery(CheckpointMatch Match, RngCheckpoint? Checkpoint = null, string? Error = null);
