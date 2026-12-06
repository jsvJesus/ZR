using System.Net.Mail;
using System.Text;

namespace Server.Accounts;

internal static class AccountValidation
{
    public const int MinimumLoginLength = 3;
    public const int MaximumLoginLength = 32;

    public const int MinimumPasswordLength = 15;
    public const int MaximumPasswordLength = 128;

    public const int MaximumEmailLength = 254;

    public static bool TryNormalizeLogin(
        string? value,
        out string login,
        out byte[] key)
    {
        login = value?.Trim() ?? string.Empty;
        key = [];

        if (login.Length < MinimumLoginLength ||
            login.Length > MaximumLoginLength)
        {
            return false;
        }

        foreach (char character in login)
        {
            if (!char.IsAsciiLetterOrDigit(character) &&
                character != '_' &&
                character != '-' &&
                character != '.')
            {
                return false;
            }
        }

        key = Encoding.UTF8.GetBytes(
            login.ToUpperInvariant());

        return true;
    }

    public static bool TryNormalizeEmail(
        string? value,
        out string email,
        out byte[] key)
    {
        email = value?.Trim() ?? string.Empty;
        key = [];

        if (email.Length == 0 ||
            email.Length > MaximumEmailLength)
        {
            return false;
        }

        foreach (char character in email)
        {
            if (character < 33 || character > 126)
            {
                return false;
            }
        }

        if (!MailAddress.TryCreate(
                email,
                out MailAddress? address) ||
            address is null)
        {
            return false;
        }

        if (!string.Equals(
                address.Address,
                email,
                StringComparison.Ordinal) ||
            !address.Host.Contains('.'))
        {
            return false;
        }

        key = Encoding.UTF8.GetBytes(
            email.ToUpperInvariant());

        return true;
    }

    public static bool IsValidRegistrationPassword(
        string? password)
    {
        return IsValidPassword(
            password,
            MinimumPasswordLength);
    }

    public static bool IsValidLoginPassword(
        string? password)
    {
        return IsValidPassword(
            password,
            1);
    }

    private static bool IsValidPassword(
        string? password,
        int minimumLength)
    {
        if (string.IsNullOrEmpty(password) ||
            password.Length > MaximumPasswordLength * 2)
        {
            return false;
        }

        int length = 0;

        foreach (Rune character in password.EnumerateRunes())
        {
            length++;
        }

        return length >= minimumLength &&
               length <= MaximumPasswordLength;
    }
}
