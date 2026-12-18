using System.Text.RegularExpressions;

namespace Rockpedia.Web.Components;

public sealed record SafeTextSegment(string Text, string? Href);

/// <summary>
/// Splits untrusted plain text into display text and explicitly safe external
/// links. Only absolute HTTP(S) URLs without embedded credentials are linked.
/// The UI must render segment text as normal Razor content (never MarkupString).
/// </summary>
public static class SafeTextLinkParser
{
    private static readonly Regex UrlPattern = new(
        @"https?://[^\\s<>""']+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<SafeTextSegment> Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return Array.Empty<SafeTextSegment>();

        var segments = new List<SafeTextSegment>();
        var position = 0;

        foreach (Match match in UrlPattern.Matches(text))
        {
            if (match.Index > position)
                segments.Add(new SafeTextSegment(text[position..match.Index], null));

            var candidate = match.Value;
            var link = candidate.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}');
            var suffix = candidate[link.Length..];

            if (IsSafeHttpUrl(link))
                segments.Add(new SafeTextSegment(link, link));
            else
                segments.Add(new SafeTextSegment(link, null));

            if (suffix.Length > 0)
                segments.Add(new SafeTextSegment(suffix, null));

            position = match.Index + match.Length;
        }

        if (position < text.Length)
            segments.Add(new SafeTextSegment(text[position..], null));

        return segments;
    }

    private static bool IsSafeHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrWhiteSpace(uri.Host)
        && string.IsNullOrEmpty(uri.UserInfo);
}
