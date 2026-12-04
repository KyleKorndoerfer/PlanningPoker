using System.Security.Cryptography;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// Room codes look like <c>K7QM-2XR</c>: four characters, a hyphen, three characters.
/// </summary>
/// <remarks>
/// The alphabet leaves out 0/O, 1/I/L and U/V so codes are easy to read aloud and type.
/// That leaves 29 characters, so 29^7 (about 17 billion) codes. They come from a cryptographic random source so
/// nobody can predict the next table's code and wander in uninvited.
/// </remarks>
public static class RoomCode
{
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTWXYZ";
    public const int Length = 7;
    private const int HyphenAfter = 4;

    public static string Generate()
    {
        var chars = RandomNumberGenerator.GetItems<char>(Alphabet, Length);
        return Format(new string(chars));
    }

    /// <summary>
    /// Tidies what someone typed: ignores case, spaces and hyphens, so "k7qm 2xr" becomes
    /// "K7QM-2XR". Returns null if it cannot be a room code.
    /// </summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var chars = input.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray();
        if (chars.Length != Length || chars.Any(c => !Alphabet.Contains(c, StringComparison.Ordinal)))
        {
            return null;
        }

        return Format(new string(chars));
    }

    private static string Format(string sevenChars) =>
        string.Concat(sevenChars.AsSpan(0, HyphenAfter), "-", sevenChars.AsSpan(HyphenAfter));
}
