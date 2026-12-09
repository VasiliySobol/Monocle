using System.Text.RegularExpressions;
using Monocle.Models;

namespace Monocle.Services;

public static partial class ReceiptPeriodService
{
    private static readonly string MonthGenitiveAlternatives = string.Join("|", UkrainianMonthsService.Genitive);

    private const RegexOptions PeriodRegexOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Electricity: "01 квітня 2026 - 30 квітня 2026", the period is the month of the start date.
    private static readonly Regex DateRangePeriodRegex = new(
        $@"\d{{1,2}}\s*(?<month>{MonthGenitiveAlternatives})\s*(?<year>\d{{4}})\s*[-–—]\s*\d{{1,2}}\s*(?:{MonthGenitiveAlternatives})\s*\d{{4}}",
        PeriodRegexOptions);

    // Rent: "період 03.2026" (or "период 03.2026").
    [GeneratedRegex(@"пер[іи]од\D{0,20}?(?<month>0[1-9]|1[0-2])\.(?<year>\d{4})", PeriodRegexOptions)]
    private static partial Regex NumericPeriodRegex();

    // Other utilities: "червня 2026". A day number in front means a date, not a period.
    private static readonly Regex MonthNamePeriodRegex = new(
        $@"(?<!\d\s*)(?<month>{MonthGenitiveAlternatives})\s*(?<year>\d{{4}})",
        PeriodRegexOptions);

    // The most specific formats go first, so a date range is not taken for a bare "month year".
    private static readonly Regex[] PeriodRegexes = [DateRangePeriodRegex, NumericPeriodRegex(), MonthNamePeriodRegex];

    public static DateOnly? Parse(string text)
    {
        var match = PeriodRegexes.Select(regex => regex.Match(text)).FirstOrDefault(candidate => candidate.Success);

        if (match == null)
        {
            return null;
        }

        var monthValue = match.Groups["month"].Value;
        var month = int.TryParse(monthValue, out var numericMonth)
            ? numericMonth
            : UkrainianMonthsService.FromGenitive(monthValue);

        // A number like "00001234" right after a month name gives year 0, which is not a valid date.
        if (!int.TryParse(match.Groups["year"].Value, out var year) || year < DateOnly.MinValue.Year || month == 0)
        {
            return null;
        }

        return new DateOnly(year, month, 1);
    }

    // The period of the receipts that have one, if it is the same for all of them.
    public static DateOnly? GetCommonPeriod(IEnumerable<RenameEntry> entries)
    {
        var periods = entries
            .Where(entry => entry.Period.HasValue)
            .Select(entry => entry.Period!.Value)
            .Distinct()
            .ToList();

        return periods.Count == 1 ? periods[0] : null;
    }

    // Receipts are usually paid for the previous month, so it is taken when a receipt has no period.
    public static DateOnly GetFallbackPeriod(DateOnly today)
    {
        return new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
    }

    // Some receipts (e.g. Dniprovodokanal service) do not mention the period, they take the common one.
    public static void FillMissingPeriods(List<RenameEntry> entries)
    {
        var commonPeriod = GetCommonPeriod(entries);

        if (commonPeriod == null)
        {
            return;
        }

        foreach (var entry in entries.Where(entry => entry.Period == null))
        {
            entry.Period = commonPeriod;
        }
    }
}
