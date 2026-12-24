namespace Pharmacy.Domain;

using System.Security.Cryptography;

/// <summary>Создаёт и проверяет код для просмотра статуса брони.</summary>
public static class ReservationTrackingCode
{
    private const int Length = 32;

    /// <summary>Создаёт случайный код из 32 шестнадцатеричных символов.</summary>
    public static string Create() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    /// <summary>Принимает код с пробелами или дефисами между группами.</summary>
    public static bool TryNormalize(string? value, out string code)
    {
        code = string.Empty;
        if (string.IsNullOrEmpty(value) || value.Length > 48)
        {
            return false;
        }

        Span<char> characters = stackalloc char[Length];
        var count = 0;
        foreach (var character in value)
        {
            if (character is ' ' or '-')
            {
                continue;
            }

            if (!char.IsAsciiHexDigit(character) || count == Length)
            {
                return false;
            }

            characters[count++] = char.ToUpperInvariant(character);
        }

        if (count != Length)
        {
            return false;
        }

        code = new string(characters);
        return true;
    }

    /// <summary>Разделяет код на группы для чтения и ввода.</summary>
    public static string Format(string code) =>
        string.Join("-", code.Chunk(8).Select(characters => new string(characters)));
}
