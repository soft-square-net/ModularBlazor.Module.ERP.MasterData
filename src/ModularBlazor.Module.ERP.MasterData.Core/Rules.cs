namespace ModularBlazor.Module.ERP.MasterData.Core;

/// <summary>The checks the aggregates share.</summary>
public static class Rules
{
    public const int NameMaxLength = 200;
    public const int CompanyCodeMaxLength = 20;

    public static string Currency(string? code)
    {
        var text = code?.Trim().ToUpperInvariant() ?? "";
        return text.Length == 3 && text.All(char.IsAsciiLetterUpper)
            ? text
            : throw new DomainException($"'{code}' is not a currency code: three letters, e.g. EGP.");
    }

    /// <summary>A short code people type: letters, digits and hyphens, upper case.</summary>
    public static string Code(string? code, int maxLength)
    {
        var text = code?.Trim().ToUpperInvariant() ?? "";
        return text.Length > 0 && text.Length <= maxLength && text.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')
            ? text
            : throw new DomainException($"A code is 1 to {maxLength} English letters, digits or hyphens.");
    }

    /// <summary>The English and Arabic names; one of them may be left out and takes the other.</summary>
    public static (string En, string Ar) Names(string? nameEn, string? nameAr)
    {
        var en = nameEn?.Trim() ?? "";
        var ar = nameAr?.Trim() ?? "";
        if (en.Length == 0) en = ar;
        if (ar.Length == 0) ar = en;
        if (en.Length == 0) throw new DomainException("A name is needed, in English or Arabic.");
        if (en.Length > NameMaxLength || ar.Length > NameMaxLength)
            throw new DomainException($"A name is at most {NameMaxLength} characters.");
        return (en, ar);
    }

    public static string? Optional(string? text, int maxLength, string what)
    {
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value)) return null;
        return value.Length <= maxLength ? value : throw new DomainException($"{what} is at most {maxLength} characters.");
    }
}
