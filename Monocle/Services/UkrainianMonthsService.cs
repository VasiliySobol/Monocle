namespace Monocle.Services;

public static class UkrainianMonthsService
{
    private static readonly string[] NominativeNames =
    [
        "Січень",
        "Лютий",
        "Березень",
        "Квітень",
        "Травень",
        "Червень",
        "Липень",
        "Серпень",
        "Вересень",
        "Жовтень",
        "Листопад",
        "Грудень"
    ];

    // Receipts write the period with the month name in the genitive case: "червня 2026".
    private static readonly string[] GenitiveNames =
    [
        "січня",
        "лютого",
        "березня",
        "квітня",
        "травня",
        "червня",
        "липня",
        "серпня",
        "вересня",
        "жовтня",
        "листопада",
        "грудня"
    ];

    public static IReadOnlyList<string> Genitive { get; } = Array.AsReadOnly(GenitiveNames);

    // Returns the nominative month name for the month number (1-12), e.g. "Червень" for 6.
    public static string GetName(int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, NominativeNames.Length);

        return NominativeNames[month - 1];
    }

    // Returns the month number (1-12), or 0 if the name is not a genitive month name.
    public static int FromGenitive(string name)
    {
        return Array.FindIndex(GenitiveNames, genitive => genitive.Equals(name, StringComparison.OrdinalIgnoreCase)) + 1;
    }
}
