namespace Rockpedia.Domain.Common;

internal static class Guard
{
    public static string RequiredText(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        return value.Trim();
    }

    public static Guid RequiredId(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException($"{fieldName} is required.");
        }

        return value;
    }
}

/// <summary>
/// Shared validation for optional descriptive fields (owner-approved set,
/// 2026-12-12): blank becomes null, short text is whitespace-collapsed,
/// long text keeps its paragraphs and is only trimmed.
/// </summary>
public static class DescriptiveText
{
    public const int ShortTextMaxLength = 200;
    public const int LongTextMaxLength = 5000;

    internal static string? OptionalShortText(string? value, string fieldName, int maxLength = ShortTextMaxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = NameNormalization.CollapseWhitespace(value);
        if (collapsed.Length > maxLength)
        {
            throw new DomainException(
                $"{fieldName} must be at most {maxLength} characters.");
        }

        return collapsed;
    }

    internal static string? OptionalLongText(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > LongTextMaxLength)
        {
            throw new DomainException(
                $"{fieldName} must be at most {LongTextMaxLength} characters.");
        }

        return trimmed;
    }

    /// <summary>Optional ISO 3166-1 alpha-2 country code, stored uppercase.</summary>
    internal static string? OptionalCountryCode(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var code = value.Trim().ToUpperInvariant();
        if (code.Length != 2 || code.Any(c => !char.IsAsciiLetterUpper(c)))
        {
            throw new DomainException(
                $"{fieldName} must be an ISO 3166-1 alpha-2 code (two letters).");
        }

        return code;
    }
}
