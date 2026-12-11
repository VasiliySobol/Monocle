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
        // Act
        var period = ReceiptPeriodService.Parse(text);

        // Assert
        Assert.Equal(new DateOnly(year, month, 1), period);
    }

    [Fact]
    public void Parse_DateRange_WinsOverBareMonthName()
    {
        // Arrange
        // The bare "month year" regex alone would take the earlier "квітня 2026".
        var text = "Борг за квітня 2026. Період: 01 травня 2026 - 31 травня 2026";

        // Act
        var period = ReceiptPeriodService.Parse(text);

        // Assert
        Assert.Equal(new DateOnly(2026, 5, 1), period);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Квитанція без періоду")]
    [InlineData("Дата платежу: 15 червня 2026")]
    [InlineData("червня 00001234")]
    public void Parse_NoPeriod_ReturnsNull(string text)
    {
        // Act
        var period = ReceiptPeriodService.Parse(text);

        // Assert
        Assert.Null(period);
    }

    [Theory]
    [InlineData(2026, 3, 15, 2026, 2)]
    [InlineData(2026, 1, 1, 2025, 12)]
    public void GetFallbackPeriod_ReturnsPreviousMonth(int year, int month, int day, int expectedYear, int expectedMonth)
    {
        // Arrange
        var today = new DateOnly(year, month, day);

        // Act
        var fallback = ReceiptPeriodService.GetFallbackPeriod(today);

        // Assert
        Assert.Equal(new DateOnly(expectedYear, expectedMonth, 1), fallback);
    }

    [Fact]
    public void GetCommonPeriod_SamePeriodIgnoringMissing_ReturnsIt()
    {
        // Arrange
        var period = new DateOnly(2026, 4, 1);
        RenameEntry[] entries = [new() { Period = period }, new() { Period = null }, new() { Period = period }];

        // Act
        var commonPeriod = ReceiptPeriodService.GetCommonPeriod(entries);

        // Assert
        Assert.Equal(period, commonPeriod);
    }

    [Fact]
    public void GetCommonPeriod_DifferentPeriods_ReturnsNull()
    {
        // Arrange
        RenameEntry[] entries = [new() { Period = new DateOnly(2026, 4, 1) }, new() { Period = new DateOnly(2026, 5, 1) }];

        // Act
        var commonPeriod = ReceiptPeriodService.GetCommonPeriod(entries);

        // Assert
        Assert.Null(commonPeriod);
    }

    [Fact]
    public void GetCommonPeriod_NoPeriods_ReturnsNull()
    {
        // Arrange
        RenameEntry[] entries = [new(), new()];

        // Act
        var commonPeriod = ReceiptPeriodService.GetCommonPeriod(entries);

        // Assert
        Assert.Null(commonPeriod);
    }

    [Fact]
    public void FillMissingPeriods_CommonPeriod_FillsEntriesWithoutPeriod()
    {
        // Arrange
        var period = new DateOnly(2026, 4, 1);
        List<RenameEntry> entries = [new() { Period = period }, new() { Period = null }];

        // Act
        ReceiptPeriodService.FillMissingPeriods(entries);

        // Assert
        Assert.All(entries, entry => Assert.Equal(period, entry.Period));
    }

    [Fact]
    public void FillMissingPeriods_NoCommonPeriod_LeavesEntriesUnchanged()
    {
        // Arrange
        List<RenameEntry> entries =
        [
            new() { Period = new DateOnly(2026, 4, 1) },
            new() { Period = new DateOnly(2026, 5, 1) },
            new() { Period = null }
        ];

        // Act
        ReceiptPeriodService.FillMissingPeriods(entries);

        // Assert
        Assert.Null(entries[2].Period);
    }
}
