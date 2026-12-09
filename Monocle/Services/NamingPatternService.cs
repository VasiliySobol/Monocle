using System.Text.RegularExpressions;

namespace Monocle.Services;

public static partial class NamingPatternService
{
    private const string YearToken = "YYYY";
    private const string MonthToken = "MM";

    // Embedded into a regex character class, so '-' must stay last to be taken literally, not as a range.
    private const string Separators = "._ -";
    private static readonly char[] SeparatorChars = Separators.ToCharArray();

    // Only the date part is allowed in the naming pattern: tokens, digits and simple separators.
    [GeneratedRegex("[^YM0-9" + Separators + "]")]
    private static partial Regex InvalidPatternCharsRegex();

    // A standalone 4-digit year / 2-digit month written explicitly in the naming pattern.
    [GeneratedRegex(@"(?<!\d)\d{4}(?!\d)")]
    private static partial Regex LiteralYearRegex();

    [GeneratedRegex(@"(?<!\d)(0[1-9]|1[0-2])(?!\d)")]
    private static partial Regex LiteralMonthRegex();

    // Letters left after the tokens are replaced, e.g. the extra one in "YYYYY" or a lone "M".
    [GeneratedRegex("[YM]")]
    private static partial Regex LeftoverTokenCharsRegex();

    // The pattern describes the date part only, so everything else is dropped.
    public static string Sanitize(string pattern)
    {
        return InvalidPatternCharsRegex().Replace(pattern.ToUpperInvariant(), string.Empty);
    }

    public static string Apply(string pattern, string baseName, DateOnly? period, DateOnly fallbackPeriod)
    {
        var date = period ?? fallbackPeriod;
        var datePart = pattern
            .Replace(YearToken, date.Year.ToString())
            .Replace(MonthToken, date.Month.ToString("D2"));

        datePart = LeftoverTokenCharsRegex().Replace(datePart, string.Empty).Trim(SeparatorChars);

        return string.IsNullOrEmpty(datePart) ? baseName : $"{datePart} {baseName}";
    }

    public static string GetSubfolderName(string pattern, DateOnly? period, DateOnly fallbackPeriod)
    {
        var (year, month) = ResolvePeriod(pattern, period ?? fallbackPeriod);

        return $"{year}.{month:D2} {UkrainianMonthsService.GetName(month)}";
    }

    // YYYY / MM tokens resolve to the receipt period, or to the fallback one when the receipt has none.
    // A literal year or month in the pattern wins.
    private static (int Year, int Month) ResolvePeriod(string pattern, DateOnly period)
    {
        var year = ResolveLiteral(pattern, YearToken, LiteralYearRegex(), period.Year);
        var month = ResolveLiteral(pattern, MonthToken, LiteralMonthRegex(), period.Month);

        return (year, month);
    }

    // A literal value is looked for only when the pattern has no token for it.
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
