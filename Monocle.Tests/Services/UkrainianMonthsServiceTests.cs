using Monocle.Services;

namespace Monocle.Tests.Services;

public class UkrainianMonthsServiceTests
{
    [Theory]
    [InlineData(1, "Січень")]
    [InlineData(6, "Червень")]
    [InlineData(12, "Грудень")]
    public void GetName_ReturnsNominativeName(int month, string expected)
    {
        // Act
        var name = UkrainianMonthsService.GetName(month);

        // Assert
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void GetName_MonthOutOfRange_Throws(int month)
    {
        // Act
        var exception = Record.Exception(() => UkrainianMonthsService.GetName(month));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }

    [Theory]
    [InlineData("січня", 1)]
    [InlineData("червня", 6)]
    [InlineData("ГРУДНЯ", 12)]
    public void FromGenitive_GenitiveName_ReturnsMonthNumber(string name, int expected)
    {
        // Act
        var month = UkrainianMonthsService.FromGenitive(name);

        // Assert
        Assert.Equal(expected, month);
    }

    [Theory]
    [InlineData("червень")]
    [InlineData("")]
    [InlineData("june")]
    public void FromGenitive_NotGenitiveName_ReturnsZero(string name)
    {
        // Act
        var month = UkrainianMonthsService.FromGenitive(name);

        // Assert
        Assert.Equal(0, month);
    }

    [Fact]
    public void Genitive_HasTwelveMonthsInOrder()
    {
        // Act
        var genitive = UkrainianMonthsService.Genitive;

        // Assert
        Assert.Equal(12, genitive.Count);
        Assert.Equal("січня", genitive[0]);
        Assert.Equal("грудня", genitive[11]);
    }
}
