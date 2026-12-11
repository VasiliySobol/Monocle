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
        Assert.Equal(expected, UkrainianMonthsService.GetName(month));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void GetName_MonthOutOfRange_Throws(int month)
    {
        Assert.Throws<IndexOutOfRangeException>(() => UkrainianMonthsService.GetName(month));
    }

    [Theory]
    [InlineData("січня", 1)]
    [InlineData("червня", 6)]
    [InlineData("ГРУДНЯ", 12)]
    public void FromGenitive_GenitiveName_ReturnsMonthNumber(string name, int expected)
    {
        Assert.Equal(expected, UkrainianMonthsService.FromGenitive(name));
    }

    [Theory]
    [InlineData("червень")]
    [InlineData("")]
    [InlineData("june")]
    public void FromGenitive_NotGenitiveName_ReturnsZero(string name)
    {
        Assert.Equal(0, UkrainianMonthsService.FromGenitive(name));
    }

    [Fact]
    public void Genitive_HasTwelveMonthsInOrder()
    {
        Assert.Equal(12, UkrainianMonthsService.Genitive.Count);
        Assert.Equal("січня", UkrainianMonthsService.Genitive[0]);
        Assert.Equal("грудня", UkrainianMonthsService.Genitive[11]);
    }
}
