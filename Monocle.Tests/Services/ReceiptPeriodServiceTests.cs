using Monocle.Models;
using Monocle.Services;

namespace Monocle.Tests.Services;

public class ReceiptPeriodServiceTests
{
    [Theory]
    [InlineData("Період: 01 квітня 2026 - 30 квітня 2026", 2026, 4)]
    [InlineData("15 березня 2026 – 14 квітня 2026", 2026, 3)]
    [InlineData("Оплата за період 03.2026", 2026, 3)]
    [InlineData("период 11.2025", 2025, 11)]
    [InlineData("Нараховано за червня 2026", 2026, 6)]
    public void Parse_KnownFormat_ReturnsFirstDayOfPeriod(string text, int year, int month)
    {
        Assert.Equal(new DateOnly(year, month, 1), ReceiptPeriodService.Parse(text));
    }

    [Fact]
    public void Parse_DateRange_WinsOverBareMonthName()
    {
        // The bare "month year" regex alone would take the earlier "квітня 2026".
        var text = "Борг за квітня 2026. Період: 01 травня 2026 - 31 травня 2026";

        Assert.Equal(new DateOnly(2026, 5, 1), ReceiptPeriodService.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Квитанція без періоду")]
    [InlineData("Дата платежу: 15 червня 2026")]
    [InlineData("червня 00001234")]
    public void Parse_NoPeriod_ReturnsNull(string text)
    {
        Assert.Null(ReceiptPeriodService.Parse(text));
    }

    [Theory]
    [InlineData(2026, 3, 15, 2026, 2)]
    [InlineData(2026, 1, 1, 2025, 12)]
    public void GetFallbackPeriod_ReturnsPreviousMonth(int year, int month, int day, int expectedYear, int expectedMonth)
    {
        var fallback = ReceiptPeriodService.GetFallbackPeriod(new DateOnly(year, month, day));

        Assert.Equal(new DateOnly(expectedYear, expectedMonth, 1), fallback);
    }

    [Fact]
    public void GetCommonPeriod_SamePeriodIgnoringMissing_ReturnsIt()
    {
        var period = new DateOnly(2026, 4, 1);
        RenameEntry[] entries = [new() { Period = period }, new() { Period = null }, new() { Period = period }];

        Assert.Equal(period, ReceiptPeriodService.GetCommonPeriod(entries));
    }

    [Fact]
    public void GetCommonPeriod_DifferentPeriods_ReturnsNull()
    {
        RenameEntry[] entries = [new() { Period = new DateOnly(2026, 4, 1) }, new() { Period = new DateOnly(2026, 5, 1) }];

        Assert.Null(ReceiptPeriodService.GetCommonPeriod(entries));
    }

    [Fact]
    public void GetCommonPeriod_NoPeriods_ReturnsNull()
    {
        Assert.Null(ReceiptPeriodService.GetCommonPeriod([new RenameEntry(), new RenameEntry()]));
    }

    [Fact]
    public void FillMissingPeriods_CommonPeriod_FillsEntriesWithoutPeriod()
    {
        var period = new DateOnly(2026, 4, 1);
        List<RenameEntry> entries = [new() { Period = period }, new() { Period = null }];

        ReceiptPeriodService.FillMissingPeriods(entries);

        Assert.All(entries, entry => Assert.Equal(period, entry.Period));
    }

    [Fact]
    public void FillMissingPeriods_NoCommonPeriod_LeavesEntriesUnchanged()
    {
        List<RenameEntry> entries =
        [
            new() { Period = new DateOnly(2026, 4, 1) },
            new() { Period = new DateOnly(2026, 5, 1) },
            new() { Period = null }
        ];

        ReceiptPeriodService.FillMissingPeriods(entries);

        Assert.Null(entries[2].Period);
    }
}
