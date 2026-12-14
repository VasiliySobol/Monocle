namespace Monocle.Services;

public static class UkrainianPluralService
{
    // Returns the noun form agreeing with the count: one for 1, 21, 31, few for 2-4, 22-24, many for 0, 5-20, 25-30.
    public static string GetForm(int count, string one, string few, string many)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        // 11-14 end in 1-4 but still take the "many" form: "11 файлів", "14 файлів".
        if (count % 100 is >= 11 and <= 14)
        {
            return many;
        }

        return (count % 10) switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many
        };
    }
}
