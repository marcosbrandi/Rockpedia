using System.Globalization;
using System.Text;

namespace Rockpedia.Domain.Common;

/// <summary>
/// Q7 name normalization: trim, collapse internal whitespace, and compare
/// case-insensitively and diacritic-insensitively. The entered text is
/// preserved for display; the normalized form is stored for uniqueness
/// and search.
/// </summary>
public static class NameNormalization
{
    public static string Normalize(string value)
    {
        var collapsed = CollapseWhitespace(Guard.RequiredText(value, "Name"));
        var decomposed = collapsed.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character)
                != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString()
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();
    }

    /// <summary>Trims and collapses internal whitespace, preserving diacritics.</summary>
    public static string CollapseWhitespace(string value) =>
        string.Join(
            ' ',
            value.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
