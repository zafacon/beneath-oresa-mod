using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using BeneathOresa.Model;

namespace BeneathOresa.Modules;

public static class SeedDerivation
{
    public const int Version = 1;

    public static int Derive(int seed, RngKey key)
    {
        ArgumentExceptionIfInvalid(key);
        using var bytes = new MemoryStream();
        using var writer = new BinaryWriter(bytes, Encoding.UTF8, true);
        writer.Write(Encoding.ASCII.GetBytes("ORESA-RNG\0"));
        writer.Write((uint)Version);
        writer.Write(seed);
        WriteString(writer, key.Domain);
        writer.Write(key.Chapter);
        writer.Write(key.Encounter);
        WriteString(writer, key.Warband);
        writer.Write(key.Option);
        writer.Flush();
        return BinaryPrimitives.ReadInt32LittleEndian(SHA256.HashData(bytes.ToArray()));
    }

    internal static void ArgumentExceptionIfInvalid(RngKey key)
    {
        if (string.IsNullOrWhiteSpace(key.Domain) || key.Warband is null ||
            key.Chapter < -1 || key.Encounter < -1 || key.Option < -1)
            throw new ArgumentException("Invalid RNG key.", nameof(key));
    }

    private static void WriteString(BinaryWriter writer, string value)
    {
        var bytes = new UTF8Encoding(false, true).GetBytes(value);
        writer.Write((uint)bytes.Length);
        writer.Write(bytes);
    }
}
