using System.Text.RegularExpressions;

namespace Monocle.Services;

public static partial class NamingPatternService
{
    private const string YearToken = "YYYY";
    private const string MonthToken = "MM";

    // Embedded into a regex character class, so '-' must stay last to be taken literally, not as a range.
    private const string Separators = "._ -";
    private static readonly char[] SeparatorChars = Separators.ToCharArray();

    // Matches characters not allowed in the pattern: anything but tokens, digits and simple separators.
    [GeneratedRegex("[^YM0-9" + Separators + "]")]
    private static partial Regex InvalidPatternCharsRegex();

    // Matches a standalone 4-digit year written explicitly in the pattern.
    [GeneratedRegex(@"(?<!\d)\d{4}(?!\d)")]
    private static partial Regex LiteralYearRegex();

    // Matches a standalone 2-digit month (01-12) written explicitly in the pattern.
    [GeneratedRegex(@"(?<!\d)(0[1-9]|1[0-2])(?!\d)")]
    private static partial Regex LiteralMonthRegex();

    // Matches token letters left after replacement, e.g. the extra one in "YYYYY" or a lone "M".
    [GeneratedRegex("[YM]")]
    private static partial Regex LeftoverTokenCharsRegex();

    // Drops everything from the pattern except the date part: tokens, digits and separators.
    public static string Sanitize(string pattern)
    {
        return InvalidPatternCharsRegex().Replace(pattern.ToUpperInvariant(), string.Empty);
    }

    // Builds the new file name by prefixing the base name with the date part of the pattern.
    public static string Apply(string pattern, string baseName, DateOnly? period, DateOnly fallbackPeriod)
    {
        var date = period ?? fallbackPeriod;
        var datePart = pattern
            .Replace(YearToken, date.Year.ToString())
            .Replace(MonthToken, date.Month.ToString("D2"));

        datePart = LeftoverTokenCharsRegex().Replace(datePart, string.Empty).Trim(SeparatorChars);

        return string.IsNullOrEmpty(datePart) ? baseName : $"{datePart} {baseName}";
    }

    // Builds the subfolder name like "2026.04 Квітень" from the pattern and the receipt period.
    public static string GetSubfolderName(string pattern, DateOnly? period, DateOnly fallbackPeriod)
    {
        var (year, month) = ResolvePeriod(pattern, period ?? fallbackPeriod);

        return $"{year}.{month:D2} {UkrainianMonthsService.GetName(month)}";
    }

    // Resolves the subfolder year and month, a literal one in the pattern wins over the period.
    private static (int Year, int Month) ResolvePeriod(string pattern, DateOnly period)
    {
        var year = ResolveLiteral(pattern, YearToken, LiteralYearRegex(), period.Year);
        var month = ResolveLiteral(pattern, MonthToken, LiteralMonthRegex(), period.Month);

        return (year, month);
    }

    // Takes a literal value from the pattern, but only when the pattern has no token for it.
    private static int ResolveLiteral(string pattern, string token, Regex literalRegex, int periodValue)
    {
        if (pattern.Contains(token))
        {
            return periodValue;
        }

        var literal = literalRegex.Match(pattern);

        return literal.Success ? int.Parse(literal.Value) : periodValue;
    }
}
