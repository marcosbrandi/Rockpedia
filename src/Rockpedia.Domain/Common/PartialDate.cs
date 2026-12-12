using System.Globalization;

namespace Rockpedia.Domain.Common;

/// <summary>Closed precision set for partial dates (owner decision Q6).</summary>
public enum PartialDatePrecision
{
    Exact,
    Circa,
    Before,
    After,
    OnOrBefore,
    OnOrAfter,
}

/// <summary>
/// A partial date stored as <c>YYYY</c>, <c>YYYY-MM</c> or <c>YYYY-MM-DD</c>
/// plus a precision from the closed Q6 set. Chronology checks compare the
/// interval each date may denote and only ever warn: they never block a save.
/// </summary>
public sealed record PartialDate
{
    private PartialDate()
    {
        Value = string.Empty;
    }

    private PartialDate(int year, int? month, int? day, PartialDatePrecision precision)
    {
        Value = (month, day) switch
        {
            (null, _) => year.ToString("D4", CultureInfo.InvariantCulture),
            (var m, null) => $"{year:D4}-{m:D2}",
            (var m, var d) => $"{year:D4}-{m:D2}-{d:D2}",
        };
        Precision = precision;
    }

    /// <summary>The stored <c>YYYY[-MM[-DD]]</c> value (Q6).</summary>
    public string Value { get; private set; }

    public int Year => int.Parse(Value[..4], CultureInfo.InvariantCulture);

    public int? Month => Value.Length >= 7
        ? int.Parse(Value[5..7], CultureInfo.InvariantCulture)
        : null;

    public int? Day => Value.Length >= 10
        ? int.Parse(Value[8..10], CultureInfo.InvariantCulture)
        : null;

    public PartialDatePrecision Precision { get; private set; }

    public static PartialDate Create(
        int year,
        int? month = null,
        int? day = null,
        PartialDatePrecision precision = PartialDatePrecision.Exact)
    {
        if (year is < 1 or > 9999)
        {
            throw new DomainException("Partial date year must be between 1 and 9999.");
        }

        if (month is < 1 or > 12)
        {
            throw new DomainException("Partial date month must be between 1 and 12.");
        }

        if (day is not null && month is null)
        {
            throw new DomainException("A partial date day requires a month.");
        }

        if (day is not null && (day < 1 || day > DateTime.DaysInMonth(year, month!.Value)))
        {
            throw new DomainException("Partial date day is not valid for its month and year.");
        }

        return new PartialDate(year, month, day, precision);
    }

    /// <summary>
    /// Parses the stored form. A null or empty precision means
    /// <see cref="PartialDatePrecision.Exact"/> (Q6).
    /// </summary>
    public static PartialDate Parse(string value, string? precision = null)
    {
        var text = Guard.RequiredText(value, "Partial date");
        var parts = text.Split('-');
        if (parts.Length is < 1 or > 3
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || parts[0].Length != 4)
        {
            throw new DomainException($"Partial date '{value}' is not in YYYY[-MM[-DD]] form.");
        }

        int? month = null;
        int? day = null;
        if (parts.Length >= 2)
        {
            if (parts[1].Length != 2
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parsedMonth))
            {
                throw new DomainException($"Partial date '{value}' is not in YYYY[-MM[-DD]] form.");
            }

            month = parsedMonth;
        }

        if (parts.Length == 3)
        {
            if (parts[2].Length != 2
                || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var parsedDay))
            {
                throw new DomainException($"Partial date '{value}' is not in YYYY[-MM[-DD]] form.");
            }

            day = parsedDay;
        }

        return Create(year, month, day, ParsePrecision(precision));
    }

    public static PartialDatePrecision ParsePrecision(string? precision) =>
        precision?.Trim().ToLowerInvariant() switch
        {
            null or "" or "exact" => PartialDatePrecision.Exact,
            "circa" => PartialDatePrecision.Circa,
            "before" => PartialDatePrecision.Before,
            "after" => PartialDatePrecision.After,
            "on_or_before" => PartialDatePrecision.OnOrBefore,
            "on_or_after" => PartialDatePrecision.OnOrAfter,
            _ => throw new DomainException($"Unknown partial date precision '{precision}'."),
        };

    public string ToStorageValue() => Value;

    public string PrecisionStorageValue => Precision switch
    {
        PartialDatePrecision.Exact => "exact",
        PartialDatePrecision.Circa => "circa",
        PartialDatePrecision.Before => "before",
        PartialDatePrecision.After => "after",
        PartialDatePrecision.OnOrBefore => "on_or_before",
        PartialDatePrecision.OnOrAfter => "on_or_after",
        _ => throw new DomainException($"Unknown partial date precision '{Precision}'."),
    };

    /// <summary>The interval this date may denote; a null bound is unbounded.</summary>
    public (DateOnly? Earliest, DateOnly? Latest) DenotedInterval
    {
        get
        {
            var start = new DateOnly(Year, Month ?? 1, Day ?? 1);
            var end = (Month, Day) switch
            {
                (null, _) => new DateOnly(Year, 12, 31),
                (var month, null) => new DateOnly(Year, month.Value, DateTime.DaysInMonth(Year, month.Value)),
                _ => start,
            };

            return Precision switch
            {
                PartialDatePrecision.Before => (null, start.AddDays(-1)),
                PartialDatePrecision.After => (end.AddDays(1), null),
                PartialDatePrecision.OnOrBefore => (null, end),
                PartialDatePrecision.OnOrAfter => (start, null),
                _ => (start, end),
            };
        }
    }

    /// <summary>
    /// True only on a definite inconsistency (Q6): this date's interval ends
    /// before the other interval begins. Ambiguous overlap, and any
    /// <see cref="PartialDatePrecision.Circa"/> side, never counts as definite.
    /// Callers surface this as a warning; it must not block saving.
    /// </summary>
    public bool IsDefinitelyBefore(PartialDate other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Precision == PartialDatePrecision.Circa
            || other.Precision == PartialDatePrecision.Circa)
        {
            return false;
        }

        var (_, latest) = DenotedInterval;
        var (otherEarliest, _) = other.DenotedInterval;
        return latest is not null && otherEarliest is not null && latest < otherEarliest;
    }

    public override string ToString() => ToStorageValue();
}
